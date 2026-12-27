using System.Text;
using ApexPost.Branch.Models;

namespace ApexPost.Branch.Behaviors;

/// <summary>
/// Lets an Entry take only a tracking number: letters become upper case, anything but APX- and 8 digits is left out,
/// and the field is marked while the number is not complete.
/// </summary>
public sealed class TrackingNumberBehavior : EntryRuleBehavior
{
    /// <inheritdoc />
    protected override bool IsAllowed(string text) => TrackingNumber.IsValid(text);

    /// <inheritdoc />
    protected override string Correct(string newText, string oldText)
    {
        ArgumentNullException.ThrowIfNull(newText);
        ArgumentNullException.ThrowIfNull(oldText);
        var upper = newText.ToUpperInvariant();
        var kept = Keep(upper);

        // Removing a character in the middle must stay possible, so a shorter text is only marked, not cut further.
        if (kept == upper || newText.Length < oldText.Length)
        {
            return upper;
        }

        // A wrong key in the middle would cut off everything behind it; the old text stays instead.
        return kept.Length < oldText.Length ? oldText : kept;
    }

    // The characters that fit the pattern at their position, in order.
    private static string Keep(string text)
    {
        var kept = new StringBuilder(TrackingNumber.Length);
        foreach (var character in text)
        {
            var position = kept.Length;
            if (position < TrackingNumber.Prefix.Length
                ? character == TrackingNumber.Prefix[position]
                : position < TrackingNumber.Length && char.IsAsciiDigit(character))
            {
                kept.Append(character);
            }
        }

        return kept.ToString();
    }
}
