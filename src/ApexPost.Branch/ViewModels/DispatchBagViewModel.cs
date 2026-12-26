using ApexPost.Branch.Models;
using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels.Base;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

/// <summary>Collects the parcels of one dispatch bag.</summary>
public sealed partial class DispatchBagViewModel : ViewModelBase
{
    /// <summary>Creates the view model.</summary>
    public DispatchBagViewModel()
    {
        Title = "Dispatch bag";
        Bag.Items.CollectionChanged += (_, _) => ShowItems();
    }

    /// <summary>The bag that is being filled.</summary>
    public OpenBag Bag { get; } = new(AppPreferences.BagLimit);

    /// <summary>The parcels by city.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<BagGroup> Groups { get; private set; } = [];

    private bool HasItems => Bag.Items.Count > 0;

    private void ShowItems()
    {
        Groups = [.. Bag.Items
            .GroupBy(item => item.City)
            .OrderBy(group => group.Key, StringComparer.CurrentCulture)
            .Select(group => new BagGroup(group.Key, group))];
        CloseBagCommand.NotifyCanExecuteChanged();
    }

    // The scanner gets the bag itself, so it can add parcels and count them while it stays open.
    [RelayCommand(AllowConcurrentExecutions = false)]
    private Task ScanAsync() => RunSafelyAsync(() => AppRoutes.GoToAsync(
        AppRoutes.ScanFor(ScanPurpose.Bag),
        new ShellNavigationQueryParameters { [QueryKeys.Bag] = Bag }));

    // The bag exists only on this device, so the summary gets the object and not an id. It replaces this page, because
    // nothing can be added to a closed bag.
    [RelayCommand(CanExecute = nameof(HasItems), AllowConcurrentExecutions = false)]
    private Task CloseBagAsync() => RunSafelyAsync(() => AppRoutes.GoToAsync(
        $"{AppRoutes.Back}/{AppRoutes.BagSummary}",
        new ShellNavigationQueryParameters { [QueryKeys.Bag] = Bag.Close() }));
}
