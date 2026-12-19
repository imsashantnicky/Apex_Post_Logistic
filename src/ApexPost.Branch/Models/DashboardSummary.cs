namespace ApexPost.Branch.Models;

/// <summary>The numbers on the dashboard cards.</summary>
/// <param name="ShipmentsToday">Shipments created today, in the time zone of the branch.</param>
/// <param name="InTransit">Shipments that are InTransit now.</param>
/// <param name="Delivered">Shipments that are Delivered.</param>
/// <param name="Failed">Shipments that are Failed.</param>
public sealed record DashboardSummary(int ShipmentsToday, int InTransit, int Delivered, int Failed);
