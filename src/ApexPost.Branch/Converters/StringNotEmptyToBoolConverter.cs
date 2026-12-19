using System.Globalization;

namespace ApexPost.Branch.Converters;

/// <summary>True for a text that is not empty, so a message label takes up space only when it has a message.</summary>
public sealed class StringNotEmptyToBoolConverter : IValueConverter
{
    /// <inheritdoc />
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is string text && !string.IsNullOrWhiteSpace(text);

    /// <inheritdoc />
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException("A bool cannot be turned back into a text.");
}
