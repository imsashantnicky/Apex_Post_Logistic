using System.Net;
using System.Net.Http.Headers;

namespace ApexPost.Admin.Auth;

/// <summary>
/// Puts the circuit's token on every API call of the typed client. Without a usable token (none, or within
/// <see cref="AdminSession.ExpiryMargin"/> of its expiry) the call is not sent at all; after a 401 from the API
/// the token is dropped. In both cases <see cref="AdminSession.Expire"/> sends the user to
/// /login?expired=true, and the caller sees a 401, which the error handler leaves to that redirect.
/// </summary>
/// <param name="session">The session of the circuit (scoped, created with the client of that circuit).</param>
public sealed class BearerTokenHandler(AdminSession session) : DelegatingHandler
{
    /// <inheritdoc />
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!session.IsActive || session.AccessToken is not { } token)
        {
            session.Expire();
            return new HttpResponseMessage(HttpStatusCode.Unauthorized) { RequestMessage = request };
        }

        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var response = await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            session.Expire();
        }

        return response;
    }
}
