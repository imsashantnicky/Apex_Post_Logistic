using ApexPost.Branch.Resources.Styles;

namespace ApexPost.Branch.Services;

/// <summary>
/// Switches the app between the light and the dark theme while it runs. Styles and pages read theme colours with
/// DynamicResource, so they follow as soon as the dictionary is replaced.
/// </summary>
/// <param name="app">The application whose resources hold the theme.</param>
public sealed class ThemeService(Application app)
{
    /// <summary>Whether the dark theme is in use.</summary>
    public bool IsDark { get; private set; }

    /// <summary>Replaces the theme dictionary and puts the native controls in the same theme.</summary>
    /// <param name="dark">True for the dark theme, false for the light one.</param>
    public void Apply(bool dark)
    {
        var dictionaries = app.Resources.MergedDictionaries;
        var current = dictionaries.Single(dictionary => dictionary is LightTheme or DarkTheme);
        dictionaries.Remove(current);
        dictionaries.Add(dark ? new DarkTheme() : new LightTheme());

        app.UserAppTheme = dark ? AppTheme.Dark : AppTheme.Light;
        IsDark = dark;
    }
}
