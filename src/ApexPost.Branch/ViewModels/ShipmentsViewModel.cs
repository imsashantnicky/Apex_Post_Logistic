using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using ApexPost.Branch.Converters;
using ApexPost.Branch.Models;
using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels.Base;
using ApexPost.Client;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

/// <summary>The shipments list: search, status filter, paging and opening a shipment.</summary>
public sealed partial class ShipmentsViewModel : LiveViewModelBase
{
    private const string TrackingNumberPrefix = "APX-";

    private readonly IShipmentDataService _data;
    private readonly ShipmentCacheService _saved;
    private ShipmentQuery _query = new();

    /// <summary>Creates the view model.</summary>
    /// <param name="data">The data service.</param>
    /// <param name="saved">The shipments on this device.</param>
    public ShipmentsViewModel(IShipmentDataService data, ShipmentCacheService saved)
    {
        _data = data;
        _saved = saved;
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
        ? $"Page {page.Page} of {Math.Max(page.TotalPages, 1)} ({page.TotalCount} {TotalName})"
        : string.Empty;

    private string TotalName => IsSavedCopy ? "on this device" : "in total";

    /// <summary>Whether there is a page before this one and no call is running.</summary>
    public bool CanGoPrevious => !IsBusy && _query.Page > 1;

    /// <summary>Whether there is a page after this one and no call is running.</summary>
    public bool CanGoNext => !IsBusy && LoadedPage?.HasNext == true;

    // Whether the list was read from this device, because the API has not answered yet or can't be reached.
    private bool IsSavedCopy { get; set; }

    // The page that is shown; the page text and the paging buttons follow from it.
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PageText), nameof(CanGoPrevious), nameof(CanGoNext))]
    [NotifyCanExecuteChangedFor(nameof(PreviousPageCommand), nameof(NextPageCommand))]
    private partial PagedResponseOfShipmentResponse? LoadedPage { get; set; }

    /// <inheritdoc />
    protected override IDisposable Watch() =>
        _saved.Watch(changed => _ = RunSafelyAsync(() => ShowChangesAsync(changed)));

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

    // The shipments on this device come first, and then the answer of the API replaces them. Without a connection they
    // stay. A page that is already shown is not replaced by its saved copy, which has fewer fields.
    private Task LoadPageAsync(ShipmentQuery query) => RunApiAsync(async () =>
    {
        if ((LoadedPage is null || query != _query) && await FindSavedAsync(query) is var (usedOffline, saved))
        {
            Show(usedOffline, saved.Page, saved.UpdatedAtUtc, isSavedCopy: true);
        }

        var (used, page) = await FindAsync(query);
        Show(used, page, DateTime.UtcNow, isSavedCopy: false);
    });

    // The query becomes the current one only together with its shipments, so the chips and the page text always
    // describe what is shown.
    private void Show(ShipmentQuery used, PagedResponseOfShipmentResponse page, DateTime updatedAtUtc, bool isSavedCopy)
    {
        _query = used;
        IsSavedCopy = isSavedCopy;
        UpdatedAtUtc = updatedAtUtc;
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
    }

    // Another part of the app saved or removed shipments. Only the rows on the screen matter.
    private async Task ShowChangesAsync(IReadOnlyList<string> changed)
    {
        foreach (var shown in Shipments.Where(shipment => changed.Contains(shipment.TrackingNumber)).ToList())
        {
            var saved = await _saved.GetAsync(shown.TrackingNumber);
            var index = Shipments.IndexOf(shown);
            if (index < 0)
            {
                // A new page was loaded in the meantime.
                continue;
            }

            if (saved is null || (_query.Status is { } status && saved.Status != status))
            {
                Shipments.RemoveAt(index);
            }
            else if (saved.ApplyTo(shown) is var newer && !ReferenceEquals(newer, shown))
            {
                Shipments[index] = newer;
            }
        }
    }

    // The same search as FindAsync, on this device.
    private async Task<(ShipmentQuery Used, SavedShipments Saved)?> FindSavedAsync(ShipmentQuery query)
    {
        if (!IsTrackingNumber(query.City))
        {
            return await _saved.GetPageAsync(query) is { } page ? (query, page) : null;
        }

        if (await _saved.GetAsync(query.City.ToUpperInvariant()) is not { } shipment)
        {
            return null;
        }

        var found = new PagedResponseOfShipmentResponse { Page = 1, TotalCount = 1, Items = [shipment.ToResponse()] };
        return (query with { Status = null }, new SavedShipments(found, shipment.SavedAtUtc));
    }

    private static bool IsTrackingNumber([NotNullWhen(true)] string? text) =>
        text?.StartsWith(TrackingNumberPrefix, StringComparison.OrdinalIgnoreCase) == true;

    // The API filters by city only. A tracking number is looked up with the call for one shipment instead, which
    // knows no status filter, so the chips go back to All.
    private async Task<(ShipmentQuery Used, PagedResponseOfShipmentResponse Page)> FindAsync(ShipmentQuery query)
    {
        if (!IsTrackingNumber(query.City))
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

    // Opens the details of the selected shipment.
    [RelayCommand(AllowConcurrentExecutions = false)]
    private Task OpenAsync() => RunSafelyAsync(async () =>
    {
        var shipment = SelectedShipment;
        SelectedShipment = null;
        if (shipment is not null)
        {
            await AppRoutes.GoToAsync(AppRoutes.DetailsOf(shipment.TrackingNumber));
        }
    });

    // Opens the form for a new shipment.
    [RelayCommand(AllowConcurrentExecutions = false)]
    private Task NewAsync() => RunSafelyAsync(() => AppRoutes.GoToAsync(AppRoutes.Create()));
}
