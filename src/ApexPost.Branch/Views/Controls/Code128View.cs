using ApexPost.Branch.Drawing;

namespace ApexPost.Branch.Views.Controls;

/// <summary>
/// Draws a text as a Code 128 barcode. ZXing.Net.Maui draws the QR code, but its Code 128 fails on Windows.
/// </summary>
public sealed partial class Code128View : GraphicsView, IDrawable
{
    /// <summary>Backs <see cref="Text"/>.</summary>
    public static readonly BindableProperty TextProperty = BindableProperty.Create(
        nameof(Text),
        typeof(string),
        typeof(Code128View),
        propertyChanged: (view, _, _) => ((Code128View)view).Invalidate());

    // The empty space a scanner needs on each side, in widths of the narrowest bar.
    private const int QuietZone = 10;

    /// <summary>Creates the view.</summary>
    public Code128View() => Drawable = this;

    /// <summary>The text of the barcode; nothing is drawn while it is empty.</summary>
    public string? Text
    {
        get => (string?)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    /// <summary>The colour of the bars.</summary>
    public Color BarColor { get; set; } = Colors.Black;

    /// <inheritdoc />
    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        ArgumentNullException.ThrowIfNull(canvas);
        if (string.IsNullOrEmpty(Text))
        {
            return;
        }

        var widths = Code128.Encode(Text);
        var total = widths.Sum() + (2 * QuietZone);

        // The narrowest bar covers whole pixels of the screen, so every edge is sharp.
        var density = (float)DeviceDisplay.Current.MainDisplayInfo.Density;
        var unit = MathF.Max(1, MathF.Floor(dirtyRect.Width * density / total)) / density;
        var x = MathF.Round((dirtyRect.Width - (total * unit)) / 2 * density) / density + (QuietZone * unit);

        canvas.Antialias = false;
        canvas.FillColor = BarColor;
        for (var i = 0; i < widths.Count; i++)
        {
            var width = widths[i] * unit;
            if (i % 2 == 0)
            {
                canvas.FillRectangle(x, 0, width, dirtyRect.Height);
            }

            x += width;
        }
    }
}
