using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels.Base;

namespace ApexPost.Branch.ViewModels;

/// <summary>The sign-in page: user name, password and the sign-in call.</summary>
public sealed class SignInViewModel : ViewModelBase
{
    private readonly IShipmentDataService _data;

    /// <summary>Creates the view model.</summary>
    /// <param name="data">The data service.</param>
    /// <param name="message">Why the user is back here, for example "Session expired".</param>
    public SignInViewModel(IShipmentDataService data, string message = "")
    {
        _data = data;
        SignInCommand = CreateCommand(SignInAsync, () => IsFilled && !IsBusy);
#if DEBUG
        SignInAsTestCourierCommand = CreateCommand(() => SignInWithAsync(() => _data.SignInAsTestCourierAsync()));
#endif
        ErrorMessage = message;
    }

    /// <summary>Raised after a successful sign-in; the app then shows the main pages.</summary>
    public event EventHandler? SignedIn;

    /// <summary>The user name.</summary>
    public string UserName
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
            {
                SignInCommand.RaiseCanExecuteChanged();
            }
        }
    } = string.Empty;

    /// <summary>The password; sent once and not stored anywhere else.</summary>
    public string Password
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
            {
                SignInCommand.RaiseCanExecuteChanged();
            }
        }
    } = string.Empty;

    /// <summary>Signs in; possible when both fields are filled and no call is running.</summary>
    public AsyncRelayCommand SignInCommand { get; }

    /// <summary>
    /// Signs in as courier CR-101, to show what happens without permission. Null in a Release build; the property stays
    /// there because the compiled binding of the page needs it.
    /// </summary>
    public AsyncRelayCommand? SignInAsTestCourierCommand { get; }

    private bool IsFilled => !string.IsNullOrWhiteSpace(UserName) && !string.IsNullOrWhiteSpace(Password);

    /// <inheritdoc />
    protected override void OnBusyChanged() => SignInCommand.RaiseCanExecuteChanged();

    private Task<bool> SignInAsync() => SignInWithAsync(() => _data.SignInAsync(UserName.Trim(), Password));

    private Task<bool> SignInWithAsync(Func<Task> signInAsync) => RunApiAsync(async () =>
    {
        await signInAsync();
        SignedIn?.Invoke(this, EventArgs.Empty);
    });
}
