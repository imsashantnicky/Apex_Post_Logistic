using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

/// <summary>Receives a parcel at the counter.</summary>
public partial class IntakePage : ContentPage
{
    /// <summary>Loads the page.</summary>
    public IntakePage()
    {
        InitializeComponent();
        BindingContext = new IntakeViewModel(AppServices.Permissions, AppServices.Intakes);
    }
}
