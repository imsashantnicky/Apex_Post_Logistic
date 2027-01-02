using System.Text.Json;
using ApexPost.Branch.Models;
using ApexPost.Branch.Services;
using ApexPost.Client;
using Couchbase.Lite;
using Couchbase.Lite.Query;

namespace ApexPost.Branch.Data;

/// <summary>The outbox collection. The id of a document is the id of the entry.</summary>
/// <param name="database">The database.</param>
public sealed class OutboxRepository(CouchbaseDatabase database) : IOutboxRepository
{
    internal const string Status = "status";

    private const string UserName = "userName";
    private const string Operation = "operation";
    private const string TrackingNumber = "trackingNumber";
    private const string Payload = "payload";
    private const string CreatedAtUtc = "createdAtUtc";
    private const string Attempts = "attempts";
    private const string LastError = "lastError";
    private const string NextAttemptAtUtc = "nextAttemptAtUtc";
    private const string ServerShipment = "serverShipment";

    /// <inheritdoc />
    public Task<IReadOnlyList<OutboxEntry>> GetAllAsync(string userName) =>
        database.RunAsync<IReadOnlyList<OutboxEntry>>(CollectionNames.Outbox, outbox => Find(
            outbox,
            "userName = $userName",
            new Parameters().SetString("userName", userName)));

    /// <inheritdoc />
    public Task<OutboxEntry?> GetAsync(Guid id) => database.RunAsync(
        CollectionNames.Outbox,
        outbox => outbox.GetDocument(id.ToString()) is { } document ? Read(document) : null);

    /// <inheritdoc />
    public Task<IReadOnlyDictionary<string, ShipmentStatus>> GetPendingStatusesAsync() =>
        database.RunAsync<IReadOnlyDictionary<string, ShipmentStatus>>(CollectionNames.Outbox, PendingStatusesOf);

    /// <inheritdoc />
    public Task AddShipmentAsync(OutboxEntry entry, CachedShipment shipment) =>
        database.RunInTransactionAsync(collections =>
        {
            collections[CollectionNames.Shipments].Save(ShipmentRepository.Write(shipment));
            collections[CollectionNames.Outbox].Save(Write(entry));
        });

    /// <inheritdoc />
    public Task AddStatusAsync(OutboxEntry entry) => SaveAsync(entry);

    /// <inheritdoc />
    public Task AddIntakeAsync(OutboxEntry entry, IntakeRecord intake) =>
        database.RunInTransactionAsync(collections =>
        {
            collections[CollectionNames.Intakes].Save(IntakeRepository.Write(entry.Id.ToString(), intake));
            collections[CollectionNames.Outbox].Save(Write(entry));
        });

    /// <inheritdoc />
    public Task UpdateAsync(OutboxEntry entry) => SaveAsync(entry);

    /// <inheritdoc />
    public Task CompleteAsync(OutboxEntry entry, CachedShipment? answer) =>
        database.RunInTransactionAsync(collections =>
        {
            var outbox = collections[CollectionNames.Outbox];
            Delete(outbox, entry.Id);
            if (answer is not null)
            {
                collections[CollectionNames.Shipments].Save(ShipmentRepository.Write(answer));
                UseVersion(outbox, answer);
            }

            ShowPendingStatus(collections, entry.TrackingNumber);
        });

    /// <inheritdoc />
    public Task ReplaceAsync(OutboxEntry old, OutboxEntry replacement) =>
        database.RunInTransactionAsync(collections =>
        {
            Delete(collections[CollectionNames.Outbox], old.Id);
            collections[CollectionNames.Outbox].Save(Write(replacement));
            ShowPendingStatus(collections, replacement.TrackingNumber);
        });

    /// <inheritdoc />
    public Task DiscardAsync(OutboxEntry entry) => database.RunInTransactionAsync(collections =>
    {
        Delete(collections[CollectionNames.Outbox], entry.Id);
        var shipments = collections[CollectionNames.Shipments];
        if (entry.Operation == OutboxOperation.CreateShipment
            && shipments.GetDocument(entry.TrackingNumber) is { } document
            && ShipmentRepository.Read(document).IsOnlyHere)
        {
            shipments.Delete(document);
        }

        ShowPendingStatus(collections, entry.TrackingNumber);
    });

    /// <inheritdoc />
    public IDisposable Watch(Action changed) => database.Watch(CollectionNames.Outbox, _ => changed());

    /// <summary>The status that waits to be sent, by tracking number; of several for one shipment the last.</summary>
    internal static Dictionary<string, ShipmentStatus> PendingStatusesOf(Collection outbox)
    {
        var pending = new Dictionary<string, ShipmentStatus>();
        foreach (var entry in FindWaitingStatuses(outbox))
        {
            if (entry.Read<UpdateStatusRequest>().Status is { } status)
            {
                pending[entry.TrackingNumber] = status;
            }
        }

        return pending;
    }

    private static List<OutboxEntry> FindWaitingStatuses(Collection outbox) => Find(
        outbox,
        "status = $status AND operation = $operation",
        new Parameters()
            .SetString("status", nameof(OutboxState.Waiting))
            .SetString("operation", nameof(OutboxOperation.ChangeStatus)));

    private Task SaveAsync(OutboxEntry entry) => database.RunInTransactionAsync(collections =>
    {
        // At a conflict the local copy becomes what the server has.
        if (entry is { State: OutboxState.Conflict, ServerShipment: { } server })
        {
            collections[CollectionNames.Shipments].Save(ShipmentRepository.Write(server));
        }

        collections[CollectionNames.Outbox].Save(Write(entry));
        ShowPendingStatus(collections, entry.TrackingNumber);
    });

    // The next changes of the same shipment were made after the one that was just accepted, so they build on the
    // version of its answer.
    private static void UseVersion(Collection outbox, CachedShipment answer)
    {
        foreach (var entry in FindWaitingStatuses(outbox).Where(e => e.TrackingNumber == answer.TrackingNumber))
        {
            var request = entry.Read<UpdateStatusRequest>();
            request.Version = answer.Version;
            outbox.Save(Write(entry.With(request)));
        }
    }

    private static void ShowPendingStatus(IReadOnlyDictionary<string, Collection> collections, string trackingNumber)
    {
        var shipments = collections[CollectionNames.Shipments];
        if (shipments.GetDocument(trackingNumber) is not { } document)
        {
            return;
        }

        var pending = PendingStatusesOf(collections[CollectionNames.Outbox]);
        var saved = ShipmentRepository.Read(document);
        var shown = saved.WithPending(pending);
        if (shown != saved)
        {
            shipments.Save(ShipmentRepository.Write(shown));
        }
    }

    private static void Delete(Collection outbox, Guid id)
    {
        if (outbox.GetDocument(id.ToString()) is { } document)
        {
            outbox.Delete(document);
        }
    }

    // The filter is fixed text from this class; the values are parameters.
    private static List<OutboxEntry> Find(Collection outbox, string filter, Parameters parameters)
    {
        using var query = outbox.CreateQuery($"SELECT META().id FROM outbox WHERE {filter} ORDER BY createdAtUtc");
        query.Parameters = parameters;
        return
        [
            .. query.Execute()
                .Select(row => outbox.GetDocument(row.GetString(0) ?? string.Empty))
                .OfType<Document>()
                .Select(Read),
        ];
    }

    private static OutboxEntry Read(Document document) => new()
    {
        Id = Guid.Parse(document.Id),
        UserName = document.GetString(UserName) ?? string.Empty,
        Operation = Enum.Parse<OutboxOperation>(document.GetString(Operation) ?? string.Empty),
        TrackingNumber = document.GetString(TrackingNumber) ?? string.Empty,
        Payload = document.GetString(Payload) ?? string.Empty,
        CreatedAtUtc = DocumentTime.Parse(document.GetString(CreatedAtUtc)),
        State = Enum.Parse<OutboxState>(document.GetString(Status) ?? string.Empty),
        Attempts = document.GetInt(Attempts),
        LastError = ReadJson<ApiError>(document.GetString(LastError)),
        NextAttemptAtUtc = document.GetString(NextAttemptAtUtc) is { } time ? DocumentTime.Parse(time) : null,
        ServerShipment = ReadJson<CachedShipment>(document.GetString(ServerShipment)),
    };

    private static MutableDocument Write(OutboxEntry entry) => new(
        entry.Id.ToString(),
        new Dictionary<string, object?>
        {
            [UserName] = entry.UserName,
            [Operation] = entry.Operation.ToString(),
            [TrackingNumber] = entry.TrackingNumber,
            [Payload] = entry.Payload,
            [CreatedAtUtc] = DocumentTime.ToText(entry.CreatedAtUtc),
            [Status] = entry.State.ToString(),
            [Attempts] = entry.Attempts,
            [LastError] = WriteJson(entry.LastError),
            [NextAttemptAtUtc] = entry.NextAttemptAtUtc is { } time ? DocumentTime.ToText(time) : null,
            [ServerShipment] = WriteJson(entry.ServerShipment),
        });

    private static T? ReadJson<T>(string? json)
        where T : class => json is null ? null : JsonSerializer.Deserialize<T>(json, OutboxEntry.Json);

    private static string? WriteJson<T>(T? value)
        where T : class => value is null ? null : JsonSerializer.Serialize(value, OutboxEntry.Json);
}
