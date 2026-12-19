namespace ApexPost.Branch.Services;

/// <summary>The one place that knows where the ApexPost API runs.</summary>
public static class ApiSettings
{
#if ANDROID
    /// <summary>
    /// The emulator reaches the developer's PC through 10.0.2.2 and does not trust the development certificate, so
    /// it uses the API's http launch profile (Development only).
    /// </summary>
    public const string BaseAddress = "http://10.0.2.2:5310";
#elif WINDOWS
    /// <summary>The API's https launch profile on the same PC.</summary>
    public const string BaseAddress = "https://localhost:7310";
#endif
}
