using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels;
using ApexPost.Branch.Views;

namespace ApexPost.Branch;

/// <summary>The flyout menu and the four main pages; details and edit pages are pushed on top of them.</summary>
public partial class AppShell : Shell
{
    /// <summary>Loads the menu and says how each main page is created when it is first opened.</summary>
    /// <param name="data">The data service.</param>
    /// <param name="dialogs">Asks the user before a delete.</param>
    /// <param name="session">Who is signed in.</param>
    /// <param name="settings">Has the user name and Sign out, for the settings page and for the menu.</param>
    public AppShell(
        IShipmentDataService data,
        IDialogService dialogs,
        SessionContext session,
        SettingsViewModel settings)
    {
        InitializeComponent();
        BindingContext = settings;
        DashboardContent.ContentTemplate =
            new DataTemplate(() => new DashboardPage(new DashboardViewModel(data, session)));
        ShipmentsContent.ContentTemplate =
            new DataTemplate(() => new ShipmentsPage(new ShipmentsViewModel(data, dialogs)));
        NewShipmentContent.ContentTemplate =
            new DataTemplate(() => new ShipmentEditPage(new ShipmentEditViewModel(data, dialogs)));
        SettingsContent.ContentTemplate = new DataTemplate(() => new SettingsPage(settings));
    }
}
