using ApexPost.Client;

namespace ApexPost.Branch.Models;

/// <summary>Shipments that were read from this device.</summary>
/// <param name="Page">The page, in the shape of an answer of the API.</param>
/// <param name="UpdatedAtUtc">When the oldest of them came from the API.</param>
public sealed record SavedShipments(PagedResponseOfShipmentResponse Page, DateTime UpdatedAtUtc);
