using System.Security.Cryptography;
using System.Text;
using ApexPost.Application.Abstractions;
using Microsoft.Extensions.Options;

namespace ApexPost.Api.Security;

/// <summary>
/// Checks the Development admin account (<see cref="AdminAccountOptions"/>) and issues a 30-minute Admin token.
/// The user name is compared as SHA-256 digests with a fixed-time comparison, and the PBKDF2 password check always
/// runs, so a wrong user name and a wrong password take the same time and give the same answer.
/// </summary>
public sealed class DevAdminSignIn(
    IOptionsMonitor<AdminAccountOptions> account,
    IPasswordHasher hasher,
    DevTokenIssuer issuer)
{
    /// <summary>Signs the admin in; <paramref name="token"/> is set only when the outcome is SignedIn.</summary>
    public AdminSignInOutcome TrySignIn(string username, string password, out AdminTokenResponse? token)
    {
        ArgumentNullException.ThrowIfNull(username);
        ArgumentNullException.ThrowIfNull(password);
        token = null;
        var configured = account.CurrentValue;
        if (string.IsNullOrWhiteSpace(configured.Username) || string.IsNullOrWhiteSpace(configured.PasswordHash))
        {
            return AdminSignInOutcome.NotConfigured;
        }

        var userMatches = CryptographicOperations.FixedTimeEquals(Digest(username), Digest(configured.Username));
        var passwordMatches = hasher.Verify(password, configured.PasswordHash);
        if (!(userMatches & passwordMatches))
        {
            return AdminSignInOutcome.InvalidCredentials;
        }

        return Issue(configured.Username, out token);
    }

    /// <summary>A new token for an admin whose refresh token was accepted, unless the account was changed.</summary>
    public AdminSignInOutcome TryRenew(string username, out AdminTokenResponse? token)
    {
        token = null;
        return string.Equals(username, account.CurrentValue.Username, StringComparison.Ordinal)
            ? Issue(username, out token)
            : AdminSignInOutcome.InvalidCredentials;
    }

    private AdminSignInOutcome Issue(string username, out AdminTokenResponse? token)
    {
        token = issuer.IssueAdmin(username);
        return token is null ? AdminSignInOutcome.NotConfigured : AdminSignInOutcome.SignedIn;
    }

    private static byte[] Digest(string text) => SHA256.HashData(Encoding.UTF8.GetBytes(text));
}
