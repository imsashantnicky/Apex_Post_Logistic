using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels.Base;
using ApexPost.Client;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApexPost.Branch.ViewModels;

/// <summary>The label of one shipment.</summary>
public sealed partial class LabelViewModel : ViewModelBase, IQueryAttributable
{
    private readonly IShipmentDataService _data;
    private string _trackingNumber = string.Empty;

    /// <summary>Creates the view model.</summary>
    /// <param name="data">The data service.</param>
    public LabelViewModel(IShipmentDataService data)
    {
        _data = data;
        Title = "Label";
    }

    /// <summary>The shipment on the label; null until the API has answered.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsLoaded))]
    public partial ShipmentResponse? Shipment { get; private set; }

    /// <summary>Whether there is a label to show.</summary>
    public bool IsLoaded => Shipment is not null;

    /// <summary>Receives the tracking number from the URI.</summary>
    /// <param name="query">The query parameters.</param>
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.ReadText(QueryKeys.TrackingNumber) is { Length: > 0 } number)
        {
            _trackingNumber = number;
        }
    }

    [RelayCommand(AllowConcurrentExecutions = false)]
    private Task LoadAsync() =>
        RunApiAsync(async () => Shipment = await _data.GetShipmentAsync(_trackingNumber));
}
