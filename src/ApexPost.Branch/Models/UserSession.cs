namespace ApexPost.Branch.Models;

/// <summary>Who is signed in. The token is not here: only <c>SessionContext</c> holds it.</summary>
/// <param name="UserName">The name shown in the app.</param>
/// <param name="ExpiresAtUtc">When the API stops accepting the token.</param>
public sealed record UserSession(string UserName, DateTime ExpiresAtUtc);
