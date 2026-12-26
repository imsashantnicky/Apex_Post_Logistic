using ApexPost.Branch.Models;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.Views.Controls;

/// <summary>The floating bar at the bottom of the main pages.</summary>
public partial class BottomBar : ContentView
{
    /// <summary>Identifies <see cref="ActiveRoute"/>.</summary>
    public static readonly BindableProperty ActiveRouteProperty =
        BindableProperty.Create(nameof(ActiveRoute), typeof(string), typeof(BottomBar), string.Empty);

    /// <summary>Loads the control.</summary>
    public BottomBar()
    {
        InitializeComponent();
    }

    /// <summary>The route of the page that shows the bar; its button is highlighted.</summary>
    public string ActiveRoute
    {
        get => (string)GetValue(ActiveRouteProperty);
        set => SetValue(ActiveRouteProperty, value);
    }

    // Opens the route in the CommandParameter, unless that page is already shown.
    [RelayCommand]
    private void GoTo(string? route)
    {
        if (route is not null && route != ActiveRoute)
        {
            _ = AppRoutes.GoToMainAsync(route);
        }
    }

    // Scan is not a main page: the scanner opens on top of the page that is shown.
    [RelayCommand(AllowConcurrentExecutions = false)]
    private static Task ScanAsync() => AppRoutes.GoToAsync(AppRoutes.ScanFor(ScanPurpose.Find));
}
