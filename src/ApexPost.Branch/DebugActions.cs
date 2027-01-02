namespace ApexPost.Branch;

/// <summary>
/// Three test actions produce a 403, a 401 and a token refresh: "Sign in as test courier", "Expire session" and "Expire
/// access token". Two test options help to measure an intake: the original photo and High accuracy. XAML has no #if, so
/// the pages hide them with this value. In a Release build the code of the actions doesn't exist and the options have no
/// effect.
/// </summary>
public static class DebugActions
{
#if DEBUG
    /// <summary>Whether the test actions are shown.</summary>
    public const bool AreVisible = true;
#else
    /// <summary>Whether the test actions are shown.</summary>
    public const bool AreVisible = false;
#endif
}
