using ApexPost.Branch.Models;
using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels.Base;

namespace ApexPost.Branch.ViewModels;

/// <summary>The dashboard: the numbers of the day and the quick actions.</summary>
public sealed class DashboardViewModel : ViewModelBase
{
    private readonly IShipmentDataService _data;

    /// <summary>Creates the view model.</summary>
    /// <param name="data">The data service.</param>
    /// <param name="session">Who is signed in.</param>
    public DashboardViewModel(IShipmentDataService data, SessionContext session)
    {
        ArgumentNullException.ThrowIfNull(session);
        _data = data;
        Title = "Dashboard";
        Welcome = $"Welcome, {session.User?.UserName}";
        LoadCommand = CreateCommand(LoadAsync);
        RefreshCommand = CreateCommand(LoadAsync);
        GoToCommand = CreateCommand<string>(route => AppRoutes.GoToAsync(route!));
    }

    /// <summary>The greeting with the user name.</summary>
    public string Welcome { get; }

    /// <summary>The numbers on the cards.</summary>
    public DashboardSummary Summary
    {
        get;
        private set => SetProperty(ref field, value);
    } = new(0, 0, 0, 0);

    /// <summary>Loads the numbers when the page appears.</summary>
    public AsyncRelayCommand LoadCommand { get; }

    /// <summary>Loads the numbers again when the user asks for it.</summary>
    public AsyncRelayCommand RefreshCommand { get; }

    /// <summary>Opens the route in the CommandParameter.</summary>
    public AsyncRelayCommand<string> GoToCommand { get; }

    private Task LoadAsync() => RunApiAsync(async () => Summary = await _data.GetDashboardAsync());
}
