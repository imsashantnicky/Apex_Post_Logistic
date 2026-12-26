using ApexPost.Branch.Models;
using ApexPost.Branch.ViewModels.Base;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ApexPost.Branch.ViewModels;

/// <summary>The summary of a closed dispatch bag.</summary>
public sealed partial class BagSummaryViewModel : ViewModelBase, IQueryAttributable
{
    /// <summary>Creates the view model.</summary>
    public BagSummaryViewModel() => Title = "Bag summary";

    /// <summary>The closed bag; null until Shell has passed it.</summary>
    [ObservableProperty]
    public partial DispatchBag? Bag { get; private set; }

    /// <summary>Receives the bag as an object.</summary>
    /// <param name="query">The query parameters.</param>
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (query.TryGetValue(QueryKeys.Bag, out var bag))
        {
            Bag = (DispatchBag)bag;
        }
    }
}
