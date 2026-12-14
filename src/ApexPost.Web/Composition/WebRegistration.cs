using ApexPost.Application.Abstractions;
using ApexPost.Domain.Personnel;
using ApexPost.Web.Filters;
using ApexPost.Web.Security;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace ApexPost.Web.Composition;

/// <summary>MVC with antiforgery on every POST, cookie authentication and the named policies.</summary>
public static class WebRegistration
{
    private const string AuthCookieName = ".ApexPost.Auth";
    private const string TempDataCookieName = ".ApexPost.TempData";
    private static readonly TimeSpan SessionLength = TimeSpan.FromMinutes(30);

    public static IServiceCollection AddApexWeb(this IServiceCollection services)
    {
        services.AddControllersWithViews(options =>
        {
            options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
            options.Filters.AddService<AuditActionFilter>(FilterOrder.Audit);
            options.Filters.AddService<PerformanceFilter>(FilterOrder.Performance);
            options.Filters.AddService<ValidationFilter>(FilterOrder.Validation);
            options.Filters.AddService<BranchAccessFilter>(FilterOrder.BranchAccess);
            options.Filters.AddService<DomainExceptionFilter>(FilterOrder.DomainException);
        });
        services.AddScoped<AuditActionFilter>();
        services.AddSingleton<PerformanceFilter>();
        services.AddSingleton<ValidationFilter>();
        services.AddSingleton<DomainExceptionFilter>();
        services.AddScoped<BranchAccessFilter>();
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, ClaimsCurrentUser>();
        services.AddScoped<RevalidatingCookieEvents>();
        services.AddScoped<IAuthorizationHandler, SameBranchHandler>();

        // The antiforgery cookie gets the same flags as the auth cookie; by default it is not Secure (Burp B-H7).
        services.AddAntiforgery(options =>
        {
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.Cookie.SameSite = SameSiteMode.Strict;
        });
        // TempData holds flash messages and remembered form fields; by default its cookie is not Secure and is
        // SameSite=Lax (S-19, curl B-H7).
        services.Configure<CookieTempDataProviderOptions>(options =>
        {
            options.Cookie.Name = TempDataCookieName;
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.Cookie.SameSite = SameSiteMode.Strict;
        });
        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(ConfigureCookie);
        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build())
            .AddPolicy(ApexPolicies.BranchManagerOnly, policy => RequireRoles(policy, StaffRole.BranchManager))
            .AddPolicy(ApexPolicies.SameBranchOnly, policy => policy.AddRequirements(new SameBranchRequirement()))
            .AddPolicy(
                ApexPolicies.CanTransact,
                policy => RequireRoles(policy, StaffRole.CounterClerk, StaffRole.BranchManager))
            .AddPolicy(
                ApexPolicies.CanViewReports,
                policy => RequireRoles(policy, StaffRole.BranchManager, StaffRole.Auditor, StaffRole.Administrator))
            .AddPolicy(ApexPolicies.AdministratorOnly, policy => RequireRoles(policy, StaffRole.Administrator))
            .AddPolicy(
                ApexPolicies.AuditViewers,
                policy => RequireRoles(policy, StaffRole.Auditor, StaffRole.Administrator));
        return services;
    }

    private static void ConfigureCookie(CookieAuthenticationOptions options)
    {
        options.Cookie.Name = AuthCookieName;
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.ExpireTimeSpan = SessionLength;
        options.SlidingExpiration = true;
        options.LoginPath = ApexRoutes.LoginPath;
        options.EventsType = typeof(RevalidatingCookieEvents);
    }

    private static void RequireRoles(AuthorizationPolicyBuilder policy, params StaffRole[] roles) =>
        policy.RequireRole(roles.Select(role => role.ToString()));
}
