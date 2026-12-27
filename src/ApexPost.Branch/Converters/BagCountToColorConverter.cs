using System.Globalization;
using ApexPost.Branch.Services;

namespace ApexPost.Branch.Converters;

/// <summary>Shows how full a dispatch bag is: a warning colour near the limit, another one at the limit.</summary>
public sealed class BagCountToColorConverter : IValueConverter
{
    private const double NearlyFull = 0.8;

    /// <inheritdoc />
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var filled = value is int count ? (double)count / AppPreferences.BagLimit : 0;
        var key = filled switch
        {
            >= 1 => "Danger",
            >= NearlyFull => "Warning",
            _ => "Success",
        };
        return Application.Current?.Resources[key];
    }

    /// <inheritdoc />
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException("A colour is only shown, never turned back into a count.");
}
