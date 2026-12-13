using System.Net;
using System.Net.Http.Json;

namespace ApexPost.Admin.Auth;

/// <summary>
/// Calls POST /dev/admin-token. This one endpoint is not part of the OpenAPI contract (it exists in Development only),
/// so it is not in the generated client; it is the only call the panel makes without the typed client, and it is a
/// typed HttpClient from IHttpClientFactory, so it carries traceparent like every other call.
/// </summary>
/// <param name="http">The typed client, with the API base address.</param>
public sealed class AdminLoginClient(HttpClient http)
{
    /// <summary>The route of the sign-in endpoint.</summary>
    public const string Route = "dev/admin-token";

    /// <summary>Signs in; the result says why when no token came back.</summary>
    /// <param name="username">The admin user name.</param>
    /// <param name="password">The admin password; sent once and not kept.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    public async Task<LoginResult> SignInAsync(string username, string password, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await http
                .PostAsJsonAsync(Route, new { username, password }, cancellationToken)
                .ConfigureAwait(false);
            return response.StatusCode switch
            {
                HttpStatusCode.OK => await TokenOfAsync(response, cancellationToken).ConfigureAwait(false),
                HttpStatusCode.Unauthorized or HttpStatusCode.BadRequest =>
                    LoginResult.Failed("The user name or password is not correct."),
                HttpStatusCode.TooManyRequests =>
                    LoginResult.Failed("Too many sign-in attempts. Wait a minute and try again."),
                HttpStatusCode.NotFound =>
                    LoginResult.Failed("The API offers no admin sign-in here (it exists in Development only)."),
                _ => LoginResult.Failed("The API could not sign you in. Check that the admin account is set up."),
            };
        }
        catch (HttpRequestException)
        {
            return LoginResult.Failed("The API cannot be reached. Is it running?");
        }
    }

    private static async Task<LoginResult> TokenOfAsync(HttpResponseMessage response, CancellationToken token)
    {
        var body = await response.Content.ReadFromJsonAsync<AdminTokenBody>(token).ConfigureAwait(false);
        return string.IsNullOrEmpty(body?.AccessToken)
            ? LoginResult.Failed("The API answered without a token.")
            : LoginResult.Succeeded(body.AccessToken);
    }

    private sealed record AdminTokenBody(string AccessToken, DateTime ExpiresAtUtc);
}
