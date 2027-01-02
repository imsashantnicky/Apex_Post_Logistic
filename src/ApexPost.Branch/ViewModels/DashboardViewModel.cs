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

    /// <summary>Creates the view model.</summary>
    /// <param name="data">The data service.</param>
    /// <param name="session">Who is signed in.</param>
    /// <param name="outbox">The changes that wait to be sent.</param>
    public DashboardViewModel(IShipmentDataService data, SessionContext session, OutboxService outbox)
    {
        ArgumentNullException.ThrowIfNull(session);
        _data = data;
        _outbox = outbox;
        Title = "Dashboard";
        Welcome = $"Welcome, {session.User?.UserName}";
    }

    /// <summary>The greeting with the user name.</summary>
    public string Welcome { get; }

    /// <summary>The numbers on the cards.</summary>
    [ObservableProperty]
    public partial DashboardSummary Summary { get; private set; } = new(0, 0, 0, 0);

    /// <summary>How many changes the API doesn't have yet.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasWaiting))]
    public partial int WaitingToSend { get; private set; }

    /// <summary>Whether changes wait to be sent.</summary>
    public bool HasWaiting => WaitingToSend > 0;

    /// <inheritdoc />
    protected override IDisposable Watch()
    {
        var subscription = _outbox.Watch(() => _ = CountWaitingAsync());
        _ = CountWaitingAsync();
        return subscription;
    }

    private Task CountWaitingAsync() =>
        RunSafelyAsync(async () => WaitingToSend = await _outbox.CountWaitingAsync());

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
