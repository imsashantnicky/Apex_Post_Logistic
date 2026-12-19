using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

/// <summary>The numbers of the day and the quick actions.</summary>
public partial class DashboardPage : ContentPage
{
    /// <summary>Loads the page.</summary>
    /// <param name="viewModel">The state and behaviour of the page.</param>
    public DashboardPage(DashboardViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
