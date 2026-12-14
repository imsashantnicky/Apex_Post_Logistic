using System.Text.Json;
using System.Xml.Linq;

namespace ApexPost.Courier.UnitTests.Security;

/// <summary>
/// MOBILE-SECURITY.md M-1 to M-3 and the HTTPS checks, read from the committed files of the courier app (the MAUI
/// project is not built in the main solution, so its configuration is checked here): no backup or device transfer,
/// no cleartext HTTP, no debuggable flag, HTTPS API addresses, and the certificate bypass only in Debug builds.
/// </summary>
[Trait("Category", "Unit")]
public sealed class MobileConfigurationTests
{
    private const string App = "src/Mobile/ApexPost.Courier";
    private const string CertificateCallback = "ServerCertificateCustomValidationCallback";
    private static readonly XNamespace Android = "http://schemas.android.com/apk/res/android";
    private static readonly string ObjFolder = $"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}";

    [Fact]
    public void AndroidManifest_Application_TurnsOffBackupCleartextAndDebuggable()
    {
        // Arrange
        var manifest = XDocument.Load(PathOf($"{App}/Platforms/Android/AndroidManifest.xml"));

        // Act
        var application = manifest.Root!.Element("application")!;

        // Assert
        Assert.Equal("false", application.Attribute(Android + "allowBackup")?.Value);
        Assert.Equal("false", application.Attribute(Android + "fullBackupContent")?.Value);
        Assert.Equal("false", application.Attribute(Android + "usesCleartextTraffic")?.Value);
        Assert.Equal("@xml/data_extraction_rules", application.Attribute(Android + "dataExtractionRules")?.Value);
        Assert.Null(application.Attribute(Android + "debuggable"));
    }

    [Theory]
    [InlineData("cloud-backup")]
    [InlineData("device-transfer")]
    public void DataExtractionRules_Section_ExcludesEveryDomain(string section)
    {
        // Arrange
        var rules = XDocument.Load(PathOf($"{App}/Platforms/Android/Resources/xml/data_extraction_rules.xml"));

        // Act
        var excluded = rules.Root!.Element(section)!.Elements("exclude")
            .Select(rule => rule.Attribute("domain")!.Value)
            .ToHashSet(StringComparer.Ordinal);

        // Assert
        Assert.Superset(new HashSet<string>(["root", "file", "database", "sharedpref", "external"]), excluded);
        Assert.Empty(rules.Root!.Element(section)!.Elements("include"));
    }

    [Fact]
    public void AppSettings_ApiBaseUrls_AreHttps()
    {
        // Arrange
        using var settings = JsonDocument.Parse(File.ReadAllText(PathOf($"{App}/appsettings.json")));

        // Act
        var urls = settings.RootElement.GetProperty("Api").GetProperty("BaseUrl").EnumerateObject()
            .Select(platform => platform.Value.GetString()!)
            .ToList();

        // Assert
        Assert.NotEmpty(urls);
        Assert.All(urls, url => Assert.StartsWith("https://", url, StringComparison.Ordinal));
    }

    [Fact]
    public void CertificateValidationBypass_ExistsOnlyInDebugBuilds()
    {
        // Arrange
        var bypass = File.ReadAllText(PathOf($"{App}/Security/DevCertificateBypass.cs")).Trim();
        var program = File.ReadAllLines(PathOf($"{App}/MauiProgram.cs"));
        var courierSources = Directory.EnumerateFiles(PathOf("src/Mobile"), "*.cs", SearchOption.AllDirectories)
            .Concat(Directory.EnumerateFiles(PathOf("src/Courier"), "*.cs", SearchOption.AllDirectories))
            .Where(path => !path.Contains(ObjFolder, StringComparison.Ordinal))
            .Where(path => !path.EndsWith("DevCertificateBypass.cs", StringComparison.Ordinal));

        // Act
        var usage = Array.FindIndex(program, line => line.Contains("DevCertificateBypass", StringComparison.Ordinal));
        var otherCallbacks = courierSources
            .Where(path => File.ReadAllText(path).Contains(CertificateCallback, StringComparison.Ordinal))
            .ToList();

        // Assert
        Assert.StartsWith("#if DEBUG", bypass, StringComparison.Ordinal);
        Assert.EndsWith("#endif", bypass, StringComparison.Ordinal);
        Assert.True(usage > 0, "MauiProgram no longer uses the bypass; update this test.");
        Assert.Equal("#if DEBUG", program[usage - 1].Trim());
        Assert.Equal("#endif", program[usage + 1].Trim());
        Assert.Empty(otherCallbacks);
    }

    private static string PathOf(string relative)
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && folder.GetFiles("*.slnx").Length == 0)
        {
            folder = folder.Parent;
        }

        return Path.Combine(
            folder?.FullName ?? throw new InvalidOperationException("The solution folder was not found."),
            relative.Replace('/', Path.DirectorySeparatorChar));
    }
}
