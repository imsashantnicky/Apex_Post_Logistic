using ApexPost.Branch.Models;
using ApexPost.Client;

namespace ApexPost.Branch.Services;

/// <summary>
/// Builds the dashboard numbers from list calls, because the API has no summary endpoint. A status is counted by asking
/// for a page of one shipment and reading the total. The API has no date filter either, so for "today" every page is
/// read and counted here. MAUI-DESIGN.md lists both as API limitations.
/// </summary>
internal static class DashboardCounter
{
    private const int LargestPage = 50;

    /// <summary>Asks for all numbers at the same time.</summary>
    /// <param name="data">The service to ask.</param>
    /// <param name="cancellationToken">Cancels the calls.</param>
    public static async Task<DashboardSummary> CountAsync(
        IShipmentDataService data,
        CancellationToken cancellationToken)
    {
        var today = CountTodayAsync(data, cancellationToken);
        var inTransit = CountAsync(data, ShipmentStatus.InTransit, cancellationToken);
        var delivered = CountAsync(data, ShipmentStatus.Delivered, cancellationToken);
        var failed = CountAsync(data, ShipmentStatus.Failed, cancellationToken);
        await Task.WhenAll(today, inTransit, delivered, failed);
        return new DashboardSummary(await today, await inTransit, await delivered, await failed);
    }

    private static async Task<int> CountAsync(
        IShipmentDataService data,
        ShipmentStatus status,
        CancellationToken cancellationToken)
    {
        var page = await data.ListShipmentsAsync(new ShipmentQuery(PageSize: 1, Status: status), cancellationToken);
        return page.TotalCount;
    }

    private static async Task<int> CountTodayAsync(IShipmentDataService data, CancellationToken cancellationToken)
    {
        var count = 0;
        var query = new ShipmentQuery(PageSize: LargestPage);
        while (true)
        {
            var page = await data.ListShipmentsAsync(query, cancellationToken);
            count += page.Items.Count(shipment => shipment.CreatedAtUtc.ToLocalTime().Date == DateTime.Today);
            if (!page.HasNext)
            {
                return count;
            }

            query = query with { Page = query.Page + 1 };
        }
    }
}
