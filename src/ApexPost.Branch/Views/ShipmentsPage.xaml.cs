using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

/// <summary>The shipments list with search, status filter and paging.</summary>
public partial class ShipmentsPage : ContentPage
{
    /// <summary>Loads the page.</summary>
    /// <param name="viewModel">The state and behaviour of the page.</param>
    public ShipmentsPage(ShipmentsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
