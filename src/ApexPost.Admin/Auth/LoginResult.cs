namespace ApexPost.Admin.Auth;

/// <summary>The outcome of a sign-in: a token, or the message to show on the login page.</summary>
/// <param name="AccessToken">The JWT, or null when the sign-in failed.</param>
/// <param name="Error">What to tell the user, or null on success.</param>
public sealed record LoginResult(string? AccessToken, string? Error)
{
    /// <summary>A successful sign-in.</summary>
    public static LoginResult Succeeded(string accessToken) => new(accessToken, null);

    /// <summary>A failed sign-in with a message for the user (never which of user name or password was wrong).</summary>
    public static LoginResult Failed(string error) => new(null, error);
}
