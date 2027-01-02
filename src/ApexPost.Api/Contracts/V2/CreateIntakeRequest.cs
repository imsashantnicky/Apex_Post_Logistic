using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using ApexPost.Api.Contracts.Validation;
using ApexPost.Domain.Tracking;

namespace ApexPost.Api.Contracts.V2;

/// <summary>
/// The body of POST /api/v2/intakes: one parcel received at a branch counter. The photo stays on the device.
/// </summary>
public sealed class CreateIntakeRequest : IValidatableObject
{
    /// <summary>The received shipment; it must exist.</summary>
    /// <example>APX-20000001</example>
    [Required]
    [RegularExpression(ContractRules.TrackingNumberPattern, ErrorMessage = ContractRules.TrackingNumberMessage)]
    public string TrackingNumber { get; init; } = string.Empty;

    /// <summary>The condition of the parcel: Good, Damaged, Wet or Opened.</summary>
    /// <example>Good</example>
    [Required]
    [EnumDataType(typeof(IntakeCondition))]
    [JsonConverter(typeof(JsonStringEnumConverter<IntakeCondition>))]
    public IntakeCondition? Condition { get; init; }

    /// <summary>What else there was to say.</summary>
    /// <example>One corner is dented.</example>
    [StringLength(ParcelIntake.NotesLength)]
    public string? Notes { get; init; }

    /// <summary>Degrees north, -90 to 90; only together with a longitude.</summary>
    /// <example>51.5072</example>
    [Range(-ParcelIntake.MaximumLatitude, ParcelIntake.MaximumLatitude)]
    public double? Latitude { get; init; }

    /// <summary>Degrees east, -180 to 180; only together with a latitude.</summary>
    /// <example>-0.1276</example>
    [Range(-ParcelIntake.MaximumLongitude, ParcelIntake.MaximumLongitude)]
    public double? Longitude { get; init; }

    /// <summary>How far off the location can be, in metres.</summary>
    /// <example>12.5</example>
    [Range(0, double.MaxValue, ErrorMessage = "AccuracyMetres must be 0 or more.")]
    public double? AccuracyMetres { get; init; }

    /// <summary>When the intake was saved on the device, in UTC; at most 2 minutes ahead of the server clock.</summary>
    /// <example>2026-11-05T09:30:00.0000000Z</example>
    [Required]
    [NotInFuture]
    public DateTime? CapturedAtUtc { get; init; }

    /// <summary>The installation of the app that recorded the intake, a GUID.</summary>
    /// <example>3f2504e0-4f89-41d3-9a0c-0305e82c3301</example>
    [Required]
    public Guid? DeviceId { get; init; }

    /// <summary>The rules across fields: a location is complete or absent, and the device id is not empty.</summary>
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Latitude is null != Longitude is null)
        {
            yield return new ValidationResult(
                "A location needs both a latitude and a longitude.",
                [nameof(Latitude), nameof(Longitude)]);
        }

        if (DeviceId == Guid.Empty)
        {
            yield return new ValidationResult("DeviceId must not be an empty GUID.", [nameof(DeviceId)]);
        }
    }
}
