using System.Diagnostics;
using ApexPost.Branch.Models;

namespace ApexPost.Branch.Services;

/// <summary>Asks the device where it is, and turns every way that can fail into a message.</summary>
public static class LocationService
{
    /// <summary>Asks for the current location; the permission must be granted already.</summary>
    /// <param name="accuracy">How exact it must be.</param>
    /// <returns>The location, or the reason there is none.</returns>
    public static async Task<LocationFix> GetAsync(GeolocationAccuracy accuracy)
    {
        var watch = Stopwatch.StartNew();
        LocationFix Failed(string problem) => new(null, watch.ElapsedMilliseconds, problem);
        try
        {
            var request = new GeolocationRequest(accuracy, IntakeSettings.LocationTimeout);
            var location = await Geolocation.Default.GetLocationAsync(request);
            return location is null
                ? Failed("No location was found in time. Try again near a window or outdoors.")
                : new LocationFix(location, watch.ElapsedMilliseconds);
        }
        catch (FeatureNotEnabledException)
        {
            return Failed("Location is switched off on this device.");
        }
        catch (FeatureNotSupportedException)
        {
            return Failed("Location is not available on this device.");
        }
        catch (PermissionException)
        {
            return Failed("Location is not allowed for this app.");
        }
    }
}
