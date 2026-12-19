using ApexPost.Branch.Services;

namespace ApexPost.Branch.Views;

/// <summary>The first page: user name and password.</summary>
public partial class SignInPage : ContentPage
{
    private readonly App _app;
    private readonly IShipmentDataService _data;

    /// <summary>Loads the page.</summary>
    /// <param name="app">Shows the main pages after the sign-in.</param>
    /// <param name="data">The data service.</param>
    /// <param name="message">Why the user is back here, for example "Session expired".</param>
    public SignInPage(App app, IShipmentDataService data, string message = "")
    {
        InitializeComponent();
        (_app, _data) = (app, data);
        MessageLabel.Text = message;
    }

    private bool IsFilled =>
        !string.IsNullOrWhiteSpace(UserNameEntry.Text) && !string.IsNullOrWhiteSpace(PasswordEntry.Text);

    private void OnTextChanged(object? sender, TextChangedEventArgs e) => SignInButton.IsEnabled = IsFilled;

    private void OnUserNameCompleted(object? sender, EventArgs e) => PasswordEntry.Focus();

    private async void OnSignIn(object? sender, EventArgs e)
    {
        if (!IsFilled || Busy.IsRunning)
        {
            return;
        }

        SetBusy(true);
        try
        {
            _app.ShowMain(await _data.SignInAsync(UserNameEntry.Text.Trim(), PasswordEntry.Text));
        }
        catch (ApexApiException exception)
        {
            MessageLabel.Text = exception.Error.Message;
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void SetBusy(bool busy)
    {
        Busy.IsRunning = busy;
        SignInButton.IsEnabled = !busy && IsFilled;
    }
}
