using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

/// <summary>The shipments list with search, status filter and paging.</summary>
public partial class ShipmentsPage : ContentPage
{
    /// <summary>Loads the page.</summary>
    public ShipmentsPage()
    {
        InitializeComponent();
        BindingContext = new ShipmentsViewModel(AppServices.Data, AppServices.SavedShipments);
    }
}
