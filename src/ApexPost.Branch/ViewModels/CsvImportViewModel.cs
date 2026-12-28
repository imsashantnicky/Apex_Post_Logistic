using ApexPost.Branch.Models;
using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels.Base;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

/// <summary>Creates shipments from a CSV file: choose, preview, import.</summary>
public sealed partial class CsvImportViewModel : ViewModelBase
{
    private static readonly PickOptions CsvFiles = new()
    {
        PickerTitle = "Choose a CSV file",
        FileTypes = new FilePickerFileType(new Dictionary<DevicePlatform, IEnumerable<string>>
        {
            // File apps on Android often report a CSV file as plain text, or as Excel when Excel is installed. A file
            // that is something else is refused by its first row.
            [DevicePlatform.Android] =
                ["text/csv", "text/comma-separated-values", "text/plain", "application/vnd.ms-excel"],
            [DevicePlatform.WinUI] = [".csv"],
        }),
    };

    private readonly IShipmentDataService _data;
    private IReadOnlyList<CsvRow> _rows = [];

    /// <summary>Creates the view model.</summary>
    /// <param name="data">The data service.</param>
    public CsvImportViewModel(IShipmentDataService data)
    {
        _data = data;
        Title = "CSV import";
    }

    /// <summary>What the page says before there is a preview.</summary>
    public string MaximumRowsText { get; } =
        $"Choose a CSV file with at most {ShipmentCsv.MaximumRows} rows to see a preview.";

    /// <summary>The rows of the file, valid ones first.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<CsvRowGroup> Groups { get; private set; } = [];

    /// <summary>The name of the file and its number of rows.</summary>
    [ObservableProperty]
    public partial string Status { get; private set; } = string.Empty;

    /// <summary>How many rows this import sends; 0 before it starts.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasProgress), nameof(Progress))]
    public partial int RowsToImport { get; private set; }

    /// <summary>How many of them the API created.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Progress))]
    public partial int ImportedCount { get; private set; }

    /// <summary>How many of them the API refused.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasRefused), nameof(Progress))]
    public partial int RefusedCount { get; private set; }

    /// <summary>Whether the import was cancelled.</summary>
    [ObservableProperty]
    public partial bool IsCancelled { get; private set; }

    /// <summary>Whether there is an import to show the counts of.</summary>
    public bool HasProgress => RowsToImport > 0;

    /// <summary>Whether the API refused a row.</summary>
    public bool HasRefused => RefusedCount > 0;

    /// <summary>The part of the rows that has an answer, from 0 to 1.</summary>
    public double Progress => HasProgress ? (double)(ImportedCount + RefusedCount) / RowsToImport : 0;

    /// <summary>Whether rows are being sent; another file can't be chosen meanwhile.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ChooseFileCommand))]
    public partial bool IsImporting { get; private set; }

    private bool CanChooseFile => !IsImporting;

    private bool HasValidRows => _rows.Any(row => row.State == CsvRowState.Valid);

    [RelayCommand(CanExecute = nameof(CanChooseFile), AllowConcurrentExecutions = false)]
    private Task ChooseFileAsync() => RunSafelyAsync(async () =>
    {
        if (await FilePicker.Default.PickAsync(CsvFiles) is not { } file)
        {
            return;
        }

        ErrorMessage = string.Empty;
        using var reader = new StreamReader(await file.OpenReadAsync());
        try
        {
            ShowRows(ShipmentCsv.Read(await reader.ReadToEndAsync()));
            Status = $"{file.FileName}: {_rows.Count} rows";
        }
        catch (FormatException exception)
        {
            ShowRows([]);
            Status = file.FileName;
            ErrorMessage = exception.Message;
        }
    });

    // One row after the other. A refused row doesn't stop the rest. The generated ImportCancelCommand cancels the token.
    [RelayCommand(CanExecute = nameof(HasValidRows), AllowConcurrentExecutions = false, IncludeCancelCommand = true)]
    private Task ImportAsync(CancellationToken cancellationToken) => RunSafelyAsync(async () =>
    {
        var rows = _rows.Where(row => row.State == CsvRowState.Valid).ToList();
        IsImporting = true;
        try
        {
            ResetProgress(rows.Count);
            foreach (var row in rows)
            {
                if (cancellationToken.IsCancellationRequested || !await SendAsync(row, cancellationToken))
                {
                    break;
                }
            }
        }
        finally
        {
            IsImporting = false;
            ImportCommand.NotifyCanExecuteChanged();
        }

        IsCancelled = cancellationToken.IsCancellationRequested;
    });

    // Creates one shipment. Returns false when the next row makes no sense: cancelled, or the session has ended.
    private async Task<bool> SendAsync(CsvRow row, CancellationToken cancellationToken)
    {
        try
        {
            await _data.CreateShipmentAsync(row.Request, cancellationToken);
            row.State = CsvRowState.Imported;
            row.Reason = string.Empty;
            ImportedCount++;
            return true;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            row.Reason = "Cancelled while it was sent. The shipment may exist already.";
            return false;
        }
        catch (ApexApiException exception)
        {
            row.State = CsvRowState.Refused;
            row.Reason = exception.Error.Details;
            RefusedCount++;
            return exception.Error.Kind != ApiErrorKind.Unauthorized;
        }
    }

    private void ShowRows(IReadOnlyList<CsvRow> rows)
    {
        _rows = rows;
        ResetProgress(rowsToImport: 0);
        Groups = [.. rows
            .GroupBy(row => row.State)
            .OrderBy(group => group.Key)
            .Select(group => new CsvRowGroup($"{group.Key} ({group.Count()})", group))];
        ImportCommand.NotifyCanExecuteChanged();
    }

    private void ResetProgress(int rowsToImport)
    {
        IsCancelled = false;
        ImportedCount = 0;
        RefusedCount = 0;
        RowsToImport = rowsToImport;
    }
}
