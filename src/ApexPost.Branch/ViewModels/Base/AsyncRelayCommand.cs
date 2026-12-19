namespace ApexPost.Branch.ViewModels.Base;

/// <summary>A command that runs an async method of a view model without a parameter.</summary>
/// <param name="execute">What to do.</param>
/// <param name="onError">Receives an exception that <paramref name="execute"/> didn't handle.</param>
/// <param name="canExecute">Whether it may run now; null means always.</param>
public sealed class AsyncRelayCommand(Func<Task> execute, Action<Exception> onError, Func<bool>? canExecute = null)
    : AsyncRelayCommand<object>(_ => execute(), onError, canExecute is null ? null : _ => canExecute());
