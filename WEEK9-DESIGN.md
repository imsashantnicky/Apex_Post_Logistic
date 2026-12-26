# ApexPost Branch, Week 9 – design notes

Week 9 extends the branch app of [MAUI-DESIGN.md](MAUI-DESIGN.md).

## Toolkit migration: before and after

All view models use the source generators of CommunityToolkit.Mvvm. The hand-written `ObservableObject`,
`RelayCommand` and `AsyncRelayCommand` are deleted; they stay in the Git history (last on `main` at `cb84d98`).

The example is `ViewModels/ShipmentEditViewModel.cs`, the form with a rule for Save. It went from 295 to 225 lines.

**A required field that decides whether Save is possible.** Before, each of the six fields had this setter:

```csharp
public string RecipientName
{
    get;
    set
    {
        if (SetProperty(ref field, value ?? string.Empty))
        {
            SaveCommand.RaiseCanExecuteChanged();
        }
    }
} = string.Empty;
```

After:

```csharp
[ObservableProperty]
[NotifyCanExecuteChangedFor(nameof(SaveCommand))]
public partial string RecipientName { get; set; } = string.Empty;
```

**The Save command.** Before, it was a property that the constructor filled:

```csharp
public AsyncRelayCommand SaveCommand { get; }

SaveCommand = CreateCommand(SaveAsync, () => IsFilled && !IsBusy);   // in the constructor
```

After, the generator creates `SaveCommand` from the method:

```csharp
[RelayCommand(CanExecute = nameof(CanSave), AllowConcurrentExecutions = false)]
private Task SaveAsync() => RunApiAsync(async () => { /* unchanged */ });
```

What to know about the new version:

- **Partial properties, not fields.** `[ObservableProperty]` on a field gives warning MVVMTK0045 on Windows, and every
  warning is an error in this repository.
- **Unexpected exceptions.** The old command caught them; a toolkit command lets them end the app. `RunApiAsync` and
  `RunSafelyAsync` in `ViewModelBase` catch them now and show the same message as before.
- **`IsBusy` is in the base class,** where `[NotifyCanExecuteChangedFor]` can't name the commands of a derived class.
  `ViewModelBase` therefore calls `OnBusyChanged`, and the form refreshes Save and Cancel there.
- **Computed properties** use `[NotifyPropertyChangedFor]`: `HasError` follows `ErrorMessage`, and `PageText`,
  `CanGoPrevious` and `CanGoNext` follow the last answer of the API.

## Permissions and device capabilities

The app asks for a permission when a feature needs it, never at start-up. `Services/PermissionService.cs` does it in one
place:

| Answer | What the user sees | Result |
| --- | --- | --- |
| Allowed | Nothing; the feature starts | `Granted` |
| Refused, Android will ask again | Why it is needed, with **Try again** | `Denied` after Cancel |
| Refused, Android won't ask again | Why it is needed, with **Open settings** | `DeniedPermanently` |

- **How a permanent refusal is recognised.** Android has no direct answer. `ShouldShowRationale` is false right after a
  refusal when Android won't ask again. It is also false when the user closes the very first question without choosing;
  the app then offers the settings too early, and the next attempt asks normally.
- **Approximate location** counts as granted, because it is still a location.
- **Windows capabilities.** `Package.appxmanifest` declares `webcam` and `location`, but only a packaged (MSIX) app is
  held to them. This app is unpackaged (`WindowsPackageType=None`), so Windows doesn't enforce them. The privacy settings
  of Windows decide instead.

`Services/DeviceCapabilities.cs` tells what the device has:

| Capability | Android | Windows |
| --- | --- | --- |
| Scan with the camera | When there is a camera | No: ZXing.Net.Maui has no live scanning there. The number is typed |
| Take a photo | When there is a camera | When a camera is connected |
| Location | When the device has it | Yes, an estimate from the location service of Windows |

## UC4: parcel label

`label?trackingNumber=…` opens from the details page and shows the number, the city, the weight, a QR code and a Code 128
barcode. It is black on white in both themes, because a scanner needs dark bars on a light background and because the
label is meant for paper. It needs no permission and works the same on Windows.

- **QR code:** drawn by `BarcodeGeneratorView` of ZXing.Net.Maui.
- **Code 128:** drawn by `Drawing/Code128.cs` and `Views/Controls/Code128View.cs`, a `GraphicsView`. The library (0.10.4)
  fails on Windows for this format at every size and margin tried, with "Unable to expand length of this stream
  beyond its capacity". The encoder uses only code set B, which is enough for a tracking number.
- **Sharp bars:** the narrowest bar covers whole pixels of the screen, and there is empty space of ten bars on each side.
