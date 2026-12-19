using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

/// <summary>The numbers of the day and the quick actions.</summary>
public partial class DashboardPage : ContentPage
{
    private readonly App _app;
    private readonly IShipmentDataService _data;

    /// <summary>Loads the page.</summary>
    /// <param name="app">Holds the theme and the session.</param>
    /// <param name="data">The data service.</param>
    public DashboardPage(App app, IShipmentDataService data)
    {
        ArgumentNullException.ThrowIfNull(app);
        InitializeComponent();
        (_app, _data) = (app, data);
        WelcomeLabel.Text = $"Welcome, {app.User?.UserName}";
    }

    /// <summary>Loads the numbers each time the page is shown.</summary>
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        Busy.IsRunning = true;
        RetryButton.IsVisible = false;
        MessageLabel.Text = string.Empty;
        try
        {
            var summary = await _data.GetDashboardAsync();
            TodayCard.Value = summary.ShipmentsToday;
            InTransitCard.Value = summary.InTransit;
            DeliveredCard.Value = summary.Delivered;
            FailedCard.Value = summary.Failed;
        }
        catch (ApexApiException exception)
        {
            MessageLabel.Text = exception.Error.Message;
            RetryButton.IsVisible = true;
        }
        finally
        {
            Busy.IsRunning = false;
        }
    }

    private async void OnRetry(object? sender, EventArgs e) => await LoadAsync();

    private async void OnNew(object? sender, EventArgs e) => await Navigation.PushAsync(new ShipmentEditPage(new ShipmentEditViewModel(_data)));

    private async void OnShipments(object? sender, EventArgs e) =>
        await Navigation.PushAsync(new ShipmentsPage(new ShipmentsViewModel(_data)));

    private async void OnSettings(object? sender, EventArgs e) => await Navigation.PushAsync(new SettingsPage(_app));
}
