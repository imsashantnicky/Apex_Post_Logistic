using System.Globalization;
using ApexPost.Branch.Services;
using ApexPost.Client;

namespace ApexPost.Branch.Views;

/// <summary>The form for a new shipment and for changing or deleting an existing one.</summary>
public partial class ShipmentEditPage : ContentPage
{
    private readonly IShipmentDataService _data;
    private readonly ShipmentResponse? _shipment;

    /// <summary>Loads the form.</summary>
    /// <param name="data">The data service.</param>
    /// <param name="shipment">The shipment to change, or null for a new one.</param>
    public ShipmentEditPage(IShipmentDataService data, ShipmentResponse? shipment = null)
    {
        InitializeComponent();
        (_data, _shipment) = (data, shipment);
        Title = shipment is null ? "New shipment" : $"Edit {shipment.TrackingNumber}";

        // A new shipment always starts as Created, so there is nothing to choose or to delete yet.
        StatusPicker.ItemsSource = Enum.GetValues<ShipmentStatus>();
        StatusPicker.SelectedItem = shipment?.Status ?? ShipmentStatus.Created;
        StatusPicker.IsEnabled = DeleteButton.IsVisible = shipment is not null;
        TrackingNumberEntry.IsEnabled = shipment is null;
        if (shipment is not null)
        {
            TrackingNumberEntry.Text = shipment.TrackingNumber;
            NameEntry.Text = shipment.Recipient.Name;
            PhoneEntry.Text = shipment.Recipient.Phone;
            AddressEntry.Text = shipment.Recipient.Address;
            CityEntry.Text = shipment.Recipient.City;
            WeightEntry.Text = shipment.WeightKg.ToString(CultureInfo.CurrentCulture);
        }
    }

    private async void OnSave(object? sender, EventArgs e)
    {
        ShowErrors(new ApiError(ApiErrorKind.Unknown, string.Empty));
        if (!double.TryParse(WeightEntry.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out var weightKg))
        {
            WeightError.Text = "Enter the weight as a number, for example 2.5.";
            return;
        }

        await RunAsync(() => SaveAsync(weightKg), () => Navigation.PopAsync());
    }

    private async Task SaveAsync(double weightKg)
    {
        var recipient = new RecipientRequest
        {
            Name = NameEntry.Text ?? string.Empty,
            Phone = PhoneEntry.Text ?? string.Empty,
            Address = AddressEntry.Text ?? string.Empty,
            City = CityEntry.Text ?? string.Empty,
        };
        if (_shipment is null)
        {
            await _data.CreateShipmentAsync(new CreateShipmentRequest
            {
                TrackingNumber = TrackingNumberEntry.Text ?? string.Empty,
                Recipient = recipient,
                WeightKg = weightKg,
            });
            return;
        }

        // Details first: once a shipment is Delivered or Failed, the API refuses to change them.
        await _data.UpdateShipmentAsync(
            _shipment.TrackingNumber,
            new UpdateShipmentRequest { Recipient = recipient, WeightKg = weightKg });
        if (StatusPicker.SelectedItem is ShipmentStatus status && status != _shipment.Status)
        {
            await _data.ChangeStatusAsync(_shipment.TrackingNumber, status);
        }
    }

    private async void OnCancel(object? sender, EventArgs e) => await Navigation.PopAsync();

    private async void OnDelete(object? sender, EventArgs e)
    {
        var number = _shipment!.TrackingNumber;
        if (await DisplayAlertAsync("Delete shipment", $"Delete {number}? This can't be undone.", "Delete", "Cancel"))
        {
            await RunAsync(() => _data.DeleteShipmentAsync(number), () => Navigation.PopToRootAsync());
        }
    }

    private async Task RunAsync(Func<Task> call, Func<Task> leave)
    {
        SetBusy(true);
        try
        {
            await call();
            await leave();
        }
        catch (ApexApiException exception)
        {
            ShowErrors(exception.Error);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void ShowErrors(ApiError error)
    {
        MessageLabel.Text = error.Message;
        TrackingNumberError.Text = error.FieldErrors.GetValueOrDefault("TrackingNumber");
        NameError.Text = error.FieldErrors.GetValueOrDefault("Recipient.Name");
        PhoneError.Text = error.FieldErrors.GetValueOrDefault("Recipient.Phone");
        AddressError.Text = error.FieldErrors.GetValueOrDefault("Recipient.Address");
        CityError.Text = error.FieldErrors.GetValueOrDefault("Recipient.City");
        WeightError.Text = error.FieldErrors.GetValueOrDefault("WeightKg");
    }

    private void SetBusy(bool busy)
    {
        Busy.IsRunning = busy;
        SaveButton.IsEnabled = DeleteButton.IsEnabled = !busy;
    }
}
