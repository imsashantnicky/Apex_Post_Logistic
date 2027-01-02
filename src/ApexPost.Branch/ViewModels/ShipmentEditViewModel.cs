using System.Globalization;
using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels.Base;
using ApexPost.Client;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

/// <summary>The form for a new shipment and for changing or deleting an existing one.</summary>
public sealed partial class ShipmentEditViewModel : ViewModelBase, IQueryAttributable
{
    private readonly IShipmentDataService _data;
    private readonly ShipmentCacheService _saved;
    private readonly OutboxService _outbox;
    private readonly IDialogService _dialogs;
    private ShipmentResponse? _shipment;
    private bool _isOnTop;

    /// <summary>Creates the view model.</summary>
    /// <param name="data">The data service.</param>
    /// <param name="saved">The shipments on this device.</param>
    /// <param name="outbox">Saves and sends a new shipment and a new status.</param>
    /// <param name="dialogs">Asks the user before the shipment is deleted.</param>
    public ShipmentEditViewModel(
        IShipmentDataService data,
        ShipmentCacheService saved,
        OutboxService outbox,
        IDialogService dialogs)
    {
        _data = data;
        _saved = saved;
        _outbox = outbox;
        _dialogs = dialogs;
        Title = "New shipment";
    }

    /// <summary>Whether the form is for a new shipment; only then can the tracking number be typed.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    public partial bool IsNew { get; private set; } = true;

    /// <summary>
    /// Whether the recipient and the weight can be changed. Not without a connection, because this device doesn't keep
    /// them, and not while another change of the shipment waits, because that would be in conflict with it.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsStatusOnly))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    public partial bool CanEditDetails { get; private set; } = true;

    /// <summary>Whether only the status can be changed.</summary>
    public bool IsStatusOnly => !CanEditDetails;

    /// <summary>All statuses. The API decides which change is allowed and answers the others with 409.</summary>
    public IReadOnlyList<ShipmentStatus> Statuses { get; } = Enum.GetValues<ShipmentStatus>();

    /// <summary>The chosen status; a new shipment always starts as Created.</summary>
    [ObservableProperty]
    public partial ShipmentStatus Status { get; set; }

    /// <summary>The ApexPost branches.</summary>
    public IReadOnlyList<string> Branches { get; } =
        ["Central Counter", "Harbour Point", "Airport Terminal", "Northgate", "Westfield", "Old Quay"];

    /// <summary>The chosen branch. It is not saved: a shipment of the API has no branch (MAUI-DESIGN.md).</summary>
    [ObservableProperty]
    public partial string? Branch { get; set; }

    /// <summary>APX- followed by 8 digits.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    public partial string TrackingNumber { get; set; } = string.Empty;

    /// <summary>The API's message about the tracking number.</summary>
    [ObservableProperty]
    public partial string? TrackingNumberError { get; private set; }

    /// <summary>Who receives the shipment.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    public partial string RecipientName { get; set; } = string.Empty;

    /// <summary>The API's message about the name.</summary>
    [ObservableProperty]
    public partial string? RecipientNameError { get; private set; }

    /// <summary>The recipient's phone number.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    public partial string RecipientPhone { get; set; } = string.Empty;

    /// <summary>The API's message about the phone number.</summary>
    [ObservableProperty]
    public partial string? RecipientPhoneError { get; private set; }

    /// <summary>The street address.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    public partial string RecipientAddress { get; set; } = string.Empty;

    /// <summary>The API's message about the address.</summary>
    [ObservableProperty]
    public partial string? RecipientAddressError { get; private set; }

    /// <summary>The city.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    public partial string RecipientCity { get; set; } = string.Empty;

    /// <summary>The API's message about the city.</summary>
    [ObservableProperty]
    public partial string? RecipientCityError { get; private set; }

    /// <summary>The weight in kilograms, as typed.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    public partial string WeightKg { get; set; } = string.Empty;

    /// <summary>The API's message about the weight.</summary>
    [ObservableProperty]
    public partial string? WeightKgError { get; private set; }

    // Every required field is filled and no call is running.
    private bool CanSave =>
        !IsBusy
        && (IsNew || _shipment is not null)
        && (IsStatusOnly
            || new[] { TrackingNumber, RecipientName, RecipientPhone, RecipientAddress, RecipientCity, WeightKg }
                .All(value => !string.IsNullOrWhiteSpace(value)));

    // Not while a save runs, because that closes the form itself.
    private bool CanCancel => !IsBusy;

    /// <summary>
    /// Receives the shipment to change, or the number to fill in for a new one. The form in the menu gets neither.
    /// </summary>
    /// <param name="query">The query parameters.</param>
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (query.Count == 0)
        {
            return;
        }

        _isOnTop = true;
        IsNew = query.ReadText(QueryKeys.Mode) == QueryKeys.CreateMode;
        TrackingNumber = query.ReadText(QueryKeys.TrackingNumber);
        Title = IsNew ? "New shipment" : $"Edit {TrackingNumber}";
    }

    /// <inheritdoc />
    protected override void OnBusyChanged()
    {
        SaveCommand.NotifyCanExecuteChanged();
        CancelCommand.NotifyCanExecuteChanged();
    }

    /// <inheritdoc />
    protected override void ShowFieldErrors(IReadOnlyDictionary<string, string> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);
        TrackingNumberError = errors.GetValueOrDefault("TrackingNumber");
        RecipientNameError = errors.GetValueOrDefault("Recipient.Name");
        RecipientPhoneError = errors.GetValueOrDefault("Recipient.Phone");
        RecipientAddressError = errors.GetValueOrDefault("Recipient.Address");
        RecipientCityError = errors.GetValueOrDefault("Recipient.City");
        WeightKgError = errors.GetValueOrDefault("WeightKg");
    }

    // Fills the form when the page appears. Only once, so nothing that was typed is lost.
    [RelayCommand(AllowConcurrentExecutions = false)]
    private Task LoadAsync() => IsNew || _shipment is not null ? Task.CompletedTask : RunApiAsync(async () =>
    {
        _shipment = await FindAsync();
        RecipientName = _shipment.Recipient.Name;
        RecipientPhone = _shipment.Recipient.Phone ?? string.Empty;
        RecipientAddress = _shipment.Recipient.Address ?? string.Empty;
        RecipientCity = _shipment.Recipient.City;
        WeightKg = _shipment.WeightKg.ToString(CultureInfo.CurrentCulture);
        Status = _shipment.Status;
    });

    // Without a connection the copy on this device is enough to change the status.
    private async Task<ShipmentResponse> FindAsync()
    {
        try
        {
            CanEditDetails = !await _outbox.HasChangesAsync(TrackingNumber);
            return await _data.GetShipmentAsync(TrackingNumber);
        }
        catch (ApexApiException exception) when (exception.Error.Kind == ApiErrorKind.Network)
        {
            if (await _saved.GetAsync(TrackingNumber) is not { } saved)
            {
                throw;
            }

            CanEditDetails = false;
            return saved.ToResponse();
        }
    }

    // Closing the page belongs to the call, so that a retry closes it as well.
    [RelayCommand(CanExecute = nameof(CanSave), AllowConcurrentExecutions = false)]
    private Task SaveAsync() => RunApiAsync(async () =>
    {
        if (IsStatusOnly)
        {
            await SaveStatusAsync(_shipment!);
            return;
        }

        if (!double.TryParse(WeightKg, NumberStyles.Float, CultureInfo.CurrentCulture, out var weightKg))
        {
            WeightKgError = "Enter the weight as a number, for example 2.5.";
            return;
        }

        if (_shipment is null)
        {
            var number = TrackingNumber.Trim();
            await _outbox.CreateShipmentAsync(
                new CreateShipmentRequest { TrackingNumber = number, Recipient = Recipient(), WeightKg = weightKg });
            await ShowCreatedAsync(number);
        }
        else
        {
            await UpdateAsync(_shipment, weightKg);
        }
    });

    // The API has one call for the details and one for the status, so only what changed is sent. The details go first:
    // once a shipment is Delivered or Failed, the API refuses to change them.
    private async Task UpdateAsync(ShipmentResponse shipment, double weightKg)
    {
        if (HasNewDetails(shipment, weightKg))
        {
            shipment = _shipment = await _data.UpdateShipmentAsync(
                shipment.TrackingNumber,
                new UpdateShipmentRequest { Recipient = Recipient(), WeightKg = weightKg });
        }

        await SaveStatusAsync(shipment);
    }

    // Goes back, or to the conflict when someone else changed the shipment in the meantime.
    private async Task SaveStatusAsync(ShipmentResponse shipment)
    {
        var isSaved = Status == shipment.Status || await _outbox.ChangeStatusAsync(shipment, Status);
        await AppRoutes.GoToAsync(isSaved ? AppRoutes.Back : $"{AppRoutes.Back}/{AppRoutes.Conflicts}");
    }

    // Leaves the form without saving. The form in the menu has no page below it, so it shows the list.
    [RelayCommand(CanExecute = nameof(CanCancel), AllowConcurrentExecutions = false)]
    private Task CancelAsync() => RunSafelyAsync(() =>
    {
        if (_isOnTop)
        {
            return AppRoutes.GoToAsync(AppRoutes.Back);
        }

        Clear();
        return AppRoutes.GoToMainAsync(AppRoutes.Shipments);
    });

    // The details replace the form, so Back doesn't return to a form that is already saved.
    private Task ShowCreatedAsync(string trackingNumber)
    {
        var details = AppRoutes.DetailsOf(trackingNumber);
        if (_isOnTop)
        {
            return AppRoutes.GoToAsync($"{AppRoutes.Back}/{details}");
        }

        Clear();
        return AppRoutes.GoToMainAsync($"{AppRoutes.Shipments}/{details}");
    }

    // Shell keeps the form in the menu, so it is emptied for the next shipment.
    private void Clear()
    {
        TrackingNumber = RecipientName = RecipientPhone = RecipientAddress = RecipientCity = WeightKg = string.Empty;
        Branch = null;
        ShowFieldErrors(ApiError.NoFieldErrors);
    }

    private bool HasNewDetails(ShipmentResponse shipment, double weightKg) =>
        RecipientName != shipment.Recipient.Name
        || RecipientPhone != shipment.Recipient.Phone
        || RecipientAddress != shipment.Recipient.Address
        || RecipientCity != shipment.Recipient.City
        || weightKg != shipment.WeightKg;

    private RecipientRequest Recipient() => new()
    {
        Name = RecipientName.Trim(),
        Phone = RecipientPhone.Trim(),
        Address = RecipientAddress.Trim(),
        City = RecipientCity.Trim(),
    };

    // Deletes the shipment after a confirmation and goes back past the details.
    [RelayCommand(AllowConcurrentExecutions = false)]
    private Task DeleteAsync() => RunSafelyAsync(async () =>
    {
        var number = TrackingNumber;
        if (await _dialogs.ConfirmAsync("Delete shipment", $"Delete {number}? This can't be undone.", "Delete"))
        {
            await RunApiAsync(async () =>
            {
                await _data.DeleteShipmentAsync(number);
                await AppRoutes.GoToAsync($"{AppRoutes.Back}/{AppRoutes.Back}");
            });
        }
    });
}
