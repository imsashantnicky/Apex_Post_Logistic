using ApexPost.Api.Security;
using ApexPost.Application.Tracking;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ApexPost.Api.Controllers;

/// <summary>
/// POST /dev/admin-token: the Admin panel's sign-in in Development. It checks the one admin account from
/// user-secrets and answers a 30-minute Admin token signed with the same key as /dev/token, and on request a refresh
/// token for <see cref="RefreshTokenController"/>. Outside Development this controller is not registered at all
/// (<see cref="DevelopmentOnlyControllers"/>), so the route answers 404. It is rate-limited per client address and
/// left out of the OpenAPI documents.
/// </summary>
[ApiController]
[ApiVersionNeutral]
[ApiExplorerSettings(IgnoreApi = true)]
[AllowAnonymous]
[Route(Route)]
[ProducesJson]
[EnableRateLimiting(RateLimitPolicy)]
public sealed class AdminTokenController(DevAdminSignIn signIn, IRefreshTokenStore refreshTokens) : ControllerBase
{
    /// <summary>The route of the endpoint.</summary>
    public const string Route = "dev/admin-token";

    /// <summary>The rate-limiting policy: a few attempts per minute and client address.</summary>
    public const string RateLimitPolicy = "admin-login";

    /// <summary>The one answer for an unknown user or a wrong password.</summary>
    public const string InvalidCredentialsDetail = "The user name or password is not correct.";

    /// <summary>The detail of a 500 when the admin account or the signing key is missing.</summary>
    public const string NotConfiguredDetail =
        "No admin account or JWT signing key is configured. Run dotnet run scripts/setup-admin-secret.cs and " +
        "dotnet user-jwts create --project src/ApexPost.Api once.";

    /// <summary>
    /// 200 with a 30-minute Admin token; 400 for a missing field; 401 for wrong credentials (one generic message);
    /// 429 after too many attempts; 500 when the account or the signing key is not configured.
    /// </summary>
    /// <param name="request">The admin user name and password.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    [HttpPost]
    [Consumes(ApiRoutes.Json)]
    public async Task<ActionResult<AdminTokenResponse>> Issue(
        AdminTokenRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        return signIn.TrySignIn(request.Username ?? string.Empty, request.Password ?? string.Empty, out var token)
            switch
            {
                AdminSignInOutcome.SignedIn => Ok(request.IncludeRefreshToken
                    ? await WithRefreshTokenAsync(token!, cancellationToken)
                    : token),
                AdminSignInOutcome.InvalidCredentials => Problem(
                    statusCode: StatusCodes.Status401Unauthorized,
                    title: "Unauthorized",
                    detail: InvalidCredentialsDetail),
                _ => Problem(
                    statusCode: StatusCodes.Status500InternalServerError,
                    title: "Server error",
                    detail: NotConfiguredDetail),
            };
    }

    private async Task<AdminTokenResponse> WithRefreshTokenAsync(
        AdminTokenResponse token,
        CancellationToken cancellationToken)
    {
        var refresh = await refreshTokens.CreateAsync(token.Username, cancellationToken);
        return token with { RefreshToken = refresh.Value, RefreshTokenExpiresAtUtc = refresh.ExpiresAtUtc };
    }
}
