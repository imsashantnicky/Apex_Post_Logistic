using System.Security.Cryptography;
using ApexPost.Courier.Offline.Scans;

namespace ApexPost.Courier.Security;

/// <summary>
/// The data key of the offline scan store, kept in MAUI <see cref="SecureStorage"/> (Android Keystore-backed
/// encrypted preferences, Windows DPAPI) and never next to the database file. A random 256-bit key is created on
/// first use; the lock keeps two first callers from creating two keys. If SecureStorage is wiped (app data cleared),
/// a new key is made and older encrypted fields can no longer be read, which is the intended outcome.
/// </summary>
public sealed class SecureStorageScanKey : IScanFieldKeySource, IDisposable
{
    private const string KeyName = "apexpost.offline_data_key";

    private readonly SemaphoreSlim _gate = new(1, 1);
    private byte[]? _key;

    /// <inheritdoc />
    public async ValueTask<byte[]> GetOrCreateKeyAsync(CancellationToken ct)
    {
        if (_key is { } cached)
        {
            return cached;
        }

        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            _key ??= Decode(await SecureStorage.Default.GetAsync(KeyName).ConfigureAwait(false))
                ?? await CreateKeyAsync().ConfigureAwait(false);
            return _key;
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <inheritdoc />
    public void Dispose() => _gate.Dispose();

    private static async Task<byte[]> CreateKeyAsync()
    {
        var key = RandomNumberGenerator.GetBytes(AesGcmScanFieldCipher.KeyBytes);
        await SecureStorage.Default.SetAsync(KeyName, Convert.ToBase64String(key)).ConfigureAwait(false);
        return key;
    }

    private static byte[]? Decode(string? stored)
    {
        var buffer = new byte[AesGcmScanFieldCipher.KeyBytes];
        return stored is not null && Convert.TryFromBase64String(stored, buffer, out var written)
            && written == AesGcmScanFieldCipher.KeyBytes
                ? buffer
                : null;
    }
}
