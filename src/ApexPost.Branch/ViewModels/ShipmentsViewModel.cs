using System.Collections.ObjectModel;
using ApexPost.Branch.Converters;
using ApexPost.Branch.Models;
using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels.Base;
using ApexPost.Branch.Views;
using ApexPost.Client;

namespace ApexPost.Branch.ViewModels;

/// <summary>The shipments list: search, status filter, paging and opening a shipment.</summary>
public sealed class ShipmentsViewModel : ViewModelBase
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
        LoadCommand = CreateCommand(() => LoadAsync(_query));
        RefreshCommand = CreateCommand(() => LoadAsync(_query));
        SearchCommand = CreateCommand(() => LoadAsync(_query with { Page = 1, City = SearchText.Trim() }));
        FilterByStatusCommand = CreateCommand<StatusFilter>(
            filter => LoadAsync(_query with { Page = 1, Status = filter?.Status, City = SearchText.Trim() }));
        PreviousPageCommand = CreateCommand(
            () => LoadAsync(_query with { Page = _query.Page - 1 }),
            () => HasPrevious && !IsBusy);
        NextPageCommand = CreateCommand(
            () => LoadAsync(_query with { Page = _query.Page + 1 }),
            () => HasNext && !IsBusy);
        OpenCommand = CreateCommand<ShipmentResponse>(OpenAsync);
        NewCommand = CreateCommand(
            () => Navigation.PushAsync(new ShipmentEditPage(new ShipmentEditViewModel(_data, _dialogs))));
    }

    /// <summary>The shipments of the current page.</summary>
    public ObservableCollection<ShipmentResponse> Shipments { get; } = [];

    /// <summary>The chips: All and one per status.</summary>
    public IReadOnlyList<StatusFilter> StatusFilters { get; }

    /// <summary>A city, or a tracking number that starts with APX-.</summary>
    public string SearchText
    {
        get;
        set => SetProperty(ref field, value ?? string.Empty);
    } = string.Empty;

    /// <summary>The selected item of the list; cleared at once, so the same shipment can be tapped again.</summary>
    public ShipmentResponse? SelectedShipment
    {
        get;
        set => SetProperty(ref field, value);
    }

    /// <summary>Where the user is, for example "Page 1 of 2 (30 in total)".</summary>
    public string PageText
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Loads the current page when the list appears.</summary>
    public AsyncRelayCommand LoadCommand { get; }

    /// <summary>Loads the current page again when the user asks for it.</summary>
    public AsyncRelayCommand RefreshCommand { get; }

    /// <summary>Searches for <see cref="SearchText"/>.</summary>
    public AsyncRelayCommand SearchCommand { get; }

    /// <summary>Shows only the status of the tapped chip.</summary>
    public AsyncRelayCommand<StatusFilter> FilterByStatusCommand { get; }

    /// <summary>Shows the previous page.</summary>
    public AsyncRelayCommand PreviousPageCommand { get; }

    /// <summary>Shows the next page.</summary>
    public AsyncRelayCommand NextPageCommand { get; }

    /// <summary>Opens the details of the tapped shipment.</summary>
    public AsyncRelayCommand<ShipmentResponse> OpenCommand { get; }

    /// <summary>Opens the form for a new shipment.</summary>
    public AsyncRelayCommand NewCommand { get; }

    private bool HasPrevious => _query.Page > 1;

    private bool HasNext { get; set; }

    /// <inheritdoc />
    protected override void OnBusyChanged()
    {
        PreviousPageCommand.RaiseCanExecuteChanged();
        NextPageCommand.RaiseCanExecuteChanged();
    }

    // The query becomes the current one only when the call succeeds, so the chips and the page text always describe
    // the shipments that are shown.
    private Task<bool> LoadAsync(ShipmentQuery query) => RunApiAsync(async () =>
    {
        var (used, page) = await FindAsync(query);
        _query = used;
        HasNext = page.HasNext;
        Shipments.Clear();
        foreach (var shipment in page.Items)
        {
            Shipments.Add(shipment);
        }

        PageText = $"Page {page.Page} of {Math.Max(page.TotalPages, 1)} ({page.TotalCount} in total)";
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

    private async Task OpenAsync(ShipmentResponse? shipment)
    {
        SelectedShipment = null;
        if (shipment is not null)
        {
            var viewModel = new ShipmentDetailsViewModel(_data, _dialogs, shipment);
            await Navigation.PushAsync(new ShipmentDetailsPage(viewModel));
        }
    }
}
