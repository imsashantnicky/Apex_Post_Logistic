using System.Globalization;
using System.Threading.RateLimiting;
using ApexPost.Api.Controllers;
using ApexPost.Api.Security;
using ApexPost.Application.Tracking;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;

namespace ApexPost.Api.Composition;

/// <summary>
/// JWT bearer authentication and the current courier. Issuer and audiences come from
/// <c>Authentication:Schemes:Bearer</c> in appsettings; the signing key only from user-secrets, where
/// dotnet user-jwts keeps it (<c>Authentication:Schemes:Bearer:SigningKeys</c>).
/// </summary>
public static class ApiSecurityRegistration
{
    /// <summary>The clock skew allowed on exp and nbf, smaller than the 5-minute default.</summary>
    public static readonly TimeSpan ClockSkew = TimeSpan.FromSeconds(30);

    /// <summary>How long a browser keeps to HTTPS after it saw the Strict-Transport-Security header.</summary>
    public static readonly TimeSpan HstsMaxAge = TimeSpan.FromDays(365);

    /// <summary>Sign-in attempts at /dev/admin-token allowed per client address and window.</summary>
    public const int AdminLoginPermitLimit = 5;

    /// <summary>Calls of /dev/refresh-token allowed per client address and window.</summary>
    public const int RefreshPermitLimit = 30;

    /// <summary>The window of both limits.</summary>
    public static readonly TimeSpan SignInWindow = TimeSpan.FromMinutes(1);

    /// <summary>
    /// Registers bearer authentication, authorization, the courier of the request, the dev token issuer and the
    /// Development admin sign-in with its rate limits. Outside Development the controllers of the /dev routes are
    /// removed from the application.
    /// </summary>
    public static IServiceCollection AddApexSecurity(this IServiceCollection services, IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(environment);
        if (!environment.IsDevelopment())
        {
            services.AddControllers().ConfigureApplicationPartManager(parts =>
                parts.FeatureProviders.Add(new DevelopmentOnlyControllers()));
        }

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                // Keep the claim names of the token (role, courierId, sub) instead of the long WS-* URIs.
                options.MapInboundClaims = false;
                options.Events = new BearerProblemEvents();
            });

        // Runs after the framework has bound the Bearer section. Every check is switched on explicitly, so a missing
        // issuer, audience or key refuses every token instead of skipping that check.
        services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
        {
            var validation = options.TokenValidationParameters;
            validation.ValidateIssuer = true;
            validation.ValidateAudience = true;
            validation.ValidateLifetime = true;
            validation.ValidateIssuerSigningKey = true;
            validation.RequireExpirationTime = true;
            validation.RequireSignedTokens = true;
            validation.ClockSkew = ClockSkew;
            validation.NameClaimType = ApiClaims.Subject;
            validation.RoleClaimType = ApiClaims.Role;
        });

        services.AddAuthorization();
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentCourier, ClaimsCurrentCourier>();
        services.AddSingleton<DevTokenIssuer>();

        // The Development admin account (user-secrets only) and the rate limits on its sign-in and refresh endpoints.
        services.AddOptions<AdminAccountOptions>().BindConfiguration(AdminAccountOptions.SectionName);
        services.AddSingleton<DevAdminSignIn>();
        services.AddRateLimiter(AddSignInLimits);

        // Partner keys for the X-Api-Key filter, read from the PartnerKeys section (user-secrets in Development).
        services.AddSingleton<PartnerKeyStore>();

        // Strict-Transport-Security for a year, subdomains included; UseHsts sends it outside Development only.
        services.AddHsts(options =>
        {
            options.MaxAge = HstsMaxAge;
            options.IncludeSubDomains = true;
        });
        return services;
    }

    /// <summary>
    /// A fixed window per client address and minute: <see cref="AdminLoginPermitLimit"/> attempts for
    /// /dev/admin-token and <see cref="RefreshPermitLimit"/> calls for /dev/refresh-token; a refused attempt gets 429 ProblemDetails with Retry-After and costs no password hashing.
    /// </summary>
    private static void AddSignInLimits(RateLimiterOptions options)
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        options.AddPolicy(AdminTokenController.RateLimitPolicy, context => PerAddress(context, AdminLoginPermitLimit));
        options.AddPolicy(RefreshTokenController.RateLimitPolicy, context => PerAddress(context, RefreshPermitLimit));
        options.OnRejected = async (rejected, cancellationToken) =>
        {
            var http = rejected.HttpContext;
            if (rejected.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
            {
                http.Response.Headers.RetryAfter =
                    ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
            }

            await http.RequestServices.GetRequiredService<IProblemDetailsService>().WriteAsync(new ProblemDetailsContext
            {
                HttpContext = http,
                ProblemDetails =
                {
                    Status = StatusCodes.Status429TooManyRequests,
                    Title = "Too many requests",
                    Detail = "Too many sign-in attempts. Wait a minute and try again.",
                },
            }).ConfigureAwait(false);
        };
    }

    private static RateLimitPartition<string> PerAddress(HttpContext context, int permitLimit) =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = permitLimit,
                Window = SignInWindow,
                QueueLimit = 0,
            });
}
