using ApexPost.Branch.Models;

namespace ApexPost.Branch;

/// <summary>The routes of the Shell. XAML reads them with x:Static, so each name is written only here.</summary>
public static class AppRoutes
{
    /// <summary>The dashboard.</summary>
    public const string Dashboard = "dashboard";

    /// <summary>The shipments list.</summary>
    public const string Shipments = "shipments";

    /// <summary>The form for a new shipment, opened from the menu.</summary>
    public const string NewShipment = "newshipment";

    /// <summary>The settings.</summary>
    public const string Settings = "settings";

    /// <summary>One shipment.</summary>
    public const string ShipmentDetails = "shipment-details";

    /// <summary>The form for a shipment, on top of another page.</summary>
    public const string ShipmentEdit = "shipment-edit";

    /// <summary>The scanner, used for every purpose.</summary>
    public const string Scanner = "scanner";

    /// <summary>Receives a parcel at the counter.</summary>
    public const string Intake = "intake";

    /// <summary>Collects parcels in a bag.</summary>
    public const string DispatchBag = "dispatch-bag";

    /// <summary>The summary of a closed bag.</summary>
    public const string BagSummary = "bag-summary";

    /// <summary>The label of a shipment.</summary>
    public const string Label = "label";

    /// <summary>Creates shipments from a CSV file.</summary>
    public const string CsvImport = "csv-import";

    /// <summary>Finds the nearest branch.</summary>
    public const string BranchFinder = "branch-finder";

    /// <summary>The report of the day.</summary>
    public const string DayReport = "day-report";

    /// <summary>The changes that the API did not accept.</summary>
    public const string Conflicts = "conflicts";

    /// <summary>Goes back to the previous page.</summary>
    public const string Back = "..";

    /// <summary>The URI that shows a shipment. Only the number is passed; the page loads the rest from the API.</summary>
    /// <param name="trackingNumber">The shipment.</param>
    public static string DetailsOf(string trackingNumber) => WithNumber(ShipmentDetails, trackingNumber);

    /// <summary>The URI that opens the form to change a shipment.</summary>
    /// <param name="trackingNumber">The shipment.</param>
    public static string EditOf(string trackingNumber) => WithNumber(ShipmentEdit, trackingNumber);

    /// <summary>The URI that opens the form for a new shipment.</summary>
    /// <param name="trackingNumber">The number to fill in; empty for none.</param>
    public static string Create(string trackingNumber = "") =>
        $"{WithNumber(ShipmentEdit, trackingNumber)}&{QueryKeys.Mode}={QueryKeys.CreateMode}";

    /// <summary>The URI that receives a shipment at the counter.</summary>
    /// <param name="trackingNumber">The shipment.</param>
    public static string IntakeOf(string trackingNumber) => WithNumber(Intake, trackingNumber);

    /// <summary>The URI that shows the label of a shipment.</summary>
    /// <param name="trackingNumber">The shipment.</param>
    public static string LabelOf(string trackingNumber) => WithNumber(Label, trackingNumber);

    /// <summary>The URI that opens the scanner.</summary>
    /// <param name="purpose">What the scanned number is for.</param>
    public static string ScanFor(ScanPurpose purpose) =>
        $"{Scanner}?{QueryKeys.Purpose}={purpose.ToString().ToLowerInvariant()}";

    /// <summary>Opens a main page. The two slashes replace the navigation stack instead of adding to it.</summary>
    /// <param name="route">The route of a page in the menu.</param>
    public static Task GoToMainAsync(string route) => GoToAsync($"//{route}");

    /// <summary>Goes to a URI: a page on top of the current one, or a relative route such as "..".</summary>
    /// <param name="uri">The URI with its query parameters.</param>
    public static Task GoToAsync(string uri) => Shell.Current.GoToAsync(uri);

    /// <summary>The same, with objects that Shell hands over once and then forgets.</summary>
    /// <param name="uri">The URI.</param>
    /// <param name="parameters">The objects by the names in <see cref="QueryKeys"/>.</param>
    public static Task GoToAsync(string uri, ShellNavigationQueryParameters parameters) =>
        Shell.Current.GoToAsync(uri, parameters);

    private static string WithNumber(string route, string trackingNumber) =>
        $"{route}?{QueryKeys.TrackingNumber}={Uri.EscapeDataString(trackingNumber)}";
}
