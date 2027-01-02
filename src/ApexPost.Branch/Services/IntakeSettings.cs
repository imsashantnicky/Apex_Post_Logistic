namespace ApexPost.Branch.Services;

/// <summary>The one place for the choices about photos and locations of an intake.</summary>
public static class IntakeSettings
{
    /// <summary>The longest side of a saved photo, in pixels.</summary>
    public const int MaximumPhotoPixels = 1600;

    /// <summary>The JPEG quality of a saved photo, from 0 to 100.</summary>
    public const int PhotoQuality = 75;

    /// <summary>How many days the photo of a saved intake is kept; the intake itself stays.</summary>
    public const int PhotoRetentionDays = 30;

    /// <summary>The longest notes that the API accepts.</summary>
    public const int NotesLength = 500;

    /// <summary>How exact the location must be; more exact takes longer.</summary>
    public const GeolocationAccuracy LocationAccuracy = GeolocationAccuracy.Medium;

    /// <summary>How long to wait for a location.</summary>
    public static readonly TimeSpan LocationTimeout = TimeSpan.FromSeconds(10);
}
