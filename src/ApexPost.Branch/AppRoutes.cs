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

    /// <summary>Opens a main page. The two slashes replace the navigation stack instead of adding to it.</summary>
    /// <param name="route">The route of a page in the menu.</param>
    public static Task GoToMainAsync(string route) => GoToAsync($"//{route}");

    /// <summary>Goes to a URI: a page on top of the current one, or a relative route such as "..".</summary>
    /// <param name="uri">The URI with its query parameters.</param>
    public static Task GoToAsync(string uri) => Shell.Current.GoToAsync(uri);

    private static string WithNumber(string route, string trackingNumber) =>
        $"{route}?{QueryKeys.TrackingNumber}={Uri.EscapeDataString(trackingNumber)}";
}
