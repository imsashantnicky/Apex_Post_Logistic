using System.Collections;
using System.Collections.Concurrent;
using System.Reflection;
using ApexPost.Application.Abstractions;
using Serilog.Core;
using Serilog.Events;

namespace ApexPost.Observability.Logging;

/// <summary>
/// Destructures (<c>{@Value}</c>) every object that carries sensitive data member by member, writing
/// <see cref="SensitiveNames.Mask"/> for each sensitive member, so such an object is never logged whole. It applies
/// to a type marked <see cref="SensitiveDataAttribute"/> and to any type with a member that
/// <see cref="SensitiveNames"/> flags; every other type keeps Serilog's default destructuring. The member list of
/// each type is worked out once and cached.
/// </summary>
public sealed class SensitiveDataDestructuringPolicy : IDestructuringPolicy
{
    private static readonly ConcurrentDictionary<Type, PropertyInfo[]?> Plans = new();

    /// <inheritdoc />
    public bool TryDestructure(
        object value,
        ILogEventPropertyValueFactory propertyValueFactory,
        out LogEventPropertyValue result)
    {
        ArgumentNullException.ThrowIfNull(value);
        ArgumentNullException.ThrowIfNull(propertyValueFactory);
        var type = value.GetType();
        if (Plans.GetOrAdd(type, PlanFor) is not { } members)
        {
            result = null!;
            return false;
        }

        result = new StructureValue(
            members.Select(member => new LogEventProperty(
                member.Name,
                SensitiveNames.IsSensitive(member)
                    ? new ScalarValue(SensitiveNames.Mask)
                    : propertyValueFactory.CreatePropertyValue(member.GetValue(value), destructureObjects: true))),
            type.Name);
        return true;
    }

    /// <summary>The readable members of a type that needs masking, or null to leave the type to Serilog.</summary>
    private static PropertyInfo[]? PlanFor(Type type)
    {
        if (type.IsPrimitive || type.IsEnum || type == typeof(string) || typeof(IEnumerable).IsAssignableFrom(type))
        {
            return null;
        }

        var members = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(member => member.CanRead && member.GetIndexParameters().Length == 0)
            .ToArray();
        var marked = type.IsDefined(typeof(SensitiveDataAttribute), inherit: true);
        return marked || members.Any(SensitiveNames.IsSensitive) ? members : null;
    }
}
