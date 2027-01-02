namespace ApexPost.Branch.Data;

/// <summary>The changes that wait to be sent to the API.</summary>
public interface IOutboxRepository
{
    /// <summary>How many are waiting.</summary>
    Task<int> CountWaitingAsync();

    /// <summary>Calls back after the outbox changed until the result is disposed.</summary>
    IDisposable Watch(Action changed);
}
