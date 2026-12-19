using ApexPost.Branch.Services;
using ApexPost.Branch.Views;

namespace ApexPost.Branch;

/// <summary>The branch staff application.</summary>
public partial class App : Application
{
    private readonly IShipmentDataService _data;
    private readonly ThemeService _theme;

    /// <summary>Loads the resources, starts in the light theme and creates the one data service of the app.</summary>
    public App()
    {
        InitializeComponent();
        _theme = new ThemeService(this);
        _theme.Apply(dark: false);

        // Week 8 changes only this line, to the service that calls the live API.
        IShipmentDataService data = new InMemoryShipmentDataService();
        _data = data;
    }

    /// <inheritdoc />
    protected override Window CreateWindow(IActivationState? activationState) =>
        new(new PlaceholderPage()) { Title = "ApexPost Branch" };
}
