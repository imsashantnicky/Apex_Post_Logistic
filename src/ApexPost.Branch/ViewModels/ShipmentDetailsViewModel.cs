using System.Collections.ObjectModel;
using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels.Base;
using ApexPost.Branch.Views;
using ApexPost.Client;

namespace ApexPost.Branch.ViewModels;

/// <summary>One shipment with its scan history.</summary>
public sealed class ShipmentDetailsViewModel : ViewModelBase
{
    private readonly IShipmentDataService _data;
    private readonly IDialogService _dialogs;

    /// <summary>Creates the view model.</summary>
    /// <param name="data">The data service.</param>
    /// <param name="dialogs">Asks the user before the shipment is deleted.</param>
    /// <param name="shipment">The shipment that was tapped in the list.</param>
    public ShipmentDetailsViewModel(IShipmentDataService data, IDialogService dialogs, ShipmentResponse shipment)
    {
        ArgumentNullException.ThrowIfNull(shipment);
        _data = data;
        _dialogs = dialogs;
        Shipment = shipment;
        Title = shipment.TrackingNumber;
        LoadCommand = CreateCommand(LoadAsync);
        ShowOverviewCommand = new RelayCommand(() => IsScanHistory = false);
        ShowScanHistoryCommand = new RelayCommand(() => IsScanHistory = true);
        EditCommand = CreateCommand(
            () => Navigation.PushAsync(
                new ShipmentEditPage(new ShipmentEditViewModel(_data, _dialogs, Shipment))));
        DeleteCommand = CreateCommand(DeleteAsync);
    }

    /// <summary>The shipment as last loaded.</summary>
    public ShipmentResponse Shipment
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>The scans, oldest first.</summary>
    public ObservableCollection<ScanResponse> Scans { get; } = [];

    /// <summary>Which content the header shows: the scan history, or the overview.</summary>
    public bool IsScanHistory
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Loads the shipment and its scans each time the page appears, so an edit is visible at once.</summary>
    public AsyncRelayCommand LoadCommand { get; }

    /// <summary>Shows the fields of the shipment.</summary>
    public RelayCommand ShowOverviewCommand { get; }

    /// <summary>Shows the scans.</summary>
    public RelayCommand ShowScanHistoryCommand { get; }

    /// <summary>Opens the form with this shipment.</summary>
    public AsyncRelayCommand EditCommand { get; }

    /// <summary>Deletes the shipment after a confirmation and returns to the list.</summary>
    public AsyncRelayCommand DeleteCommand { get; }

    private Task LoadAsync() => RunApiAsync(async () =>
    {
        Shipment = await _data.GetShipmentAsync(Shipment.TrackingNumber);
        var scans = await _data.GetScansAsync(Shipment.TrackingNumber);
        Scans.Clear();
        foreach (var scan in scans)
        {
            Scans.Add(scan);
        }
    });

    private async Task DeleteAsync()
    {
        var number = Shipment.TrackingNumber;
        if (await _dialogs.ConfirmAsync("Delete shipment", $"Delete {number}? This can't be undone.", "Delete"))
        {
            await RunApiAsync(async () =>
            {
                await _data.DeleteShipmentAsync(number);
                await Navigation.PopToRootAsync();
            });
        }
    }
}
