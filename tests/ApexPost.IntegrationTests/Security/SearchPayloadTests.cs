using ApexPost.IntegrationTests.Support;

namespace ApexPost.IntegrationTests.Security;

/// <summary>
/// Burp plan B-I5 to B-I7 (SECURITY-FINDINGS.md section 5): SQL and script payloads in the Catalogue search box.
/// The search is a LINQ filter (a parameter, so SQL text matches no product) and Razor encodes the echoed value,
/// so the payload never appears as markup.
/// </summary>
[Trait("Category", "Integration")]
public sealed class SearchPayloadTests(ApexFactory factory) : IClassFixture<ApexFactory>
{
    private const string EmptySearchText = "No product matches this search.";

    [Theory]
    [InlineData("' OR 1=1--")]
    [InlineData("'; WAITFOR DELAY '0:0:5'--")]
    public async Task CatalogueSearch_SqlPayload_MatchesNoProduct(string payload)
    {
        // Arrange
        using var admin = await AdminBrowser.SignInAsync(factory, DemoAccounts.Administrator);

        // Act
        var page = await admin.ReadPageAsync($"/Catalogue?search={Uri.EscapeDataString(payload)}");

        // Assert
        Assert.Contains(EmptySearchText, page, StringComparison.Ordinal);
        Assert.DoesNotContain("PKG-0001", page, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("<script>alert(1)</script>", "&lt;script&gt;alert(1)&lt;/script&gt;")]
    [InlineData("\"><img src=x onerror=alert(1)>", "&quot;&gt;&lt;img src=x onerror=alert(1)&gt;")]
    public async Task CatalogueSearch_ScriptPayload_IsHtmlEncodedNotRendered(string payload, string encoded)
    {
        // Arrange
        using var admin = await AdminBrowser.SignInAsync(factory, DemoAccounts.Administrator);

        // Act
        var page = await admin.ReadPageAsync($"/Catalogue?search={Uri.EscapeDataString(payload)}");

        // Assert
        Assert.DoesNotContain(payload, page, StringComparison.Ordinal);
        Assert.Contains(encoded, page, StringComparison.Ordinal);
    }
}
