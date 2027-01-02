using System.Text.Json.Serialization;
using ApexPost.Domain.Tracking;

namespace ApexPost.Api.Contracts.V2;

/// <summary>A stored intake.</summary>
public sealed record IntakeResponse
{
    /// <summary>The id the server gave the intake.</summary>
    /// <example>019a5b6c-7d8e-7f90-a1b2-c3d4e5f60718</example>
    public required Guid Id { get; init; }

    /// <summary>The received shipment.</summary>
    /// <example>APX-20000001</example>
    public required string TrackingNumber { get; init; }

    /// <summary>The condition of the parcel: Good, Damaged, Wet or Opened.</summary>
    /// <example>Good</example>
    [JsonConverter(typeof(JsonStringEnumConverter<IntakeCondition>))]
    public required IntakeCondition Condition { get; init; }

    /// <summary>What else there was to say, or null.</summary>
    /// <example>One corner is dented.</example>
    public required string? Notes { get; init; }

    /// <summary>Degrees north, or null without a location.</summary>
    /// <example>51.5072</example>
    public required double? Latitude { get; init; }

    /// <summary>Degrees east, or null without a location.</summary>
    /// <example>-0.1276</example>
    public required double? Longitude { get; init; }

    /// <summary>How far off the location can be in metres, or null.</summary>
    /// <example>12.5</example>
    public required double? AccuracyMetres { get; init; }

    /// <summary>When the intake was saved on the device, in UTC.</summary>
    /// <example>2026-11-05T09:30:00.0000000Z</example>
    public required DateTime CapturedAtUtc { get; init; }

    /// <summary>The installation of the app that recorded the intake.</summary>
    /// <example>3f2504e0-4f89-41d3-9a0c-0305e82c3301</example>
    public required Guid DeviceId { get; init; }

    /// <summary>When the server stored the intake, in UTC.</summary>
    /// <example>2026-11-05T09:45:00.0000000Z</example>
    public required DateTime CreatedAtUtc { get; init; }
}
