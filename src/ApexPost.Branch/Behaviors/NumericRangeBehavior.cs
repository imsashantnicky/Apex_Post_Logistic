using System.Globalization;

namespace ApexPost.Branch.Behaviors;

/// <summary>Marks an Entry while its text is not a number from <see cref="Minimum"/> to <see cref="Maximum"/>.</summary>
public sealed class NumericRangeBehavior : EntryRuleBehavior
{
    /// <summary>The smallest allowed number.</summary>
    public double Minimum { get; set; }

    /// <summary>The largest allowed number.</summary>
    public double Maximum { get; set; } = double.MaxValue;

    /// <inheritdoc />
    protected override bool IsAllowed(string text) =>
        double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out var number)
        && number >= Minimum
        && number <= Maximum;
}
