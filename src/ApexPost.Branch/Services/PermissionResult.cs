namespace ApexPost.Branch.Services;

/// <summary>The answer of the user, or of the device, to a permission request.</summary>
public enum PermissionResult
{
    /// <summary>The feature can be used.</summary>
    Granted = 1,

    /// <summary>Refused for now; the device shows the question again the next time.</summary>
    Denied = 2,

    /// <summary>Refused for good; only the settings of the device can change it.</summary>
    DeniedPermanently = 3,
}
