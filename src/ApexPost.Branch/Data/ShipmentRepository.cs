using ApexPost.Branch.Models;
using ApexPost.Client;
using Couchbase.Lite;
using Couchbase.Lite.Query;

namespace ApexPost.Branch.Data;

/// <summary>The shipments collection. The id of a document is the tracking number.</summary>
/// <param name="database">The database.</param>
public sealed class ShipmentRepository(CouchbaseDatabase database) : IShipmentRepository
{
    internal const string TrackingNumber = "trackingNumber";
    internal const string Status = "status";

    private const string City = "city";
    private const string WeightKg = "weightKg";
    private const string Version = "version";
    private const string RecipientInitials = "recipientInitials";
    private const string SavedAtUtc = "savedAtUtc";

    /// <inheritdoc />
    public Task<CachedShipment?> GetAsync(string trackingNumber) => database.RunAsync(
        CollectionNames.Shipments,
        shipments => shipments.GetDocument(trackingNumber) is { } document ? Read(document) : null);

    /// <inheritdoc />
    public Task<(IReadOnlyList<CachedShipment> Shipments, int Total)> GetPageAsync(ShipmentQuery query)
    {
        ArgumentNullException.ThrowIfNull(query);
        return database.RunAsync<(IReadOnlyList<CachedShipment>, int)>(CollectionNames.Shipments, shipments =>
        {
            using var count = shipments.CreateQuery($"SELECT COUNT(*) FROM shipments {FilterOf(query)}");
            count.Parameters = ParametersOf(query);
            using var page = shipments.CreateQuery(
                $"SELECT META().id FROM shipments {FilterOf(query)} ORDER BY trackingNumber LIMIT $count OFFSET $skip");
            page.Parameters = ParametersOf(query)
                .SetInt("count", query.PageSize)
                .SetInt("skip", (query.Page - 1) * query.PageSize);
            return (ReadAll(shipments, page), count.Execute().First().GetInt(0));
        });
    }

    /// <inheritdoc />
    public Task SaveAsync(CachedShipment shipment) => database.RunInTransactionAsync(
        CollectionNames.Shipments,
        shipments => shipments.Save(Write(shipment)));

    /// <inheritdoc />
    public Task SavePageAsync(ShipmentQuery query, IReadOnlyList<CachedShipment> shipments, bool isLastPage)
    {
        ArgumentNullException.ThrowIfNull(query);
        return database.RunInTransactionAsync(CollectionNames.Shipments, saved =>
        {
            DeleteMissing(saved, query, shipments, isLastPage);
            foreach (var shipment in shipments)
            {
                saved.Save(Write(shipment));
            }
        });
    }

    /// <inheritdoc />
    public Task DeleteAsync(string trackingNumber) => database.RunInTransactionAsync(
        CollectionNames.Shipments,
        shipments => Delete(shipments, trackingNumber));

    /// <inheritdoc />
    public IDisposable Watch(Action<IReadOnlyList<string>> changed) =>
        database.Watch(CollectionNames.Shipments, changed);

    private static void DeleteMissing(
        Collection saved,
        ShipmentQuery query,
        IReadOnlyList<CachedShipment> shipments,
        bool isLastPage)
    {
        // Nothing is before the first page and nothing after the last one; "~" sorts after every tracking number.
        var first = query.Page == 1 || shipments.Count == 0 ? string.Empty : shipments[0].TrackingNumber;
        var last = isLastPage || shipments.Count == 0 ? "~" : shipments[^1].TrackingNumber;
        if (query.Page > 1 && shipments.Count == 0)
        {
            return;
        }

        using var range = saved.CreateQuery(
            $"SELECT META().id FROM shipments {FilterOf(query)} AND trackingNumber BETWEEN $first AND $last");
        range.Parameters = ParametersOf(query).SetString("first", first).SetString("last", last);
        var received = shipments.Select(shipment => shipment.TrackingNumber).ToHashSet();
        foreach (var id in IdsOf(range).Where(id => !received.Contains(id)))
        {
            Delete(saved, id);
        }
    }

    private static void Delete(Collection shipments, string trackingNumber)
    {
        if (shipments.GetDocument(trackingNumber) is { } document)
        {
            shipments.Delete(document);
        }
    }

    // Only fixed text: the values are always parameters. SQL++ refuses reserved words as their names, such as $from and
    // $limit.
    private static string FilterOf(ShipmentQuery query) => "WHERE trackingNumber IS NOT MISSING"
        + (query.Status is null ? string.Empty : " AND status = $status")
        + (string.IsNullOrWhiteSpace(query.City) ? string.Empty : " AND LOWER(city) = LOWER($city)");

    private static Parameters ParametersOf(ShipmentQuery query)
    {
        var parameters = new Parameters();
        if (query.Status is { } status)
        {
            parameters.SetString("status", status.ToString());
        }

        if (!string.IsNullOrWhiteSpace(query.City))
        {
            parameters.SetString("city", query.City.Trim());
        }

        return parameters;
    }

    private static List<string> IdsOf(IQuery query) =>
        [.. query.Execute().Select(row => row.GetString(0)).OfType<string>()];

    private static List<CachedShipment> ReadAll(Collection shipments, IQuery ids) =>
        [.. IdsOf(ids).Select(shipments.GetDocument).OfType<Document>().Select(Read)];

    private static CachedShipment Read(Document document) => new(
        document.Id,
        Enum.Parse<ShipmentStatus>(document.GetString(Status) ?? string.Empty),
        document.GetString(City) ?? string.Empty,
        document.GetDouble(WeightKg),
        document.GetInt(Version),
        document.GetString(RecipientInitials) ?? string.Empty,
        DocumentTime.Parse(document.GetString(SavedAtUtc)));

    private static MutableDocument Write(CachedShipment shipment) => new(
        shipment.TrackingNumber,
        new Dictionary<string, object?>
        {
            [TrackingNumber] = shipment.TrackingNumber,
            [Status] = shipment.Status.ToString(),
            [City] = shipment.City,
            [WeightKg] = shipment.WeightKg,
            [Version] = shipment.Version,
            [RecipientInitials] = shipment.RecipientInitials,
            [SavedAtUtc] = DocumentTime.ToText(shipment.SavedAtUtc),
        });
}
