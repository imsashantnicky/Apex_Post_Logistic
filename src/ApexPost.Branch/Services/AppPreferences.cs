namespace ApexPost.Branch.Services;

/// <summary>The settings that are remembered on the device.</summary>
public static class AppPreferences
{
    /// <summary>The smallest bag limit that can be set.</summary>
    public const double MinimumBagLimit = 1;

    /// <summary>The largest bag limit that can be set.</summary>
    public const double MaximumBagLimit = 100;

    private const string ThemeKey = "theme";
    private const string BagLimitKey = "bag-limit";
    private const int DefaultBagLimit = 20;

    /// <summary>The chosen theme. Unspecified, the default, follows the device.</summary>
    public static AppTheme Theme
    {
        get => Enum.TryParse<AppTheme>(Preferences.Default.Get(ThemeKey, string.Empty), out var theme)
            ? theme
            : AppTheme.Unspecified;
        set => Preferences.Default.Set(ThemeKey, value.ToString());
    }

    /// <summary>How many parcels fit in a dispatch bag.</summary>
    public static int BagLimit
    {
        get => Preferences.Default.Get(BagLimitKey, DefaultBagLimit);
        set => Preferences.Default.Set(BagLimitKey, value);
    }
}
