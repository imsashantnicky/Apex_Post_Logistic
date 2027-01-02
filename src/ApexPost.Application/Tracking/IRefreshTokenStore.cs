namespace ApexPost.Application.Tracking;

/// <summary>Keeps the refresh tokens of signed-in users. Every token works once.</summary>
public interface IRefreshTokenStore
{
    /// <summary>Issues the first token of a sign-in.</summary>
    Task<RefreshToken> CreateAsync(string username, CancellationToken cancellationToken);

    /// <summary>
    /// Exchanges a token for the next one of the same sign-in; null for an unknown or expired token. A token that was
    /// already exchanged may have been stolen, so it also ends its whole sign-in.
    /// </summary>
    Task<RefreshToken?> RotateAsync(string token, CancellationToken cancellationToken);

    /// <summary>Ends the sign-in of a token; an unknown token changes nothing.</summary>
    Task RevokeAsync(string token, CancellationToken cancellationToken);
}
