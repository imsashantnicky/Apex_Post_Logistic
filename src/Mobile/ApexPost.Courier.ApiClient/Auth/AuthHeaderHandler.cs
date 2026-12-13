using System.Net;
using System.Net.Http.Headers;

namespace ApexPost.Courier.ApiClient.Auth;

/// <summary>
/// Adds <c>Authorization: Bearer &lt;token&gt;</c> to every request of the typed client, reading the token from
/// <see cref="IAccessTokenStore"/> on each call so a new sign-in applies at once. A 401 for the stored token clears it.
/// The token is never logged.
/// </summary>
/// <param name="tokens">Where the token is kept (SecureStorage in the app).</param>
public sealed class AuthHeaderHandler(IAccessTokenStore tokens) : DelegatingHandler
{
    /// <summary>The authentication scheme the API expects.</summary>
    public const string Scheme = "Bearer";

    /// <inheritdoc />
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        // A header set by the caller (for example a one-off token) wins over the stored token.
        var usesStoredToken = false;
        if (request.Headers.Authorization is null)
        {
            var token = await tokens.GetAccessTokenAsync(cancellationToken).ConfigureAwait(false);
            if (!string.IsNullOrWhiteSpace(token))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue(Scheme, token.Trim());
                usesStoredToken = true;
            }
        }

        var response = await base.SendAsync(request, cancellationToken).ConfigureAwait(false);

        // The API refused the stored token (expired, revoked, signed with an old key): forget it on every call path,
        // not only during sync, so the next screen asks the courier to sign in again (MOBILE-SECURITY.md M-4).
        if (usesStoredToken && response.StatusCode == HttpStatusCode.Unauthorized)
        {
            tokens.Clear();
        }

        return response;
    }
}
