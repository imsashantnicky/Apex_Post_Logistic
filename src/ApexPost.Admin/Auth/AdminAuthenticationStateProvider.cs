using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;

namespace ApexPost.Admin.Auth;

/// <summary>
/// The user of the circuit, built from the token in <see cref="AdminSession"/>: name = sub, one role claim per
/// role and the expiry as an "exp" claim. Anonymous when there is no token or it is (nearly) expired. Recomputed
/// whenever the session changes, so &lt;AuthorizeView&gt; and &lt;AuthorizeRouteView&gt; react to sign-in and out.
/// </summary>
public sealed class AdminAuthenticationStateProvider : AuthenticationStateProvider, IDisposable
{
    /// <summary>The authentication type of a signed-in admin.</summary>
    public const string AuthenticationType = "ApexPostApiToken";

    /// <summary>The claim with the token expiry (ISO-8601 UTC).</summary>
    public const string ExpiryClaim = "exp";

    private static readonly Task<AuthenticationState> Anonymous =
        Task.FromResult(new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity())));

    private readonly AdminSession _session;

    /// <summary>Listens to the session of the circuit.</summary>
    public AdminAuthenticationStateProvider(AdminSession session)
    {
        _session = session;
        _session.Changed += OnSessionChanged;
    }

    /// <inheritdoc />
    public override Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        if (!_session.IsActive || _session.Claims is not { } token)
        {
            return Anonymous;
        }

        List<Claim> claims =
        [
            new(ClaimTypes.Name, token.Subject),
            new(ExpiryClaim, token.ExpiresAtUtc.ToString("O", CultureInfo.InvariantCulture)),
            .. token.Roles.Select(role => new Claim(ClaimTypes.Role, role)),
        ];
        return Task.FromResult(new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity(
            claims,
            AuthenticationType,
            ClaimTypes.Name,
            ClaimTypes.Role))));
    }

    /// <inheritdoc />
    public void Dispose() => _session.Changed -= OnSessionChanged;

    private void OnSessionChanged() => NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
}
