namespace ApexPost.Branch.Services;

/// <summary>The Android part of <see cref="ApiSettings"/>.</summary>
public static partial class ApiSettings
{
    /// <summary>
    /// The emulator reaches the developer's PC through 10.0.2.2 and does not trust the development certificate, so
    /// it uses the API's http launch profile (Development only).
    /// </summary>
    public const string BaseAddress = "http://10.0.2.2:5310";
}
