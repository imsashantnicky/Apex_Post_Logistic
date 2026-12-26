using System.Collections.ObjectModel;
using ApexPost.Branch.Converters;
using ApexPost.Branch.Models;
using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels.Base;
using ApexPost.Branch.Views;
using ApexPost.Client;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

/// <summary>The shipments list: search, status filter, paging and opening a shipment.</summary>
public sealed partial class ShipmentsViewModel : ViewModelBase
{
    private const string TrackingNumberPrefix = "APX-";

    private readonly IShipmentDataService _data;
    private readonly IDialogService _dialogs;
    private ShipmentQuery _query = new();

    /// <summary>Creates the view model.</summary>
    /// <param name="data">The data service.</param>
    /// <param name="dialogs">Passed on to the details page and the form, which ask before a delete.</param>
    public ShipmentsViewModel(IShipmentDataService data, IDialogService dialogs)
    {
        _data = data;
        _dialogs = dialogs;
        Title = "Shipments";
        StatusFilters =
        [
            new StatusFilter("All", null) { IsSelected = true },
            .. Enum.GetValues<ShipmentStatus>().Select(s => new StatusFilter(StatusToTextConverter.TextOf(s), s)),
        ];
    }

    /// <summary>The shipments of the current page.</summary>
    public ObservableCollection<ShipmentResponse> Shipments { get; } = [];

    /// <summary>The chips: All and one per status.</summary>
    public IReadOnlyList<StatusFilter> StatusFilters { get; }

    /// <summary>A city, or a tracking number that starts with APX-.</summary>
    [ObservableProperty]
    public partial string? SearchText { get; set; } = string.Empty;

    /// <summary>The selected item of the list; cleared at once, so the same shipment can be tapped again.</summary>
    [ObservableProperty]
    public partial ShipmentResponse? SelectedShipment { get; set; }

    /// <summary>Where the user is, for example "Page 1 of 2 (30 in total)"; empty before the first answer.</summary>
    public string PageText => LoadedPage is { } page
        ? $"Page {page.Page} of {Math.Max(page.TotalPages, 1)} ({page.TotalCount} in total)"
        : string.Empty;

    /// <summary>Whether there is a page before this one and no call is running.</summary>
    public bool CanGoPrevious => !IsBusy && _query.Page > 1;

    /// <summary>Whether there is a page after this one and no call is running.</summary>
    public bool CanGoNext => !IsBusy && LoadedPage?.HasNext == true;

    // The last answer of the API; the page text and the paging buttons follow from it.
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PageText), nameof(CanGoPrevious), nameof(CanGoNext))]
    [NotifyCanExecuteChangedFor(nameof(PreviousPageCommand), nameof(NextPageCommand))]
    private partial PagedResponseOfShipmentResponse? LoadedPage { get; set; }

    /// <inheritdoc />
    protected override void OnBusyChanged()
    {
        OnPropertyChanged(nameof(CanGoPrevious));
        OnPropertyChanged(nameof(CanGoNext));
        PreviousPageCommand.NotifyCanExecuteChanged();
        NextPageCommand.NotifyCanExecuteChanged();
    }

    // Loads the current page when the list appears.
    [RelayCommand(AllowConcurrentExecutions = false)]
    private Task LoadAsync() => LoadPageAsync(_query);

    // Loads the current page again when the user asks for it.
    [RelayCommand(AllowConcurrentExecutions = false)]
    private Task RefreshAsync() => LoadPageAsync(_query);

    [RelayCommand(AllowConcurrentExecutions = false)]
    private Task SearchAsync() => LoadPageAsync(_query with { Page = 1, City = SearchText?.Trim() });

    // Shows only the status of the tapped chip.
    [RelayCommand(AllowConcurrentExecutions = false)]
    private Task FilterByStatusAsync(StatusFilter? filter) =>
        LoadPageAsync(_query with { Page = 1, Status = filter?.Status, City = SearchText?.Trim() });

    [RelayCommand(CanExecute = nameof(CanGoPrevious), AllowConcurrentExecutions = false)]
    private Task PreviousPageAsync() => LoadPageAsync(_query with { Page = _query.Page - 1 });

    [RelayCommand(CanExecute = nameof(CanGoNext), AllowConcurrentExecutions = false)]
    private Task NextPageAsync() => LoadPageAsync(_query with { Page = _query.Page + 1 });

    // The query becomes the current one only when the call succeeds, so the chips and the page text always describe
    // the shipments that are shown.
    private Task LoadPageAsync(ShipmentQuery query) => RunApiAsync(async () =>
    {
        var (used, page) = await FindAsync(query);
        _query = used;
        LoadedPage = page;
        Shipments.Clear();
        foreach (var shipment in page.Items)
        {
            Shipments.Add(shipment);
        }

        foreach (var filter in StatusFilters)
        {
            filter.IsSelected = filter.Status == used.Status;
        }
    });

    // The API filters by city only. A tracking number is looked up with the call for one shipment instead, which
    // knows no status filter, so the chips go back to All.
    private async Task<(ShipmentQuery Used, PagedResponseOfShipmentResponse Page)> FindAsync(ShipmentQuery query)
    {
        if (query.City?.StartsWith(TrackingNumberPrefix, StringComparison.OrdinalIgnoreCase) != true)
        {
            return (query, await _data.ListShipmentsAsync(query));
        }

        var page = new PagedResponseOfShipmentResponse { Page = 1 };
        try
        {
            page.Items.Add(await _data.GetShipmentAsync(query.City.ToUpperInvariant()));
            page.TotalCount = 1;
        }
        catch (ApexApiException exception) when (exception.Error.Kind == ApiErrorKind.NotFound)
        {
            ErrorMessage = exception.Error.Message;
        }

        return (query with { Status = null }, page);
    }

    // Opens the details of the tapped shipment.
    [RelayCommand(AllowConcurrentExecutions = false)]
    private Task OpenAsync(ShipmentResponse? shipment) => RunSafelyAsync(async () =>
    {
        SelectedShipment = null;
        if (shipment is not null)
        {
            var viewModel = new ShipmentDetailsViewModel(_data, _dialogs, shipment);
            await Navigation.PushAsync(new ShipmentDetailsPage(viewModel));
        }
    });

    // Opens the form for a new shipment.
    [RelayCommand(AllowConcurrentExecutions = false)]
    private Task NewAsync() => RunSafelyAsync(
        () => Navigation.PushAsync(new ShipmentEditPage(new ShipmentEditViewModel(_data, _dialogs))));
}
