namespace ApexPost.Api.Security;

/// <summary>
/// The one Development admin account behind POST /dev/admin-token, read from the "Admin" section. Both values live
/// in user-secrets only (set them with <c>dotnet run scripts/setup-admin-secret.cs</c>); the password is stored as a
/// PBKDF2 hash, never in clear text.
/// </summary>
public sealed class AdminAccountOptions
{
    /// <summary>The configuration section.</summary>
    public const string SectionName = "Admin";

    /// <summary>The admin user name (Admin:Username).</summary>
    public string? Username { get; set; }

    /// <summary>The PBKDF2 hash of the admin password (Admin:PasswordHash), as written by the setup script.</summary>
    public string? PasswordHash { get; set; }
}
