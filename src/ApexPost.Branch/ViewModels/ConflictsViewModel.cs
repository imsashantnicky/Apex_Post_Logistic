using ApexPost.Branch.Models;
using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels.Base;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

/// <summary>The changes that the API did not accept, each with the choice between the two versions.</summary>
public sealed partial class ConflictsViewModel : LiveViewModelBase
{
    private readonly OutboxService _outbox;

    /// <summary>Creates the view model.</summary>
    /// <param name="outbox">The changes of this device.</param>
    public ConflictsViewModel(OutboxService outbox)
    {
        _outbox = outbox;
        Title = "Conflicts";
    }

    /// <summary>The changes, the oldest first.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<OutboxProblem> Problems { get; private set; } = [];

    /// <inheritdoc />
    protected override IDisposable Watch()
    {
        var subscription = _outbox.Watch(() => _ = ShowProblemsAsync());
        _ = ShowProblemsAsync();
        return subscription;
    }

    private Task ShowProblemsAsync() => RunSafelyAsync(async () =>
        Problems = [.. (await _outbox.GetProblemsAsync()).Select(entry => new OutboxProblem(entry))]);

    // The version of the server counts; the change of this device is given up.
    [RelayCommand(AllowConcurrentExecutions = false)]
    private Task DiscardAsync(OutboxProblem problem) => RunApiAsync(() => _outbox.DiscardAsync(problem.Entry));

    // When the server refuses it again, it comes back to this list with the new answer.
    [RelayCommand(AllowConcurrentExecutions = false)]
    private Task SendAgainAsync(OutboxProblem problem) => RunApiAsync(() => _outbox.SendAgainAsync(problem.Entry));
}
