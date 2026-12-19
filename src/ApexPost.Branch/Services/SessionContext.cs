using ApexPost.Branch.Models;

namespace ApexPost.Branch.Services;

/// <summary>
/// The signed-in user and the JWT, in memory only: nothing is written to the device, so closing the app signs out.
/// </summary>
public sealed class SessionContext
{
    /// <summary>The JWT to send with every call, or null when nobody is signed in.</summary>
    public string? AccessToken { get; private set; }

    /// <summary>The signed-in user, or null.</summary>
    public UserSession? User { get; private set; }

    /// <summary>Whether a token is held that has not expired.</summary>
    public bool IsActive => AccessToken is not null && User is { } user && DateTime.UtcNow < user.ExpiresAtUtc;

    /// <summary>Keeps the user and the token of a successful sign-in.</summary>
    /// <param name="user">The signed-in user.</param>
    /// <param name="accessToken">The JWT.</param>
    public void Start(UserSession user, string accessToken) => (User, AccessToken) = (user, accessToken);

#if DEBUG
    /// <summary>Forgets only the token, so the API answers the next call with a 401 as if it had expired.</summary>
    public void ExpireToken() => AccessToken = null;

#endif
    /// <summary>Forgets the user and the token.</summary>
    public void Clear() => (User, AccessToken) = (null, null);
}
