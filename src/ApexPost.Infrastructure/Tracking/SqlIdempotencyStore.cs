using ApexPost.Application.Tracking;
using Microsoft.EntityFrameworkCore;

namespace ApexPost.Infrastructure.Tracking;

/// <summary>
/// Keeps the idempotency keys next to the data they protect. The key is inserted first, then the action runs on the
/// same scoped <see cref="TrackingDbContext"/> and so in the same transaction. That gives three guarantees: a crash
/// leaves neither the key nor half an action, a second request with the key waits at the unique index until the first
/// one is done, and an answer is kept exactly when its changes are.
/// </summary>
public sealed class SqlIdempotencyStore(TrackingDbContext database, TimeProvider time) : IIdempotencyStore
{
    public async Task<IdempotentResponse> RunOnceAsync(
        IdempotentRequest request,
        Func<CancellationToken, Task<IdempotentResponse>> action,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(action);

        // EF Core allows an own transaction only inside its retry strategy. A retry starts again from a clean context.
        return await database.Database.CreateExecutionStrategy().ExecuteAsync(
            async token =>
            {
                database.ChangeTracker.Clear();
                return await FindAsync(request, token).ConfigureAwait(false)
                    ?? await RunNewAsync(request, action, token).ConfigureAwait(false)
                    ?? await FindAsync(request, token).ConfigureAwait(false)
                    ?? throw new InvalidOperationException("The idempotency key was taken, but its answer is missing.");
            },
            cancellationToken).ConfigureAwait(false);
    }

    private async Task<IdempotentResponse?> FindAsync(IdempotentRequest request, CancellationToken cancellationToken)
    {
        var stored = await KeyOf(request).AsNoTracking()
            .SingleOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);
        if (stored is null)
        {
            return null;
        }

        return stored.Method == request.Method && stored.Path == request.Path
            ? new IdempotentResponse(stored.StatusCode, stored.ContentType, stored.Location, stored.ResponseBody)
            : throw new IdempotencyKeyReusedException();
    }

    /// <summary>Takes the key and runs the action; null when another request took the key first.</summary>
    private async Task<IdempotentResponse?> RunNewAsync(
        IdempotentRequest request,
        Func<CancellationToken, Task<IdempotentResponse>> action,
        CancellationToken cancellationToken)
    {
        await using var transaction = await database.Database
            .BeginTransactionAsync(cancellationToken)
            .ConfigureAwait(false);
        if (!await TryTakeKeyAsync(request, cancellationToken).ConfigureAwait(false))
        {
            return null;
        }

        var response = await action(cancellationToken).ConfigureAwait(false);
        if (response.IsFinal)
        {
            // Direct SQL: a refused action can leave unsaved entities in the context, and they must not be saved here.
            await KeyOf(request).ExecuteUpdateAsync(
                row => row
                    .SetProperty(record => record.StatusCode, response.StatusCode)
                    .SetProperty(record => record.ContentType, response.ContentType)
                    .SetProperty(record => record.Location, response.Location)
                    .SetProperty(record => record.ResponseBody, response.Body),
                cancellationToken).ConfigureAwait(false);
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        }

        // Without the commit, disposing the transaction takes back the key and everything the action stored.
        return response;
    }

    private async Task<bool> TryTakeKeyAsync(IdempotentRequest request, CancellationToken cancellationToken)
    {
        database.IdempotencyKeys.Add(new IdempotencyKeyRecord
        {
            Key = request.Key,
            Owner = request.Owner,
            Method = request.Method,
            Path = request.Path,
            DeviceId = request.DeviceId,
            CreatedAtUtc = time.GetUtcNow().UtcDateTime,
        });
        try
        {
            await database.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            return true;
        }
        catch (DbUpdateException exception) when (TrackingUnitOfWork.IsDuplicateKey(exception))
        {
            database.ChangeTracker.Clear();
            return false;
        }
    }

    private IQueryable<IdempotencyKeyRecord> KeyOf(IdempotentRequest request) =>
        database.IdempotencyKeys.Where(record => record.Key == request.Key && record.Owner == request.Owner);
}
