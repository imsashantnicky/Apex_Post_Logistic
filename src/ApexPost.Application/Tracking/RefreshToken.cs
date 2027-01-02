using ApexPost.Application.Abstractions;

namespace ApexPost.Application.Tracking;

/// <summary>A refresh token that was just issued; its value is known only here and to the caller.</summary>
/// <param name="Value">The secret value to send back once.</param>
/// <param name="Username">Whom it belongs to.</param>
/// <param name="ExpiresAtUtc">When the sign-in ends; a renewed token keeps this time.</param>
[SensitiveData]
public sealed record RefreshToken(string Value, string Username, DateTime ExpiresAtUtc);
