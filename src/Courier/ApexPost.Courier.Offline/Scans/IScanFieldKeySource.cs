namespace ApexPost.Courier.Offline.Scans;

/// <summary>
/// Where the data key of the offline store comes from. The app keeps it in MAUI SecureStorage (Android Keystore,
/// Windows DPAPI), never next to the database; tests use an in-memory key.
/// </summary>
public interface IScanFieldKeySource
{
    /// <summary>The 32-byte key, created on first use.</summary>
    /// <param name="ct">Cancels the read.</param>
    ValueTask<byte[]> GetOrCreateKeyAsync(CancellationToken ct);
}
