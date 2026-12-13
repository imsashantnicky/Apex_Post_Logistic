using System.Reflection;

namespace ApexPost.Api.Tests.Security;

/// <summary>
/// Regression test for SECURITY-FINDINGS.md S-01. The API resolves Microsoft.Bcl.Cryptography transitively
/// (SqlClient -> IdentityModel), and 10.0.2 has advisory GHSA-jhxf-6qff-p2jg. The API pins 10.0.16; if that pin is
/// removed or lowered, the version loaded here falls back below the patched one and this test fails. Restore also
/// fails then, because NuGetAudit reports NU1903 and warnings are errors.
/// </summary>
[Trait("Category", "Unit")]
public sealed class PatchedDependencyTests
{
    private static readonly Version FirstPatched = new(10, 0, 0, 16);

    [Fact]
    public void BclCryptography_ResolvedForTheApi_IsAtLeastThePatchedVersion()
    {
        // Arrange
        var name = new AssemblyName("Microsoft.Bcl.Cryptography");

        // Act
        var loaded = Assembly.Load(name).GetName().Version;

        // Assert
        Assert.NotNull(loaded);
        Assert.True(loaded >= FirstPatched, $"Microsoft.Bcl.Cryptography {loaded} is below {FirstPatched}.");
    }
}
