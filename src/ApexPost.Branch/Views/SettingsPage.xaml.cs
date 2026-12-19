using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

/// <summary>The theme switch, the API address in use and sign-out.</summary>
public partial class SettingsPage : ContentPage
{
    /// <summary>Loads the page.</summary>
    /// <param name="viewModel">The state and behaviour of the page.</param>
    public SettingsPage(SettingsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
