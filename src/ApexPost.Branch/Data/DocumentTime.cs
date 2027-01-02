using System.Globalization;

namespace ApexPost.Branch.Data;

/// <summary>Times in documents: UTC text of a fixed length, so the text sorts and compares like the time.</summary>
internal static class DocumentTime
{
    private const string Format = "O";

    public static string ToText(DateTime time) =>
        time.ToUniversalTime().ToString(Format, CultureInfo.InvariantCulture);

    public static DateTime Parse(string? text) => DateTime.ParseExact(
        text ?? string.Empty,
        Format,
        CultureInfo.InvariantCulture,
        DateTimeStyles.RoundtripKind);
}
