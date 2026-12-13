using System.Diagnostics;
using Serilog.Core;
using Serilog.Events;

namespace ApexPost.Observability.Logging;

/// <summary>
/// Adds <c>TraceId</c> and <c>SpanId</c> of the current W3C activity to every log event, so a log line can be found
/// in the trace view (and the other way round) by the same id. Nothing is added outside an activity.
/// </summary>
public sealed class TraceContextEnricher : ILogEventEnricher
{
    /// <summary>The property names.</summary>
    public const string TraceIdProperty = "TraceId";

    /// <inheritdoc cref="TraceIdProperty"/>
    public const string SpanIdProperty = "SpanId";

    /// <inheritdoc />
    public void Enrich(LogEvent logEvent, ILogEventPropertyFactory propertyFactory)
    {
        ArgumentNullException.ThrowIfNull(logEvent);
        ArgumentNullException.ThrowIfNull(propertyFactory);
        if (Activity.Current is not { } activity)
        {
            return;
        }

        logEvent.AddPropertyIfAbsent(
            propertyFactory.CreateProperty(TraceIdProperty, activity.TraceId.ToHexString()));
        logEvent.AddPropertyIfAbsent(propertyFactory.CreateProperty(SpanIdProperty, activity.SpanId.ToHexString()));
    }
}
