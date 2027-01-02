using ApexPost.Domain.Common;

namespace ApexPost.Domain.Tracking;

/// <summary>
/// One parcel received at a branch counter. Intakes are append-only history. The photo is not part of it: it stays on
/// the device that took it.
/// </summary>
public sealed class ParcelIntake : Entity<Guid>
{
    public const int NotesLength = 500;
    public const double MaximumLatitude = 90;
    public const double MaximumLongitude = 180;

    private ParcelIntake(Guid id)
        : base(id)
    {
    }

    // Only for persistence frameworks.
    private ParcelIntake()
    {
    }

    public string TrackingNumber { get; private set; } = string.Empty;

    public IntakeCondition Condition { get; private set; }

    public string? Notes { get; private set; }

    public double? Latitude { get; private set; }

    public double? Longitude { get; private set; }

    /// <summary>How far off the location can be; null when the device did not say.</summary>
    public double? AccuracyMetres { get; private set; }

    /// <summary>When the clerk saved the intake on the device, which can be long before it was sent.</summary>
    public DateTime CapturedAtUtc { get; private set; }

    /// <summary>The installation of the app that recorded it.</summary>
    public Guid DeviceId { get; private set; }

    /// <summary>When the server stored it.</summary>
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>Records an intake; every field is checked here.</summary>
    public static ParcelIntake Record(IntakeDetails details, DateTime createdAtUtc)
    {
        Guard.Required(details, "Intake");
        if (!TrackingFormats.IsTrackingNumber(details.TrackingNumber))
        {
            throw new DomainException("Tracking number must be APX- followed by 8 digits.");
        }

        CheckLocation(details);
        return new ParcelIntake(Guid.CreateVersion7())
        {
            TrackingNumber = details.TrackingNumber,
            Condition = Guard.Defined(details.Condition, "Condition"),
            Notes = string.IsNullOrWhiteSpace(details.Notes)
                ? null
                : Guard.NotBlank(details.Notes, "Notes", NotesLength),
            Latitude = details.Latitude,
            Longitude = details.Longitude,
            AccuracyMetres = details.AccuracyMetres,
            CapturedAtUtc = TrackedShipment.Utc(details.CapturedAtUtc),
            DeviceId = Guard.NotEmpty(details.DeviceId, "Device id"),
            CreatedAtUtc = TrackedShipment.Utc(createdAtUtc),
        };
    }

    private static void CheckLocation(IntakeDetails details)
    {
        if (details.Latitude is null != details.Longitude is null)
        {
            throw new DomainException("A location needs both a latitude and a longitude.");
        }

        // "is not" patterns, so NaN is refused as well.
        if (details.Latitude is not (null or (>= -MaximumLatitude and <= MaximumLatitude)))
        {
            throw new DomainException("Latitude must be between -90 and 90.");
        }

        if (details.Longitude is not (null or (>= -MaximumLongitude and <= MaximumLongitude)))
        {
            throw new DomainException("Longitude must be between -180 and 180.");
        }

        if (details.AccuracyMetres is not (null or (>= 0 and <= double.MaxValue)))
        {
            throw new DomainException("Accuracy must be 0 or more.");
        }
    }
}
