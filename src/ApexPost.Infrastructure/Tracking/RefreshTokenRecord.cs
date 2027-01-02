namespace ApexPost.Infrastructure.Tracking;

/// <summary>One row of RefreshTokens. Only the hash of a token is stored, so the table can't be used to sign in.</summary>
public sealed class RefreshTokenRecord
{
    public const int UsernameLength = 128;

    public required byte[] TokenHash { get; init; }

    /// <summary>The same for every token of one sign-in.</summary>
    public required Guid FamilyId { get; init; }

    public required string Username { get; init; }

    public required DateTime CreatedAtUtc { get; init; }

    public required DateTime ExpiresAtUtc { get; init; }

    /// <summary>When it was exchanged for the next token; null while it is the newest one.</summary>
    public DateTime? UsedAtUtc { get; init; }
}
