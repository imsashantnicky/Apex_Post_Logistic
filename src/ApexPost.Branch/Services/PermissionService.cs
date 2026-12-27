namespace ApexPost.Branch.Services;

/// <summary>Asks for a permission at the moment a feature needs it, and explains what a refusal means.</summary>
/// <param name="dialogs">Shows the explanation.</param>
public sealed class PermissionService(IDialogService dialogs)
{
    /// <summary>
    /// Returns at once when the permission is already granted. After a refusal the user can try again, or open the
    /// settings when the device no longer shows the question.
    /// </summary>
    /// <typeparam name="TPermission">The permission, for example <see cref="Permissions.Camera"/>.</typeparam>
    /// <returns>Whether the feature can be used.</returns>
    public async Task<PermissionResult> CheckAndRequestAsync<TPermission>()
        where TPermission : Permissions.BasePermission, new()
    {
        if (IsGranted(await Permissions.CheckStatusAsync<TPermission>()))
        {
            return PermissionResult.Granted;
        }

        while (!IsGranted(await Permissions.RequestAsync<TPermission>()))
        {
            // After a refusal, Android wants an explanation only while it is still willing to ask again.
            if (!Permissions.ShouldShowRationale<TPermission>())
            {
                await OfferSettingsAsync<TPermission>();
                return PermissionResult.DeniedPermanently;
            }

            if (!await dialogs.ConfirmAsync("Permission needed", ReasonFor<TPermission>(), "Try again"))
            {
                return PermissionResult.Denied;
            }
        }

        return PermissionResult.Granted;
    }

    private async Task OfferSettingsAsync<TPermission>()
    {
        var message = $"{ReasonFor<TPermission>()} The permission is blocked. You can allow it in the settings.";
        if (await dialogs.ConfirmAsync("Permission blocked", message, "Open settings"))
        {
            AppInfo.Current.ShowSettingsUI();
        }
    }

    // Restricted is the answer when the user allows only an approximate location, which is still a location.
    private static bool IsGranted(PermissionStatus status) =>
        status is PermissionStatus.Granted or PermissionStatus.Restricted;

    private static string ReasonFor<TPermission>() => typeof(TPermission) == typeof(Permissions.Camera)
        ? "ApexPost Branch needs the camera to scan labels and to take photos of parcels."
        : "ApexPost Branch needs the location to record where a parcel is received and to find the nearest branch.";
}
