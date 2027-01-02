namespace ApexPost.Branch.Models;

/// <summary>Who is signed in. The tokens are not here: only <c>TokenStorageService</c> has them.</summary>
/// <param name="UserName">The name shown in the app.</param>
/// <param name="ExpiresAtUtc">When the user has to enter the password again.</param>
public sealed record UserSession(string UserName, DateTime ExpiresAtUtc);
