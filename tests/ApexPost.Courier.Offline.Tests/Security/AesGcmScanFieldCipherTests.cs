using System.Security.Cryptography;
using ApexPost.Courier.Offline.Scans;

namespace ApexPost.Courier.Offline.Tests.Security;

/// <summary>MOBILE-SECURITY.md M-5: the AES-GCM field cipher of the offline store.</summary>
[Trait("Category", "Unit")]
public sealed class AesGcmScanFieldCipherTests
{
    private const string Note = "Left with neighbour Ava Example, door code 4711";

    private readonly AesGcmScanFieldCipher _cipher =
        new(RandomNumberGenerator.GetBytes(AesGcmScanFieldCipher.KeyBytes));

    [Fact]
    public void ProtectThenUnprotect_AnyText_ReturnsTheOriginal()
    {
        // Arrange
        var stored = _cipher.Protect(Note);

        // Act
        var plain = _cipher.Unprotect(stored);

        // Assert
        Assert.Equal(Note, plain);
        Assert.StartsWith(AesGcmScanFieldCipher.Prefix, stored, StringComparison.Ordinal);
        Assert.DoesNotContain("Ava", stored, StringComparison.Ordinal);
    }

    [Fact]
    public void Protect_SameTextTwice_GivesDifferentCiphertexts()
    {
        // Arrange
        // Act
        var first = _cipher.Protect(Note);
        var second = _cipher.Protect(Note);

        // Assert
        Assert.NotEqual(first, second);
    }

    [Fact]
    public void Unprotect_ValueStoredBeforeEncryption_IsReturnedAsItIs()
    {
        // Arrange
        // Act
        var plain = _cipher.Unprotect("Maple Depot");

        // Assert
        Assert.Equal("Maple Depot", plain);
    }

    [Fact]
    public void Unprotect_TamperedCiphertext_ThrowsFormatException()
    {
        // Arrange
        var stored = _cipher.Protect(Note);
        var bytes = Convert.FromBase64String(stored[AesGcmScanFieldCipher.Prefix.Length..]);
        bytes[^1] ^= 0x01;
        var tampered = AesGcmScanFieldCipher.Prefix + Convert.ToBase64String(bytes);

        // Act
        var unprotect = () => _cipher.Unprotect(tampered);

        // Assert
        Assert.Throws<FormatException>(unprotect);
    }

    [Fact]
    public void Unprotect_ValueOfAnotherKey_ThrowsFormatException()
    {
        // Arrange
        var other = new AesGcmScanFieldCipher(RandomNumberGenerator.GetBytes(AesGcmScanFieldCipher.KeyBytes));
        var stored = other.Protect(Note);

        // Act
        var unprotect = () => _cipher.Unprotect(stored);

        // Assert
        Assert.Throws<FormatException>(unprotect);
    }

    [Theory]
    [InlineData(16)]
    [InlineData(31)]
    [InlineData(33)]
    public void Constructor_KeyNot32Bytes_ThrowsArgumentException(int length)
    {
        // Arrange
        var key = new byte[length];

        // Act
        var create = () => new AesGcmScanFieldCipher(key);

        // Assert
        var error = Assert.Throws<ArgumentException>(create);
        Assert.Equal("key", error.ParamName);
    }
}
