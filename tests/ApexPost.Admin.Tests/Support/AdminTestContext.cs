using ApexPost.Admin.Auth;
using ApexPost.Admin.Services;
using Bunit;
using Bunit.TestDoubles;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Moq;
using MudBlazor.Services;

namespace ApexPost.Admin.Tests.Support;

/// <summary>
/// A bUnit context with what every Admin component needs: MudBlazor services (JS calls answered loosely), a fixed
/// clock, the circuit's session, the error handler and a Moq <see cref="IAdminApiService"/> instead of the API.
/// </summary>
public abstract class AdminTestContext : BunitContext
{
    protected AdminTestContext()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddMudServices();
        Services.AddSingleton<TimeProvider>(Clock);
        Services.AddScoped<AdminSession>();
        Services.AddScoped<ApiErrorHandler>();
        Services.AddSingleton(Api.Object);
        Services.AddSingleton(new AdminLoginClient(new HttpClient { BaseAddress = ApiAddress }));
    }

    /// <summary>A fictional API address; no request reaches it.</summary>
    protected static readonly Uri ApiAddress = new("https://api.apexpost.test/");

    /// <summary>The fixed clock (2026-11-05 12:00 UTC).</summary>
    protected FakeTimeProvider Clock { get; } = new(TestJwt.Now);

    /// <summary>The API, as the pages see it.</summary>
    protected Mock<IAdminApiService> Api { get; } = new();

    /// <summary>The test navigation manager.</summary>
    protected BunitNavigationManager Navigation => Services.GetRequiredService<BunitNavigationManager>();

    /// <summary>The session of the test "circuit".</summary>
    protected AdminSession Session => Services.GetRequiredService<AdminSession>();
}
