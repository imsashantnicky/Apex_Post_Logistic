using ApexPost.Api.Security;
using ApexPost.Application.Tracking;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ApexPost.Api.Controllers;

/// <summary>
/// POST /dev/refresh-token: a new Admin token without the password, for a signed-in branch counter. Like the sign-in
/// it exists in Development only (<see cref="DevelopmentOnlyControllers"/>), is rate-limited per client address and is
/// left out of the OpenAPI documents. It is anonymous because the access token has usually expired by then.
/// </summary>
[ApiController]
[ApiVersionNeutral]
[ApiExplorerSettings(IgnoreApi = true)]
[AllowAnonymous]
[Route(Route)]
[ProducesJson]
[EnableRateLimiting(RateLimitPolicy)]
public sealed class RefreshTokenController(IRefreshTokenStore refreshTokens, DevAdminSignIn signIn) : ControllerBase
{
    /// <summary>The route of the endpoint.</summary>
    public const string Route = "dev/refresh-token";

    /// <summary>The rate-limiting policy, separate from the sign-in.</summary>
    public const string RateLimitPolicy = "refresh-token";

    /// <summary>The one answer for an unknown, expired, used or revoked token.</summary>
    public const string InvalidTokenDetail = "The refresh token is not valid. Sign in again.";

    /// <summary>
    /// 200 with a new access token and a new refresh token; the sent one stops working. 400 without a token; 401 for a
    /// token that is not valid; 429 after too many calls; 500 when the signing key is not configured.
    /// </summary>
    /// <param name="request">The refresh token.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    [HttpPost]
    [Consumes(ApiRoutes.Json)]
    public async Task<ActionResult<AdminTokenResponse>> Refresh(
        RefreshTokenRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var next = await refreshTokens.RotateAsync(request.RefreshToken!, cancellationToken);
        AdminTokenResponse? token = null;
        var outcome = next is null
            ? AdminSignInOutcome.InvalidCredentials
            : signIn.TryRenew(next.Username, out token);
        return outcome switch
        {
            AdminSignInOutcome.SignedIn => Ok(token! with
            {
                RefreshToken = next!.Value,
                RefreshTokenExpiresAtUtc = next.ExpiresAtUtc,
            }),
            AdminSignInOutcome.InvalidCredentials => Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Unauthorized",
                detail: InvalidTokenDetail),
            _ => Problem(
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Server error",
                detail: AdminTokenController.NotConfiguredDetail),
        };
    }

    /// <summary>
    /// 204: the sign-in of this token has ended, also when the token was not valid. Access tokens stay valid until
    /// they expire.
    /// </summary>
    /// <param name="request">The refresh token.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    [HttpPost("revoke")]
    [Consumes(ApiRoutes.Json)]
    public async Task<IActionResult> Revoke(RefreshTokenRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        await refreshTokens.RevokeAsync(request.RefreshToken!, cancellationToken);
        return NoContent();
    }
}
