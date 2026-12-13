using ApexPost.Application.Abstractions;

namespace ApexPost.Api.Security;

/// <summary>An Admin token from POST /dev/admin-token.</summary>
/// <param name="AccessToken">The signed JWT to send as Authorization: Bearer.</param>
/// <param name="TokenType">Always Bearer.</param>
/// <param name="ExpiresAtUtc">When the token stops being accepted (30 minutes after sign-in).</param>
/// <param name="Username">The admin the token belongs to (its sub claim).</param>
[SensitiveData]
public sealed record AdminTokenResponse(string AccessToken, string TokenType, DateTime ExpiresAtUtc, string Username);
