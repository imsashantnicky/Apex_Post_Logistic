using ApexPost.Admin.Auth;
using ApexPost.Client;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ApexPost.Admin.Services;

/// <summary>
/// Everything the Admin panel registers: the circuit's session and authentication state, the typed API client with
/// the bearer handler, the login client and the services the pages use.
/// </summary>
public static class AdminPanelRegistration
{
    /// <summary>The name of the pooled HttpClient handler the typed client sends through.</summary>
    public const string ApiClientName = "ApexPostApi";

    /// <summary>The configuration key of the API address.</summary>
    public const string BaseUrlKey = "Api:BaseUrl";

    /// <summary>Registers the panel's services; the API address comes from <see cref="BaseUrlKey"/>.</summary>
    public static IServiceCollection AddAdminPanel(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        var baseUrl = new Uri(configuration[BaseUrlKey]
            ?? throw new InvalidOperationException($"{BaseUrlKey} is not configured."));

        // Authorization runs inside the circuit (AuthorizeRouteView); the HTTP request only serves the app shell.
        services.AddCascadingAuthenticationState();
        services.AddAuthorization();
        services.AddSingleton<IAuthorizationMiddlewareResultHandler, ComponentAuthorizationResultHandler>();

        // One session per circuit: the token stays in server memory.
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<AdminSession>();
        services.AddScoped<AdminAuthenticationStateProvider>();
        services.AddScoped<AuthenticationStateProvider>(provider =>
            provider.GetRequiredService<AdminAuthenticationStateProvider>());

        // IHttpClientFactory handlers live in their own DI scope and cannot see the circuit's session, so the typed
        // client is built per circuit: the circuit's BearerTokenHandler in front of a pooled handler from the factory.
        services.AddHttpClient(ApiClientName);
        services.AddHttpClient<AdminLoginClient>(client => client.BaseAddress = baseUrl);
        services.AddScoped(provider => new BearerTokenHandler(provider.GetRequiredService<AdminSession>())
        {
            InnerHandler = provider.GetRequiredService<IHttpMessageHandlerFactory>().CreateHandler(ApiClientName),
        });
        services.AddKeyedScoped(ApiClientName, (provider, _) => new HttpClient(
            provider.GetRequiredService<BearerTokenHandler>(),
            disposeHandler: false)
        {
            BaseAddress = baseUrl,
        });
        services.AddScoped<IApexPostApiClient>(provider =>
            new ApexPostApiClient(provider.GetRequiredKeyedService<HttpClient>(ApiClientName)));

        services.AddScoped<IAdminApiService, AdminApiService>();
        services.AddScoped<ApiErrorHandler>();
        return services;
    }
}
