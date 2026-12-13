using ApexPost.Domain.Tracking;

namespace ApexPost.Application.Tracking;

/// <summary>One checked page of the shipment list, optionally limited to one status and one city.</summary>
public sealed record ShipmentListFilter(int Page, int PageSize, ShipmentStatus? Status, string? City)
{
    /// <summary>
    /// The rows before this page. Computed in 64 bits and capped at int.MaxValue: a page far past the end is simply
    /// empty, instead of wrapping to a negative OFFSET that SQL Server refuses (DEBUGGING-LOG.md D-1).
    /// </summary>
    public int Skip => (int)Math.Min((long)(Page - 1) * PageSize, int.MaxValue);
}
