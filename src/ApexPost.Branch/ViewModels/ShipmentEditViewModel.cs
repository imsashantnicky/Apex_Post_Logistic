using System.Globalization;
using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels.Base;
using ApexPost.Client;

namespace ApexPost.Branch.ViewModels;

/// <summary>The form for a new shipment and for changing or deleting an existing one.</summary>
public sealed class ShipmentEditViewModel : ViewModelBase
{
    private readonly IShipmentDataService _data;
    private readonly IDialogService _dialogs;
    private ShipmentResponse? _shipment;

    /// <summary>Creates the view model.</summary>
    /// <param name="data">The data service.</param>
    /// <param name="dialogs">Asks the user before the shipment is deleted.</param>
    /// <param name="shipment">The shipment to change, or null for a new one.</param>
    public ShipmentEditViewModel(IShipmentDataService data, IDialogService dialogs, ShipmentResponse? shipment = null)
    {
        _data = data;
        _dialogs = dialogs;
        _shipment = shipment;
        Title = shipment is null ? "New shipment" : $"Edit {shipment.TrackingNumber}";
        SaveCommand = CreateCommand(SaveAsync, () => IsFilled && !IsBusy);
        DeleteCommand = CreateCommand(DeleteAsync);
        CancelCommand = CreateCommand(CloseAsync, () => !IsBusy);
        if (shipment is not null)
        {
            TrackingNumber = shipment.TrackingNumber;
            RecipientName = shipment.Recipient.Name;
            RecipientPhone = shipment.Recipient.Phone;
            RecipientAddress = shipment.Recipient.Address;
            RecipientCity = shipment.Recipient.City;
            WeightKg = shipment.WeightKg.ToString(CultureInfo.CurrentCulture);
            Status = shipment.Status;
        }
    }

    /// <summary>Whether the form is for a new shipment; only then can the tracking number be typed.</summary>
    public bool IsNew => _shipment is null;

    /// <summary>All statuses. The API decides which change is allowed and answers the others with 409.</summary>
    public IReadOnlyList<ShipmentStatus> Statuses { get; } = Enum.GetValues<ShipmentStatus>();

    /// <summary>The chosen status; a new shipment always starts as Created.</summary>
    public ShipmentStatus Status
    {
        get;
        set => SetProperty(ref field, value);
    }

    /// <summary>The ApexPost branches.</summary>
    public IReadOnlyList<string> Branches { get; } =
        ["Central Counter", "Harbour Point", "Airport Terminal", "Northgate", "Westfield", "Old Quay"];

    /// <summary>The chosen branch. It is not saved: a shipment of the API has no branch (MAUI-DESIGN.md).</summary>
    public string? Branch
    {
        get;
        set => SetProperty(ref field, value);
    }

    /// <summary>APX- followed by 8 digits.</summary>
    public string TrackingNumber
    {
        get;
        set
        {
            if (SetProperty(ref field, value ?? string.Empty))
            {
                SaveCommand.RaiseCanExecuteChanged();
            }
        }
    } = string.Empty;

    /// <summary>The API's message about the tracking number.</summary>
    public string? TrackingNumberError
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Who receives the shipment.</summary>
    public string RecipientName
    {
        get;
        set
        {
            if (SetProperty(ref field, value ?? string.Empty))
            {
                SaveCommand.RaiseCanExecuteChanged();
            }
        }
    } = string.Empty;

    /// <summary>The API's message about the name.</summary>
    public string? RecipientNameError
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>The recipient's phone number.</summary>
    public string RecipientPhone
    {
        get;
        set
        {
            if (SetProperty(ref field, value ?? string.Empty))
            {
                SaveCommand.RaiseCanExecuteChanged();
            }
        }
    } = string.Empty;

    /// <summary>The API's message about the phone number.</summary>
    public string? RecipientPhoneError
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>The street address.</summary>
    public string RecipientAddress
    {
        get;
        set
        {
            if (SetProperty(ref field, value ?? string.Empty))
            {
                SaveCommand.RaiseCanExecuteChanged();
            }
        }
    } = string.Empty;

    /// <summary>The API's message about the address.</summary>
    public string? RecipientAddressError
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>The city.</summary>
    public string RecipientCity
    {
        get;
        set
        {
            if (SetProperty(ref field, value ?? string.Empty))
            {
                SaveCommand.RaiseCanExecuteChanged();
            }
        }
    } = string.Empty;

    /// <summary>The API's message about the city.</summary>
    public string? RecipientCityError
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>The weight in kilograms, as typed.</summary>
    public string WeightKg
    {
        get;
        set
        {
            if (SetProperty(ref field, value ?? string.Empty))
            {
                SaveCommand.RaiseCanExecuteChanged();
            }
        }
    } = string.Empty;

    /// <summary>The API's message about the weight.</summary>
    public string? WeightKgError
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Saves the form; possible when every required field is filled and no call is running.</summary>
    public AsyncRelayCommand SaveCommand { get; }

    /// <summary>Deletes the shipment after a confirmation and returns to the list.</summary>
    public AsyncRelayCommand DeleteCommand { get; }

    /// <summary>Leaves the form without saving; not while a save runs, because that closes the form itself.</summary>
    public AsyncRelayCommand CancelCommand { get; }

    private bool IsFilled =>
        new[] { TrackingNumber, RecipientName, RecipientPhone, RecipientAddress, RecipientCity, WeightKg }
            .All(value => !string.IsNullOrWhiteSpace(value));

    /// <inheritdoc />
    protected override void OnBusyChanged()
    {
        SaveCommand.RaiseCanExecuteChanged();
        CancelCommand.RaiseCanExecuteChanged();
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

    // Closing the page belongs to the call, so that a retry closes it as well.
    private Task SaveAsync() => RunApiAsync(async () =>
    {
        if (!double.TryParse(WeightKg, NumberStyles.Float, CultureInfo.CurrentCulture, out var weightKg))
        {
            WeightKgError = "Enter the weight as a number, for example 2.5.";
            return;
        }

        await (_shipment is null ? CreateAsync(weightKg) : UpdateAsync(_shipment, weightKg));
        await CloseAsync();
    });

    private Task<ShipmentResponse> CreateAsync(double weightKg) => _data.CreateShipmentAsync(new CreateShipmentRequest
    {
        TrackingNumber = TrackingNumber.Trim(),
        Recipient = Recipient(),
        WeightKg = weightKg,
    });

    // The API has one call for the details and one for the status, so only what changed is sent. The details go first:
    // once a shipment is Delivered or Failed, the API refuses to change them.
    private async Task UpdateAsync(ShipmentResponse shipment, double weightKg)
    {
        if (HasNewDetails(shipment, weightKg))
        {
            _shipment = await _data.UpdateShipmentAsync(
                shipment.TrackingNumber,
                new UpdateShipmentRequest { Recipient = Recipient(), WeightKg = weightKg });
        }

        if (Status != shipment.Status)
        {
            _shipment = await _data.ChangeStatusAsync(shipment.TrackingNumber, Status);
        }
    }

    // The form is on top of the list or the details page, unless it was opened from the menu. Then there is nothing to
    // return to: it shows the list and is empty when it is opened again.
    private Task CloseAsync()
    {
        if (Navigation.NavigationStack.Count > 1)
        {
            return Navigation.PopAsync();
        }

        TrackingNumber = RecipientName = RecipientPhone = RecipientAddress = RecipientCity = WeightKg = string.Empty;
        Branch = null;
        ShowFieldErrors(ApiError.NoFieldErrors);
        return AppRoutes.GoToAsync(AppRoutes.Shipments);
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

    private async Task DeleteAsync()
    {
        var number = TrackingNumber;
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
