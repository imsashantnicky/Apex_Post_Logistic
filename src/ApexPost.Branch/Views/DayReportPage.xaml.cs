using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

/// <summary>The report of the day.</summary>
public partial class DayReportPage : ContentPage
{
    /// <summary>Loads the page.</summary>
    public DayReportPage()
    {
        InitializeComponent();
        BindingContext = new DayReportViewModel(AppServices.Intakes);
    }
}
