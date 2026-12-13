using System.Globalization;
using Serilog.Core;
using Serilog.Events;
using Serilog.Formatting.Json;

namespace ApexPost.UnitTests.Support;

/// <summary>A Serilog sink that keeps every event in memory and renders it as JSON, like a file sink.</summary>
internal sealed class InMemorySink : ILogEventSink
{
    private readonly List<LogEvent> _events = [];

    public IReadOnlyList<LogEvent> Events => _events;

    public void Emit(LogEvent logEvent) => _events.Add(logEvent);

    /// <summary>Every event as one JSON line: the rendered message plus all properties.</summary>
    public string AsJson()
    {
        using var writer = new StringWriter(CultureInfo.InvariantCulture);
        var formatter = new JsonFormatter(renderMessage: true, formatProvider: CultureInfo.InvariantCulture);
        foreach (var logEvent in _events)
        {
            formatter.Format(logEvent, writer);
        }

        return writer.ToString();
    }
}
