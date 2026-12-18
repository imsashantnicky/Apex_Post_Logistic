using ApexPost.Branch.Views;

namespace ApexPost.Branch;

/// <summary>The branch staff application.</summary>
public partial class App : Application
{
    /// <summary>Loads the application resources.</summary>
    public App()
    {
        InitializeComponent();
    }

    /// <inheritdoc />
    protected override Window CreateWindow(IActivationState? activationState) =>
        new(new PlaceholderPage()) { Title = "ApexPost Branch" };
}
