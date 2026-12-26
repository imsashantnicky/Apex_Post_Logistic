using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels.Base;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

/// <summary>The settings: the theme, who is signed in, and sign-out.</summary>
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
        IsDarkTheme = theme.IsDark;
    }

    /// <summary>Raised after sign-out; the app then shows the sign-in page.</summary>
    public event EventHandler? SignedOut;

    /// <summary>The signed-in user.</summary>
    public string? UserName { get; }

    /// <summary>The position of the theme switch. A Switch has no Command, so the change applies the theme.</summary>
    [ObservableProperty]
    public partial bool IsDarkTheme { get; set; }

#if !DEBUG
    /// <summary>Null in a Release build; it exists because the compiled binding of the page needs it.</summary>
    public IRelayCommand? ExpireSessionCommand { get; }

#endif
    partial void OnIsDarkThemeChanged(bool value)
    {
        if (value != _theme.IsDark)
        {
            _theme.Apply(value);
        }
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
