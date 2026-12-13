using Serilog.Core;
using Serilog.Events;

namespace ApexPost.Observability.Logging;

/// <summary>
/// The last line of defence before any sink: replaces the value of every property whose name
/// <see cref="SensitiveNames"/> flags with <see cref="SensitiveNames.Mask"/>. It also looks inside structures,
/// dictionaries and lists, so a scope dictionary or an object destructured by another policy is masked too.
/// It runs after every other enricher.
/// </summary>
public sealed class SensitiveDataEnricher : ILogEventEnricher
{
    private static readonly ScalarValue Masked = new(SensitiveNames.Mask);

    /// <inheritdoc />
    public void Enrich(LogEvent logEvent, ILogEventPropertyFactory propertyFactory)
    {
        ArgumentNullException.ThrowIfNull(logEvent);
        foreach (var (name, value) in logEvent.Properties.ToList())
        {
            var safe = SensitiveNames.IsSensitive(name) ? Masked : Redact(value);
            if (!ReferenceEquals(safe, value))
            {
                logEvent.AddOrUpdateProperty(new LogEventProperty(name, safe));
            }
        }
    }

    /// <summary>The value with every sensitive nested member masked; the same instance when nothing changed.</summary>
    private static LogEventPropertyValue Redact(LogEventPropertyValue value) => value switch
    {
        StructureValue structure => RedactStructure(structure),
        DictionaryValue dictionary => RedactDictionary(dictionary),
        SequenceValue sequence => RedactSequence(sequence),
        _ => value,
    };

    private static StructureValue RedactStructure(StructureValue structure)
    {
        var members = structure.Properties
            .Select(member => new LogEventProperty(
                member.Name,
                SensitiveNames.IsSensitive(member.Name) ? Masked : Redact(member.Value)))
            .ToList();
        return Unchanged(structure.Properties.Select(member => member.Value), members.Select(member => member.Value))
            ? structure
            : new StructureValue(members, structure.TypeTag);
    }

    private static DictionaryValue RedactDictionary(DictionaryValue dictionary)
    {
        var entries = dictionary.Elements
            .Select(entry => new KeyValuePair<ScalarValue, LogEventPropertyValue>(
                entry.Key,
                SensitiveNames.IsSensitive(entry.Key.Value?.ToString()) ? Masked : Redact(entry.Value)))
            .ToList();
        return Unchanged(dictionary.Elements.Select(entry => entry.Value), entries.Select(entry => entry.Value))
            ? dictionary
            : new DictionaryValue(entries);
    }

    private static SequenceValue RedactSequence(SequenceValue sequence)
    {
        var elements = sequence.Elements.Select(Redact).ToList();
        return Unchanged(sequence.Elements, elements) ? sequence : new SequenceValue(elements);
    }

    private static bool Unchanged(
        IEnumerable<LogEventPropertyValue> before,
        IEnumerable<LogEventPropertyValue> after) =>
        before.Zip(after).All(pair => ReferenceEquals(pair.First, pair.Second));
}
