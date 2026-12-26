namespace ApexPost.Branch.Models;

/// <summary>A closed dispatch bag, passed as an object to its summary page.</summary>
/// <param name="Items">The tracking numbers in the order they were added.</param>
/// <param name="StartedAt">When the bag was opened.</param>
/// <param name="ClosedAt">When the bag was closed.</param>
/// <param name="DuplicatesRejected">How many scans were refused because the number was already in the bag.</param>
public sealed record DispatchBag(
    IReadOnlyList<string> Items,
    DateTimeOffset StartedAt,
    DateTimeOffset ClosedAt,
    int DuplicatesRejected);
