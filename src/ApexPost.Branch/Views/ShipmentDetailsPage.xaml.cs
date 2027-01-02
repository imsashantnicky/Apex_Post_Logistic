using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

/// <summary>One shipment: its fields or its scan history, with Edit and Delete.</summary>
public partial class ShipmentDetailsPage : ContentPage
{
    /// <summary>Loads the page.</summary>
    public ShipmentDetailsPage()
    {
        InitializeComponent();
        BindingContext = new ShipmentDetailsViewModel(
            AppServices.Data,
            AppServices.SavedShipments,
            AppServices.Dialogs,
            AppServices.Intakes);
    }
}
