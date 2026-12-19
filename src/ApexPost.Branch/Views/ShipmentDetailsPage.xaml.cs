using System.ComponentModel;
using ApexPost.Branch.ViewModels;

namespace ApexPost.Branch.Views;

/// <summary>One shipment: its fields or its scan history, with Edit and Delete.</summary>
public partial class ShipmentDetailsPage : ContentPage
{
    private readonly ShipmentDetailsViewModel _viewModel;
    private readonly OverviewView _overview = new();
    private readonly ScanHistoryView _scanHistory = new();

    /// <summary>Loads the page.</summary>
    /// <param name="viewModel">The state and behaviour of the page, with the selected shipment.</param>
    public ShipmentDetailsPage(ShipmentDetailsViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
        ShowContent();
        viewModel.PropertyChanged += OnViewModelChanged;
    }

    private void OnViewModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ShipmentDetailsViewModel.IsScanHistory))
        {
            ShowContent();
        }
    }

    // Purely visual: the view model says which content, the page puts that view into the host.
    private void ShowContent() => Host.Content = _viewModel.IsScanHistory ? _scanHistory : _overview;
}
