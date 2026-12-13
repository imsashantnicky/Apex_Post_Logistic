using System.Security.Cryptography;
using System.Text;

namespace ApexPost.Courier.Offline.Scans;

/// <summary>
/// AES-256-GCM for the free-text scan fields. Each value gets a random 96-bit nonce and a 128-bit tag, so the same
/// note never produces the same ciphertext and any change to the stored text is detected. Stored form:
/// <c>enc:v1:</c> + Base64(nonce | tag | ciphertext). A value without the prefix was written before encryption was
/// switched on and is returned unchanged; it is encrypted the next time the scan is saved.
/// </summary>
public sealed class AesGcmScanFieldCipher : IScanFieldCipher
{
    /// <summary>The prefix that marks an encrypted value.</summary>
    public const string Prefix = "enc:v1:";

    /// <summary>The key length: 32 bytes (AES-256).</summary>
    public const int KeyBytes = 32;

    private const int NonceBytes = 12;
    private const int TagBytes = 16;

    private readonly byte[] _key;

    /// <summary>Creates the cipher with a 32-byte key.</summary>
    /// <param name="key">The data key (kept in SecureStorage by the app).</param>
    public AesGcmScanFieldCipher(byte[] key)
    {
        ArgumentNullException.ThrowIfNull(key);
        if (key.Length != KeyBytes)
        {
            throw new ArgumentException($"The key must be {KeyBytes} bytes.", nameof(key));
        }

        _key = [.. key];
    }

    /// <inheritdoc />
    public string Protect(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        var plain = Encoding.UTF8.GetBytes(value);
        var sealedValue = new byte[NonceBytes + TagBytes + plain.Length];
        var nonce = sealedValue.AsSpan(0, NonceBytes);
        RandomNumberGenerator.Fill(nonce);
        using var aes = new AesGcm(_key, TagBytes);
        aes.Encrypt(nonce, plain, sealedValue.AsSpan(NonceBytes + TagBytes), sealedValue.AsSpan(NonceBytes, TagBytes));
        return Prefix + Convert.ToBase64String(sealedValue);
    }

    /// <inheritdoc />
    public string Unprotect(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (!value.StartsWith(Prefix, StringComparison.Ordinal))
        {
            return value;
        }

        try
        {
            var sealedValue = Convert.FromBase64String(value[Prefix.Length..]);
            if (sealedValue.Length < NonceBytes + TagBytes)
            {
                throw new FormatException("The encrypted field is too short.");
            }

            var plain = new byte[sealedValue.Length - NonceBytes - TagBytes];
            using var aes = new AesGcm(_key, TagBytes);
            aes.Decrypt(
                sealedValue.AsSpan(0, NonceBytes),
                sealedValue.AsSpan(NonceBytes + TagBytes),
                sealedValue.AsSpan(NonceBytes, TagBytes),
                plain);
            return Encoding.UTF8.GetString(plain);
        }
        catch (CryptographicException exception)
        {
            throw new FormatException("An encrypted scan field cannot be decrypted with this key.", exception);
        }
    }
}
