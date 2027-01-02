using ApexPost.Domain.Tracking;

namespace ApexPost.Api.Contracts.V2;

/// <summary>The translation between the intake contracts and the application.</summary>
public static class IntakeMapping
{
    /// <summary>
    /// A request that passed validation as the fields of an intake. A time with a zone becomes UTC; a time without
    /// one counts as UTC, as in the [NotInFuture] rule.
    /// </summary>
    public static IntakeDetails ToDetails(this CreateIntakeRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var captured = request.CapturedAtUtc.GetValueOrDefault();
        return new IntakeDetails(
            request.TrackingNumber,
            request.Condition.GetValueOrDefault(),
            request.Notes,
            request.Latitude,
            request.Longitude,
            request.AccuracyMetres,
            captured.Kind == DateTimeKind.Unspecified
                ? DateTime.SpecifyKind(captured, DateTimeKind.Utc)
                : captured.ToUniversalTime(),
            request.DeviceId.GetValueOrDefault());
    }

    /// <summary>A stored intake as the response.</summary>
    public static IntakeResponse ToResponse(this ParcelIntake intake)
    {
        ArgumentNullException.ThrowIfNull(intake);
        return new IntakeResponse
        {
            Id = intake.Id,
            TrackingNumber = intake.TrackingNumber,
            Condition = intake.Condition,
            Notes = intake.Notes,
            Latitude = intake.Latitude,
            Longitude = intake.Longitude,
            AccuracyMetres = intake.AccuracyMetres,
            CapturedAtUtc = intake.CapturedAtUtc,
            DeviceId = intake.DeviceId,
            CreatedAtUtc = intake.CreatedAtUtc,
        };
    }
}
