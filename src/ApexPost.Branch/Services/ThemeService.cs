using ApexPost.Branch.Resources.Styles;

namespace ApexPost.Branch.Services;

/// <summary>
/// Switches the app between the light and the dark theme while it runs. Styles and pages read theme colours with
/// DynamicResource, so they follow as soon as the dictionary is replaced.
/// </summary>
public sealed class ThemeService
{
    private readonly Application _app;

    /// <summary>Restores the remembered theme and listens for a change of the device theme.</summary>
    /// <param name="app">The application whose resources hold the theme.</param>
    public ThemeService(Application app)
    {
        ArgumentNullException.ThrowIfNull(app);
        _app = app;
        app.RequestedThemeChanged += (_, e) => ShowTheme(e.RequestedTheme);
        Apply(AppPreferences.Theme);
    }

    /// <summary>Applies a theme and remembers it for the next start.</summary>
    /// <param name="theme">Light, Dark, or Unspecified to follow the device.</param>
    public void Apply(AppTheme theme)
    {
        AppPreferences.Theme = theme;

        // Also puts the native controls and every AppThemeBinding in that theme.
        _app.UserAppTheme = theme;
        ShowTheme(_app.RequestedTheme);
    }

    private void ShowTheme(AppTheme theme)
    {
        var dictionaries = _app.Resources.MergedDictionaries;
        var current = dictionaries.Single(dictionary => dictionary is LightTheme or DarkTheme);
        var dark = theme == AppTheme.Dark;
        if (current is DarkTheme != dark)
        {
            dictionaries.Remove(current);
            dictionaries.Add(dark ? new DarkTheme() : new LightTheme());
        }
    }
}
