using ApexPost.Application.Tracking;
using Azure.Monitor.OpenTelemetry.Exporter;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace ApexPost.Observability.Telemetry;

/// <summary>
/// OpenTelemetry for both hosts: traces from ASP.NET Core, HttpClient, SqlClient (every EF Core command) and the
/// <see cref="ScanTelemetry"/> source; metrics from ASP.NET Core, HttpClient, the .NET runtime and the scan meter.
/// The exporter is chosen by configuration (environment variables), never hard-coded:
/// <see cref="AppInsightsVariable"/> sends to Azure Monitor, else <see cref="OtlpEndpointVariable"/> sends OTLP to a
/// local collector (Aspire dashboard or Jaeger, see docker-compose.observability.yml), else nothing is exported and
/// the activities only feed the TraceId and SpanId of the logs.
/// </summary>
public static class ApexTelemetry
{
    /// <summary>The Application Insights connection string variable (never stored in a file).</summary>
    public const string AppInsightsVariable = "APPLICATIONINSIGHTS_CONNECTION_STRING";

    /// <summary>The standard OTLP endpoint variable, for example <c>http://localhost:4317</c>.</summary>
    public const string OtlpEndpointVariable = "OTEL_EXPORTER_OTLP_ENDPOINT";

    /// <summary>The built-in .NET runtime meter (GC, thread pool, exceptions).</summary>
    public const string RuntimeMeter = "System.Runtime";

    /// <summary>Registers tracing, metrics and the exporter for one service.</summary>
    /// <param name="services">The host services.</param>
    /// <param name="configuration">The host configuration, environment variables included.</param>
    /// <param name="serviceName">The service name shown in the trace view, such as ApexPost.Api.</param>
    public static IServiceCollection AddApexTelemetry(
        this IServiceCollection services,
        IConfiguration configuration,
        string serviceName)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        var telemetry = services.AddOpenTelemetry()
            .ConfigureResource(resource => resource.AddService(serviceName))
            .WithTracing(tracing => tracing
                .AddSource(ScanTelemetry.Name)
                .AddAspNetCoreInstrumentation()
                .AddHttpClientInstrumentation()
                .AddSqlClientInstrumentation())
            .WithMetrics(metrics => metrics
                .AddMeter(ScanTelemetry.Name, RuntimeMeter)
                .AddAspNetCoreInstrumentation()
                .AddHttpClientInstrumentation());
        AddExporter(telemetry, configuration);
        return services;
    }

    private static void AddExporter(OpenTelemetryBuilder telemetry, IConfiguration configuration)
    {
        var appInsights = configuration[AppInsightsVariable];
        if (!string.IsNullOrWhiteSpace(appInsights))
        {
            telemetry
                .WithTracing(tracing => tracing.AddAzureMonitorTraceExporter(o => o.ConnectionString = appInsights))
                .WithMetrics(metrics => metrics.AddAzureMonitorMetricExporter(o => o.ConnectionString = appInsights));
        }
        else if (!string.IsNullOrWhiteSpace(configuration[OtlpEndpointVariable]))
        {
            telemetry
                .WithTracing(tracing => tracing.AddOtlpExporter())
                .WithMetrics(metrics => metrics.AddOtlpExporter());
        }
    }
}
