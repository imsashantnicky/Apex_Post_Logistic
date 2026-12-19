namespace ApexPost.Branch;

/// <summary>
/// The two test actions that produce a 403 and a 401: "Sign in as test courier" and "Expire session". XAML has no
/// #if, so the pages hide the buttons with this value; the code behind them doesn't exist in a Release build.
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
