namespace ApexPost.Branch.ViewModels.Base;

/// <summary>A command that runs a method of a view model without a parameter.</summary>
/// <param name="execute">What to do.</param>
/// <param name="canExecute">Whether it may run now; null means always.</param>
public sealed class RelayCommand(Action execute, Func<bool>? canExecute = null)
    : RelayCommand<object>(_ => execute(), canExecute is null ? null : _ => canExecute());
