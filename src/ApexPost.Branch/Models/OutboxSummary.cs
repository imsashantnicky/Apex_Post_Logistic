namespace ApexPost.Branch.Models;

/// <summary>The state of the outbox in numbers.</summary>
/// <param name="Waiting">How many changes wait to be sent.</param>
/// <param name="Problems">How many were refused or are in conflict, so the user has to decide.</param>
/// <param name="LastError">Why the last attempt failed; null when there was none.</param>
/// <param name="NextAttemptAtUtc">When it is tried again.</param>
public sealed record OutboxSummary(int Waiting, int Problems, string? LastError, DateTime? NextAttemptAtUtc)
{
    /// <summary>An empty outbox.</summary>
    public static readonly OutboxSummary Empty = new(0, 0, null, null);
}
