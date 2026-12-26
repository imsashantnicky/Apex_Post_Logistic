namespace ApexPost.Branch.Services;

/// <summary>The Android part of <see cref="ApiSettings"/>.</summary>
public static partial class ApiSettings
{
    /// <summary>
    /// "adb reverse tcp:5310 tcp:5310" leads this address to the API on the developer's PC, for a phone and for the
    /// emulator. Android does not trust the development certificate, so the API runs its http launch profile.
    /// </summary>
    public const string BaseAddress = "http://localhost:5310";
}
