using ApexPost.Branch.Models;
using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels.Base;
using CommunityToolkit.Maui.Storage;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

/// <summary>Shows the parcels received today on this device and saves them as a CSV file.</summary>
/// <param name="intakes">The intakes on this device.</param>
public sealed partial class DayReportViewModel(IntakeService intakes) : LiveViewModelBase
{
    /// <summary>The report of today; null until it is loaded.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ExportCommand))]
    public partial DayReport? Report { get; private set; }

    /// <summary>Where the file was saved; empty before that.</summary>
    [ObservableProperty]
    public partial string SavedMessage { get; private set; } = string.Empty;

    private bool HasIntakes => Report is { Intakes.Count: > 0 };

    /// <inheritdoc />
    protected override IDisposable Watch() => intakes.Watch(() => _ = LoadAsync());

    [RelayCommand(AllowConcurrentExecutions = false)]
    private Task LoadAsync() => RunSafelyAsync(async () =>
    {
        var today = DateOnly.FromDateTime(DateTime.Now);
        Report = new DayReport(today, await intakes.GetOfDayAsync(today));
    });

    [RelayCommand(CanExecute = nameof(HasIntakes), AllowConcurrentExecutions = false)]
    private Task ExportAsync(CancellationToken cancellationToken) => RunSafelyAsync(async () =>
    {
        SavedMessage = string.Empty;
        ErrorMessage = string.Empty;
        if (Report is not { } report)
        {
            return;
        }

        using var stream = new MemoryStream();
        await DayReportCsv.WriteAsync(report, stream);
        stream.Position = 0;
        var result = await FileSaver.Default.SaveAsync(DayReportCsv.FileNameOf(report), stream, cancellationToken);
        if (result.IsSuccessful)
        {
            SavedMessage = $"Saved: {result.FilePath}";
        }
        else
        {
            ErrorMessage = result.IsCancelled
                ? "The report was not saved, because no place was chosen."
                : $"The report could not be saved. {result.Exception?.Message}";
        }
    });
}
