using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

/// <summary>Reads a tracking number for the page that opened it.</summary>
public partial class ScannerPage : ContentPage
{
    /// <summary>Loads the page.</summary>
    public ScannerPage()
    {
        InitializeComponent();
        BindingContext = new ScannerViewModel();
    }
}
