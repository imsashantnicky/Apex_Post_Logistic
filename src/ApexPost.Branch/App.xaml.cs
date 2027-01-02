using System.Diagnostics;
using System.Text.Json;
using ApexPost.Branch.Models;
using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels;
using ApexPost.Branch.Views;

namespace ApexPost.Branch;

/// <summary>
/// The branch staff application. It creates the services once, keeps them in AppServices and decides whether the
/// sign-in page or the main pages are shown.
/// </summary>
public partial class App : Application
{
    private const string AppName = "ApexPost Branch";

    private readonly SessionContext _session = new();
    private readonly TokenStorageService _tokens = new(SecureStorage.Default, Preferences.Default);
    private readonly DeviceIdService _device = new(SecureStorage.Default);
    private readonly IShipmentDataService _data;
    private readonly ThemeService _theme;

    /// <summary>Loads the resources, restores the theme and creates the one data service of the app.</summary>
    public App()
    {
        InitializeComponent();
        _theme = new ThemeService(this);

        // Week 8 changes only this line, to the service that calls the live API.
        IShipmentDataService data = new ApiShipmentDataService(_session, _tokens);
        _data = data;
        AppServices.Set(_data, new DialogService(), _session);
        _data.SessionExpired += (_, _) => ShowSignIn("Session expired. Please sign in again.");
    }

    /// <inheritdoc />
    protected override void OnStart()
    {
        base.OnStart();
        _ = DeleteExpiredPhotosAsync();
    }

    /// <inheritdoc />
    protected override Window CreateWindow(IActivationState? activationState)
    {
        var window = new Window(CreateStartPage())
        {
            Title = AppName,
            Width = 1100,
            Height = 800,
            MinimumWidth = 720,

            // Windows only: red like the page header, because the white menu button is drawn on it in both themes.
            TitleBar = new TitleBar
            {
                Title = AppName,
                BackgroundColor = (Color)Resources["Brand"],
                ForegroundColor = (Color)Resources["OnBrand"],
            },
        };
        _ = ShowFirstPageAsync(window);
        return window;
    }

    // Shown for the moment it takes to read the secure storage.
    private static ContentPage CreateStartPage() => new()
    {
        Content = new ActivityIndicator
        {
            IsRunning = true,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
        },
    };

    // Nobody waits for this and nobody can act on a failure, so it is only traced; the next start tries again.
    private static async Task DeleteExpiredPhotosAsync()
    {
        try
        {
            await AppServices.Intakes.DeleteExpiredPhotosAsync();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            Trace.TraceWarning($"Expired photos were not deleted: {exception.Message}");
        }
    }

    // The main pages when the last sign-in is still good, also without a connection; otherwise the sign-in page.
    private async Task ShowFirstPageAsync(Window window)
    {
        try
        {
            await _device.LoadAsync();
            await _tokens.MoveFromPreferencesAsync();
            if (await _tokens.GetAsync() is { } tokens && DateTime.UtcNow < tokens.EndsAtUtc)
            {
                _session.Start(new UserSession(tokens.UserName, tokens.EndsAtUtc));
                window.Page = CreateShell();
                return;
            }
        }
        catch (Exception exception)
        {
            Trace.TraceWarning($"The last sign-in could not be restored: {exception.GetType().Name}");
        }

        _session.Clear();
        _tokens.Clear();
        window.Page = CreateSignInPage();
    }

    private SignInPage CreateSignInPage(string message = "")
    {
        var viewModel = new SignInViewModel(_data, message);
        viewModel.SignedIn += (_, _) => Windows[0].Page = CreateShell();
        return new SignInPage(viewModel);
    }

    private void ShowSignIn(string message) => Windows[0].Page = CreateSignInPage(message);

    private AppShell CreateShell()
    {
        var settings = new SettingsViewModel(_data, _session, _theme, _device, _tokens);
        settings.SignedOut += (_, _) => ShowSignIn(string.Empty);
        return new AppShell(settings);
    }
}
