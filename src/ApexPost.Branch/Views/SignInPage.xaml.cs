using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

/// <summary>The first page: user name and password.</summary>
public partial class SignInPage : ContentPage
{
    /// <summary>Loads the page.</summary>
    /// <param name="viewModel">The state and behaviour of the page.</param>
    public SignInPage(SignInViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
