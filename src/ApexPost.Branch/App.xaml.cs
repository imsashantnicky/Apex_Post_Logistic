using System.Diagnostics;
using ApexPost.Branch.Data;
using ApexPost.Branch.Models;
using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels;
using ApexPost.Branch.Views;

namespace ApexPost.Branch;

/// <summary>
/// The branch staff application. It hands the services to AppServices and decides whether the
/// sign-in page or the main pages are shown.
/// </summary>
public partial class App : Application
{
    private const string AppName = "ApexPost Branch";

    private readonly IServiceProvider _services;
    private readonly SessionContext _session;
    private readonly TokenStorageService _tokens;
    private readonly DeviceIdService _device;
    private readonly IShipmentDataService _data;
    private readonly ThemeService _theme;
    private readonly SyncService _sync;

    /// <summary>Loads the resources and restores the theme.</summary>
    /// <param name="services">The services of MauiProgram.</param>
    public App(IServiceProvider services)
    {
        InitializeComponent();
        _theme = new ThemeService(this);
        _services = services;
        _session = services.GetRequiredService<SessionContext>();
        _tokens = services.GetRequiredService<TokenStorageService>();
        _device = services.GetRequiredService<DeviceIdService>();
        _data = services.GetRequiredService<IShipmentDataService>();
        AppServices.Set(services);
        _sync = services.GetRequiredService<SyncService>();
        _sync.Start();

        // The sync can find out on a background thread that the session has ended.
        _data.SessionExpired += (_, _) => MainThread.BeginInvokeOnMainThread(
            () => ShowSignIn("Session expired. Please sign in again."));
    }

    /// <inheritdoc />
    protected override void OnStart()
    {
        base.OnStart();
        _ = DeleteExpiredPhotosAsync();
    }

    /// <inheritdoc />
    protected override void OnResume()
    {
        base.OnResume();
        _ = _sync.SendAsync(isForced: true);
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

        // MAUI doesn't dispose its container when the app ends, so the database is closed with the window.
        window.Destroying += (_, _) => _services.GetRequiredService<CouchbaseDatabase>().Close();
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
        catch (Exception exception)
        {
            Trace.TraceWarning($"Expired photos were not deleted: {exception.GetType().Name}");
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

    // Somebody is signed in from here on, so what waits can be sent.
    private AppShell CreateShell()
    {
        var settings = new SettingsViewModel(_data, _session, _theme, _device, _tokens);
        settings.SignedOut += (_, _) => ShowSignIn(string.Empty);
        _ = _sync.SendAsync(isForced: true);
        return new AppShell(settings);
    }
}
