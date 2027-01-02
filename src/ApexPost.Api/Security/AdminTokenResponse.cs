using System.Text.Json.Serialization;
using ApexPost.Application.Abstractions;

namespace ApexPost.Api.Security;

/// <summary>An Admin token from POST /dev/admin-token or POST /dev/refresh-token.</summary>
/// <param name="AccessToken">The signed JWT to send as Authorization: Bearer.</param>
/// <param name="TokenType">Always Bearer.</param>
/// <param name="ExpiresAtUtc">When the token stops being accepted (30 minutes after it was issued).</param>
/// <param name="Username">The admin the token belongs to (its sub claim).</param>
[SensitiveData]
public sealed record AdminTokenResponse(string AccessToken, string TokenType, DateTime ExpiresAtUtc, string Username)
{
    /// <summary>Gets the next access token, once. Only in the answer when the caller asked for it.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? RefreshToken { get; init; }

    /// <summary>When the user has to sign in with the password again.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public DateTime? RefreshTokenExpiresAtUtc { get; init; }
}
