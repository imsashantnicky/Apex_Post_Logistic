using System.Globalization;

namespace ApexPost.Branch.Converters;

/// <summary>Shows a location as "18.5204° N, 73.8567° E"; an empty text when there is none.</summary>
public sealed class CoordinatesToTextConverter : IValueConverter
{
    /// <inheritdoc />
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is Location location
            ? $"{Degrees(location.Latitude, 'N', 'S', culture)}, {Degrees(location.Longitude, 'E', 'W', culture)}"
            : string.Empty;

    /// <inheritdoc />
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException("The text is only shown, never turned back into a location.");

    // South and west are negative numbers, so the sign becomes a letter.
    private static string Degrees(double value, char positive, char negative, CultureInfo culture) =>
        string.Create(culture, $"{Math.Abs(value):F4}° {(value < 0 ? negative : positive)}");
}
