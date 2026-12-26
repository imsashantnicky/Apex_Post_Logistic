using ApexPost.Branch.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels.Base;

/// <summary>What every screen needs: a title, the busy state and messages for failed API calls.</summary>
public abstract partial class ViewModelBase : CommunityToolkit.Mvvm.ComponentModel.ObservableObject
{
    private Func<Task>? _failedCall;

    private static Page CurrentPage => Application.Current!.Windows[0].Page!;

    /// <summary>The title of the page.</summary>
    [ObservableProperty]
    public partial string Title { get; protected set; } = string.Empty;

    /// <summary>Whether a call to the API is running.</summary>
    [ObservableProperty]
    public partial bool IsBusy { get; private set; }

    /// <summary>What went wrong, in the words of the user; empty when nothing did.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    public partial string ErrorMessage { get; protected set; } = string.Empty;

    /// <summary>Whether the last call failed because the server could not be reached.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RetryCommand))]
    public partial bool CanRetry { get; private set; }

    /// <summary>Whether there is a message to show.</summary>
    public bool HasError => ErrorMessage.Length > 0;

    /// <summary>
    /// Runs a call to the API with the busy state on and turns an <see cref="ApexApiException"/> into messages. The
    /// service has already chosen the words (403 "You don't have permission", the detail of a 409, and so on) and, when
    /// a session ends with a 401, has raised SessionExpired, which brings the user back to the sign-in page.
    /// </summary>
    /// <param name="call">The call and what follows its success; a retry repeats both.</param>
    protected async Task RunApiAsync(Func<Task> call)
    {
        ArgumentNullException.ThrowIfNull(call);
        if (IsBusy)
        {
            return;
        }

        ShowError(null);
        IsBusy = true;
        try
        {
            await call();
        }
        catch (ApexApiException exception)
        {
            ShowError(exception.Error);
            _failedCall = call;
        }
        catch (Exception)
        {
            ShowUnexpected();
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>
    /// Runs what a command does outside an API call, such as opening a page. A toolkit command would let an exception
    /// end the app, so it becomes a message on this screen instead.
    /// </summary>
    /// <param name="action">What to do.</param>
    protected async Task RunSafelyAsync(Func<Task> action)
    {
        ArgumentNullException.ThrowIfNull(action);
        try
        {
            await action();
        }
        catch (Exception)
        {
            ShowUnexpected();
        }
    }

    /// <summary>Creates a command whose unexpected exceptions become a message on this screen.</summary>
    /// <param name="execute">What to do.</param>
    /// <param name="canExecute">Whether it may run now; null means always.</param>
    protected AsyncRelayCommand CreateCommand(Func<Task> execute, Func<bool>? canExecute = null) =>
        new(execute, _ => ShowUnexpected(), canExecute);

    /// <summary>The same as the other overload, for a command with a CommandParameter.</summary>
    /// <param name="execute">What to do.</param>
    /// <param name="canExecute">Whether it may run now; null means always.</param>
    protected AsyncRelayCommand<T> CreateCommand<T>(Func<T?, Task> execute, Func<T?, bool>? canExecute = null) =>
        new(execute, _ => ShowUnexpected(), canExecute);

    /// <summary>
    /// Called when <see cref="IsBusy"/> changes. A screen refreshes its own commands here, because
    /// NotifyCanExecuteChangedFor can't name the commands of a derived class.
    /// </summary>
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

    /// <summary>Opens pages on top of the current one and returns from them.</summary>
    protected static INavigation Navigation => CurrentPage.Navigation;

    partial void OnIsBusyChanged(bool value) => OnBusyChanged();

    // Repeats the call that could not reach the server. One call is kept, not a command, so the same parameter (page,
    // filter, form) is sent again.
    [RelayCommand(CanExecute = nameof(CanRetry), AllowConcurrentExecutions = false)]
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

    private void ShowUnexpected() => ShowError(ApiError.Of(ApiErrorKind.Unknown));
}
