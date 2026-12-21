using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

/// <summary>One shipment: its fields or its scan history, with Edit and Delete.</summary>
public partial class ShipmentDetailsPage : ContentPage
{
    /// <summary>Loads the page.</summary>
    /// <param name="viewModel">The state and behaviour of the page, with the selected shipment.</param>
    public ShipmentDetailsPage(ShipmentDetailsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
