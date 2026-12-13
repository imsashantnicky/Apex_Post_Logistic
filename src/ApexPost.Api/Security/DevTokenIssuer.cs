using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace ApexPost.Api.Security;

/// <summary>
/// Signs the Development tokens (Courier tokens for /dev/token, Admin tokens for /dev/admin-token) with the issuer,
/// audience and signing key the bearer handler validates against (the key that dotnet user-jwts keeps in
/// user-secrets), so a dev token is checked like any other.
/// </summary>
public sealed class DevTokenIssuer(IOptionsMonitor<JwtBearerOptions> bearerOptions, TimeProvider time)
{
    /// <summary>How long a Courier dev token is accepted.</summary>
    public static readonly TimeSpan Lifetime = TimeSpan.FromHours(1);

    /// <summary>How long an Admin token is accepted: short, because it can create and delete shipments.</summary>
    public static readonly TimeSpan AdminLifetime = TimeSpan.FromMinutes(30);

    /// <summary>A Courier token for the courier; null when no issuer, audience or signing key is configured.</summary>
    public DevTokenResponse? Issue(string courierId)
    {
        var claims = new Dictionary<string, object>
        {
            [ApiClaims.Subject] = courierId,
            [ApiClaims.Role] = ApiRoles.Courier,
            [ApiClaims.CourierId] = courierId,
        };
        return Sign(claims, Lifetime) is var (token, expires)
            ? new DevTokenResponse(token, JwtBearerDefaults.AuthenticationScheme, expires, courierId)
            : null;
    }

    /// <summary>An Admin token for the admin; null when no issuer, audience or signing key is configured.</summary>
    public AdminTokenResponse? IssueAdmin(string username)
    {
        var claims = new Dictionary<string, object>
        {
            [ApiClaims.Subject] = username,
            [ApiClaims.Role] = ApiRoles.Admin,
        };
        return Sign(claims, AdminLifetime) is var (token, expires)
            ? new AdminTokenResponse(token, JwtBearerDefaults.AuthenticationScheme, expires, username)
            : null;
    }

    private (string Token, DateTime ExpiresAtUtc)? Sign(Dictionary<string, object> claims, TimeSpan lifetime)
    {
        var validation = bearerOptions.Get(JwtBearerDefaults.AuthenticationScheme).TokenValidationParameters;
        var issuer = validation.ValidIssuers?.FirstOrDefault() ?? validation.ValidIssuer;
        var audience = validation.ValidAudiences?.FirstOrDefault() ?? validation.ValidAudience;
        var key = validation.IssuerSigningKeys?.FirstOrDefault() ?? validation.IssuerSigningKey;
        if (issuer is null || audience is null || key is null)
        {
            return null;
        }

        var now = time.GetUtcNow().UtcDateTime;
        var expires = now + lifetime;
        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = issuer,
            Audience = audience,
            IssuedAt = now,
            NotBefore = now,
            Expires = expires,
            Claims = claims,
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256),
        });
        return (token, expires);
    }
}
