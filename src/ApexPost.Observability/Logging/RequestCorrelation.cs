using System.Diagnostics;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http;
using Serilog;

namespace ApexPost.Observability.Logging;

/// <summary>
/// The ids a request log carries: the correlation id and the W3C trace and span ids. A caller may send its own
/// <c>X-Correlation-Id</c>; it is used only when it is short and safe (letters, digits, <c>. _ -</c>), otherwise the
/// trace id stands in, so a log line can never be forged into another line or carry markup.
/// </summary>
public static partial class RequestCorrelation
{
    /// <summary>The request header and log property name.</summary>
    public const string Header = "X-Correlation-Id";

    /// <summary>The log property of the correlation id.</summary>
    public const string Property = "CorrelationId";

    /// <summary>A safe incoming correlation id, else the trace id, else the request's own identifier.</summary>
    /// <param name="context">The request.</param>
    public static string IdOf(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var incoming = context.Request.Headers[Header].ToString();
        if (SafeId().IsMatch(incoming))
        {
            return incoming;
        }

        return Activity.Current is { } activity ? activity.TraceId.ToHexString() : context.TraceIdentifier;
    }

    /// <summary>Adds TraceId and SpanId of the current activity to the request log.</summary>
    /// <param name="diagnostics">The request's diagnostic context.</param>
    public static void AddTraceContext(IDiagnosticContext diagnostics)
    {
        ArgumentNullException.ThrowIfNull(diagnostics);
        if (Activity.Current is { } activity)
        {
            diagnostics.Set(TraceContextEnricher.TraceIdProperty, activity.TraceId.ToHexString());
            diagnostics.Set(TraceContextEnricher.SpanIdProperty, activity.SpanId.ToHexString());
        }
    }

    [GeneratedRegex(@"\A[A-Za-z0-9._-]{1,64}\z")]
    private static partial Regex SafeId();
}
