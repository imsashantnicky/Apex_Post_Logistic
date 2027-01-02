using Couchbase.Lite;

namespace ApexPost.Branch.Data;

/// <summary>One change listener of a page. Couchbase calls it on a thread of its own; this brings it back.</summary>
internal sealed class ChangeSubscription : IDisposable
{
    private readonly Action<IReadOnlyList<string>> _changed;
    private readonly SynchronizationContext? _context = SynchronizationContext.Current;
    private ListenerToken? _token;
    private volatile bool _isStopped;

    public ChangeSubscription(Collection collection, Action<IReadOnlyList<string>> changed)
    {
        _changed = changed;
        _token = collection.AddChangeListener((_, change) => Report(change.DocumentIDs));
    }

    public void Dispose()
    {
        _isStopped = true;
        try
        {
            _token?.Remove();
        }
        catch (CouchbaseException)
        {
            // The database was closed first, when the app ends. That removed the listener already.
        }

        _token = null;
    }

    private void Report(IReadOnlyList<string> ids)
    {
        if (_context is null)
        {
            Call(ids);
        }
        else
        {
            _context.Post(_ => Call(ids), null);
        }
    }

    // A change can already be on its way to this thread when the page closes.
    private void Call(IReadOnlyList<string> ids)
    {
        if (!_isStopped)
        {
            _changed(ids);
        }
    }
}
