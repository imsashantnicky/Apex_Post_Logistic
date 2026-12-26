namespace ApexPost.Branch.Services;

/// <summary>The settings that are remembered on the device.</summary>
public static class AppPreferences
{
    private const string BagLimitKey = "bag-limit";
    private const int DefaultBagLimit = 20;

    /// <summary>How many parcels fit in a dispatch bag.</summary>
    public static int BagLimit
    {
        get => Preferences.Default.Get(BagLimitKey, DefaultBagLimit);
        set => Preferences.Default.Set(BagLimitKey, value);
    }
}
