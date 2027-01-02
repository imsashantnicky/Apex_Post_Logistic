namespace ApexPost.Application.Tracking;

/// <summary>Runs an action once per idempotency key and remembers its answer.</summary>
public interface IIdempotencyStore
{
    /// <summary>
    /// Runs <paramref name="action"/> when the key is new and keeps the answer; what the action stores and the key
    /// are committed together or not at all. For a known key it returns the kept answer without running the action.
    /// A second request with the same key at the same time waits for the first. A key that was used for another
    /// method or path throws <see cref="IdempotencyKeyReusedException"/> (422).
    /// </summary>
    Task<IdempotentResponse> RunOnceAsync(
        IdempotentRequest request,
        Func<CancellationToken, Task<IdempotentResponse>> action,
        CancellationToken cancellationToken);
}
