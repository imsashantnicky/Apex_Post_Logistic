using System.Net;
using ApexPost.IntegrationTests.Support;
using Microsoft.AspNetCore.Mvc.Testing;

namespace ApexPost.IntegrationTests.Security;

/// <summary>
/// Burp plan B-H6 and B-H7 (SECURITY-FINDINGS.md section 5) and S-19: the auth, antiforgery and TempData cookies
/// the Web app sets are HttpOnly, Secure and SameSite=Strict. A cookie without Secure would also be sent over plain
/// HTTP, where it can be read in transit.
/// </summary>
[Trait("Category", "Integration")]
public sealed class CookieFlagTests(ApexFactory factory) : IClassFixture<ApexFactory>
{
    private const string LoginPath = "/Account/Login";
    private const string AntiforgeryCookiePrefix = ".AspNetCore.Antiforgery.";
    private const string AuthCookiePrefix = ".ApexPost.Auth=";
    private const string TempDataCookiePrefix = ".ApexPost.TempData=";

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

    [Fact]
    public async Task InvalidForm_TempDataCookie_IsHttpOnlySecureAndSameSiteStrict()
    {
        // Arrange: an invalid form flashes a message and remembers the posted fields in TempData (S-19).
        using var clerk = await CounterBrowser.SignInAsync(factory, DemoAccounts.Clerk);
        var counter = await Counter.OpenAsync(clerk);

        // Act
        using var response = await clerk.PostAsync(
            counter.Path,
            $"/Transactions/AddRetail/{counter.Id}",
            new Dictionary<string, string> { ["Sku"] = "PKG-0001", ["Quantity"] = "many" });

        // Assert
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var cookie = Assert.Single(
            response.Headers.GetValues("Set-Cookie"),
            value => value.Contains("TempData", StringComparison.Ordinal));
        AssertHardened(cookie);
        Assert.StartsWith(TempDataCookiePrefix, cookie, StringComparison.Ordinal);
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
