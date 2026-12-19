using System.Globalization;
using ApexPost.Client;

namespace ApexPost.Branch.Converters;

/// <summary>Shows a shipment status as words: InTransit becomes "In transit".</summary>
public sealed class StatusToTextConverter : IValueConverter
{
    /// <inheritdoc />
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value switch
    {
        ShipmentStatus.PickedUp => "Picked up",
        ShipmentStatus.InTransit => "In transit",
        ShipmentStatus.OutForDelivery => "Out for delivery",
        ShipmentStatus status => status.ToString(),
        _ => string.Empty,
    };

    /// <inheritdoc />
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException("The text is only shown, never turned back into a status.");
}
