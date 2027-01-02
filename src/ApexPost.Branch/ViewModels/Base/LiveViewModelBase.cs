using System.Diagnostics;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels.Base;

/// <summary>A screen that follows the database while it is open. The page runs the two commands.</summary>
public abstract partial class LiveViewModelBase : ViewModelBase
{
    private IDisposable? _subscription;

    /// <summary>Starts to follow the changes this screen shows.</summary>
    /// <returns>Dispose it to stop.</returns>
    protected abstract IDisposable Watch();

    // When the page appears. Without live changes the page still works, so a failure is only traced.
    [RelayCommand]
    private void StartWatching()
    {
        try
        {
            _subscription ??= Watch();
        }
        catch (Exception exception)
        {
            Trace.TraceWarning($"The screen doesn't follow changes: {exception.GetType().Name}");
        }
    }

    // When the page closes or another one covers it.
    [RelayCommand]
    private void StopWatching()
    {
        _subscription?.Dispose();
        _subscription = null;
    }
}
