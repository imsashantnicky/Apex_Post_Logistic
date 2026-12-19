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
        SignInCommand = CreateCommand(SignInAsync, () => IsFilled);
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

    /// <summary>Signs in; possible when both fields are filled.</summary>
    public AsyncRelayCommand SignInCommand { get; }

    private bool IsFilled => !string.IsNullOrWhiteSpace(UserName) && !string.IsNullOrWhiteSpace(Password);

    private Task SignInAsync() => RunApiAsync(async () =>
    {
        await _data.SignInAsync(UserName.Trim(), Password);
        SignedIn?.Invoke(this, EventArgs.Empty);
    });
}
