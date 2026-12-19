using System.Globalization;
using ApexPost.Client;

namespace ApexPost.Branch.Converters;

/// <summary>Shows a shipment status or a scan type as words: InTransit becomes "In transit".</summary>
public sealed class StatusToTextConverter : IValueConverter
{
    /// <summary>The words for a status or scan type; an empty text for anything else.</summary>
    /// <param name="value">A <see cref="ShipmentStatus"/> or <see cref="ScanType"/>.</param>
    public static string TextOf(object? value) => value switch
    {
        ShipmentStatus.PickedUp => "Picked up",
        ShipmentStatus.InTransit or ScanType.InTransit => "In transit",
        ShipmentStatus.OutForDelivery => "Out for delivery",
        ShipmentStatus or ScanType => value.ToString()!,
        _ => string.Empty,
    };

    /// <inheritdoc />
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => TextOf(value);

    /// <inheritdoc />
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException("The text is only shown, never turned back into a status.");
}
