using System.Windows.Input;

namespace ApexPost.Branch.ViewModels.Base;

/// <summary>A command that runs a method of a view model with the CommandParameter.</summary>
/// <typeparam name="T">The type of the parameter.</typeparam>
/// <param name="execute">What to do.</param>
/// <param name="canExecute">Whether it may run now; null means always.</param>
public class RelayCommand<T>(Action<T?> execute, Func<T?, bool>? canExecute = null) : ICommand
{
    /// <inheritdoc />
    public event EventHandler? CanExecuteChanged;

    /// <inheritdoc />
    public bool CanExecute(object? parameter) => canExecute?.Invoke(Convert(parameter)) ?? true;

    /// <inheritdoc />
    public void Execute(object? parameter)
    {
        if (CanExecute(parameter))
        {
            execute(Convert(parameter));
        }
    }

    /// <summary>Makes the bound control ask <see cref="CanExecute"/> again.</summary>
    public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);

    private static T? Convert(object? parameter) => parameter is T value ? value : default;
}
