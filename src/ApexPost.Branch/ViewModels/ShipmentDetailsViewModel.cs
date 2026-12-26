using System.Collections.ObjectModel;
using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels.Base;
using ApexPost.Branch.Views;
using ApexPost.Client;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

/// <summary>One shipment with its scan history.</summary>
public sealed partial class ShipmentDetailsViewModel : ViewModelBase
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
    }

    /// <summary>The shipment as last loaded.</summary>
    [ObservableProperty]
    public partial ShipmentResponse Shipment { get; private set; }

    /// <summary>The scans, oldest first.</summary>
    public ObservableCollection<ScanResponse> Scans { get; } = [];

    /// <summary>Which content the header shows: the scan history, or the overview.</summary>
    [ObservableProperty]
    public partial bool IsScanHistory { get; private set; }

    // Loads the shipment and its scans each time the page appears, so an edit is visible at once.
    [RelayCommand(AllowConcurrentExecutions = false)]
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

    [RelayCommand]
    private void ShowOverview() => IsScanHistory = false;

    [RelayCommand]
    private void ShowScanHistory() => IsScanHistory = true;

    // Opens the form with this shipment.
    [RelayCommand(AllowConcurrentExecutions = false)]
    private Task EditAsync() => RunSafelyAsync(
        () => Navigation.PushAsync(new ShipmentEditPage(new ShipmentEditViewModel(_data, _dialogs, Shipment))));

    // Deletes the shipment after a confirmation and returns to the list.
    [RelayCommand(AllowConcurrentExecutions = false)]
    private Task DeleteAsync() => RunSafelyAsync(async () =>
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
    });
}
