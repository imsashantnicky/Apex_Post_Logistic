using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

/// <summary>Collects parcels in a dispatch bag.</summary>
public partial class DispatchBagPage : ContentPage
{
    /// <summary>Loads the page.</summary>
    public DispatchBagPage()
    {
        InitializeComponent();
        BindingContext = new DispatchBagViewModel();
    }
}
