using ApexPost.Api.Composition;
using ApexPost.Api.Idempotency;
using ApexPost.Api.OpenApi;
using ApexPost.Api.Security;
using ApexPost.Infrastructure;
using ApexPost.Infrastructure.Tracking;
using ApexPost.Observability.Logging;
using ApexPost.Observability.Telemetry;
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

    // Serilog from the "Serilog" section (sinks, levels, enrichers) with masking added in code; OpenTelemetry traces
    // and metrics, exported to Azure Monitor or OTLP only when the environment names one (OBSERVABILITY.md).
    builder.AddApexLogging();
    builder.Services.AddApexTelemetry(builder.Configuration, "ApexPost.Api");

    // Week 3 SQL Server persistence and the shared infrastructure (clock, hashing, simulated partners), unchanged.
    builder.Services.AddSqlPersistence(builder.Configuration);
    builder.Services.AddInfrastructureServices(builder.Configuration);

    // Week 4 shipment tracking: its own context, migrations, ports and service on the same database; the scan
    // uploads are wrapped in the ApexPost.Scans span and counter.
    builder.Services.AddShipmentTracking(builder.Configuration);

    builder.Services.AddApexApi(builder.Configuration);

    // JWT bearer tokens (issuer and audience from appsettings, signing key from user-secrets via dotnet user-jwts),
    // the role rules on the actions, the courier of the request for the scan ownership check in the tracking
    // service, and POST /dev/token for the fictional couriers CR-101 and CR-102 (Development only).
    builder.Services.AddApexSecurity(builder.Environment);

    // URL-segment versioning (v1 deprecated, v2 current; /api/shipments stays a v1 alias) and the built-in .NET
    // OpenAPI generator with one document per version; ApexDocumentTransformer fills title, description and contact.
    builder.Services.AddApexApiVersioning().AddApexOpenApi();

    var app = builder.Build();

    // Only a developer's database is migrated and seeded by the host; other environments deploy migrations on purpose.
    if (app.Environment.IsDevelopment())
    {
        await app.PrepareDevelopmentDatabaseAsync();
    }

    // Browser protection headers (nosniff, CSP, frame and referrer policy); set first so every answer has them.
    app.UseApiSecurityHeaders();

    // One structured log line per request (method, path, status, ms) with CorrelationId, CourierId (the claim id,
    // never a name), TraceId and SpanId; above the exception handler, so failed requests carry their final status.
    app.UseApexRequestLogging((diagnostics, context) =>
    {
        diagnostics.Set(RequestCorrelation.Property, RequestCorrelation.IdOf(context));
        if (context.User.FindFirst(ApiClaims.CourierId)?.Value is { } courierId)
        {
            diagnostics.Set("CourierId", courierId);
        }
    });

    // Exceptions become ProblemDetails through ApiExceptionHandler; it sits above everything that can throw.
    app.UseExceptionHandler();

    // Tokens and API keys must never travel in clear text. Outside Development the browser is told to use HTTPS only
    // (HSTS; a developer's localhost certificate should not be pinned), and every plain HTTP request is redirected.
    if (!app.Environment.IsDevelopment())
    {
        app.UseHsts();
    }

    app.UseHttpsRedirection();

    // Empty error responses (unknown route, wrong method, wrong content type) get a ProblemDetails body as well.
    app.UseStatusCodePages();

    // /openapi/v1.json, /openapi/v2.json and Swagger UI at /swagger exist in Development only; elsewhere 404.
    app.MapApexDocumentationInDevelopment();

    // Rate limits (the admin sign-in) before authentication: a refused attempt costs no token or password work.
    app.UseRateLimiter();

    // Who is calling (bearer token), then whether the action allows it; 401 and 403 are written as ProblemDetails.
    app.UseAuthentication();
    app.UseAuthorization();

    // A POST or PATCH with an Idempotency-Key runs once and its answer is kept. The second exception handler sits
    // inside, so a 404 or 409 thrown by the action is already an answer that can be kept with the key.
    app.UseMiddleware<IdempotencyMiddleware>();
    app.UseExceptionHandler();

    app.MapControllers();

    await app.RunAsync();
}
catch (Exception exception) when (exception is not HostAbortedException)
{
    Log.Fatal(exception, "ApexPost.Api stopped during start-up or shutdown");
    throw;
}
finally
{
    await Log.CloseAndFlushAsync();
}
