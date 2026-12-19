namespace ApexPost.Branch.Views;

/// <summary>The theme switch, the API address in use and sign-out.</summary>
public partial class SettingsPage : ContentPage
{
    private readonly App _app;

    /// <summary>Loads the page.</summary>
    /// <param name="app">Holds the theme and the session.</param>
    public SettingsPage(App app)
    {
        ArgumentNullException.ThrowIfNull(app);
        InitializeComponent();
        _app = app;
        UserLabel.Text = app.User?.UserName;
        DarkSwitch.IsToggled = app.Theme.IsDark;
    }

    private void OnDarkToggled(object? sender, ToggledEventArgs e)
    {
        if (e.Value != _app.Theme.IsDark)
        {
            _app.Theme.Apply(e.Value);
        }
    }

    private void OnSignOut(object? sender, EventArgs e) => _app.SignOut();
}
