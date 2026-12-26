namespace ApexPost.Branch.Models;

/// <summary>The parcels of a bag that go to the same city.</summary>
/// <param name="city">The city.</param>
/// <param name="items">The parcels.</param>
public sealed class BagGroup(string city, IEnumerable<BagItem> items) : List<BagItem>(items)
{
    /// <summary>The city.</summary>
    public string City { get; } = city;
}
