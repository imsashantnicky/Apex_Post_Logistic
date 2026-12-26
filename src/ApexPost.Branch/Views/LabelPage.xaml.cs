using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

/// <summary>The printable label of a shipment.</summary>
public partial class LabelPage : ContentPage
{
    /// <summary>Loads the page.</summary>
    public LabelPage()
    {
        InitializeComponent();
        BindingContext = new LabelViewModel(AppServices.Data);
    }
}
