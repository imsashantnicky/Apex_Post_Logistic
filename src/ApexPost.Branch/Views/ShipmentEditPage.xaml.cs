using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

/// <summary>The form for a new shipment and for changing or deleting an existing one.</summary>
public partial class ShipmentEditPage : ContentPage
{
    /// <summary>Loads the page.</summary>
    /// <param name="viewModel">The state and behaviour of the page.</param>
    public ShipmentEditPage(ShipmentEditViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
