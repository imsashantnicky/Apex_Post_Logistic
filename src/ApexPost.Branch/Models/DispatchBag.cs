namespace ApexPost.Branch.Models;

/// <summary>A closed dispatch bag, passed as an object to its summary page.</summary>
/// <param name="Items">The parcels in the order they were added.</param>
/// <param name="StartedAt">When the bag was opened.</param>
/// <param name="ClosedAt">When the bag was closed.</param>
/// <param name="DuplicatesRejected">How many scans were refused because the parcel was already in the bag.</param>
public sealed record DispatchBag(
    IReadOnlyList<BagItem> Items,
    DateTimeOffset StartedAt,
    DateTimeOffset ClosedAt,
    int DuplicatesRejected)
{
    /// <summary>How long it took to fill the bag.</summary>
    public TimeSpan Duration => ClosedAt - StartedAt;
}
