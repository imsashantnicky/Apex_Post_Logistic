using System.Collections.ObjectModel;
using ApexPost.Branch.Models;
using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels.Base;
using ApexPost.Client;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

/// <summary>One shipment with its scan history.</summary>
public sealed partial class ShipmentDetailsViewModel : ViewModelBase, IQueryAttributable
{
    private readonly IShipmentDataService _data;
    private readonly IDialogService _dialogs;
    private readonly IntakeStore _intakes;
    private string _trackingNumber = string.Empty;

    /// <summary>Creates the view model.</summary>
    /// <param name="data">The data service.</param>
    /// <param name="dialogs">Asks the user before the shipment is deleted.</param>
    /// <param name="intakes">The intakes on this device.</param>
    public ShipmentDetailsViewModel(IShipmentDataService data, IDialogService dialogs, IntakeStore intakes)
    {
        _data = data;
        _dialogs = dialogs;
        _intakes = intakes;
    }

    /// <summary>The shipment as last loaded; null until the API has answered.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsOverview))]
    [NotifyCanExecuteChangedFor(nameof(EditCommand), nameof(DeleteCommand))]
    [NotifyCanExecuteChangedFor(nameof(ReceiveCommand), nameof(LabelCommand))]
    public partial ShipmentResponse? Shipment { get; private set; }

    /// <summary>The latest intake of this parcel on this device; null when there is none.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasIntake), nameof(IntakePhotoPath))]
    public partial IntakeRecord? LatestIntake { get; private set; }

    /// <summary>Whether the parcel was received on this device.</summary>
    public bool HasIntake => LatestIntake is not null;

    /// <summary>Where the photo of the latest intake is; null without a photo.</summary>
    public string? IntakePhotoPath => IntakeStore.PathOf(LatestIntake?.PhotoFile);

    /// <summary>The scans, oldest first.</summary>
    public ObservableCollection<ScanResponse> Scans { get; } = [];

    /// <summary>Which content the header shows: the scan history, or the overview.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsOverview))]
    public partial bool IsScanHistory { get; private set; }

    /// <summary>Whether the overview is shown; not before there is a shipment.</summary>
    public bool IsOverview => !IsScanHistory && IsLoaded;

    private bool IsLoaded => Shipment is not null;

    /// <summary>Receives the tracking number from the URI.</summary>
    /// <param name="query">The query parameters.</param>
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        var trackingNumber = query.ReadText(QueryKeys.TrackingNumber);
        if (trackingNumber.Length > 0)
        {
            Title = _trackingNumber = trackingNumber;
        }
    }

    // Loads the shipment and its scans each time the page appears, so an edit is visible at once.
    [RelayCommand(AllowConcurrentExecutions = false)]
    private Task LoadAsync() => RunApiAsync(async () =>
    {
        Shipment = await _data.GetShipmentAsync(_trackingNumber);
        var scans = await _data.GetScansAsync(_trackingNumber);
        Scans.Clear();
        foreach (var scan in scans)
        {
            Scans.Add(scan);
        }

        LatestIntake = await _intakes.GetLatestAsync(_trackingNumber);
    });

    [RelayCommand]
    private void ShowOverview() => IsScanHistory = false;

    [RelayCommand]
    private void ShowScanHistory() => IsScanHistory = true;

    [RelayCommand(CanExecute = nameof(IsLoaded), AllowConcurrentExecutions = false)]
    private Task ReceiveAsync() => RunSafelyAsync(() => AppRoutes.GoToAsync(AppRoutes.IntakeOf(_trackingNumber)));

    [RelayCommand(CanExecute = nameof(IsLoaded), AllowConcurrentExecutions = false)]
    private Task LabelAsync() => RunSafelyAsync(() => AppRoutes.GoToAsync(AppRoutes.LabelOf(_trackingNumber)));

    // Opens the form, which loads this shipment itself.
    [RelayCommand(CanExecute = nameof(IsLoaded), AllowConcurrentExecutions = false)]
    private Task EditAsync() => RunSafelyAsync(() => AppRoutes.GoToAsync(AppRoutes.EditOf(_trackingNumber)));

    // Deletes the shipment after a confirmation and goes back.
    [RelayCommand(CanExecute = nameof(IsLoaded), AllowConcurrentExecutions = false)]
    private Task DeleteAsync() => RunSafelyAsync(async () =>
    {
        if (await _dialogs.ConfirmAsync("Delete shipment", $"Delete {_trackingNumber}? This can't be undone.", "Delete"))
        {
            await RunApiAsync(async () =>
            {
                await _data.DeleteShipmentAsync(_trackingNumber);
                await AppRoutes.GoToAsync(AppRoutes.Back);
            });
        }
    });
}
