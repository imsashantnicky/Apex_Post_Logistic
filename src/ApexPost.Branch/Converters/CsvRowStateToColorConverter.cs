using System.Globalization;
using ApexPost.Branch.Models;

namespace ApexPost.Branch.Converters;

/// <summary>Shows the state of a CSV row as a colour from Colors.xaml, on which white text is readable.</summary>
public sealed class CsvRowStateToColorConverter : IValueConverter
{
    /// <inheritdoc />
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value switch
    {
        CsvRowState.Imported => Application.Current?.Resources["Success"],
        CsvRowState.Refused => Application.Current?.Resources["Warning"],
        CsvRowState.Invalid => Application.Current?.Resources["Danger"],
        _ => Application.Current?.Resources["Neutral"],
    };

    /// <inheritdoc />
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException("A colour is only shown, never turned back into a state.");
}
