using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;

namespace ApexPost.Admin.Tests.Support;

/// <summary>
/// Unsigned JWTs for the panel's own parsing: the panel never checks a signature (the API does), it only reads sub,
/// role and exp. All values are fictional.
/// </summary>
public static class TestJwt
{
    /// <summary>The fixed "now" of the tests.</summary>
    public static readonly DateTimeOffset Now = new(2026, 11, 5, 12, 0, 0, TimeSpan.Zero);

    /// <summary>The fictional admin.</summary>
    public const string Admin = "admin.test";

    /// <summary>A token for the subject that expires <paramref name="expiresIn"/> after <see cref="Now"/>.</summary>
    public static string Create(TimeSpan expiresIn, string subject = Admin, object? role = null)
    {
        var header = Encode(new { alg = "HS256", typ = "JWT" });
        var payload = Encode(new
        {
            sub = subject,
            role = role ?? "Admin",
            exp = (Now + expiresIn).ToUnixTimeSeconds(),
        });
        return $"{header}.{payload}.c2lnbmF0dXJl";
    }

    private static string Encode(object value) =>
        WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(value)));
}
