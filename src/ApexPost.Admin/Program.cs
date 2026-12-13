using ApexPost.Admin;
using ApexPost.Admin.Services;
using ApexPost.Observability.Logging;
using ApexPost.Observability.Telemetry;
using MudBlazor.Services;
using Serilog;

// A console logger with the masking rules until the configuration is read, so a failed start-up is still logged.
Log.Logger = ApexLogging.CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    builder.Host.UseDefaultServiceProvider(options =>
    {
        options.ValidateScopes = true;
        options.ValidateOnBuild = true;
    });

    // Serilog and OpenTelemetry exactly as in the API (OBSERVABILITY.md): every call to the API is an HttpClient span
    // whose W3C traceparent the API continues, so one trace runs Admin -> API -> SQL.
    builder.AddApexLogging();
    builder.Services.AddApexTelemetry(builder.Configuration, "ApexPost.Admin");

    builder.Services.AddRazorComponents().AddInteractiveServerComponents();
    builder.Services.AddMudServices();
    builder.Services.AddAdminPanel(builder.Configuration);

    var app = builder.Build();

    if (!app.Environment.IsDevelopment())
    {
        app.UseExceptionHandler("/Error", createScopeForErrors: true);
        app.UseHsts();
    }

    app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
    app.UseHttpsRedirection();

    // One log line per request with its correlation and trace ids.
    app.UseApexRequestLogging((diagnostics, context) =>
        diagnostics.Set(RequestCorrelation.Property, RequestCorrelation.IdOf(context)));

    // [Authorize] is enforced in the circuit; this only lets the shell through (ComponentAuthorizationResultHandler).
    app.UseAuthorization();
    app.UseAntiforgery();

    app.MapStaticAssets();
    app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

    await app.RunAsync();
}
catch (Exception exception) when (exception is not HostAbortedException)
{
    Log.Fatal(exception, "ApexPost.Admin stopped during start-up or shutdown");
    throw;
}
finally
{
    await Log.CloseAndFlushAsync();
}
