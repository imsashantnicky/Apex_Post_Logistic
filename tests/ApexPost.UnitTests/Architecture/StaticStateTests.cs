using System.Collections;
using System.Collections.Frozen;
using System.Collections.Immutable;
using System.Collections.ObjectModel;
using System.Reflection;
using System.Runtime.CompilerServices;
using ApexPost.Admin.Auth;
using ApexPost.Application.Tracking;
using ApexPost.Infrastructure.Tracking;
using ApexPost.Observability.Logging;

namespace ApexPost.UnitTests.Architecture;

/// <summary>
/// DEBUGGING-LOG.md D-3: a static collection lives as long as the process and roots everything put into it, so a
/// cache that only grows (the "recently uploaded batches" dictionary reproduced on week6-debug-repro) leaks memory
/// under load. No production type may keep a growable static collection, except a cache keyed by
/// <see cref="Type"/>, which is bounded by the number of types.
/// State that must be shared belongs in a DI singleton with a size limit, where it can be seen and tested.
/// </summary>
[Trait("Category", "Unit")]
public sealed class StaticStateTests
{
    private static readonly Assembly[] ProductAssemblies =
    [
        typeof(ShipmentTrackingService).Assembly,
        typeof(TrackingDbContext).Assembly,
        typeof(ApexLogging).Assembly,
        typeof(AdminSession).Assembly,
        typeof(ApexPost.Domain.Tracking.TrackedShipment).Assembly,
    ];

    [Fact]
    public void ProductAssemblies_StaticFields_HoldNoGrowableCollection()
    {
        // Arrange
        var fields = ProductAssemblies
            .SelectMany(assembly => assembly.GetTypes())
            .Where(type => !type.IsDefined(typeof(CompilerGeneratedAttribute), inherit: false))
            .SelectMany(type => type.GetFields(
                BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
            .Where(field => !field.IsLiteral && !field.IsDefined(typeof(CompilerGeneratedAttribute), inherit: false));

        // Act
        var growable = fields
            .Where(field => IsGrowable(field.FieldType))
            .Select(field => $"{field.DeclaringType!.FullName}.{field.Name}")
            .ToList();

        // Assert
        Assert.Empty(growable);
    }

    [Theory]
    [InlineData(typeof(Dictionary<string, object>), true)]
    [InlineData(typeof(List<string>), true)]
    [InlineData(typeof(HashSet<int>), true)]
    [InlineData(typeof(System.Collections.Concurrent.ConcurrentDictionary<string, int>), true)]
    [InlineData(typeof(System.Collections.Concurrent.ConcurrentDictionary<Type, int>), false)]
    [InlineData(typeof(string[]), false)]
    [InlineData(typeof(FrozenSet<string>), false)]
    [InlineData(typeof(ImmutableArray<int>), false)]
    [InlineData(typeof(ReadOnlyCollection<int>), false)]
    [InlineData(typeof(string), false)]
    public void IsGrowable_CollectionType_MatchesTheRule(Type type, bool expected)
    {
        // Arrange
        // Act
        var growable = IsGrowable(type);

        // Assert
        Assert.Equal(expected, growable);
    }

    /// <summary>A collection whose size can change, unless it is a cache keyed by Type.</summary>
    private static bool IsGrowable(Type type)
    {
        if (type.IsArray || type == typeof(string) || !typeof(IEnumerable).IsAssignableFrom(type))
        {
            return false;
        }

        var name = type.Namespace ?? string.Empty;
        if (name.StartsWith("System.Collections.Frozen", StringComparison.Ordinal)
            || name.StartsWith("System.Collections.Immutable", StringComparison.Ordinal)
            || type.Name.StartsWith("ReadOnly", StringComparison.Ordinal))
        {
            return false;
        }

        var dictionary = type.GetInterfaces().Append(type).FirstOrDefault(candidate =>
            candidate.IsGenericType && candidate.GetGenericTypeDefinition() == typeof(IDictionary<,>));
        if (dictionary is not null && dictionary.GetGenericArguments()[0] == typeof(Type))
        {
            return false;
        }

        return typeof(ICollection).IsAssignableFrom(type)
            || type.GetInterfaces().Any(candidate =>
                candidate.IsGenericType && candidate.GetGenericTypeDefinition() == typeof(ICollection<>));
    }
}
