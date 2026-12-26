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

    /// <summary>The tracking numbers in the order they were added.</summary>
    public ObservableCollection<string> Items { get; } = [];

    /// <summary>How many parcels fit in the bag.</summary>
    public int Limit { get; } = limit;

    /// <summary>Adds a parcel, or counts it as a duplicate.</summary>
    /// <param name="trackingNumber">The parcel.</param>
    /// <returns>False when it was already in the bag.</returns>
    public bool TryAdd(string trackingNumber)
    {
        if (Items.Contains(trackingNumber))
        {
            _duplicatesRejected++;
            return false;
        }

        Items.Add(trackingNumber);
        return true;
    }

    /// <summary>What the summary page shows.</summary>
    public DispatchBag Close() => new([.. Items], _startedAt, DateTimeOffset.Now, _duplicatesRejected);
}
