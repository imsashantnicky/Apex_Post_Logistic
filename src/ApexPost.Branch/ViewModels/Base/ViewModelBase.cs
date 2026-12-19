using ApexPost.Branch.Services;

namespace ApexPost.Branch.ViewModels.Base;

/// <summary>What every screen needs: a title, the busy state and messages for failed API calls.</summary>
public abstract class ViewModelBase : ObservableObject
{
    private Func<Task>? _failedCall;

    /// <summary>Creates the retry command.</summary>
    protected ViewModelBase()
    {
        RetryCommand = new AsyncRelayCommand(RetryAsync, ShowUnexpected, () => CanRetry);
    }

    /// <summary>The title of the page.</summary>
    public string Title
    {
        get;
        protected set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Whether a call to the API is running.</summary>
    public bool IsBusy
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
            {
                OnBusyChanged();
            }
        }
    }

    /// <summary>What went wrong, in the words of the user; empty when nothing did.</summary>
    public string ErrorMessage
    {
        get;
        protected set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(HasError));
            }
        }
    } = string.Empty;

    /// <summary>Whether there is an error message to show.</summary>
    public bool HasError => ErrorMessage.Length > 0;

    /// <summary>Whether the last call failed because the server could not be reached.</summary>
    public bool CanRetry
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
            {
                RetryCommand.RaiseCanExecuteChanged();
            }
        }
    }

    /// <summary>Repeats the call that could not reach the server.</summary>
    public AsyncRelayCommand RetryCommand { get; }

    /// <summary>
    /// Runs a call to the API with the busy state on and turns an <see cref="ApexApiException"/> into messages. The
    /// service has already chosen the words (403 "You don't have permission", the detail of a 409, and so on) and, when
    /// a session ends with a 401, has raised SessionExpired, which brings the user back to the sign-in page.
    /// </summary>
    /// <param name="call">The call and what to do with its answer.</param>
    /// <returns>Whether the call succeeded; false as well when another call is still running.</returns>
    protected async Task<bool> RunApiAsync(Func<Task> call)
    {
        ArgumentNullException.ThrowIfNull(call);
        if (IsBusy)
        {
            return false;
        }

        ShowError(null);
        IsBusy = true;
        try
        {
            await call();
            return true;
        }
        catch (ApexApiException exception)
        {
            ShowError(exception.Error);
            _failedCall = call;
            return false;
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>Creates a command whose unexpected exceptions become a message on this screen.</summary>
    /// <param name="execute">What to do.</param>
    /// <param name="canExecute">Whether it may run now; null means always.</param>
    protected AsyncRelayCommand CreateCommand(Func<Task> execute, Func<bool>? canExecute = null) =>
        new(execute, ShowUnexpected, canExecute);

    /// <summary>The same as the other overload, for a command with a CommandParameter.</summary>
    /// <param name="execute">What to do.</param>
    /// <param name="canExecute">Whether it may run now; null means always.</param>
    protected AsyncRelayCommand<T> CreateCommand<T>(Func<T?, Task> execute, Func<T?, bool>? canExecute = null) =>
        new(execute, ShowUnexpected, canExecute);

    /// <summary>Called when <see cref="IsBusy"/> changes; a form refreshes its commands here.</summary>
    protected virtual void OnBusyChanged()
    {
    }

    /// <summary>
    /// Receives the messages per field of a 400, by the API's field names, and an empty list before every call. Only a
    /// screen with a form overrides it.
    /// </summary>
    /// <param name="errors">One message per field, for example for "Recipient.City".</param>
    protected virtual void ShowFieldErrors(IReadOnlyDictionary<string, string> errors)
    {
    }

    // One call is kept, not a command, so the same parameter (page, filter, form) is sent again.
    private async Task RetryAsync()
    {
        if (_failedCall is { } call)
        {
            await RunApiAsync(call);
        }
    }

    private void ShowError(ApiError? error)
    {
        ErrorMessage = error?.Message ?? string.Empty;
        CanRetry = error?.Kind == ApiErrorKind.Network;
        ShowFieldErrors(error?.FieldErrors ?? ApiError.NoFieldErrors);
    }

    private void ShowUnexpected(Exception exception) => ShowError(ApiError.Of(ApiErrorKind.Unknown));
}
