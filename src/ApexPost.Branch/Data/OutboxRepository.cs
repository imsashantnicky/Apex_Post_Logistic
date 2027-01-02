using Couchbase.Lite.Query;

namespace ApexPost.Branch.Data;

/// <summary>The outbox collection.</summary>
/// <param name="database">The database.</param>
public sealed class OutboxRepository(CouchbaseDatabase database) : IOutboxRepository
{
    internal const string Status = "status";

    private const string Waiting = "Waiting";

    /// <inheritdoc />
    public Task<int> CountWaitingAsync() => database.RunAsync(CollectionNames.Outbox, outbox =>
    {
        using var query = outbox.CreateQuery("SELECT COUNT(*) FROM outbox WHERE status = $status");
        query.Parameters = new Parameters().SetString("status", Waiting);
        return query.Execute().First().GetInt(0);
    });

    /// <inheritdoc />
    public IDisposable Watch(Action changed) => database.Watch(CollectionNames.Outbox, _ => changed());
}
