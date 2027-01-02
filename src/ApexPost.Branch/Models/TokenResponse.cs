namespace ApexPost.Branch.Models;

/// <summary>The answer of the API to a sign-in and to a refresh.</summary>
/// <param name="AccessToken">The JWT.</param>
/// <param name="ExpiresAtUtc">When the API stops accepting the JWT.</param>
/// <param name="RefreshToken">The refresh token; missing for the test courier.</param>
/// <param name="RefreshTokenExpiresAtUtc">When the sign-in can't be renewed any more.</param>
public sealed record TokenResponse(
    string AccessToken,
    DateTime ExpiresAtUtc,
    string? RefreshToken,
    DateTime? RefreshTokenExpiresAtUtc)
{
    /// <summary>The tokens to keep for this user.</summary>
    /// <param name="userName">Who signed in.</param>
    public SignInTokens ToTokens(string userName) =>
        new(userName, AccessToken, RefreshToken, RefreshTokenExpiresAtUtc ?? ExpiresAtUtc);

    /// <summary>Only the type name: a record would print the tokens.</summary>
    public override string ToString() => nameof(TokenResponse);
}
