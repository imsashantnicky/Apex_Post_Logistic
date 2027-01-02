using System.Globalization;

namespace ApexPost.Branch.Converters;

/// <summary>
/// Turns a UTC time of the API into the time on this device; StringFormat decides how it looks. A time that is not
/// known, as in a saved copy, gives nothing.
/// </summary>
public sealed class UtcToLocalConverter : IValueConverter
{
    /// <inheritdoc />
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is DateTime time && time != default ? DateTime.SpecifyKind(time, DateTimeKind.Utc).ToLocalTime() : null;

    /// <inheritdoc />
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException("The time is only shown, never sent back to the API.");
}
