using ApexPost.Branch.Handlers;
using CommunityToolkit.Maui;
using ZXing.Net.Maui.Controls;

namespace ApexPost.Branch;

/// <summary>Builds the MAUI app for both platforms.</summary>
public static class MauiProgram
{
    /// <summary>Customises the native controls and registers the application, its services and its fonts.</summary>
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .UseMauiCommunityToolkit()
            .UseBarcodeReader()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        // After UseMauiApp, which registers MAUI's own actions and would replace the ones of the app.
        HandlerCustomisations.Apply();
        builder.Services.AddBranchServices();
        return builder.Build();
    }
}
