using System.Diagnostics;
using ApexPost.Branch.Data;
using ApexPost.Branch.Models;
using ApexPost.Client;
using Couchbase.Lite;

namespace ApexPost.Branch.Services;

/// <summary>
/// The shipments of this device: what a page shows before the API answers, or without a connection. It is only a copy,
/// so a database that fails never stops a call to the API; the copy is missing then.
/// </summary>
/// <param name="shipments">The saved shipments.</param>
/// <param name="outbox">The changes that wait to be sent.</param>
public sealed class ShipmentCacheService(IShipmentRepository shipments, IOutboxRepository outbox)
{
    /// <summary>The saved shipments of a page, or null when there are none.</summary>
    /// <param name="query">The page and its filters.</param>
    public Task<SavedShipments?> GetPageAsync(ShipmentQuery query) => TryAsync<SavedShipments?>(
        async () =>
        {
            ArgumentNullException.ThrowIfNull(query);
            var (rows, total) = await shipments.GetPageAsync(query);
            return rows.Count == 0 ? null : ToSaved(rows, query, total);
        },
        null);

    /// <summary>One saved shipment, or null.</summary>
    /// <param name="trackingNumber">The shipment.</param>
    public Task<CachedShipment?> GetAsync(string trackingNumber) =>
        TryAsync(() => shipments.GetAsync(trackingNumber), null);

    /// <summary>Keeps an answer of the API.</summary>
    /// <param name="shipment">The answer.</param>
    public Task KeepAsync(ShipmentResponse shipment) =>
        TryAsync(() => shipments.SaveAsync(CachedShipment.From(shipment, DateTime.UtcNow)));

    /// <summary>Keeps a page of the API and forgets what is no longer on it.</summary>
    /// <param name="query">What was asked.</param>
    /// <param name="page">The answer.</param>
    public Task KeepPageAsync(ShipmentQuery query, PagedResponseOfShipmentResponse page) => TryAsync(() =>
    {
        ArgumentNullException.ThrowIfNull(page);
        var now = DateTime.UtcNow;
        return shipments.SavePageAsync(
            query,
            [.. page.Items.Select(shipment => CachedShipment.From(shipment, now))],
            isLastPage: !page.HasNext);
    });

    /// <summary>Puts the statuses that wait to be sent into an answer of the API.</summary>
    /// <param name="answer">The shipments of the answer.</param>
    public Task ShowPendingAsync(IEnumerable<ShipmentResponse> answer) => TryAsync(async () =>
    {
        var pending = await outbox.GetPendingStatusesAsync();
        foreach (var shipment in answer)
        {
            shipment.Status = pending.GetValueOrDefault(shipment.TrackingNumber, shipment.Status);
        }
    });

    /// <summary>Forgets a shipment that the API no longer has.</summary>
    /// <param name="trackingNumber">The shipment.</param>
    public Task ForgetAsync(string trackingNumber) => TryAsync(() => shipments.DeleteAsync(trackingNumber));

    /// <summary>Reports the tracking numbers of changed shipments, until the result is disposed.</summary>
    /// <param name="changed">What to do.</param>
    public IDisposable Watch(Action<IReadOnlyList<string>> changed) => shipments.Watch(changed);

    private static SavedShipments ToSaved(IReadOnlyList<CachedShipment> rows, ShipmentQuery query, int total)
    {
        var page = new PagedResponseOfShipmentResponse
        {
            Page = query.Page,
            PageSize = query.PageSize,
            TotalCount = total,
            TotalPages = (int)Math.Ceiling(total / (double)query.PageSize),
            HasNext = query.Page * query.PageSize < total,
            Items = [.. rows.Select(row => row.ToResponse())],
        };
        return new SavedShipments(page, rows.Min(row => row.SavedAtUtc));
    }

    private static Task<bool> TryAsync(Func<Task> work) => TryAsync(
        async () =>
        {
            await work();
            return true;
        },
        false);

    private static async Task<T> TryAsync<T>(Func<Task<T>> work, T otherwise)
    {
        try
        {
            return await work();
        }
        catch (Exception exception) when (exception is CouchbaseException or IOException or UnauthorizedAccessException)
        {
            var reason = exception is CouchbaseException error ? $"{error.Domain} {error.Error}" : exception.GetType().Name;
            Trace.TraceWarning($"The saved shipments failed: {reason}");
            return otherwise;
        }
    }
}
