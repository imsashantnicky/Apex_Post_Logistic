using System.Globalization;
using ApexPost.Client;

namespace ApexPost.Branch.Converters;

/// <summary>Shows a shipment status as its badge colour from Colors.xaml.</summary>
public sealed class StatusToColorConverter : IValueConverter
{
    private const string KeyPrefix = "Status";

    /// <summary>The colour with the key "Status" + status name; also used by {ext:StatusColor}.</summary>
    /// <param name="status">The shipment status.</param>
    public static Color ColorOf(ShipmentStatus status) =>
        Application.Current?.Resources.TryGetValue(KeyPrefix + status, out var value) == true && value is Color color
            ? color
            : Colors.Gray;

    /// <inheritdoc />
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is ShipmentStatus status ? ColorOf(status) : Colors.Transparent;

    /// <inheritdoc />
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException("A colour is only shown, never turned back into a status.");
}
