using ApexPost.Branch.Converters;
using ApexPost.Client;

namespace ApexPost.Branch.MarkupExtensions;

/// <summary>
/// Gives the colour of one fixed status in XAML, for example <c>{ext:StatusColor Delivered}</c> on a dashboard card.
/// The status is an enum, so a misspelled name is a build error; a StaticResource key is checked only at run time.
/// </summary>
[ContentProperty(nameof(Status))]
[AcceptEmptyServiceProvider]
public sealed class StatusColorExtension : IMarkupExtension<Color>
{
    /// <summary>The shipment status whose colour is wanted.</summary>
    public ShipmentStatus Status { get; set; }

    /// <inheritdoc />
    public Color ProvideValue(IServiceProvider serviceProvider) => StatusToColorConverter.ColorOf(Status);

    object IMarkupExtension.ProvideValue(IServiceProvider serviceProvider) => ProvideValue(serviceProvider);
}
