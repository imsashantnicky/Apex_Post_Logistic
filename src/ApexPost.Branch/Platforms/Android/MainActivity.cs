using Android.App;
using Android.Content.PM;
using Android.OS;

namespace ApexPost.Branch;

/// <summary>Android entry activity.</summary>
[Activity(
    Theme = "@style/Maui.SplashTheme",
    MainLauncher = true,
    LaunchMode = LaunchMode.SingleTop,
    ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode
        | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
    /// <inheritdoc />
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        // Couchbase Lite needs the Android context before the first window opens the database.
        Couchbase.Lite.Support.Droid.Activate(this);
        base.OnCreate(savedInstanceState);
    }
}
