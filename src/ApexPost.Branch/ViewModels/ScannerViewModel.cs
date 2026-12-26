using ApexPost.Branch.Models;
using ApexPost.Branch.ViewModels.Base;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

/// <summary>The one scanner page. Its purpose decides whether a number opens a shipment or goes back.</summary>
public sealed partial class ScannerViewModel : ViewModelBase, IQueryAttributable
{
    private ScanPurpose _purpose;

    /// <summary>Creates the view model.</summary>
    public ScannerViewModel() => Title = "Scan";

    /// <summary>A tracking number that is typed instead of scanned.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(UseNumberCommand))]
    public partial string ManualNumber { get; set; } = string.Empty;

    private bool HasNumber => !string.IsNullOrWhiteSpace(ManualNumber);

    /// <summary>Receives the purpose from the URI.</summary>
    /// <param name="query">The query parameters.</param>
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (Enum.TryParse<ScanPurpose>(query.ReadText(QueryKeys.Purpose), ignoreCase: true, out var purpose))
        {
            _purpose = purpose;
        }
    }

    // Find replaces the scanner with the shipment; the other purposes give the number to the page below.
    [RelayCommand(CanExecute = nameof(HasNumber), AllowConcurrentExecutions = false)]
    private Task UseNumberAsync() => RunSafelyAsync(() =>
    {
        var number = ManualNumber.Trim().ToUpperInvariant();
        return _purpose == ScanPurpose.Find
            ? AppRoutes.GoToAsync($"{AppRoutes.Back}/{AppRoutes.DetailsOf(number)}")
            : AppRoutes.GoToAsync(AppRoutes.Back, new ShellNavigationQueryParameters
            {
                [QueryKeys.ScannedValue] = number,
                [QueryKeys.ScannedFor] = _purpose,
            });
    });
}
