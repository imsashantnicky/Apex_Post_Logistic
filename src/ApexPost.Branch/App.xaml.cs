using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels;
using ApexPost.Branch.Views;

namespace ApexPost.Branch;

/// <summary>
/// The branch staff application. It creates the services once, hands them to the view models and decides whether the
/// sign-in page or the main pages are shown.
/// </summary>
public partial class App : Application
{
    private const string AppName = "ApexPost Branch";

    private readonly SessionContext _session = new();
    private readonly IDialogService _dialogs = new DialogService();
    private readonly IShipmentDataService _data;
    private readonly ThemeService _theme;

    /// <summary>Loads the resources, starts in the light theme and creates the one data service of the app.</summary>
    public App()
    {
        InitializeComponent();
        _theme = new ThemeService(this);
        _theme.Apply(dark: false);

        // Week 8 changes only this line, to the service that calls the live API.
        IShipmentDataService data = new ApiShipmentDataService(_session);
        _data = data;
        _data.SessionExpired += (_, _) => ShowSignIn("Session expired. Please sign in again.");
    }

    /// <inheritdoc />
    protected override Window CreateWindow(IActivationState? activationState) => new(CreateSignInPage())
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

    private SignInPage CreateSignInPage(string message = "")
    {
        var viewModel = new SignInViewModel(_data, message);
        viewModel.SignedIn += (_, _) => Windows[0].Page = CreateShell();
        return new SignInPage(viewModel);
    }

    private void ShowSignIn(string message) => Windows[0].Page = CreateSignInPage(message);

    private AppShell CreateShell()
    {
        var settings = new SettingsViewModel(_data, _session, _theme);
        settings.SignedOut += (_, _) => ShowSignIn(string.Empty);
        return new AppShell(_data, _dialogs, _session, settings);
    }
}
