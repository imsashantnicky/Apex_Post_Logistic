using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

/// <summary>The form for a new shipment and for changing or deleting an existing one.</summary>
public partial class ShipmentEditPage : ContentPage
{
    /// <summary>Loads the page.</summary>
    public ShipmentEditPage()
    {
        InitializeComponent();
        BindingContext = new ShipmentEditViewModel(
            AppServices.Data,
            AppServices.SavedShipments,
            AppServices.Outbox,
            AppServices.Dialogs);
    }
}
