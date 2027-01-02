using ApexPost.Branch.Models;
using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels.Base;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

/// <summary>The dashboard: the numbers of the day and the quick actions.</summary>
public sealed partial class DashboardViewModel : LiveViewModelBase
{
    private readonly IShipmentDataService _data;
    private readonly OutboxService _outbox;
    private readonly SyncService _sync;

    /// <summary>Creates the view model.</summary>
    /// <param name="data">The data service.</param>
    /// <param name="session">Who is signed in.</param>
    /// <param name="outbox">The changes that wait to be sent.</param>
    /// <param name="sync">Sends them.</param>
    public DashboardViewModel(
        IShipmentDataService data,
        SessionContext session,
        OutboxService outbox,
        SyncService sync)
    {
        ArgumentNullException.ThrowIfNull(session);
        _data = data;
        _outbox = outbox;
        _sync = sync;
        Title = "Dashboard";
        Welcome = $"Welcome, {session.User?.UserName}";
    }

    /// <summary>The greeting with the user name.</summary>
    public string Welcome { get; }

    /// <summary>The numbers on the cards.</summary>
    [ObservableProperty]
    public partial DashboardSummary Summary { get; private set; } = new(0, 0, 0, 0);

    /// <summary>The changes that the API doesn't have yet.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasWaiting), nameof(HasProblems), nameof(WaitingReason))]
    public partial OutboxSummary Outbox { get; private set; } = OutboxSummary.Empty;

    /// <summary>Whether changes wait to be sent.</summary>
    public bool HasWaiting => Outbox.Waiting > 0;

    /// <summary>Whether the user has to decide about a change.</summary>
    public bool HasProblems => Outbox.Problems > 0;

    /// <summary>Why the changes still wait, as far as that is known.</summary>
    public string WaitingReason => (_sync.IsOnline, Outbox) switch
    {
        (false, _) => "No connection. They are sent when it returns.",
        (_, { LastError: { } error, NextAttemptAtUtc: { } time }) =>
            $"{error}. Next attempt at {time.ToLocalTime():HH:mm:ss}.",
        _ => string.Empty,
    };

    /// <inheritdoc />
    protected override IDisposable Watch()
    {
        var subscription = _outbox.Watch(() => _ = ShowOutboxAsync());
        _ = ShowOutboxAsync();
        return subscription;
    }

    private Task ShowOutboxAsync() => RunSafelyAsync(async () => Outbox = await _outbox.GetSummaryAsync());

    // Doesn't wait for the time of the next attempt.
    [RelayCommand(AllowConcurrentExecutions = false)]
    private Task SendNowAsync() => RunSafelyAsync(async () =>
    {
        await _sync.SendAsync(isForced: true);
        OnPropertyChanged(nameof(WaitingReason));
    });

    // Loads the numbers when the page appears.
    [RelayCommand(AllowConcurrentExecutions = false)]
    private Task LoadAsync() => RunApiAsync(async () => Summary = await _data.GetDashboardAsync());

    // Loads the numbers again when the user asks for it.
    [RelayCommand(AllowConcurrentExecutions = false)]
    private Task RefreshAsync() => LoadAsync();

    // Opens the page in the CommandParameter on top of the dashboard.
    [RelayCommand(AllowConcurrentExecutions = false)]
    private Task OpenAsync(string route) => RunSafelyAsync(() => AppRoutes.GoToAsync(route));

    // Opens the main page in the CommandParameter.
    [RelayCommand(AllowConcurrentExecutions = false)]
    private Task GoToAsync(string route) => RunSafelyAsync(() => AppRoutes.GoToMainAsync(route));
}
