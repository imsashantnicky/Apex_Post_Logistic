using System.Net.Http.Headers;

namespace ApexPost.Branch.Services;

/// <summary>Adds "Authorization: Bearer {token}" to every request while somebody is signed in.</summary>
/// <param name="session">Holds the token; read on each request, so a new sign-in applies at once.</param>
public sealed class AuthHeaderHandler(SessionContext session) : DelegatingHandler(new HttpClientHandler())
{
    /// <inheritdoc />
    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (session.AccessToken is { } token)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return base.SendAsync(request, cancellationToken);
    }
}
