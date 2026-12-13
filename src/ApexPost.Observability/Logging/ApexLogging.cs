using System.Globalization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Serilog;
using Serilog.Extensions.Hosting;

namespace ApexPost.Observability.Logging;

/// <summary>
/// Serilog for both hosts. Sinks, levels and enrichers come from the "Serilog" configuration section; the masking
/// policy, the masking enricher and the trace-id enricher are added in code by <see cref="ApplyApexPolicies"/>, so
/// no configuration change can switch them off. Serilog is added as a logging provider (not as a replacement
/// factory), so ILogger scopes and any other provider keep working.
/// </summary>
public static class ApexLogging
{
    /// <summary>The request log message: path only, never the query string or a body.</summary>
    public const string RequestMessageTemplate =
        "{RequestMethod} {RequestPath} answered {StatusCode} in {Elapsed:0} ms";

    /// <summary>The logger used before the host's configuration is read (start-up failures go here).</summary>
    public static ReloadableLogger CreateBootstrapLogger() =>
        new LoggerConfiguration()
            .MinimumLevel.Information()
            .Enrich.FromLogContext()
            .WriteTo.Console(formatProvider: CultureInfo.InvariantCulture)
            .ApplyApexPolicies()
            .CreateBootstrapLogger();

    /// <summary>Adds the rules every ApexPost logger must have: masking last, after the trace ids.</summary>
    /// <param name="configuration">The logger configuration.</param>
    public static LoggerConfiguration ApplyApexPolicies(this LoggerConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        return configuration
            .Destructure.With<SensitiveDataDestructuringPolicy>()
            .Enrich.With<TraceContextEnricher>()
            .Enrich.With<SensitiveDataEnricher>();
    }

    /// <summary>The host logger: the "Serilog" section plus <see cref="ApplyApexPolicies"/>.</summary>
    /// <param name="configuration">The host configuration.</param>
    public static Serilog.Core.Logger CreateLogger(IConfiguration configuration) =>
        new LoggerConfiguration().ReadFrom.Configuration(configuration).ApplyApexPolicies().CreateLogger();

    /// <summary>
    /// Replaces the default providers (console, debug, event source) with Serilog and registers the
    /// <see cref="DiagnosticContext"/> that request logging needs.
    /// </summary>
    /// <param name="builder">The web application builder.</param>
    public static WebApplicationBuilder AddApexLogging(this WebApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        var logger = CreateLogger(builder.Configuration);
        builder.Logging.ClearProviders();
        builder.Logging.AddSerilog(logger, dispose: true);
        builder.Services.AddSingleton<Serilog.ILogger>(logger);
        var diagnostics = new DiagnosticContext(logger);
        builder.Services.AddSingleton(diagnostics);
        builder.Services.AddSingleton<IDiagnosticContext>(diagnostics);
        return builder;
    }

    /// <summary>
    /// One structured event per request (method, path, status, elapsed ms) with TraceId and SpanId, plus what
    /// <paramref name="enrich"/> adds (correlation id, caller id). Register it before the exception handler, so
    /// failed requests are logged with their final status.
    /// </summary>
    /// <param name="app">The application pipeline.</param>
    /// <param name="enrich">Adds host-specific properties when the request has finished.</param>
    public static IApplicationBuilder UseApexRequestLogging(
        this IApplicationBuilder app,
        Action<IDiagnosticContext, HttpContext> enrich)
    {
        ArgumentNullException.ThrowIfNull(app);
        ArgumentNullException.ThrowIfNull(enrich);
        return app.UseSerilogRequestLogging(options =>
        {
            options.Logger = app.ApplicationServices.GetRequiredService<Serilog.ILogger>();
            options.MessageTemplate = RequestMessageTemplate;
            options.EnrichDiagnosticContext = (diagnostics, context) =>
            {
                RequestCorrelation.AddTraceContext(diagnostics);
                enrich(diagnostics, context);
            };
        });
    }
}
