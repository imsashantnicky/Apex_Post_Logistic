using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;

namespace ApexPost.Admin.Auth;

/// <summary>
/// The claims the Admin panel needs from the API's JWT: subject, roles and expiry. The panel only reads them to
/// show the user and to know when the session ends; the signature is checked by the API on every call, which is the
/// only place a token decides anything.
/// </summary>
/// <param name="Subject">The sub claim (the admin user name).</param>
/// <param name="Roles">The role claim, which the API writes as a string or an array.</param>
/// <param name="ExpiresAtUtc">The exp claim.</param>
public sealed record TokenClaims(string Subject, IReadOnlyList<string> Roles, DateTimeOffset ExpiresAtUtc)
{
    /// <summary>Reads the payload of a JWT; null when the text is not a JWT with sub and exp.</summary>
    /// <param name="token">The compact JWT.</param>
    public static TokenClaims? Read(string? token)
    {
        var parts = token?.Split('.');
        if (parts is not { Length: 3 })
        {
            return null;
        }

        try
        {
            using var payload = JsonDocument.Parse(WebEncoders.Base64UrlDecode(parts[1]));
            var root = payload.RootElement;
            if (!root.TryGetProperty("sub", out var subject) || !root.TryGetProperty("exp", out var expiry)
                || !expiry.TryGetInt64(out var seconds))
            {
                return null;
            }

            return new TokenClaims(
                subject.GetString() ?? string.Empty,
                RolesOf(root),
                DateTimeOffset.FromUnixTimeSeconds(seconds));
        }
        catch (Exception exception) when (exception is FormatException or JsonException)
        {
            return null;
        }
    }

    private static string[] RolesOf(JsonElement root) => root.TryGetProperty("role", out var role)
        ? role.ValueKind switch
        {
            JsonValueKind.String => [role.GetString()!],
            JsonValueKind.Array => [.. role.EnumerateArray().Select(item => item.GetString()!).OfType<string>()],
            _ => [],
        }
        : [];
}
