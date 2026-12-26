using System.ComponentModel;
using ApexPost.Branch.Services;
using ApexPost.Branch.ViewModels;
using ZXing.Net.Maui;
using ZXing.Net.Maui.Controls;

namespace ApexPost.Branch.Views;

/// <summary>Reads a tracking number for the page that opened it.</summary>
public partial class ScannerPage : ContentPage
{
    private readonly ScannerViewModel _viewModel = new(AppServices.Data, AppServices.Permissions);

    /// <summary>Loads the page.</summary>
    public ScannerPage()
    {
        InitializeComponent();
        BindingContext = _viewModel;
        _viewModel.PropertyChanged += OnViewModelChanged;
    }

    // The camera view starts the camera as soon as it exists, so it is created only after the permission is given.
    // It is never created on Windows, where the library has no camera.
    private void OnViewModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(ScannerViewModel.IsCameraOn) || !_viewModel.IsCameraOn)
        {
            return;
        }

        var camera = new CameraBarcodeReaderView
        {
            Options = new BarcodeReaderOptions
            {
                Formats = BarcodeFormat.QrCode | BarcodeFormat.Code128,
                AutoRotate = true,
            },
        };
        camera.SetBinding(
            CameraBarcodeReaderView.IsTorchOnProperty,
            Binding.Create(static (ScannerViewModel viewModel) => viewModel.IsTorchOn, BindingMode.OneWay));
        camera.BarcodesDetected += OnBarcodesDetected;
        CameraArea.Insert(0, camera);
    }

    // The library raises this on its own thread.
    private void OnBarcodesDetected(object? sender, BarcodeDetectionEventArgs e)
    {
        if (e.Results.FirstOrDefault()?.Value is { Length: > 0 } code)
        {
            Dispatcher.Dispatch(() => _viewModel.ReadCodeCommand.Execute(code));
        }
    }
}
