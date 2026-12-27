using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

/// <summary>Creates shipments from a CSV file.</summary>
public partial class CsvImportPage : ContentPage
{
    /// <summary>Loads the page.</summary>
    public CsvImportPage()
    {
        InitializeComponent();
        BindingContext = new CsvImportViewModel(AppServices.Data);
    }
}
