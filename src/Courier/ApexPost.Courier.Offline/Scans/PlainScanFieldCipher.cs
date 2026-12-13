namespace ApexPost.Courier.Offline.Scans;

/// <summary>
/// Stores the fields as they are. Used by the console harness and tests, which have no secure key store; the courier
/// app uses <see cref="AesGcmScanFieldCipher"/> with a key from SecureStorage.
/// </summary>
public sealed class PlainScanFieldCipher : IScanFieldCipher
{
    /// <summary>The one instance.</summary>
    public static readonly PlainScanFieldCipher Instance = new();

    private PlainScanFieldCipher()
    {
    }

    /// <inheritdoc />
    public string Protect(string value) => value;

    /// <inheritdoc />
    public string Unprotect(string value) => value;
}
