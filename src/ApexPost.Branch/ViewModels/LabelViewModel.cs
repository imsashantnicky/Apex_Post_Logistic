using ApexPost.Branch.ViewModels.Base;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ApexPost.Branch.ViewModels;

/// <summary>The label of one shipment.</summary>
public sealed partial class LabelViewModel : ViewModelBase, IQueryAttributable
{
    /// <summary>Creates the view model.</summary>
    public LabelViewModel() => Title = "Label";

    /// <summary>The shipment of the label.</summary>
    [ObservableProperty]
    public partial string TrackingNumber { get; private set; } = string.Empty;

    /// <summary>Receives the tracking number from the URI.</summary>
    /// <param name="query">The query parameters.</param>
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.ReadText(QueryKeys.TrackingNumber) is { Length: > 0 } number)
        {
            TrackingNumber = number;
        }
    }
}
