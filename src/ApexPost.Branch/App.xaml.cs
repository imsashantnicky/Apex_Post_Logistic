using ApexPost.Branch.Services;
using ApexPost.Branch.Views;

namespace ApexPost.Branch;

/// <summary>The branch staff application.</summary>
public partial class App : Application
{
    private readonly ThemeService _theme;

    /// <summary>Loads the application resources and starts in the light theme.</summary>
    public App()
    {
        InitializeComponent();
        _theme = new ThemeService(this);
        _theme.Apply(dark: false);
    }

    /// <inheritdoc />
    protected override Window CreateWindow(IActivationState? activationState) =>
        new(new PlaceholderPage()) { Title = "ApexPost Branch" };
}
