using ApexPost.Client;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ApexPost.Branch.Models;

/// <summary>One row of a CSV file, from the preview to the answer of the API.</summary>
/// <param name="number">Which row of the file it is; the header is row 1.</param>
/// <param name="request">What is sent to the API; its fields can still be wrong.</param>
/// <param name="problem">What is wrong with it; empty for a valid row.</param>
public sealed partial class CsvRow(int number, CreateShipmentRequest request, string problem) : ObservableObject
{
    /// <summary>Which row of the file it is; the header is row 1.</summary>
    public int Number { get; } = number;

    /// <summary>What is sent to the API.</summary>
    public CreateShipmentRequest Request { get; } = request;

    /// <summary>What happened to the row.</summary>
    [ObservableProperty]
    public partial CsvRowState State { get; set; } = problem.Length == 0 ? CsvRowState.Valid : CsvRowState.Invalid;

    /// <summary>Why the row is invalid or was refused; otherwise empty.</summary>
    [ObservableProperty]
    public partial string Reason { get; set; } = problem;
}
