using System.Windows.Input;

namespace ApexPost.Branch.ViewModels.Base;

/// <summary>
/// A command that runs an async method of a view model with the CommandParameter. It can't run twice at once, so a
/// double tap can't create two shipments, and an exception goes to the error callback instead of ending the app.
/// </summary>
/// <typeparam name="T">The type of the parameter.</typeparam>
/// <param name="execute">What to do.</param>
/// <param name="onError">Receives an exception that <paramref name="execute"/> didn't handle.</param>
/// <param name="canExecute">Whether it may run now; null means always.</param>
public class AsyncRelayCommand<T>(
    Func<T?, Task> execute,
    Action<Exception> onError,
    Func<T?, bool>? canExecute = null) : ICommand
{
    /// <inheritdoc />
    public event EventHandler? CanExecuteChanged;

    /// <summary>Whether the command is running.</summary>
    public bool IsExecuting { get; private set; }

    /// <inheritdoc />
    public bool CanExecute(object? parameter) =>
        !IsExecuting && (canExecute?.Invoke(Convert(parameter)) ?? true);

    /// <summary>Starts the command. ICommand returns void, so this is the one async void that is needed.</summary>
    /// <param name="parameter">The CommandParameter.</param>
    public async void Execute(object? parameter) => await ExecuteAsync(parameter);

    /// <summary>Runs the command and completes when it is finished; never throws.</summary>
    /// <param name="parameter">The CommandParameter.</param>
    public async Task ExecuteAsync(object? parameter = null)
    {
        if (!CanExecute(parameter))
        {
            return;
        }

        SetExecuting(true);
        try
        {
            await execute(Convert(parameter));
        }
        catch (Exception exception)
        {
            onError(exception);
        }
        finally
        {
            SetExecuting(false);
        }
    }

    /// <summary>Makes the bound control ask <see cref="CanExecute"/> again.</summary>
    public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);

    private static T? Convert(object? parameter) => parameter is T value ? value : default;

    private void SetExecuting(bool executing)
    {
        IsExecuting = executing;
        RaiseCanExecuteChanged();
    }
}
