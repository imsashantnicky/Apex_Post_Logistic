using System.Collections.ObjectModel;
using ApexPost.Branch.Models;
using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels.Base;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

/// <summary>Collects the parcels of one dispatch bag.</summary>
public sealed partial class DispatchBagViewModel : ViewModelBase, IQueryAttributable
{
    private readonly DateTimeOffset _startedAt = DateTimeOffset.Now;
    private int _duplicatesRejected;

    /// <summary>Creates the view model.</summary>
    public DispatchBagViewModel() => Title = "Dispatch bag";

    /// <summary>The tracking numbers in the bag.</summary>
    public ObservableCollection<string> Items { get; } = [];

    /// <summary>How many parcels fit in the bag.</summary>
    public int Limit { get; } = AppPreferences.BagLimit;

    private bool HasItems => Items.Count > 0;

    /// <summary>Receives a number when the scanner returns.</summary>
    /// <param name="query">The query parameters.</param>
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (!query.TryGetValue(QueryKeys.ScannedValue, out var scanned))
        {
            return;
        }

        var number = (string)scanned;
        if (Items.Contains(number))
        {
            _duplicatesRejected++;
            ErrorMessage = $"{number} is already in the bag.";
            return;
        }

        ErrorMessage = string.Empty;
        Items.Add(number);
        CloseBagCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand(AllowConcurrentExecutions = false)]
    private Task ScanAsync() => RunSafelyAsync(() => AppRoutes.GoToAsync(AppRoutes.ScanFor(ScanPurpose.Bag)));

    // The bag exists only on this device, so the summary gets the object and not an id.
    [RelayCommand(CanExecute = nameof(HasItems), AllowConcurrentExecutions = false)]
    private Task CloseBagAsync() => RunSafelyAsync(() => AppRoutes.GoToAsync(
        AppRoutes.BagSummary,
        new ShellNavigationQueryParameters
        {
            [QueryKeys.Bag] = new DispatchBag([.. Items], _startedAt, DateTimeOffset.Now, _duplicatesRejected),
        }));
}
