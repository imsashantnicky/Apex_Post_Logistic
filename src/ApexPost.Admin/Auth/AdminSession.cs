namespace ApexPost.Admin.Auth;

/// <summary>
/// The signed-in admin of one circuit (one browser tab). Scoped, so the JWT lives in server memory only: it is
/// never sent to the browser, never written to localStorage, sessionStorage or a cookie, and it disappears when the
/// circuit ends (tab closed or reloaded). See ADMIN-PANEL.md, "Token storage and expiry".
/// </summary>
public sealed class AdminSession(TimeProvider time)
{
    /// <summary>A token this close to its expiry is treated as expired, so no call fails half-way.</summary>
    public static readonly TimeSpan ExpiryMargin = TimeSpan.FromSeconds(60);

    /// <summary>The bearer token, or null when signed out.</summary>
    public string? AccessToken { get; private set; }

    /// <summary>The claims read from the token, or null when signed out.</summary>
    public TokenClaims? Claims { get; private set; }

    /// <summary>Whether a token is held that is not within <see cref="ExpiryMargin"/> of its expiry.</summary>
    public bool IsActive => Claims is { } claims && time.GetUtcNow() + ExpiryMargin < claims.ExpiresAtUtc;

    /// <summary>Raised on sign-in and sign-out, so the authentication state is recomputed.</summary>
    public event Action? Changed;

    /// <summary>Raised when the session ended because the token expired or the API answered 401.</summary>
    public event Action? Expired;

    /// <summary>Keeps a new token; false (and nothing kept) when it is not a readable JWT.</summary>
    /// <param name="accessToken">The JWT from POST /dev/admin-token.</param>
    public bool SignIn(string accessToken)
    {
        if (TokenClaims.Read(accessToken) is not { } claims)
        {
            return false;
        }

        (AccessToken, Claims) = (accessToken, claims);
        Changed?.Invoke();
        return true;
    }

    /// <summary>Forgets the token (sign-out).</summary>
    public void SignOut()
    {
        (AccessToken, Claims) = (null, null);
        Changed?.Invoke();
    }

    /// <summary>Forgets the token because it can no longer be used, and tells the layout to go to the login page.</summary>
    public void Expire()
    {
        SignOut();
        Expired?.Invoke();
    }
}
