using ApexPost.Branch.Models;
using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels;
using ApexPost.Branch.Views;

namespace ApexPost.Branch;

/// <summary>The branch staff application. It decides whether the sign-in page or the main pages are shown.</summary>
public partial class App : Application
{
    private readonly SessionContext _session = new();
    private readonly IShipmentDataService _data;

    /// <summary>Loads the resources, starts in the light theme and creates the one data service of the app.</summary>
    public App()
    {
        InitializeComponent();
        Theme = new ThemeService(this);
        Theme.Apply(dark: false);

        // Week 8 changes only this line, to the service that calls the live API.
        IShipmentDataService data = new InMemoryShipmentDataService(_session);
        _data = data;
        _data.SessionExpired += (_, _) => ShowSignIn(ApiError.Of(ApiErrorKind.Unauthorized).Message);
    }

    /// <summary>Switches between the light and the dark theme.</summary>
    public ThemeService Theme { get; }

    /// <summary>The signed-in user, or null on the sign-in page.</summary>
    public UserSession? User { get; private set; }

    /// <summary>Shows the main pages after a successful sign-in.</summary>
    /// <param name="user">The signed-in user.</param>
    public void ShowMain(UserSession user)
    {
        User = user;
        Windows[0].Page = new NavigationPage(new DashboardPage(new DashboardViewModel(_data, _session, GoToAsync)));
    }

    /// <inheritdoc />
    protected override Window CreateWindow(IActivationState? activationState) =>
        new(new SignInPage(this, _data)) { Title = "ApexPost Branch", Width = 1100, Height = 800, MinimumWidth = 720 };

    private Task GoToAsync(string page) => Windows[0].Page!.Navigation.PushAsync(page switch
    {
        "new" => new ShipmentEditPage(new ShipmentEditViewModel(_data)),
        "settings" => CreateSettingsPage(),
        _ => new ShipmentsPage(new ShipmentsViewModel(_data)),
    });

    private SettingsPage CreateSettingsPage()
    {
        var viewModel = new SettingsViewModel(_data, _session, Theme);
        viewModel.SignedOut += (_, _) => ShowSignIn(string.Empty);
        return new SettingsPage(viewModel);
    }

    private void ShowSignIn(string message)
    {
        User = null;
        Windows[0].Page = new SignInPage(this, _data, message);
    }
}
