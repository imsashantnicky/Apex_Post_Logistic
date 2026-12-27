using System.Collections.ObjectModel;

namespace ApexPost.Branch.Models;

/// <summary>
/// The dispatch bag that is being filled. The bag page passes it to the scanner, which stays open between two scans.
/// </summary>
/// <param name="limit">How many parcels fit in the bag.</param>
public sealed class OpenBag(int limit)
{
    private readonly DateTimeOffset _startedAt = DateTimeOffset.Now;
    private int _duplicatesRejected;

    /// <summary>The parcels in the order they were added.</summary>
    public ObservableCollection<BagItem> Items { get; } = [];

    /// <summary>How many parcels fit in the bag.</summary>
    public int Limit { get; } = limit;

    /// <summary>Whether no parcel fits any more.</summary>
    public bool IsFull => Items.Count >= Limit;

    /// <summary>Whether a parcel is already in the bag.</summary>
    /// <param name="trackingNumber">The parcel.</param>
    public bool Contains(string trackingNumber) => Items.Any(item => item.TrackingNumber == trackingNumber);

    /// <summary>Counts a refused duplicate for the summary.</summary>
    public void CountDuplicate() => _duplicatesRejected++;

    /// <summary>What the summary page shows.</summary>
    public DispatchBag Close() => new([.. Items], _startedAt, DateTimeOffset.Now, _duplicatesRejected);
}
