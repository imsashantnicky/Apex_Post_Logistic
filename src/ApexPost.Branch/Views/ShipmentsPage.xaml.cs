using ApexPost.Branch.Converters;
using ApexPost.Branch.Models;
using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels;
using ApexPost.Client;

namespace ApexPost.Branch.Views;

/// <summary>The shipments list with search, status filter and paging.</summary>
public partial class ShipmentsPage : ContentPage
{
    private const string TrackingNumberPrefix = "APX-";

    private readonly IShipmentDataService _data;
    private ShipmentQuery _query = new();

    /// <summary>Loads the page.</summary>
    /// <param name="data">The data service.</param>
    public ShipmentsPage(IShipmentDataService data)
    {
        InitializeComponent();
        _data = data;
        AddChip("All", null);
        foreach (var status in Enum.GetValues<ShipmentStatus>())
        {
            AddChip(StatusToTextConverter.TextOf(status), status);
        }

        MarkChips();
    }

    /// <summary>Loads the current page again, so a new, changed or deleted shipment is up to date.</summary>
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadAsync();
    }

    private void AddChip(string text, ShipmentStatus? status)
    {
        var chip = new Button { Text = text, CommandParameter = status, Margin = new Thickness(0, 0, 8, 8) };
        chip.Clicked += OnChip;
        Chips.Children.Add(chip);
    }

    private void MarkChips()
    {
        foreach (var chip in Chips.Children.OfType<Button>())
        {
            var selected = Equals(chip.CommandParameter, _query.Status);
            chip.Style = (Style)Application.Current!.Resources[selected ? "SelectedChipButton" : "ChipButton"];
        }
    }

    private async void OnChip(object? sender, EventArgs e)
    {
        _query = _query with { Page = 1, Status = (ShipmentStatus?)((Button)sender!).CommandParameter };
        await LoadAsync();
    }

    private async void OnSearch(object? sender, EventArgs e)
    {
        _query = _query with { Page = 1 };
        await LoadAsync();
    }

    private async void OnRetry(object? sender, EventArgs e) => await LoadAsync();

    private async void OnPrevious(object? sender, EventArgs e) => await GoToAsync(_query.Page - 1);

    private async void OnNext(object? sender, EventArgs e) => await GoToAsync(_query.Page + 1);

    private async Task GoToAsync(int page)
    {
        _query = _query with { Page = page };
        await LoadAsync();
    }

    private async void OnNew(object? sender, EventArgs e) => await Navigation.PushAsync(new ShipmentEditPage(new ShipmentEditViewModel(_data)));

    private async void OnSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (List.SelectedItem is ShipmentResponse shipment)
        {
            List.SelectedItem = null;
            await Navigation.PushAsync(new ShipmentDetailsPage(new ShipmentDetailsViewModel(_data, shipment)));
        }
    }

    private async Task LoadAsync()
    {
        Busy.IsRunning = true;
        MessageLabel.Text = string.Empty;
        RetryButton.IsVisible = false;
        try
        {
            Show(await FindAsync(SearchEntry.Text?.Trim() ?? string.Empty));
        }
        catch (ApexApiException exception)
        {
            MessageLabel.Text = exception.Error.Message;
            RetryButton.IsVisible = exception.Error.Kind == ApiErrorKind.Network;
            Show(new PagedResponseOfShipmentResponse { Page = 1 });
        }
        finally
        {
            Busy.IsRunning = false;
        }
    }

    // The API filters by city only. A tracking number is looked up with the call for one shipment instead, which
    // knows no status filter, so the chips go back to All.
    private async Task<PagedResponseOfShipmentResponse> FindAsync(string search)
    {
        var isNumber = search.StartsWith(TrackingNumberPrefix, StringComparison.OrdinalIgnoreCase);
        _query = isNumber ? new ShipmentQuery() : _query with { City = search };
        MarkChips();
        if (!isNumber)
        {
            return await _data.ListShipmentsAsync(_query);
        }

        var shipment = await _data.GetShipmentAsync(search.ToUpperInvariant());
        return new PagedResponseOfShipmentResponse { Items = [shipment], Page = 1, TotalPages = 1, TotalCount = 1 };
    }

    private void Show(PagedResponseOfShipmentResponse page)
    {
        List.ItemsSource = page.Items;
        PageLabel.Text = $"Page {page.Page} of {Math.Max(page.TotalPages, 1)} ({page.TotalCount} in total)";
        PreviousButton.IsEnabled = page.Page > 1;
        NextButton.IsEnabled = page.HasNext;
    }
}
