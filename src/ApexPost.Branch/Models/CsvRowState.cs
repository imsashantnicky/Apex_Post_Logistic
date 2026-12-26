namespace ApexPost.Branch.Models;

/// <summary>What happened to one row of an imported CSV file.</summary>
public enum CsvRowState
{
    /// <summary>The row can be imported.</summary>
    Valid,

    /// <summary>The row has a mistake and is not sent.</summary>
    Invalid,

    /// <summary>The API created the shipment.</summary>
    Imported,

    /// <summary>The API refused the row, for example with a 409.</summary>
    Refused,
}
