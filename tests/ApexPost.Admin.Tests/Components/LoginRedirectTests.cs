using System.Reflection;
using ApexPost.Admin.Auth;
using ApexPost.Admin.Tests.Support;
using Bunit;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace ApexPost.Admin.Tests.Components;

/// <summary>
/// A signed-out visitor is sent to /login with the page they wanted as returnUrl, and every page except the
/// sign-in, sign-out and error pages requires the Admin role (so AuthorizeRouteView redirects them).
/// </summary>
[Trait("Category", "Unit")]
public sealed class LoginRedirectTests : AdminTestContext
{
    private static readonly string[] PublicPages = ["Login", "Logout", "NotFound", "Error"];

    [Fact]
    public void RedirectToLogin_SignedOutVisitorOnAPage_GoesToLoginWithReturnUrl()
    {
        // Arrange
        Navigation.NavigateTo("shipments?status=Created");

        // Act
        Render<RedirectToLogin>();

        // Assert
        Assert.Equal("http://localhost/login?returnUrl=%2Fshipments%3Fstatus%3DCreated", Navigation.Uri);
    }

    [Fact]
    public void RoutablePages_AllButPublicOnes_RequireTheAdminRole()
    {
        // Arrange
        var pages = typeof(AdminSession).Assembly.GetTypes()
            .Where(type => type.IsDefined(typeof(RouteAttribute)))
            .ToList();

        // Act
        var unprotected = pages
            .Where(page => !PublicPages.Contains(page.Name))
            .Where(page => page.GetCustomAttribute<AuthorizeAttribute>()?.Roles != AdminRoles.Admin)
            .Select(page => page.Name)
            .ToList();

        // Assert
        Assert.True(pages.Count >= 6, "The routable pages were not found.");
        Assert.Empty(unprotected);
    }

    [Theory]
    [InlineData("%2Fshipments%2FAPX-20000001", "http://localhost/shipments/APX-20000001")]
    [InlineData("%2F%2Fevil.example%2F", "http://localhost/")]
    [InlineData("https%3A%2F%2Fevil.example%2F", "http://localhost/")]
    public void SignIn_ValidCredentials_KeepsTheTokenAndReturnsOnlyToALocalPage(string returnUrl, string expected)
    {
        // Arrange
        var token = TestJwt.Create(TimeSpan.FromMinutes(30));
        Services.AddSingleton(new AdminLoginClient(new HttpClient(new TokenAnswer(token))
        {
            BaseAddress = new Uri("https://api.apexpost.test/"),
        }));
        Navigation.NavigateTo($"login?returnUrl={returnUrl}");
        var login = Render<ApexPost.Admin.Pages.Login>();
        var inputs = login.FindAll("input");
        inputs[0].Change(TestJwt.Admin);
        inputs[1].Change("Admin-password-for-tests");

        // Act
        login.Find("form").Submit();

        // Assert
        login.WaitForAssertion(() => Assert.Equal(expected, Navigation.Uri));
        Assert.Equal(token, Session.AccessToken);
        Assert.True(Session.IsActive);
    }

    private sealed class TokenAnswer(string token) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = System.Net.Http.Json.JsonContent.Create(new
                {
                    accessToken = token,
                    tokenType = "Bearer",
                    expiresAtUtc = TestJwt.Now.AddMinutes(30).UtcDateTime,
                    username = TestJwt.Admin,
                }),
            });
    }
}
