using Couchbase.Lite;
using Couchbase.Lite.Query;

namespace ApexPost.Branch.Data;

/// <summary>
/// The one Couchbase Lite database of the app, registered as a singleton. Only the repositories use it. It opens at the
/// first use, and again after <see cref="Close"/>: Android can destroy the window and show the app again later in the
/// same process.
/// </summary>
/// <param name="folder">Where the database is kept.</param>
public sealed class CouchbaseDatabase(string folder) : IDisposable
{
    private const string DatabaseName = "apexpost-branch";

    private readonly Lock _gate = new();
    private Dictionary<string, Collection>? _collections;
    private Database? _database;

    /// <summary>Runs work on a collection outside the UI thread, because Couchbase Lite calls block.</summary>
    /// <param name="collection">One of <see cref="CollectionNames"/>.</param>
    /// <param name="work">What to do.</param>
    public Task<T> RunAsync<T>(string collection, Func<Collection, T> work) => Task.Run(() => work(Open(collection)));

    /// <summary>Like <see cref="RunAsync{T}"/>, in one transaction: everything in it is saved, or nothing.</summary>
    /// <param name="collection">One of <see cref="CollectionNames"/>.</param>
    /// <param name="work">What to do.</param>
    public Task RunInTransactionAsync(string collection, Action<Collection> work) => Task.Run(() =>
    {
        var opened = Open(collection);
        opened.Database.InBatch(() => work(opened));
    });

    /// <summary>One transaction over several collections.</summary>
    /// <param name="work">What to do; it gets the collections by their <see cref="CollectionNames"/>.</param>
    public Task RunInTransactionAsync(Action<IReadOnlyDictionary<string, Collection>> work) => Task.Run(() =>
    {
        var collections = CollectionNames.All.ToDictionary(name => name, Open);
        collections[CollectionNames.Outbox].Database.InBatch(() => work(collections));
    });

    /// <summary>Calls back on the current thread, normally the UI thread, after documents changed.</summary>
    /// <param name="collection">One of <see cref="CollectionNames"/>.</param>
    /// <param name="changed">Receives the ids of the changed documents.</param>
    /// <returns>Dispose it to stop; no call comes after that.</returns>
    public IDisposable Watch(string collection, Action<IReadOnlyList<string>> changed) =>
        new ChangeSubscription(Open(collection), changed);

    /// <summary>Closes the database, so nothing is left half written when the app ends.</summary>
    public void Close()
    {
        lock (_gate)
        {
            _database?.Close();
            _database?.Dispose();
            _database = null;
            _collections = null;
        }
    }

    /// <inheritdoc />
    public void Dispose() => Close();

    private Collection Open(string collection)
    {
        lock (_gate)
        {
            if (_collections is null)
            {
                Directory.CreateDirectory(folder);
                _database = new Database(DatabaseName, new DatabaseConfiguration { Directory = folder });
                _collections = CollectionNames.All.ToDictionary(name => name, name => _database.CreateCollection(name));
                CreateIndexes(_collections);
            }

            return _collections[collection];
        }
    }

    // Creating an index that exists already does nothing.
    private static void CreateIndexes(Dictionary<string, Collection> collections)
    {
        collections[CollectionNames.Shipments].CreateIndex(
            "shipments-tracking-number",
            IndexBuilder.ValueIndex(ValueIndexItem.Property(ShipmentRepository.TrackingNumber)));
        collections[CollectionNames.Shipments].CreateIndex(
            "shipments-status",
            IndexBuilder.ValueIndex(ValueIndexItem.Property(ShipmentRepository.Status)));
        collections[CollectionNames.Intakes].CreateIndex(
            "intakes-tracking-number",
            IndexBuilder.ValueIndex(ValueIndexItem.Property(IntakeRepository.TrackingNumber)));
        collections[CollectionNames.Outbox].CreateIndex(
            "outbox-status",
            IndexBuilder.ValueIndex(ValueIndexItem.Property(OutboxRepository.Status)));
    }
}
