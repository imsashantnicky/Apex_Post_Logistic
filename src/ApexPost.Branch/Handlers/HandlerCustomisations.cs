using Microsoft.Maui.Handlers;
using Microsoft.Maui.Platform;

namespace ApexPost.Branch.Handlers;

/// <summary>
/// Changes to the native controls that MAUI properties can't make. A handler connects a MAUI control to its native
/// view, and its mapper runs one action per property. AppendToMapping adds an action after MAUI's own, so it runs for
/// every Entry, SearchBar and Button, and again whenever that property changes (for example with the theme).
/// </summary>
public static class HandlerCustomisations
{
#if WINDOWS
    private const double CornerRadius = 6;
#endif

    /// <summary>Adds the customisations; called once, before the first control is created.</summary>
    public static void Apply()
    {
        CustomiseEntry();
        CustomiseSearchBar();
        CustomiseButton();
#if ANDROID
        KeepButtonTextOnOneLine();
        CustomiseRadioButton();
#endif
#if WINDOWS
        CustomiseWindow();
#endif
    }

    private static void CustomiseEntry() =>
        EntryHandler.Mapper.AppendToMapping(nameof(IView.Background), (handler, _) =>
        {
#if ANDROID
            // The EditText underline is part of its background, so a transparent tint hides it.
            handler.PlatformView.BackgroundTintList =
                Android.Content.Res.ColorStateList.ValueOf(Android.Graphics.Color.Transparent);
#elif WINDOWS
            // No box around the TextBox at rest; WinUI still draws its line while the field has the focus.
            handler.PlatformView.BorderThickness = new Microsoft.UI.Xaml.Thickness(0);
            handler.PlatformView.CornerRadius = new Microsoft.UI.Xaml.CornerRadius(CornerRadius);
#endif
        });

    // The outline around a field is drawn by the style FieldBorder, so the native one would be a second line.
    private static void CustomiseSearchBar() =>
        SearchBarHandler.Mapper.AppendToMapping(nameof(IView.Background), (handler, _) =>
        {
#if ANDROID
            // The line under the text belongs to this part of the native SearchView.
            handler.PlatformView.FindViewById(Resource.Id.search_plate)
                ?.SetBackgroundColor(Android.Graphics.Color.Transparent);
#elif WINDOWS
            handler.PlatformView.BorderThickness = new Microsoft.UI.Xaml.Thickness(0);
            handler.PlatformView.CornerRadius = new Microsoft.UI.Xaml.CornerRadius(CornerRadius);
#endif
        });

#if ANDROID
    // MAUI rounds the width of a button to whole pixels. When it is rounded down, Android would wrap the last word or
    // letter to a second line that is hidden, for example "Impor" on the CSV page.
    private static void KeepButtonTextOnOneLine() =>
        ButtonHandler.Mapper.AppendToMapping(Button.LineBreakModeProperty.PropertyName, (handler, _) =>
            handler.PlatformView.SetHorizontallyScrolling(true));

    // The native circle keeps the colours of the light theme, so on a dark page it can hardly be seen. It gets the
    // colour of the text, and the brand colour when it is chosen. Runs again when the theme changes the text colour.
    private static void CustomiseRadioButton() =>
        RadioButtonHandler.Mapper.AppendToMapping(nameof(ITextStyle.TextColor), (handler, radioButton) =>
        {
            if (handler.PlatformView is Android.Widget.RadioButton native
                && radioButton.TextColor is { } text
                && Application.Current?.Resources["Brand"] is Color brand)
            {
                native.ButtonTintList = new Android.Content.Res.ColorStateList(
                    [[Android.Resource.Attribute.StateChecked], []],
                    [brand.ToPlatform(), text.ToPlatform()]);
            }
        });
#endif

    private static void CustomiseButton() =>
        ButtonHandler.Mapper.AppendToMapping(nameof(IButtonStroke.CornerRadius), (handler, button) =>
        {
#if ANDROID
            // The animator raises the native button and draws a shadow; the app's buttons are flat.
            handler.PlatformView.StateListAnimator = null;
#elif WINDOWS
            // As round as the fields, except for the chips, which ask for more.
            handler.PlatformView.CornerRadius =
                new Microsoft.UI.Xaml.CornerRadius(Math.Max(OwnRadiusOf(button), CornerRadius));
#endif
        });

#if WINDOWS
    // After sign-out the title bar keeps a gap where the menu button of the Shell was. The window behind it has the
    // brand colour, so the gap can't be seen; pages cover the rest of the window.
    private static void CustomiseWindow() =>
        WindowHandler.Mapper.AppendToMapping(nameof(IWindow.Content), (handler, _) =>
        {
            if (handler.PlatformView.Content is Microsoft.UI.Xaml.Controls.Panel root
                && Application.Current?.Resources["Brand"] is Color brand)
            {
                root.Background = brand.ToPlatform();
            }
        });

    private static double OwnRadiusOf(IButton button) => (button as IButtonStroke)?.CornerRadius ?? 0;
#endif
}
