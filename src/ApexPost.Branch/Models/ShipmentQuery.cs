using ApexPost.Client;

namespace ApexPost.Branch.Models;

/// <summary>One page of the shipments list, optionally of one status and one city; the filters the API offers.</summary>
/// <param name="Page">The page number, 1 or more.</param>
/// <param name="PageSize">Shipments per page, 1 to 50.</param>
/// <param name="Status">Only shipments with this status, or null for all.</param>
/// <param name="City">Only shipments to this city, ignoring case, or null for all.</param>
public sealed record ShipmentQuery(int Page = 1, int PageSize = 20, ShipmentStatus? Status = null, string? City = null);
