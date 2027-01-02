using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

/// <summary>The numbers of the day and the quick actions.</summary>
public partial class DashboardPage : ContentPage
{
    /// <summary>Loads the page.</summary>
    public DashboardPage()
    {
        InitializeComponent();
        BindingContext = new DashboardViewModel(
            AppServices.Data,
            AppServices.Session,
            AppServices.Outbox,
            AppServices.Sync);
    }
}
