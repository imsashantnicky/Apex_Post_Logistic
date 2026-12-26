namespace ApexPost.Branch.Models;

/// <summary>The valid or the invalid rows of a CSV file.</summary>
/// <param name="title">The title above them.</param>
/// <param name="rows">The rows.</param>
public sealed class CsvRowGroup(string title, IEnumerable<CsvRow> rows) : List<CsvRow>(rows)
{
    /// <summary>The title above the rows.</summary>
    public string Title { get; } = title;
}
