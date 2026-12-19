using Android.App;
using Android.Runtime;

namespace ApexPost.Branch;

/// <summary>
/// Android application object; it builds the MAUI app. Only Debug builds use the network security configuration that
/// allows plain HTTP to the emulator's host address; a Release build keeps Android's default and refuses cleartext.
/// </summary>
/// <param name="handle">Native handle.</param>
/// <param name="ownership">Handle ownership.</param>
#if DEBUG
[Application(NetworkSecurityConfig = "@xml/network_security_config")]
#else
[Application]
#endif
public class MainApplication(IntPtr handle, JniHandleOwnership ownership) : MauiApplication(handle, ownership)
{
    /// <inheritdoc />
    protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
}
