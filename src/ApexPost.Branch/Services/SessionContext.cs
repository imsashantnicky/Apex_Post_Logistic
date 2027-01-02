using ApexPost.Branch.Models;

namespace ApexPost.Branch.Services;

/// <summary>Who is signed in, for the pages. The tokens are in <see cref="TokenStorageService"/>.</summary>
public sealed class SessionContext
{
    /// <summary>The signed-in user, or null.</summary>
    public UserSession? User { get; private set; }

    /// <summary>Whether somebody is signed in and the sign-in has not ended.</summary>
    public bool IsActive => User is { } user && DateTime.UtcNow < user.ExpiresAtUtc;

    /// <summary>Keeps the user of a successful sign-in.</summary>
    /// <param name="user">The signed-in user.</param>
    public void Start(UserSession user) => User = user;

    /// <summary>Forgets the user.</summary>
    public void Clear() => User = null;
}
