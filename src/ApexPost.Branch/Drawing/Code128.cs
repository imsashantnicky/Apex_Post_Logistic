namespace ApexPost.Branch.Drawing;

/// <summary>
/// Turns text into a Code 128 barcode. It uses only code set B, which has every printable ASCII character and so every
/// tracking number.
/// </summary>
public static class Code128
{
    private const char FirstCharacter = ' ';
    private const char LastCharacter = '~';
    private const int StartB = 104;
    private const int Stop = 106;
    private const int CheckModulus = 103;

    // One symbol per value: the widths of bar, space, bar, space, and so on. The stop symbol ends with an extra bar.
    private static readonly string[] Symbols =
    [
        "212222", "222122", "222221", "121223", "121322", "131222", "122213", "122312", "132212", "221213",
        "221312", "231212", "112232", "122132", "122231", "113222", "123122", "123221", "223211", "221132",
        "221231", "213212", "223112", "312131", "311222", "321122", "321221", "312212", "322112", "322211",
        "212123", "212321", "232121", "111323", "131123", "131321", "112313", "132113", "132311", "211313",
        "231113", "231311", "112133", "112331", "132131", "113123", "113321", "133121", "313121", "211331",
        "231131", "213113", "213311", "213131", "311123", "311321", "331121", "312113", "312311", "332111",
        "314111", "221411", "431111", "111224", "111422", "121124", "121421", "141122", "141221", "112214",
        "112412", "122114", "122411", "142112", "142211", "241211", "221114", "413111", "241112", "134111",
        "111242", "121142", "121241", "114212", "124112", "124211", "411212", "421112", "421211", "212141",
        "214121", "412121", "111143", "111341", "131141", "114113", "114311", "411113", "411311", "113141",
        "114131", "311141", "411131", "211412", "211214", "211232", "2331112",
    ];

    /// <summary>Encodes the text with its start, check and stop symbols.</summary>
    /// <param name="text">The text, in printable ASCII.</param>
    /// <returns>The widths of the bars and spaces in turn, starting with a bar.</returns>
    public static IReadOnlyList<int> Encode(string text)
    {
        ArgumentException.ThrowIfNullOrEmpty(text);
        if (text.Any(character => character is < FirstCharacter or > LastCharacter))
        {
            throw new ArgumentException("Code set B has only printable ASCII characters.", nameof(text));
        }

        var values = text.Select(character => character - FirstCharacter).ToList();

        // The check symbol: the start value plus every value times its position, from 1.
        var check = (StartB + values.Select((value, index) => value * (index + 1)).Sum()) % CheckModulus;
        return [.. new[] { StartB }.Concat(values).Append(check).Append(Stop)
            .SelectMany(value => Symbols[value])
            .Select(width => width - '0')];
    }
}
