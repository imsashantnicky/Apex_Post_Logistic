using ApexPost.Client;

namespace ApexPost.Branch.Models;

/// <summary>A parcel in a dispatch bag, as the API knew it when it was added.</summary>
/// <param name="TrackingNumber">The parcel.</param>
/// <param name="City">Where it goes; the bag is grouped by it.</param>
/// <param name="Status">Its status.</param>
public sealed record BagItem(string TrackingNumber, string City, ShipmentStatus Status);
