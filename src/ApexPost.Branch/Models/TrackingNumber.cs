using System.Text.RegularExpressions;

namespace ApexPost.Branch.Models;

/// <summary>What a tracking number looks like: APX- followed by 8 digits.</summary>
public static partial class TrackingNumber
{
    /// <summary>What every number starts with.</summary>
    public const string Prefix = "APX-";

    /// <summary>How many characters a complete number has.</summary>
    public const int Length = 12;

    /// <summary>Whether a text is a complete tracking number.</summary>
    /// <param name="text">The text.</param>
    public static bool IsValid(string? text) => text is not null && Pattern().IsMatch(text);

    [GeneratedRegex(@"^APX-[0-9]{8}\z")]
    private static partial Regex Pattern();
}
