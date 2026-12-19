using ApexPost.Client;

namespace ApexPost.Branch.Views.Controls;

/// <summary>A shipment status as a coloured badge, used wherever a status is shown.</summary>
public partial class StatusBadge : ContentView
{
    /// <summary>Identifies <see cref="Status"/>.</summary>
    public static readonly BindableProperty StatusProperty =
        BindableProperty.Create(nameof(Status), typeof(ShipmentStatus), typeof(StatusBadge), ShipmentStatus.Created);

    /// <summary>Loads the control.</summary>
    public StatusBadge()
    {
        InitializeComponent();
    }

    /// <summary>The status to show.</summary>
    public ShipmentStatus Status
    {
        get => (ShipmentStatus)GetValue(StatusProperty);
        set => SetValue(StatusProperty, value);
    }
}
