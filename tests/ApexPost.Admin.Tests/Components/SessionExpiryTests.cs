using System.Net;
using ApexPost.Admin.Auth;
using ApexPost.Admin.Tests.Support;
using Bunit;

namespace ApexPost.Admin.Tests.Components;

/// <summary>
/// The end of a session in the browser: a 401 from the API, seen by the bearer handler, takes the user to
/// /login?expired=true, where the login page says "Your session expired, please sign in again".
/// </summary>
[Trait("Category", "Unit")]
public sealed class SessionExpiryTests : AdminTestContext
{
    private static CancellationToken Ct => Xunit.TestContext.Current.CancellationToken;

    [Fact]
    public async Task BearerTokenHandler_ApiAnswers401_RedirectsToLoginWithExpiredFlag()
    {
        // Arrange
        Render<SessionExpiryRedirect>();
        Session.SignIn(TestJwt.Create(TimeSpan.FromMinutes(30)));
        using var api = new StubHandler(HttpStatusCode.Unauthorized);
        using var client = new HttpClient(new BearerTokenHandler(Session) { InnerHandler = api })
        {
            BaseAddress = new Uri("https://api.apexpost.test/"),
        };

        // Act
        using var response = await client.GetAsync(new Uri("api/v2/shipments", UriKind.Relative), Ct);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("http://localhost/login?expired=true", Navigation.Uri);
    }

    [Fact]
    public void LoginPage_ExpiredFlag_ShowsTheSessionExpiredMessage()
    {
        // Arrange
        Navigation.NavigateTo("login?expired=true");

        // Act
        var page = Render<ApexPost.Admin.Pages.Login>();

        // Assert
        Assert.Equal(
            "Your session expired, please sign in again",
            page.Find("[data-testid=expired]").TextContent.Trim());
    }

    private sealed class StubHandler(HttpStatusCode status) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(status));
    }
}
