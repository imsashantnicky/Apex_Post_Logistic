using System.Collections.ObjectModel;
using ApexPost.Branch.Models;
using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels.Base;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

/// <summary>Collects the parcels of one dispatch bag.</summary>
public sealed partial class DispatchBagViewModel : ViewModelBase
{
    private readonly OpenBag _bag = new(AppPreferences.BagLimit);

    /// <summary>Creates the view model.</summary>
    public DispatchBagViewModel()
    {
        Title = "Dispatch bag";
        Items.CollectionChanged += (_, _) => CloseBagCommand.NotifyCanExecuteChanged();
    }

    /// <summary>The tracking numbers in the bag.</summary>
    public ObservableCollection<string> Items => _bag.Items;

    /// <summary>How many parcels fit in the bag.</summary>
    public int Limit => _bag.Limit;

    private bool HasItems => Items.Count > 0;

    // The scanner gets the bag itself, so it can add parcels and count them while it stays open.
    [RelayCommand(AllowConcurrentExecutions = false)]
    private Task ScanAsync() => RunSafelyAsync(() => AppRoutes.GoToAsync(
        AppRoutes.ScanFor(ScanPurpose.Bag),
        new ShellNavigationQueryParameters { [QueryKeys.Bag] = _bag }));

    // The bag exists only on this device, so the summary gets the object and not an id.
    [RelayCommand(CanExecute = nameof(HasItems), AllowConcurrentExecutions = false)]
    private Task CloseBagAsync() => RunSafelyAsync(() => AppRoutes.GoToAsync(
        AppRoutes.BagSummary,
        new ShellNavigationQueryParameters { [QueryKeys.Bag] = _bag.Close() }));
}
