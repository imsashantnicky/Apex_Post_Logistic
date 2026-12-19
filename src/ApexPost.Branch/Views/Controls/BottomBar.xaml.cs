using System.Windows.Input;
using ApexPost.Branch.ViewModels.Base;

namespace ApexPost.Branch.Views.Controls;

/// <summary>The floating bar at the bottom of the main pages.</summary>
public partial class BottomBar : ContentView
{
    /// <summary>Identifies <see cref="ActiveRoute"/>.</summary>
    public static readonly BindableProperty ActiveRouteProperty =
        BindableProperty.Create(nameof(ActiveRoute), typeof(string), typeof(BottomBar), string.Empty);

    /// <summary>Creates the command and loads the control.</summary>
    public BottomBar()
    {
        GoToCommand = new RelayCommand<string>(GoTo);
        InitializeComponent();
    }

    /// <summary>The route of the page that shows the bar; its button is highlighted.</summary>
    public string ActiveRoute
    {
        get => (string)GetValue(ActiveRouteProperty);
        set => SetValue(ActiveRouteProperty, value);
    }

    /// <summary>Opens the route in the CommandParameter, unless that page is already shown.</summary>
    public ICommand GoToCommand { get; }

    private void GoTo(string? route)
    {
        if (route is not null && route != ActiveRoute)
        {
            _ = AppRoutes.GoToAsync(route);
        }
    }
}
