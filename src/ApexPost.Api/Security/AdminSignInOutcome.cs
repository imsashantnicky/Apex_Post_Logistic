namespace ApexPost.Api.Security;

/// <summary>What a sign-in at POST /dev/admin-token ended with.</summary>
public enum AdminSignInOutcome
{
    /// <summary>The credentials matched; a token was issued.</summary>
    SignedIn = 1,

    /// <summary>Unknown user or wrong password; the caller is not told which.</summary>
    InvalidCredentials = 2,

    /// <summary>No admin account or no JWT signing key is configured.</summary>
    NotConfigured = 3,
}
