using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using ApexPost.Branch.Models;

namespace ApexPost.Branch.Services;

/// <summary>
/// Adds "Authorization: Bearer {token}" from the secure storage to every request. When the API refuses the access token
/// with a 401, it gets a new one with the refresh token and sends the request again, once. The API decides what has
/// expired, so a wrong clock on the device doesn't matter.
/// </summary>
/// <param name="storage">Holds the tokens; read on each request, so a new sign-in applies at once.</param>
/// <param name="inner">Sends the requests.</param>
public sealed class AuthTokenHandler(TokenStorageService storage, HttpMessageHandler inner) : DelegatingHandler(inner)
{
    private const string RefreshRoute = "dev/refresh-token";

    private static readonly TimeSpan RefreshTimeout = TimeSpan.FromSeconds(10);

    private readonly SemaphoreSlim _refreshing = new(1, 1);

    /// <inheritdoc />
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (await storage.GetAsync() is not { } tokens)
        {
            return await base.SendAsync(request, cancellationToken);
        }

        var response = await SendWithTokenAsync(request, tokens, cancellationToken);
        if (response.StatusCode != HttpStatusCode.Unauthorized)
        {
            return response;
        }

        try
        {
            if (await RenewAsync(tokens, cancellationToken) is not { } renewed)
            {
                return response;
            }

            response.Dispose();
            return await SendWithTokenAsync(request, renewed, cancellationToken);
        }
        catch
        {
            response.Dispose();
            throw;
        }
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _refreshing.Dispose();
        }

        base.Dispose(disposing);
    }

    private Task<HttpResponseMessage> SendWithTokenAsync(
        HttpRequestMessage request,
        SignInTokens tokens,
        CancellationToken cancellationToken)
    {
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tokens.AccessToken);
        return base.SendAsync(request, cancellationToken);
    }

    // The dashboard gets several 401s at once, and a refresh token works only once: the first call renews, the others
    // wait and find the new token. Null means the user has to sign in again.
    private async Task<SignInTokens?> RenewAsync(SignInTokens refused, CancellationToken cancellationToken)
    {
        await _refreshing.WaitAsync(cancellationToken);
        try
        {
            var current = await storage.GetAsync();
            if (current is null || current.AccessToken != refused.AccessToken)
            {
                return current;
            }

            return current.RefreshToken is null ? null : await ExchangeAsync(current, current.RefreshToken);
        }
        finally
        {
            _refreshing.Release();
        }
    }

    // Not cancelled with the page that asked: the API may have used up the refresh token already, and then its answer
    // must be kept.
    private async Task<SignInTokens?> ExchangeAsync(SignInTokens current, string refreshToken)
    {
        using var timeout = new CancellationTokenSource(RefreshTimeout);
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(ApiSettings.BaseUri, RefreshRoute))
        {
            Content = JsonContent.Create(new { refreshToken }),
        };
        using var response = await base.SendAsync(request, timeout.Token);
        if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.BadRequest or HttpStatusCode.NotFound)
        {
            // Removed here, so the calls that wait don't send the refused token again.
            storage.Clear();
            return null;
        }

        // Any other failure (429, 500) says nothing about the token: the call fails like one without a connection, and
        // the user can try again.
        response.EnsureSuccessStatusCode();
        var answer = await response.Content.ReadFromJsonAsync<TokenResponse>(timeout.Token);

        // Not kept when the user signed out in the meantime.
        var isStillSignedIn = (await storage.GetAsync())?.AccessToken == current.AccessToken;
        return answer?.ToTokens(current.UserName) is { } renewed && isStillSignedIn && await storage.SaveAsync(renewed)
            ? renewed
            : null;
    }
}
