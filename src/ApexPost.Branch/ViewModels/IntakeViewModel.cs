using ApexPost.Branch.Models;
using ApexPost.Branch.ViewModels.Base;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

/// <summary>Receives one parcel at the counter.</summary>
public sealed partial class IntakeViewModel : ViewModelBase, IQueryAttributable
{
    /// <summary>Creates the view model.</summary>
    public IntakeViewModel() => Title = "Receive at counter";

    /// <summary>The parcel that is received.</summary>
    [ObservableProperty]
    public partial string TrackingNumber { get; private set; } = string.Empty;

    /// <summary>Where the photo of the parcel is on this device; null without a photo.</summary>
    [ObservableProperty]
    public partial string? PhotoPath { get; private set; }

    /// <summary>The conditions to choose from.</summary>
    public IReadOnlyList<IntakeCondition> Conditions { get; } = Enum.GetValues<IntakeCondition>();

    /// <summary>The chosen condition.</summary>
    [ObservableProperty]
    public partial IntakeCondition Condition { get; set; }

    /// <summary>What else there is to say about the parcel; may stay empty.</summary>
    [ObservableProperty]
    public partial string Notes { get; set; } = string.Empty;

    /// <summary>Receives the number from the URI, or from the scanner when it returns.</summary>
    /// <param name="query">The query parameters.</param>
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (query.TryGetValue(QueryKeys.ScannedValue, out var scanned))
        {
            TrackingNumber = (string)scanned;
        }
        else if (query.ReadText(QueryKeys.TrackingNumber) is { Length: > 0 } number)
        {
            TrackingNumber = number;
        }
    }

    [RelayCommand(AllowConcurrentExecutions = false)]
    private Task ScanAsync() => RunSafelyAsync(() => AppRoutes.GoToAsync(AppRoutes.ScanFor(ScanPurpose.Intake)));
}
