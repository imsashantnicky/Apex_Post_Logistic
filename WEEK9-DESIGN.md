# ApexPost Branch, Week 9 – design notes

Week 9 extends the branch app of [MAUI-DESIGN.md](MAUI-DESIGN.md).

## Routes

`AppRoutes.cs` holds every route and builds the URIs, and `AppShell` registers the pages. The first four pages are in the
flyout; the others open on top of them.

| Route | Page | Parameters | Who navigates there |
| --- | --- | --- | --- |
| `dashboard` | DashboardPage | None | Flyout, bottom bar; first page after sign-in |
| `shipments` | ShipmentsPage | None | Flyout, bottom bar, dashboard; the form of `newshipment` after Cancel |
| `newshipment` | ShipmentEditPage | None | Flyout, dashboard |
| `settings` | SettingsPage | None | Flyout, bottom bar, dashboard |
| `shipment-details` | ShipmentDetailsPage | `trackingNumber` | Shipments list, scanner (`find`), form after a new shipment |
| `shipment-edit` | ShipmentEditPage | `trackingNumber`, `mode=create` | Details (Edit), shipments list (new), scanner (unknown number) |
| `scanner` | ScannerPage | `purpose`; for `bag` also the object `Bag` | Bottom bar (`find`), intake (`intake`), dispatch bag (`bag`) |
| `intake` | IntakePage | `trackingNumber` | Details; the scanner returns to it with `ScannedValue` |
| `dispatch-bag` | DispatchBagPage | None | Dashboard |
| `bag-summary` | BagSummaryPage | The object `Bag` | Dispatch bag (Close bag) |
| `label` | LabelPage | `trackingNumber` | Details |
| `csv-import` | CsvImportPage | None | Dashboard |
| `branch-finder` | BranchFinderPage | None | Dashboard |
| `day-report` | DayReportPage | None | Dashboard |

A route such as `../shipment-details?…` replaces the current page, so Back does not lead to a scanner or form that is done.

## Passing parameters and objects

- **A number goes in the URI.** The page loads the rest from the API, so it never shows an old copy.
- **An object goes in `ShellNavigationQueryParameters`.** Shell hands it over once and then forgets it. This is used where
  there is no id to load by: the open bag (dispatch bag to scanner), the closed bag (dispatch bag to summary) and the
  scanned number on its way back to the page below.
- **The receiver** is the view model, through `IQueryAttributable`. The names are constants in `QueryKeys.cs`.

```csharp
// DispatchBagViewModel: the summary gets the object itself.
AppRoutes.GoToAsync(
    $"{AppRoutes.Back}/{AppRoutes.BagSummary}",
    new ShellNavigationQueryParameters { [QueryKeys.Bag] = Bag.Close() });
```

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

## Converters and behaviors

| Converter | Turns | Into | Used on |
| --- | --- | --- | --- |
| `UtcToLocalConverter` | A UTC time of the API or an intake | The time on this device | Shipments, details, intake, day report |
| `PhotoPathToImageSourceConverter` | The path of a photo | The image, or a placeholder without a file | Intake, details |
| `CoordinatesToTextConverter` | A location | `28.6315° N, 77.2167° E` | Intake, details, branch finder, day report |
| `MetresToDistanceConverter` | Metres | `850 m` or `2.4 km` | Intake, branch finder |
| `CsvRowStateToColorConverter` | The state of a CSV row | A colour | CSV import |
| `BagCountToColorConverter` | The count and the limit of a bag | Green, orange or red | Dispatch bag, scanner |
| `StatusToColorConverter`, `StatusToTextConverter` | A shipment status | The colour and the words of the badge | Weeks 7–8 |
| `InvertedBoolConverter`, `IsStringNotNullOrWhiteSpaceConverter` | A bool, a text | A bool | From the Toolkit; they replace two own converters |

| Behavior | What it does | Used on |
| --- | --- | --- |
| `TrackingNumberBehavior` | Makes letters upper case, leaves out what doesn't fit `APX-` and 8 digits, marks an incomplete number | Scanner, form |
| `NumericRangeBehavior` | Marks a number outside the range | Weight in the form, bag limit in the settings |
| `EventToCommandBehavior` (Toolkit) | Runs a command for an event without code-behind | `Appearing`, `Disappearing`, `SelectionChanged`, `SearchButtonPressed` |

The two own behaviors share `EntryRuleBehavior`. It sets the visual state `Valid` or `Invalid` on the border around the
field, and the style `FieldBorder` draws it.

## Theme system

- **Two dictionaries,** `LightTheme.xaml` and `DarkTheme.xaml`, have the same keys with different colours. Styles read
  them with `DynamicResource`, so every open page changes at once when the dictionary is swapped.
- **`Services/ThemeService.cs`** swaps them and also sets `UserAppTheme`, which changes the native controls and every
  `AppThemeBinding`.
- **Light, Dark or System** is chosen on the settings page and saved with `Preferences`. With System, the service listens to
  `RequestedThemeChanged` and follows the device while the app is open.
- **Fixed values** such as spaces, widths and corner radii are resource keys in `Styles.xaml`. Some differ per platform with
  `OnPlatform`.
- **The parcel label** stays black on white in both themes.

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
- **Storage on Android 12 and older.** `MediaPicker` asks for it there before it takes a photo, so the manifest declares
  `WRITE_EXTERNAL_STORAGE` up to API 32. Android 13 and later don't ask.
- **Approximate location** counts as granted, because it is still a location.
- **Windows capabilities.** `Package.appxmanifest` declares `webcam` and `location`, but only a packaged (MSIX) app is
  held to them. This app is unpackaged (`WindowsPackageType=None`), so Windows doesn't enforce them. The privacy settings
  of Windows decide instead.

What each use case asks for, and what happens without it:

| Use case | Permission and moment | After a refusal | On Windows |
| --- | --- | --- | --- |
| UC1 scanner | Camera, when the page opens | The number is typed | No live scanning; the number is typed |
| UC2 photo | Camera, on Take photo | The intake is saved without a photo | An image file is chosen when there is no camera |
| UC2 location | Location, on Mark received here | The intake is saved without a location | An estimate, or a message with the reason |
| UC3 dispatch bag | Camera, when the scanner opens | The numbers are typed | The numbers are typed |
| UC4 label | None | – | The same |
| UC5 CSV import | None; the user chooses the file | – | The same, with the file dialog of Windows |
| UC6 branch finder | Location, on Find the nearest branch | The list without distances | An estimate, or the list without distances |
| UC7 day report | None; the user chooses the place | – | The same, with the save dialog of Windows |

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

## UC1: scanner

One page, `scanner?purpose=find|intake|bag`:

| Purpose | After a valid number |
| --- | --- |
| `find` | Asks the API. If the shipment exists, the details replace the scanner. A 404 offers **Create shipment**, with the number filled in |
| `intake` | Asks the API. If the shipment exists, the number returns to the intake page. Otherwise the scanner stays open and says why |
| `bag` | Adds the parcel, shows the new count and stays open for the next one |

- **Permission:** the page asks for the camera when it opens, and creates the camera view only after a yes. After a
  refusal the number can still be typed.
- **Windows:** the library has no live scanning there. The page says so and offers only the field.
- **Same label in view:** the camera reads a label again and again. The page ignores it until it was not read for
  3 seconds. That does not prove that the label was taken away, because the camera can miss it that long. The dispatch
  bag therefore has a rule of its own for counting (see UC3).
- **Refused for an intake:** an unknown number shows "There is no shipment APX-…". Without a connection the page says that
  the number could not be checked and "Can't reach the server"; the same number can be tried again.
- **Other codes:** a code that is not a tracking number is shown as text and refused.
- **Feedback:** green with a tick or red with a cross for 0.6 seconds, with a short or a long vibration on Android.
- **Decode time:** the first code after the page opens shows "Read in … ms", counted from the opening of the page.
- **Handler customisation:** `HandlerCustomisations.CustomiseSearchBar` removes the native line of the SearchBar,
  because the style `FieldBorder` already draws the outline.
- **The bag is passed as an object** (`OpenBag`), because it exists only on this device and the scanner changes it.

## UC2: receive at counter

`intake?trackingNumber=…` opens from the details page. The photo, the notes and the location are optional.

- **Photo:** `MediaPicker` takes it and makes it smaller with `MediaPickerOptions`. The result is copied to `intake/` in
  the app's data folder, and its size is shown. The camera permission is asked when the button is tapped.
- **Location:** "Mark received here" asks for the permission, then waits for one location. The page shows the
  coordinates, the accuracy, the local time and how long it took.
- **Settings:** the photo size, the quality, the days a photo is kept, the accuracy and the timeout are all in
  `Services/IntakeSettings.cs`.
- **Storage** (until Week 9; Week 10 moved the intakes to Couchbase Lite, see MAUI-DESIGN.md section 6):
  `Services/IntakeStore.cs` keeps all intakes in `intake/intakes.json`. It writes a second file and then
  swaps the two, so a crash can't leave half a file. Saving also deletes photos that no intake uses.
- **Old photos:** 30 days after the intake (`IntakeSettings.PhotoRetentionDays`) its photo is deleted, at the start of the
  app and when an intake is saved. The intake stays, and the details page shows the placeholder instead.
- **Details page:** shows the latest intake of the parcel with a thumbnail.
- **Windows:** without a camera the user chooses an image file. The location is an estimate of Windows, which can be
  kilometres off. If there is none, a message says why and the intake can still be saved.
- **Test options (Debug builds only):** "Keep the original too" saves the full-size photo as well and shows both sizes.
  "High accuracy" replaces the accuracy of the settings.

## Gaps in the API

| What the app has | What the API can't do | What the app does |
| --- | --- | --- |
| The photo of an intake | Photo upload isn't supported by the API | The photo stays on this device |
| The intake itself: condition, notes, location | There is no endpoint for intakes | It stays in a JSON file on this device |
| A dispatch bag | There is no endpoint for bags | It is shown in the summary and not stored |
| The branches | There is no endpoint for branches | The app has a fixed list, `Resources/Raw/branches.json` |
| The day report | Intakes are unknown to the API | It covers only the intakes of this device |
| Many shipments from one file | A shipment can be created only one at a time | The import sends one request per row |

## UC3: dispatch bag

The bag page opens `scanner?purpose=bag` and passes the open bag. The scanner stays open, so the clerk scans one parcel
after another. Every number is checked in this order:

| Check | Answer |
| --- | --- |
| Already in the bag | Refused. Counted as a duplicate for the summary when it is certainly a new scan |
| The bag has reached the limit of the settings | Refused. Nothing more is added until the bag is closed |
| Unknown to the API (404) | Refused |
| The API can't be reached | Refused, because the parcel could not be checked |
| None of these | Added, with its city and status |

- **Feedback:** the green or red flash and the vibration of the scanner. The count is green, orange when the bag is
  nearly full and red at the limit (`BagCountToColorConverter`).
- **Counting duplicates:** a parcel that is already in the bag is always refused with the red flash. `ScannerViewModel`
  counts it only when another parcel was scanned or typed since, when the number is typed, or when the scanner was opened
  again. Otherwise the label may never have left the picture. A code that is not a tracking number does not count as
  another parcel.
- **Limit of this rule:** a label that is taken away and shown again straight after is refused but not counted, because
  the camera reports only what it reads. The count can be too low, but a slow camera no longer makes it too high.
- **List:** a `CollectionView` grouped by city, because parcels for the same city travel together, with an `EmptyView`.
- **Close bag:** builds a `DispatchBag` and passes it with `ShellNavigationQueryParameters`. The summary replaces the bag
  page, because nothing can be added to a closed bag.

## UC5: CSV import

The page has three steps: choose a file, look at the preview, import. `samples/shipments.csv` is the example. It has 14
rows: 4 with different mistakes, and one number that already exists in the API.

- **File picker:** Android filters by type, Windows by the extension `.csv`. Everything else is the same on both. Android
  file apps don't agree on the type of a CSV file, so `text/csv`, `text/comma-separated-values`, `text/plain` and
  `application/vnd.ms-excel` are all accepted. Another text file or a real Excel file is refused by its first row.
- **Reading:** `Services/ShipmentCsv.cs`, without a package. A field in quotes may contain commas. The first row must have
  the expected column names. A weight has a decimal point, whatever the language of the device.
- **Preview:** a grouped `CollectionView` with the valid and the invalid rows and the reason of each. The rules are those
  of the API (`Services/ShipmentValidation.cs`), so most mistakes are found before anything is sent.
- **Repeated number:** the first row with a tracking number counts. Every later one is invalid, with the row it repeats,
  even when that first row has another mistake.
- **Maximum:** a file with more than 200 rows (`ShipmentCsv.MaximumRows`) is refused as a whole.
- **Progress:** the view model has only the counts. The page makes "7 of 12 imported" with a `MultiBinding` and "2 refused"
  with a `StringFormat`, and shows "Cancelled." in front of them after a cancel.
- **Import:** one row after the other through the typed client. A 400 or 409 is shown on its row, and the import
  continues with the next one. It stops only when the user cancels, leaves the page, or the session ends.
- **Cancel:** the row that is being sent may already exist on the server. The page says so. Importing it again is safe,
  because the API answers 409 for a number it has.
- **Role:** the API lets only an administrator create shipments. A courier gets "You don't have permission" on every row.

## UC6: branch finder

The page lists the 10 fictional branches of `Resources/Raw/branches.json`. The file is part of the app, so the list also
works without a connection.

- **Location:** asked for only when the user taps "Find the nearest branch", with the accuracy and the timeout of
  `Services/IntakeSettings.cs`, the same as for UC2.
- **Order:** nearest first, by `Location.CalculateDistance`. This is the distance in a straight line, not by road.
- **Accuracy:** shown above the list. On a PC it can be several kilometres, so branches at about the same distance may be
  in the wrong order.
- **No location:** the page says "Location isn't available" with the reason, and shows the list in the order of the file,
  without distances. This covers a refused permission, location switched off, and no answer in time.
- **Details:** a tap on a branch shows its address, coordinates and distance below the list.

## UC7: day report

The page shows today's intakes of this device. "Today" follows the time zone of the device, although the times are stored
in UTC.

- **Summary:** the number of parcels per condition, with a photo and with a location. The list is below it.
- **Export:** `Services/DayReportCsv.cs` writes the rows to a stream, and `FileSaver` of the Toolkit saves it. The user
  chooses the place, so the app needs no storage permission.
- **File:** `ApexPost-day-report-yyyyMMdd.csv` with `time,trackingNumber,condition,location,photo`. The time is local.
  Numbers have a decimal point whatever the language of the device, so the coordinates, which have a comma between them,
  are in quotes.
- **Result:** the page shows the path of the file, or why it was not saved.
- **Limit:** the API has no intakes, so parcels received on another device are not in the report.
