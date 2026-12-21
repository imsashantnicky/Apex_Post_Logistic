namespace ApexPost.Branch.Services;

/// <summary>
/// The one place that knows where the ApexPost API runs. Each platform gives its own
/// <c>BaseAddress</c> in a partial file under Platforms/: MAUI compiles Platforms/Android only for Android and
/// Platforms/Windows only for Windows, so no <c>#if</c> is needed.
/// </summary>
public static partial class ApiSettings
{
    /// <summary>The address as a <see cref="Uri"/>, for the HTTP client of the typed client.</summary>
    public static Uri BaseUri { get; } = new(BaseAddress);
}
