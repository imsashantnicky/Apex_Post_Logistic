using ZXing.Net.Maui;

namespace ApexPost.Branch.Services;

/// <summary>
/// What this device can do. A view model asks here first, and shows "Not available on this device" with another way
/// to do the same instead of starting something that fails.
/// </summary>
public static class DeviceCapabilities
{
    /// <summary>Whether the camera can read barcodes live. The library can't do that on Windows.</summary>
    public static bool HasCameraScanner => BarcodeScanning.IsSupported;

    /// <summary>
    /// Whether the device can give a location. A Windows PC has no GPS, but its location service gives an estimate.
    /// </summary>
    public static bool HasGps =>
#if ANDROID
        HasFeature(Android.Content.PM.PackageManager.FeatureLocation);
#else
        true;
#endif

    /// <summary>Whether there is a camera to take a photo with.</summary>
    /// <returns>True when a camera is present.</returns>
    public static async Task<bool> HasCameraAsync()
    {
#if WINDOWS
        // MediaPicker always says yes on Windows, also on a PC without a camera.
        var cameras = await Windows.Devices.Enumeration.DeviceInformation.FindAllAsync(
            Windows.Devices.Enumeration.DeviceClass.VideoCapture);
        return cameras.Count > 0;
#else
        return await Task.FromResult(MediaPicker.Default.IsCaptureSupported);
#endif
    }

#if ANDROID
    private static bool HasFeature(string feature) =>
        Platform.AppContext.PackageManager?.HasSystemFeature(feature) == true;
#endif
}
