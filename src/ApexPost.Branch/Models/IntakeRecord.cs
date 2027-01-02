using System.Text.Json.Serialization;

namespace ApexPost.Branch.Models;

/// <summary>One parcel received at the counter. The API gets everything except the photo, which stays here.</summary>
public sealed record IntakeRecord
{
    /// <summary>The parcel.</summary>
    public required string TrackingNumber { get; init; }

    /// <summary>When the intake was saved.</summary>
    public required DateTime ReceivedAtUtc { get; init; }

    /// <summary>The condition of the parcel.</summary>
    public IntakeCondition Condition { get; init; }

    /// <summary>What else there was to say; may be empty.</summary>
    public string Notes { get; init; } = string.Empty;

    /// <summary>The name of the photo in the intake folder; null without a photo.</summary>
    public string? PhotoFile { get; init; }

    /// <summary>Degrees north; null without a location.</summary>
    public double? Latitude { get; init; }

    /// <summary>Degrees east; null without a location.</summary>
    public double? Longitude { get; init; }

    /// <summary>How far off the location can be; null when the device didn't say.</summary>
    public double? AccuracyMetres { get; init; }

    /// <summary>The coordinates as one value, for the converter.</summary>
    [JsonIgnore]
    public Location? Location =>
        Latitude is { } latitude && Longitude is { } longitude ? new Location(latitude, longitude) : null;
}
