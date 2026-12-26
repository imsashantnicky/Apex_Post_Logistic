using System.Globalization;

namespace ApexPost.Branch.Converters;

/// <summary>Shows the photo at a path on the device, or a placeholder when there is no such file.</summary>
public sealed class PhotoPathToImageSourceConverter : IValueConverter
{
    private const string Placeholder = "photo_placeholder.png";

    /// <inheritdoc />
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        ImageSource.FromFile(value is string path && File.Exists(path) ? path : Placeholder);

    /// <inheritdoc />
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException("An image is only shown, never turned back into a path.");
}
