namespace ApexPost.Domain.Tracking;

/// <summary>The fields a branch device sends for one intake, before they are checked.</summary>
public sealed record IntakeDetails(
    string TrackingNumber,
    IntakeCondition Condition,
    string? Notes,
    double? Latitude,
    double? Longitude,
    double? AccuracyMetres,
    DateTime CapturedAtUtc,
    Guid DeviceId);
