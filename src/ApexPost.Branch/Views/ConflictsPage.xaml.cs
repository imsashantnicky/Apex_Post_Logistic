using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

/// <summary>The changes that the API did not accept.</summary>
public partial class ConflictsPage : ContentPage
{
    /// <summary>Loads the page.</summary>
    public ConflictsPage()
    {
        InitializeComponent();
        BindingContext = new ConflictsViewModel(AppServices.Outbox);
    }
}
