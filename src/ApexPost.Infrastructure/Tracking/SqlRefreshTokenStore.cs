using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using ApexPost.Application.Tracking;
using Microsoft.EntityFrameworkCore;

namespace ApexPost.Infrastructure.Tracking;

/// <summary>
/// Refresh tokens in SQL Server: 256 random bits each, stored as a SHA-256 hash. A token is marked as used and its
/// successor is stored in one transaction, so of two requests with the same token only one gets a new one.
/// </summary>
public sealed class SqlRefreshTokenStore(TrackingDbContext database, TimeProvider time) : IRefreshTokenStore
{
    /// <summary>How long a sign-in can be renewed. Renewing doesn't extend it.</summary>
    public static readonly TimeSpan Lifetime = TimeSpan.FromDays(7);

    private const int TokenBytes = 32;

    public async Task<RefreshToken> CreateAsync(string username, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow().UtcDateTime;
        await database.RefreshTokens
            .Where(record => record.ExpiresAtUtc <= now)
            .ExecuteDeleteAsync(cancellationToken)
            .ConfigureAwait(false);
        return await AddAsync(Guid.NewGuid(), username, now + Lifetime, now, cancellationToken).ConfigureAwait(false);
    }

    public Task<RefreshToken?> RotateAsync(string token, CancellationToken cancellationToken)
    {
        var hash = HashOf(token);

        // EF Core allows an own transaction only inside its retry strategy. A retry starts again from a clean context.
        return database.Database.CreateExecutionStrategy().ExecuteAsync(
            async cancellation =>
            {
                database.ChangeTracker.Clear();
                await using var transaction = await database.Database
                    .BeginTransactionAsync(cancellation)
                    .ConfigureAwait(false);
                var next = await ExchangeAsync(hash, cancellation).ConfigureAwait(false);
                await transaction.CommitAsync(cancellation).ConfigureAwait(false);
                return next;
            },
            cancellationToken);
    }

    public async Task RevokeAsync(string token, CancellationToken cancellationToken)
    {
        if (await FindAsync(HashOf(token), cancellationToken).ConfigureAwait(false) is { } stored)
        {
            await EndFamilyAsync(stored.FamilyId, cancellationToken).ConfigureAwait(false);
        }
    }

    private static byte[] HashOf(string token)
    {
        ArgumentNullException.ThrowIfNull(token);
        return SHA256.HashData(Encoding.UTF8.GetBytes(token));
    }

    private async Task<RefreshToken?> ExchangeAsync(byte[] hash, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow().UtcDateTime;
        var stored = await FindAsync(hash, cancellationToken).ConfigureAwait(false);
        if (stored is null || stored.ExpiresAtUtc <= now)
        {
            return null;
        }

        var exchanged = await database.RefreshTokens
            .Where(record => record.TokenHash == hash && record.UsedAtUtc == null)
            .ExecuteUpdateAsync(row => row.SetProperty(record => record.UsedAtUtc, now), cancellationToken)
            .ConfigureAwait(false);
        if (exchanged == 0)
        {
            await EndFamilyAsync(stored.FamilyId, cancellationToken).ConfigureAwait(false);
            return null;
        }

        return await AddAsync(stored.FamilyId, stored.Username, stored.ExpiresAtUtc, now, cancellationToken)
            .ConfigureAwait(false);
    }

    private async Task<RefreshToken> AddAsync(
        Guid familyId,
        string username,
        DateTime expiresAtUtc,
        DateTime now,
        CancellationToken cancellationToken)
    {
        var value = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(TokenBytes));
        database.RefreshTokens.Add(new RefreshTokenRecord
        {
            TokenHash = HashOf(value),
            FamilyId = familyId,
            Username = username,
            CreatedAtUtc = now,
            ExpiresAtUtc = expiresAtUtc,
        });
        await database.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return new RefreshToken(value, username, expiresAtUtc);
    }

    private Task<RefreshTokenRecord?> FindAsync(byte[] hash, CancellationToken cancellationToken) =>
        database.RefreshTokens.AsNoTracking()
            .SingleOrDefaultAsync(record => record.TokenHash == hash, cancellationToken);

    private Task<int> EndFamilyAsync(Guid familyId, CancellationToken cancellationToken) =>
        database.RefreshTokens
            .Where(record => record.FamilyId == familyId)
            .ExecuteDeleteAsync(cancellationToken);
}
