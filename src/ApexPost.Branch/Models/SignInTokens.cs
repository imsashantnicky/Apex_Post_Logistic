namespace ApexPost.Branch.Models;

/// <summary>What is kept of a sign-in, in the secure storage of the device only.</summary>
/// <param name="UserName">The name shown in the app.</param>
/// <param name="AccessToken">The JWT to send with every call.</param>
/// <param name="RefreshToken">Gets the next access token, once; null when the API gave none.</param>
/// <param name="EndsAtUtc">When the user has to enter the password again.</param>
public sealed record SignInTokens(string UserName, string AccessToken, string? RefreshToken, DateTime EndsAtUtc)
{
    /// <summary>Only the type name: a record would print the tokens, for example in a log or an error message.</summary>
    public override string ToString() => nameof(SignInTokens);
}
