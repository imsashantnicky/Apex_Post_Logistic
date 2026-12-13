using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;

namespace ApexPost.Admin.Auth;

/// <summary>
/// Lets the first HTTP request of a page through even when its [Authorize] attribute fails. The token lives in the
/// circuit, not in a cookie, so the server cannot know the user before the circuit starts; the page is not
/// prerendered (it is only the empty app shell), and &lt;AuthorizeRouteView&gt; enforces [Authorize] inside the
/// circuit, redirecting to /login. The real protection is the API, which checks the token on every call.
/// </summary>
public sealed class ComponentAuthorizationResultHandler : IAuthorizationMiddlewareResultHandler
{
    /// <inheritdoc />
    public Task HandleAsync(
        RequestDelegate next,
        HttpContext context,
        AuthorizationPolicy policy,
        PolicyAuthorizationResult authorizeResult)
    {
        ArgumentNullException.ThrowIfNull(next);
        return next(context);
    }
}
