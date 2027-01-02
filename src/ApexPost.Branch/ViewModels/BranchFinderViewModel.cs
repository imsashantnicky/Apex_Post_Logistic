using ApexPost.Branch.Models;
using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels.Base;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

/// <summary>Lists the branches, the nearest first once the location of the device is known.</summary>
/// <param name="permissions">Asks for the location.</param>
/// <param name="branches">The branches saved on this device.</param>
public sealed partial class BranchFinderViewModel(PermissionService permissions, BranchService branches)
    : ViewModelBase
{
    private const double MetresPerKilometre = 1000;

    private const string NoLocation = "Location isn't available.";

    private IReadOnlyList<BranchOffice> _offices = [];

    /// <summary>The branches in the order they are shown.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<BranchDistance> Branches { get; private set; } = [];

    /// <summary>The branch that was tapped.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasDetails))]
    public partial BranchDistance? Details { get; private set; }

    /// <summary>Whether a branch was tapped.</summary>
    public bool HasDetails => Details is not null;

    /// <summary>How exact the location is, in metres; null without a location.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasAccuracy))]
    public partial double? Accuracy { get; private set; }

    /// <summary>Whether the accuracy is known.</summary>
    public bool HasAccuracy => Accuracy is not null;

    /// <summary>How the list is sorted, or why it is not.</summary>
    [ObservableProperty]
    public partial string Status { get; private set; } = string.Empty;

    // The page can appear again, for example after the settings of the device. The sorted list stays then.
    [RelayCommand(AllowConcurrentExecutions = false)]
    private Task LoadAsync() => RunSafelyAsync(async () =>
    {
        if (_offices.Count == 0)
        {
            var saved = await branches.LoadAsync();
            _offices = saved.Offices;
            UpdatedAtUtc = saved.UpdatedAtUtc;
            ShowUnsorted(string.Empty);
        }
    });

    [RelayCommand(AllowConcurrentExecutions = false)]
    private Task FindNearestAsync() => RunSafelyAsync(async () =>
    {
        if (!DeviceCapabilities.HasGps)
        {
            ShowUnsorted(NoLocation);
            return;
        }

        if (await permissions.CheckAndRequestAsync<Permissions.LocationWhenInUse>() != PermissionResult.Granted)
        {
            ShowUnsorted($"{NoLocation} It is not allowed for this app.");
            return;
        }

        var fix = await LocationService.GetAsync(IntakeSettings.LocationAccuracy);
        if (fix.Location is { } here)
        {
            ShowNearestFirst(here);
        }
        else
        {
            ShowUnsorted($"{NoLocation} {fix.Problem}");
        }
    });

    [RelayCommand]
    private void ShowDetails(BranchDistance? branch) => Details = branch;

    private void ShowNearestFirst(Location here)
    {
        Show(_offices
            .Select(office => new BranchDistance(office, MetresBetween(here, office.Location)))
            .OrderBy(branch => branch.Metres));
        Accuracy = here.Accuracy;
        Status = "Nearest branch first. Distances are in a straight line.";
    }

    // Also after an earlier success, so no old distance stays on the screen.
    private void ShowUnsorted(string status)
    {
        Show(_offices.Select(office => new BranchDistance(office, null)));
        Accuracy = null;
        Status = status;
    }

    private void Show(IEnumerable<BranchDistance> branches)
    {
        Details = null;
        Branches = [.. branches];
    }

    private static double MetresBetween(Location from, Location to) =>
        Location.CalculateDistance(from, to, DistanceUnits.Kilometers) * MetresPerKilometre;
}
