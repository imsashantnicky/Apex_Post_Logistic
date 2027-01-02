using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

/// <summary>Finds the nearest branch.</summary>
public partial class BranchFinderPage : ContentPage
{
    /// <summary>Loads the page.</summary>
    public BranchFinderPage()
    {
        InitializeComponent();
        BindingContext = new BranchFinderViewModel(AppServices.Permissions, AppServices.Branches);
    }
}
