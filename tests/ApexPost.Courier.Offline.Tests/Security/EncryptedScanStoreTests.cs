using System.Security.Cryptography;
using ApexPost.Courier.Domain.Enums;
using ApexPost.Courier.Domain.Scans;
using ApexPost.Courier.Offline.Scans;
using ApexPost.Courier.Offline.Tests.Support;

namespace ApexPost.Courier.Offline.Tests.Security;

/// <summary>
/// MOBILE-SECURITY.md M-5, on a real embedded Couchbase Lite database in a temp folder: with a key source, notes and
/// location are stored encrypted (the raw document holds no clear text), every read path returns them decrypted,
/// the indexed queries still work, and documents written before encryption stay readable. The key comes from an
/// in-memory fake instead of SecureStorage.
/// </summary>
[Trait("Category", "Integration")]
public sealed class EncryptedScanStoreTests : IDisposable
{
    private const string Note = "Left with neighbour Ava Example, door code 4711";
    private const string Location = "12 Quay Street, Harbour Point";

    private readonly TempCourierDatabase _store = new();
    private readonly CouchbaseScanRepository _encrypted;

    public EncryptedScanStoreTests() =>
        _encrypted = new CouchbaseScanRepository(_store.Database, new InMemoryKeySource());

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task CreateAsync_WithKeySource_StoresNotesAndLocationEncrypted()
    {
        // Arrange
        var scan = ScanWithNote();

        // Act
        await _encrypted.CreateAsync(scan, Ct);

        // Assert
        using var raw = _store.Database.GetDefaultCollection().GetDocument(scan.Id)!;
        Assert.StartsWith(AesGcmScanFieldCipher.Prefix, raw.GetString("notes"), StringComparison.Ordinal);
        Assert.StartsWith(AesGcmScanFieldCipher.Prefix, raw.GetString("location"), StringComparison.Ordinal);
        Assert.DoesNotContain("Ava", raw.GetString("notes"), StringComparison.Ordinal);
        Assert.Equal("APX-10000001", raw.GetString("trackingNumber"));
    }

    [Fact]
    public async Task ReadPaths_WithKeySource_ReturnPlainNotesAndLocation()
    {
        // Arrange
        var scan = ScanWithNote();
        await _encrypted.CreateAsync(scan, Ct);

        // Act
        var byId = await _encrypted.GetByIdAsync(scan.Id, Ct);
        var pending = await _encrypted.GetPendingAsync(Ct);
        var byTrackingNumber = await _encrypted.GetByTrackingNumberAsync("APX-10000001", Ct);
        var all = await _encrypted.ListAllAsync(Ct);

        // Assert
        ShipmentScan[] reads = [byId!, Assert.Single(pending), Assert.Single(byTrackingNumber), Assert.Single(all)];
        foreach (var read in reads)
        {
            Assert.Equal((Note, Location), (read.Notes, read.Location));
        }
    }

    [Fact]
    public async Task GetByIdAsync_DocumentWrittenBeforeEncryption_IsStillReadable()
    {
        // Arrange
        var scan = ScanWithNote();
        await _store.Repository.CreateAsync(scan, Ct);

        // Act
        var read = await _encrypted.GetByIdAsync(scan.Id, Ct);

        // Assert
        Assert.Equal((Note, Location), (read!.Notes, read.Location));
    }

    public void Dispose() => _store.Dispose();

    private static ShipmentScan ScanWithNote() => ShipmentScan.Restore(
        ScanIds.New(),
        "APX-10000001",
        ScanType.Delivered,
        "CR-101",
        Location,
        TestScans.Start,
        Note,
        SyncStatus.Pending);

    /// <summary>A fixed random key in memory, standing in for the app's SecureStorage key.</summary>
    private sealed class InMemoryKeySource : IScanFieldKeySource
    {
        private readonly byte[] _key = RandomNumberGenerator.GetBytes(AesGcmScanFieldCipher.KeyBytes);

        public ValueTask<byte[]> GetOrCreateKeyAsync(CancellationToken ct) => ValueTask.FromResult(_key);
    }
}
