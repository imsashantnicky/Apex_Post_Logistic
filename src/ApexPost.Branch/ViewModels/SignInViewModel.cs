using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels.Base;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

/// <summary>The sign-in page: user name, password and the sign-in call.</summary>
public sealed partial class SignInViewModel : ViewModelBase
{
    private readonly IShipmentDataService _data;

    /// <summary>Creates the view model.</summary>
    /// <param name="data">The data service.</param>
    /// <param name="message">Why the user is back here, for example "Session expired".</param>
    public SignInViewModel(IShipmentDataService data, string message = "")
    {
        _data = data;
        ErrorMessage = message;
    }

    /// <summary>Raised after a successful sign-in; the app then shows the main pages.</summary>
    public event EventHandler? SignedIn;

    /// <summary>The user name.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SignInCommand))]
    public partial string UserName { get; set; } = string.Empty;

    /// <summary>The password; sent once and not stored anywhere else.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SignInCommand))]
    public partial string Password { get; set; } = string.Empty;

#if !DEBUG
    /// <summary>Null in a Release build; it exists because the compiled binding of the page needs it.</summary>
    public IAsyncRelayCommand? SignInAsTestCourierCommand { get; }

#endif
    // Possible when both fields are filled and no call is running.
    private bool CanSignIn =>
        !IsBusy && !string.IsNullOrWhiteSpace(UserName) && !string.IsNullOrWhiteSpace(Password);

    /// <inheritdoc />
    protected override void OnBusyChanged() => SignInCommand.NotifyCanExecuteChanged();

    [RelayCommand(CanExecute = nameof(CanSignIn), AllowConcurrentExecutions = false)]
    private Task SignInAsync() => SignInWithAsync(() => _data.SignInAsync(UserName.Trim(), Password));

#if DEBUG
    // Signs in as courier CR-101, to show what happens without permission.
    [RelayCommand(AllowConcurrentExecutions = false)]
    private Task SignInAsTestCourierAsync() => SignInWithAsync(() => _data.SignInAsTestCourierAsync());

#endif
    private Task SignInWithAsync(Func<Task> signInAsync) => RunApiAsync(async () =>
    {
        await signInAsync();
        SignedIn?.Invoke(this, EventArgs.Empty);
    });
}
