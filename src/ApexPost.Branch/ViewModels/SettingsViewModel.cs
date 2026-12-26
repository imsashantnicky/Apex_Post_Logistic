using System.Globalization;
using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels.Base;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

/// <summary>The settings: the theme, the bag limit, who is signed in, and sign-out.</summary>
public sealed partial class SettingsViewModel : ViewModelBase
{
    private readonly IShipmentDataService _data;
    private readonly SessionContext _session;
    private readonly ThemeService _theme;

    /// <summary>Creates the view model.</summary>
    /// <param name="data">The data service.</param>
    /// <param name="session">Who is signed in.</param>
    /// <param name="theme">Switches the theme.</param>
    public SettingsViewModel(IShipmentDataService data, SessionContext session, ThemeService theme)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(theme);
        _data = data;
        _session = session;
        _theme = theme;
        Title = "Settings";
        UserName = session.User?.UserName;
        Theme = AppPreferences.Theme;
        BagLimit = AppPreferences.BagLimit.ToString(CultureInfo.CurrentCulture);
    }

    /// <summary>Raised after sign-out; the app then shows the sign-in page.</summary>
    public event EventHandler? SignedOut;

    /// <summary>The signed-in user.</summary>
    public string? UserName { get; }

    /// <summary>The chosen theme; Unspecified follows the device. A change applies it and saves it.</summary>
    [ObservableProperty]
    public partial AppTheme Theme { get; set; }

    /// <summary>The typed bag limit. Only an allowed number is saved.</summary>
    [ObservableProperty]
    public partial string BagLimit { get; set; }

    /// <summary>What is wrong with the typed bag limit, or empty.</summary>
    [ObservableProperty]
    public partial string BagLimitError { get; private set; } = string.Empty;

#if !DEBUG
    /// <summary>Null in a Release build; it exists because the compiled binding of the page needs it.</summary>
    public IRelayCommand? ExpireSessionCommand { get; }

#endif
    partial void OnThemeChanged(AppTheme value) => _theme.Apply(value);

    partial void OnBagLimitChanged(string value)
    {
        var allowed = int.TryParse(value, NumberStyles.None, CultureInfo.CurrentCulture, out var limit)
            && limit >= AppPreferences.MinimumBagLimit
            && limit <= AppPreferences.MaximumBagLimit;
        if (allowed)
        {
            AppPreferences.BagLimit = limit;
        }

        BagLimitError = allowed
            ? string.Empty
            : $"Enter a whole number from {AppPreferences.MinimumBagLimit} to {AppPreferences.MaximumBagLimit}.";
    }

    // Forgets the token and leaves the main pages.
    [RelayCommand]
    private void SignOut()
    {
        _data.SignOut();
        SignedOut?.Invoke(this, EventArgs.Empty);
    }

#if DEBUG
    // Drops the token, so the next call to the API ends the session.
    [RelayCommand]
    private void ExpireSession() => _session.ExpireToken();
#endif
}
