using System.Globalization;
using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels.Base;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

/// <summary>The settings: the theme, the bag limit, who is signed in, the device id, and sign-out.</summary>
public sealed partial class SettingsViewModel : ViewModelBase
{
    private readonly IShipmentDataService _data;
    private readonly ThemeService _theme;
#if DEBUG
    private readonly TokenStorageService _tokens;
#endif

    /// <summary>Creates the view model.</summary>
    /// <param name="data">The data service.</param>
    /// <param name="session">Who is signed in.</param>
    /// <param name="theme">Switches the theme.</param>
    /// <param name="device">The id of this installation.</param>
    /// <param name="tokens">Used by the test actions of a Debug build only.</param>
    public SettingsViewModel(
        IShipmentDataService data,
        SessionContext session,
        ThemeService theme,
        DeviceIdService device,
        TokenStorageService tokens)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(theme);
        ArgumentNullException.ThrowIfNull(device);
        _data = data;
        _theme = theme;
#if DEBUG
        _tokens = tokens;
#endif
        Title = "Settings";
        UserName = session.User?.UserName;
        DeviceId = device.ShortId;
        Theme = AppPreferences.Theme;
        BagLimit = AppPreferences.BagLimit.ToString(CultureInfo.CurrentCulture);
    }

    /// <summary>Raised after sign-out; the app then shows the sign-in page.</summary>
    public event EventHandler? SignedOut;

    /// <summary>The signed-in user.</summary>
    public string? UserName { get; }

    /// <summary>The last characters of the device id.</summary>
    public string DeviceId { get; }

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
    public IAsyncRelayCommand? ExpireSessionCommand { get; }

    /// <summary>Null in a Release build, like <see cref="ExpireSessionCommand"/>.</summary>
    public IAsyncRelayCommand? ExpireAccessTokenCommand { get; }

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

    // Forgets the tokens and leaves the main pages.
    [RelayCommand]
    private void SignOut()
    {
        _data.SignOut();
        SignedOut?.Invoke(this, EventArgs.Empty);
    }

#if DEBUG
    // Makes both tokens invalid, so the next call to the API ends the session.
    [RelayCommand]
    private Task ExpireSessionAsync() => _tokens.ExpireAsync(refreshTokenToo: true);

    // Makes only the access token invalid, so the next call to the API renews it without the user noticing.
    [RelayCommand]
    private Task ExpireAccessTokenAsync() => _tokens.ExpireAsync(refreshTokenToo: false);
#endif
}
