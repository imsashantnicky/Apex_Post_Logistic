namespace ApexPost.Branch;

/// <summary>The routes of the Shell. XAML reads them with x:Static, so each name is written only here.</summary>
public static class AppRoutes
{
    /// <summary>The dashboard.</summary>
    public const string Dashboard = "dashboard";

    /// <summary>The shipments list.</summary>
    public const string Shipments = "shipments";

    /// <summary>The form for a new shipment.</summary>
    public const string NewShipment = "newshipment";

    /// <summary>The settings.</summary>
    public const string Settings = "settings";

    /// <summary>Opens a main page. The two slashes replace the navigation stack instead of adding to it.</summary>
    /// <param name="route">One of the routes above.</param>
    public static Task GoToAsync(string route) => Shell.Current.GoToAsync($"//{route}");
}
