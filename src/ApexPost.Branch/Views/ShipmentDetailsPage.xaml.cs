using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels;
using ApexPost.Client;

namespace ApexPost.Branch.Views;

/// <summary>One shipment: its fields or its scan history, with Edit and Delete.</summary>
public partial class ShipmentDetailsPage : ContentPage
{
    private readonly IShipmentDataService _data;
    private readonly OverviewView _overview = new();
    private readonly ScanHistoryView _scans = new();
    private ShipmentResponse _shipment;

    /// <summary>Loads the page for the shipment that was tapped in the list.</summary>
    /// <param name="data">The data service.</param>
    /// <param name="shipment">The selected shipment.</param>
    public ShipmentDetailsPage(IShipmentDataService data, ShipmentResponse shipment)
    {
        InitializeComponent();
        (_data, _shipment) = (data, shipment);
        BindingContext = _overview.BindingContext = shipment;
        Show(_overview);
    }

    /// <summary>Loads the shipment again, because it may have been edited since.</summary>
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await RunAsync(async () =>
        {
            _shipment = await _data.GetShipmentAsync(_shipment.TrackingNumber);
            _overview.BindingContext = _shipment;
            _scans.BindingContext = await _data.GetScansAsync(_shipment.TrackingNumber);
        });
    }

    private void OnShowOverview(object? sender, EventArgs e) => Show(_overview);

    private void OnShowScans(object? sender, EventArgs e) => Show(_scans);

    private void Show(ContentView view)
    {
        Host.Content = view;
        Mark(OverviewButton, view == _overview);
        Mark(ScansButton, view == _scans);
    }

    private static void Mark(Button button, bool selected) =>
        button.Style = (Style)Application.Current!.Resources[selected ? "PrimaryButton" : "BaseButton"];

    private async void OnEdit(object? sender, EventArgs e) =>
        await Navigation.PushAsync(new ShipmentEditPage(new ShipmentEditViewModel(_data, _shipment)));

    private async void OnDelete(object? sender, EventArgs e)
    {
        var number = _shipment.TrackingNumber;
        if (await DisplayAlertAsync("Delete shipment", $"Delete {number}? This can't be undone.", "Delete", "Cancel"))
        {
            await RunAsync(async () =>
            {
                await _data.DeleteShipmentAsync(number);
                await Navigation.PopAsync();
            });
        }
    }

    private async Task RunAsync(Func<Task> call)
    {
        Busy.IsRunning = true;
        DeleteButton.IsEnabled = false;
        MessageLabel.Text = string.Empty;
        try
        {
            await call();
        }
        catch (ApexApiException exception)
        {
            MessageLabel.Text = exception.Error.Message;
        }
        finally
        {
            Busy.IsRunning = false;
            DeleteButton.IsEnabled = true;
        }
    }
}
