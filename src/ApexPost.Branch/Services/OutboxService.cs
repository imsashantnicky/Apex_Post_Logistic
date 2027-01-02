using ApexPost.Branch.Data;

namespace ApexPost.Branch.Services;

/// <summary>The changes of this device that the API doesn't have yet.</summary>
/// <param name="outbox">The saved changes.</param>
public sealed class OutboxService(IOutboxRepository outbox)
{
    /// <summary>How many wait to be sent.</summary>
    public Task<int> CountWaitingAsync() => outbox.CountWaitingAsync();

    /// <summary>Calls back after the outbox changed, until the result is disposed.</summary>
    /// <param name="changed">What to do.</param>
    public IDisposable Watch(Action changed) => outbox.Watch(changed);
}
