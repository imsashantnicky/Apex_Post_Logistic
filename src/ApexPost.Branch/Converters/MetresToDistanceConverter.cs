using System.Globalization;

namespace ApexPost.Branch.Converters;

/// <summary>Shows a distance in metres as "850 m", or from one kilometre as "2.4 km".</summary>
public sealed class MetresToDistanceConverter : IValueConverter
{
    private const double MetresPerKilometre = 1000;

    /// <inheritdoc />
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not double metres)
        {
            return string.Empty;
        }

        // Rounded first, so 999.6 m is "1.0 km" and not "1000 m".
        var rounded = Math.Round(metres);
        return rounded < MetresPerKilometre
            ? string.Create(culture, $"{rounded:F0} m")
            : string.Create(culture, $"{metres / MetresPerKilometre:F1} km");
    }

    /// <inheritdoc />
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException("The text is only shown, never turned back into metres.");
}
