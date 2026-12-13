using System.Net;
using ApexPost.IntegrationTests.Support;
using Microsoft.AspNetCore.Mvc.Testing;

namespace ApexPost.IntegrationTests.Security;

/// <summary>
/// Burp plan B-H6 and B-H7 (SECURITY-FINDINGS.md section 5): both cookies the Web app sets are HttpOnly, Secure
/// and SameSite=Strict. A cookie without Secure would also be sent over plain HTTP, where it can be read in transit.
/// </summary>
[Trait("Category", "Integration")]
public sealed class CookieFlagTests(ApexFactory factory) : IClassFixture<ApexFactory>
{
    private const string LoginPath = "/Account/Login";
    private const string AntiforgeryCookiePrefix = ".AspNetCore.Antiforgery.";
    private const string AuthCookiePrefix = ".ApexPost.Auth=";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task LoginPage_AntiforgeryCookie_IsHttpOnlySecureAndSameSiteStrict()
    {
        // Arrange
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
        });

        // Act
        using var response = await client.GetAsync(LoginPath, Ct);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        AssertHardened(CookieStartingWith(response, AntiforgeryCookiePrefix));
    }

    [Fact]
    public async Task SignIn_AuthCookie_IsHttpOnlySecureAndSameSiteStrict()
    {
        // Arrange
        using var browser = new CounterBrowser(factory);

        // Act
        using var response = await browser.PostAsync(
            LoginPath,
            LoginPath,
            CounterBrowser.Login(DemoAccounts.Clerk, ApexFactory.DemoPassword));

        // Assert
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        AssertHardened(CookieStartingWith(response, AuthCookiePrefix));
    }

    private static string CookieStartingWith(HttpResponseMessage response, string prefix) =>
        Assert.Single(
            response.Headers.GetValues("Set-Cookie"),
            value => value.StartsWith(prefix, StringComparison.Ordinal));

    private static void AssertHardened(string cookie)
    {
        var flags = cookie.Split(';', StringSplitOptions.TrimEntries).Skip(1).ToList();
        Assert.Contains(flags, flag => flag.Equals("httponly", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(flags, flag => flag.Equals("secure", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(flags, flag => flag.Equals("samesite=strict", StringComparison.OrdinalIgnoreCase));
    }
}
