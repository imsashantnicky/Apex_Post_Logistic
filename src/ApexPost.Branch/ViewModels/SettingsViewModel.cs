using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels.Base;

namespace ApexPost.Branch.ViewModels;

/// <summary>The settings: the theme, who is signed in, and sign-out.</summary>
public sealed class SettingsViewModel : ViewModelBase
{
    /// <summary>Creates the view model.</summary>
    /// <param name="data">The data service.</param>
    /// <param name="session">Who is signed in.</param>
    /// <param name="theme">Switches the theme.</param>
    public SettingsViewModel(IShipmentDataService data, SessionContext session, ThemeService theme)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(theme);
        Title = "Settings";
        UserName = session.User?.UserName;
        IsDarkTheme = theme.IsDark;
        ToggleThemeCommand = new RelayCommand(() => theme.Apply(IsDarkTheme));
        SignOutCommand = new RelayCommand(() =>
        {
            data.SignOut();
            SignedOut?.Invoke(this, EventArgs.Empty);
        });
#if DEBUG
        ExpireSessionCommand = new RelayCommand(session.ExpireToken);
#endif
    }

    /// <summary>Raised after sign-out; the app then shows the sign-in page.</summary>
    public event EventHandler? SignedOut;

    /// <summary>The signed-in user.</summary>
    public string? UserName { get; }

    /// <summary>The position of the theme switch. A Switch has no Command, so the setter runs it.</summary>
    public bool IsDarkTheme
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
            {
                ToggleThemeCommand?.Execute(null);
            }
        }
    }

    /// <summary>Applies the theme that the switch shows.</summary>
    public RelayCommand ToggleThemeCommand { get; }

    /// <summary>Forgets the token and leaves the main pages.</summary>
    public RelayCommand SignOutCommand { get; }

    /// <summary>
    /// Drops the token, so the next call to the API ends the session. Null in a Release build; the property stays there
    /// because the compiled binding of the page needs it.
    /// </summary>
    public RelayCommand? ExpireSessionCommand { get; }
}
