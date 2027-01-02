using ApexPost.Branch.ViewModels;
using ApexPost.Branch.Views;

namespace ApexPost.Branch;

/// <summary>The flyout menu with the main pages, and the routes of the pages that open on top of them.</summary>
public partial class AppShell : Shell
{
    // Once per app start; a new Shell is created after every sign-in.
    static AppShell()
    {
        Routing.RegisterRoute(AppRoutes.ShipmentDetails, typeof(ShipmentDetailsPage));
        Routing.RegisterRoute(AppRoutes.ShipmentEdit, typeof(ShipmentEditPage));
        Routing.RegisterRoute(AppRoutes.Scanner, typeof(ScannerPage));
        Routing.RegisterRoute(AppRoutes.Intake, typeof(IntakePage));
        Routing.RegisterRoute(AppRoutes.DispatchBag, typeof(DispatchBagPage));
        Routing.RegisterRoute(AppRoutes.BagSummary, typeof(BagSummaryPage));
        Routing.RegisterRoute(AppRoutes.Label, typeof(LabelPage));
        Routing.RegisterRoute(AppRoutes.CsvImport, typeof(CsvImportPage));
        Routing.RegisterRoute(AppRoutes.BranchFinder, typeof(BranchFinderPage));
        Routing.RegisterRoute(AppRoutes.DayReport, typeof(DayReportPage));
        Routing.RegisterRoute(AppRoutes.Conflicts, typeof(ConflictsPage));
    }

    /// <summary>Loads the menu.</summary>
    /// <param name="settings">Has the user name and Sign out; the menu and the settings page share it.</param>
    public AppShell(SettingsViewModel settings)
    {
        InitializeComponent();
        BindingContext = settings;
        SettingsContent.ContentTemplate = new DataTemplate(() => new SettingsPage { BindingContext = settings });
    }
}
