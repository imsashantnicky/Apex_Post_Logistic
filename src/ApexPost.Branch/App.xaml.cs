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
    private readonly SessionContext _session = new();
    private readonly IShipmentDataService _data;
    private readonly ThemeService _theme;

    /// <summary>Loads the resources, starts in the light theme and creates the one data service of the app.</summary>
    public App()
    {
        InitializeComponent();
        _theme = new ThemeService(this);
        _theme.Apply(dark: false);

        // Week 8 changes only this line, to the service that calls the live API.
        IShipmentDataService data = new InMemoryShipmentDataService(_session);
        _data = data;
        _data.SessionExpired += (_, _) => ShowSignIn(ApiError.Of(ApiErrorKind.Unauthorized).Message);
    }

    /// <inheritdoc />
    protected override Window CreateWindow(IActivationState? activationState) =>
        new(CreateSignInPage()) { Title = "ApexPost Branch", Width = 1100, Height = 800, MinimumWidth = 720 };

    private SignInPage CreateSignInPage(string message = "")
    {
        var viewModel = new SignInViewModel(_data, message);
        viewModel.SignedIn += (_, _) => Windows[0].Page = new NavigationPage(CreateDashboardPage());
        return new SignInPage(viewModel);
    }

    private void ShowSignIn(string message) => Windows[0].Page = CreateSignInPage(message);

    private DashboardPage CreateDashboardPage() => new(new DashboardViewModel(_data, _session, GoToAsync));

    private Task GoToAsync(string page) => Windows[0].Page!.Navigation.PushAsync(page switch
    {
        "new" => new ShipmentEditPage(new ShipmentEditViewModel(_data)),
        "settings" => CreateSettingsPage(),
        _ => new ShipmentsPage(new ShipmentsViewModel(_data)),
    });

    private SettingsPage CreateSettingsPage()
    {
        var viewModel = new SettingsViewModel(_data, _session, _theme);
        viewModel.SignedOut += (_, _) => ShowSignIn(string.Empty);
        return new SettingsPage(viewModel);
    }
}
