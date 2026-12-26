using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

/// <summary>What is in a closed dispatch bag.</summary>
public partial class BagSummaryPage : ContentPage
{
    /// <summary>Loads the page.</summary>
    public BagSummaryPage()
    {
        InitializeComponent();
        BindingContext = new BagSummaryViewModel();
    }
}
