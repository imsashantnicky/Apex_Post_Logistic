# ApexPost Branch – design notes

The branch staff app: `src/ApexPost.Branch`, .NET MAUI for Android and Windows, on the ApexPost API v2. Staff sign in,
see the numbers of the day, and search, create, edit and delete shipments. How to run it is in the
[README](README.md#weeks-78--apexpost-branch-app); the screenshots are in [docs/week7-8](docs/week7-8/README.md).

## 1. Project structure

One project builds both apps. `ApexPost.Client`, the typed client of Week 4, is the only back-end project it references.

| Folder or file | Content |
| --- | --- |
| `App.xaml`, `App.xaml.cs` | Loads the resources and shows the sign-in page or the Shell |
| `AppShell.xaml`, `AppRoutes.cs` | The flyout with the four main pages, and their route names |
| `Views/` | The pages, and the two contents of the details page (`OverviewView`, `ScanHistoryView`) |
| `Views/Controls/` | `StatusBadge`, `StatCard`, `BottomBar`, and `AppearingBehavior`, which loads a page when it appears |
| `ViewModels/`, `ViewModels/Base/` | One view model per page; `ObservableObject`, the relay commands and `ViewModelBase` |
| `Services/` | `IShipmentDataService` with its two versions, the session, the theme and the error mapping |
| `Data/` | Week 10: `CouchbaseDatabase`, and one repository per collection (section 6) |
| `ServiceRegistration.cs` | Week 10: registers the database, the repositories and the services |
| `Models/` | `ShipmentQuery`, `DashboardSummary`, `UserSession`; shipments and scans use the DTOs of the typed client |
| `Converters/`, `MarkupExtensions/` | Value converters and the `StatusColor` extension |
| `Handlers/` | `HandlerCustomisations`, the changes to native controls |
| `Resources/` | Styles, themes, fonts, icon, splash screen and logo |
| `Platforms/Android`, `Platforms/Windows` | What only one platform needs: the API address (`ApiSettings.Android.cs`, `ApiSettings.Windows.cs`) and the Android network security file |
| `DebugActions.cs` | Whether the two test actions are visible (section 8) |

**Platform code without `#if`.** `Services/ApiSettings.cs` is a `static partial class` with the shared part
(`BaseUri`, which the data service uses). Each platform adds its `BaseAddress` constant in its own file:
`Platforms/Android/ApiSettings.Android.cs` (`http://localhost:5310`, through `adb reverse`) and `Platforms/Windows/ApiSettings.Windows.cs`
(`https://localhost:7310`). MAUI's multi-targeting compiles each `Platforms/` folder only for its own target, so the
Android build never sees the Windows address and the other way round. The settings page shows the address with
`{x:Static services:ApiSettings.BaseAddress}`.

Until Week 9 `App.xaml.cs` created the services with `new`. Since Week 10 `MauiProgram` registers them as singletons in
MAUI's container (`ServiceRegistration.cs`), because the database has to exist once and be shared. View models still get
their services through the constructor. Shell creates the pages without parameters, so a page takes them from
`AppServices`.

## 2. What a handler is

A MAUI control such as `Entry` only describes a text box: its text, colour and font. A **handler** connects it to a real
control of the platform.

```mermaid
flowchart LR
    Entry["Entry (MAUI control)"] --> Handler["EntryHandler"]
    Handler --> Android["Android: AppCompatEditText"]
    Handler --> Windows["Windows: WinUI TextBox"]
```

- The app and its XAML only know `Entry`. The user sees and uses the native control, so typing, selection and
  accessibility work as in any other app on that platform.
- `EntryHandler` creates the native control and exposes it as `PlatformView`.
- Its **mapper** is a list with one action per property. When `Entry.Text` changes, the action for `Text` sets the
  text of the native control.
- The app can add its own action to the mapper. That changes a native detail MAUI has no property for, without a new
  control class. Section 5 lists these changes.

## 3. XAML decisions

**XamlC.** XAML can be read as text while the app runs, or compiled to IL when it is built. Compiled XAML shows a
wrong type or property name as a build error instead of a crash, pages open faster because nothing is parsed at run
time, and the app is smaller because it carries no XAML text. .NET 10 doesn't check XAML in a Debug build by default,
so the project file sets `Inflator="XamlC"` for every XAML file: a Debug build now checks the XAML, and a Release
build compiles it.

**Resources.** `App.xaml` merges four dictionaries: `Colors` (fixed colours), `Converters`, the theme, and `Styles`.
`Converters` comes before `Styles`, because a style uses a converter and a `StaticResource` must already exist.

**Styles.** Base styles such as `BaseButton`, `BaseLabel` and `BaseBorder` hold what all variants share.
`PrimaryButton`, `DangerButton`, `ChipButton`, `CardBorder` and others extend them with `BasedOn`. Pages name a style
and don't repeat colours or sizes.

**Themes.** `LightTheme.xaml` and `DarkTheme.xaml` have the same keys. `ThemeService` replaces one dictionary with the
other while the app runs. Everything that uses a theme colour reads it with `DynamicResource`, so it changes at once.

### Markup extensions, with a worked example of each

| Extension | Example from the app | File | What it does there |
| --- | --- | --- | --- |
| `StaticResource` | `Style="{StaticResource PrimaryButton}"` | `Views/ShipmentEditPage.xaml` | Looks the style up once; styles, brand colours and converters never change while the app runs |
| `DynamicResource` | `Color="{DynamicResource Accent}"` on the `ActivityIndicator` | `Views/ShipmentsPage.xaml` | Keeps listening to the key, so the colour changes at once when `ThemeService` swaps light and dark |
| `Binding` with `Converter` | `BackgroundColor="{Binding Status, Source={x:Reference Root}, Converter={StaticResource StatusToColor}}"` | `Views/Controls/StatusBadge.xaml` | Turns the `ShipmentStatus` enum into the badge colour; `x:Reference Root` binds to the control's own property instead of the view model |
| `Binding` with `StringFormat` | `Text="{Binding Shipment.WeightKg, Mode=OneWay, StringFormat='{0:F2} kg'}"` | `Views/OverviewView.xaml` | Shows `2.5` as `2.50 kg` without a property for the text in the view model |
| `Binding` with `Mode` | `Text="{Binding RecipientName, Mode=TwoWay}"` on an `Entry`; `Mode=OneWay` on read-only labels | `Views/ShipmentEditPage.xaml` | Inputs write back to the view model; labels only read |
| `RelativeSource` | `SelectionChangedCommandParameter="{Binding SelectedItem, Source={RelativeSource Self}}"` | `Views/ShipmentsPage.xaml` | Passes the tapped shipment to `OpenCommand` |
| `x:Static` | `CommandParameter="{x:Static app:AppRoutes.NewShipment}"` and `Text="{x:Static services:ApiSettings.BaseAddress}"` | `Views/DashboardPage.xaml`, `Views/SettingsPage.xaml` | Reads a C# constant, so a route or the API address is written once, in `AppRoutes.cs` or the platform part of `ApiSettings` |
| `OnPlatform` | `CornerRadius="{OnPlatform Android=24, WinUI=4}"` on `BaseButton` | `Resources/Styles/Styles.xaml` | Round, touch-sized buttons on Android; flatter, smaller ones on Windows |
| `OnIdiom` | `ColumnDefinitions="{OnIdiom Phone='110,*', Desktop='180,*', Default='110,*'}"`, and `Span="{OnIdiom Phone=1, Desktop=2, Default=1}"` | `Views/OverviewView.xaml`, `Views/SettingsPage.xaml`, `Views/ShipmentEditPage.xaml`; `Views/ShipmentsPage.xaml` | A wider label column in the label/value grids on a desktop, and two columns in the shipments list |
| `ext:StatusColor` (our own) | `BarColor="{ext:StatusColor InTransit}"` on a stat card | `Views/DashboardPage.xaml` | The colour of one fixed status, from the same table as the badge |

**How `{ext:StatusColor}` is written** (`MarkupExtensions/StatusColorExtension.cs`):

```csharp
[ContentProperty(nameof(Status))]
[AcceptEmptyServiceProvider]
public sealed class StatusColorExtension : IMarkupExtension<Color>
{
    public ShipmentStatus Status { get; set; }

    public Color ProvideValue(IServiceProvider serviceProvider) => StatusToColorConverter.ColorOf(Status);

    object IMarkupExtension.ProvideValue(IServiceProvider serviceProvider) => ProvideValue(serviceProvider);
}
```

- `IMarkupExtension<Color>` says the result is a `Color`, so XamlC can check that it fits the property it is set on.
- `[ContentProperty(nameof(Status))]` lets XAML write `{ext:StatusColor InTransit}` instead of
  `{ext:StatusColor Status=InTransit}`.
- `Status` is the enum of the typed client, so a misspelled status is a build error. A `StaticResource` key is only
  checked when the page loads.
- `[AcceptEmptyServiceProvider]` tells XamlC that the extension needs no services, so it can call it with none.
- The colour comes from `StatusToColorConverter.ColorOf`, the same table the badge's converter uses, so a card and a
  badge of the same status always match.

## 4. Layout of each screen

Every layout is chosen for what the screen shows. A `ScrollView` is used only around content of a fixed size (the
details overview and the forms); never around a `CollectionView`, which scrolls by itself and would otherwise create
every row at once.

| Screen | Layouts used and why |
| --- | --- |
| Sign-in | A `ScrollView` with a `VerticalStackLayout` in the middle, at most 440 wide: a short form read from top to bottom that stays reachable when the keyboard is open. The user name, password, error, Retry and Sign in sit in a `VerticalStackLayout` inside a card `Border` |
| Dashboard | A `Grid` with one cell lays the floating `BottomBar` over a `ScrollView` with a `VerticalStackLayout`. The stat cards are in a wrapping `FlexLayout`: four in a row when the page is at least 900 wide, two by two when it is narrower. An `AdaptiveTrigger` in the `VisualStateManager` sets each card's `FlexLayout.Basis` to 20 % or 40 %, so the cards follow the window width and not only the device. The quick actions are a second wrapping `FlexLayout`, so the buttons move to a new line instead of being cut off |
| Shipments | An `AbsoluteLayout`, so the "+ New shipment" button, the busy indicator and the `BottomBar` float above a `Grid` that fills the page. The `Grid` rows hold the search (an inner `Grid`: box and two buttons), the status chips in a wrapping `FlexLayout` (one chip per status, through `BindableLayout`), the error and Retry in a `HorizontalStackLayout`, the list, and the paging buttons in a `HorizontalStackLayout` |
| Shipments list | A `CollectionView` with a `GridItemsLayout`: one column on a phone and two on a desktop (`OnIdiom`); only visible rows are created. Each row is a `Grid` inside a card `Border`. No `ScrollView` around it |
| Shipment details | A `Grid` with four rows: the Overview / Scan history buttons (a two-column `Grid`), the error and Retry (`HorizontalStackLayout`), the content, and the Edit and Delete buttons (`HorizontalStackLayout`). The content row takes the remaining height and holds an inner `Grid` with both `OverviewView` and `ScanHistoryView`; only one is visible. The overview is a `ScrollView` with a label/value `Grid` in a card; the scan history is a `CollectionView` (no `ScrollView`) |
| Create and edit | A `ScrollView` with a `VerticalStackLayout`, so Save stays reachable on a phone with the keyboard open. The fields are a two-column label/value `Grid` (`OnIdiom` for the label width), so all inputs line up; each input with its error message is a `VerticalStackLayout`. Save, Cancel and Delete are a `HorizontalStackLayout` |
| Settings | A `Grid` with one cell lays the `BottomBar` over a `VerticalStackLayout`; the name, address and theme switch are a label/value `Grid` in a card, like the details |
| Bottom bar | A `Border` with a three-column `Grid`, one button per main page |

## 5. Handler customisations

All are in `Handlers/HandlerCustomisations.cs`, called once from `MauiProgram`. `AppendToMapping` runs after MAUI's own
action, so it applies to every control of that type and again when the theme changes.

| Control | Android | Windows | Why |
| --- | --- | --- | --- |
| `Entry` | The underline of the edit text gets a transparent tint | The `TextBox` has no border and rounded corners | The app draws the same outline around every input (`FieldBorder`); the native one would be a second one. While a field has the focus, WinUI still draws its own line |
| `Button` | The state animation, which raises the button and draws a shadow, is removed | At least 6 pixels corner radius | Flat buttons that match the inputs |
| `Button` | The text stays on one line, also when MAUI rounds the width down by a pixel | – | Otherwise the last word or letter wraps to a second line that is hidden |
| `RadioButton` | The circle has the colour of the text, and the brand colour when it is chosen | – | The native circle keeps the colours of the light theme and can hardly be seen on a dark page |
| `Window` | – | The window has the brand colour behind its title bar | After sign-out the title bar keeps a gap where the menu button was; it is not visible this way |

## 6. MVVM structure

```mermaid
flowchart TD
    View["View (XAML page)"] -- "bindings and commands" --> VM["ViewModel"]
    VM -- "property changes" --> View
    VM --> Port["IShipmentDataService"]
    Port --> Api["ApiShipmentDataService"]
    Port -.-> Memory["InMemoryShipmentDataService (Week 7)"]
    Api --> Client["ApexPost.Client (typed client)"]
    Client -- "AuthHeaderHandler adds the JWT" --> Server["ApexPost API v2"]
```

- **View:** XAML only. Every code-behind calls `InitializeComponent` and sets the `BindingContext`, nothing else. The
  details page holds both of its contents in XAML and shows one of them through bindings. No page knows the data
  service.
- **ViewModel:** state and commands. `ViewModelBase.RunApiAsync` switches the busy state on and off, shows errors and
  keeps the failed call for Retry. `AsyncRelayCommand` ignores a second tap while it is running.
- **IShipmentDataService:** everything the app asks of the back end. Week 7 used sample data in memory. The switch to
  the API in Week 8 was one line in `App.xaml.cs`; it changed no view and no view model.
- **CachingShipmentDataService:** the `IShipmentDataService` the pages get since Week 10. It calls the API service and
  keeps every answer on the device.
- **SessionContext:** who is signed in, for the pages. It doesn't have the tokens.
- **TokenStorageService:** the access and the refresh token, in SecureStorage only (Android Keystore, DPAPI on Windows).
  Until Week 9 the token was in memory and closing the app signed out; now the app opens on the dashboard again for up
  to seven days. If SecureStorage fails or has nothing, the tokens are removed and the sign-in page opens.
  At start-up it also moves a token from Preferences and deletes it there. Weeks 7–9 never wrote one, so this is a
  safeguard.
- **AuthTokenHandler:** adds the access token to every request. On a 401 it gets a new one with the refresh token and
  sends the request again, once. Only if the API refuses the refresh token too, the session ends.
- **DeviceIdService:** a random GUID made at the first start and kept in SecureStorage. Settings shows its last six
  characters. It survives a sign-out.

### Data on the device (Week 10)

View model → service → repository interface → `CouchbaseDatabase` (Couchbase Lite 4.1.3). View models never use a
Couchbase type.

| Collection | Content | Index |
| --- | --- | --- |
| `shipments` | Copies of shipments the API sent; the document id is the tracking number | `trackingNumber`, `status` |
| `intakes` | The intakes made on this device; photos stay files in `AppDataDirectory/intake` | `trackingNumber` |
| `outbox` | Changes that wait to be sent | `status` |
| `notifications` | Received push messages; nothing writes it yet | – |
| `meta` | The list of branches | – |

- **One database:** a singleton that opens at the first use. MAUI doesn't dispose its container, so `App` closes the
  database when the window is destroyed.
- **Saved copy first:** the shipments list and the details show what is on the device, then the answer of the API.
  Without a connection the copy stays, with "Last updated" and Retry. Only shipments that were opened or listed are
  there; the dashboard counts are not saved.
- **What is saved of a shipment the API sent** (a default, to be confirmed): tracking number, status, city, weight, version and the
  initials of the recipient. The phone number, the address and the full name are never written, because the database is
  not encrypted. Signing out doesn't delete the copies.
- **Branch finder:** the API has no list of branches. They come from `branches.json` in the app, are saved in `meta`, and
  are saved again when the app has a new version. "Last updated" is that moment.
- **Live updates:** the shipments list, the details, the day report and the "Waiting to send" count on the dashboard
  follow the database through change listeners (`LiveViewModelBase`). They start when a page appears and are removed when
  it disappears.
- **Intakes of Week 9:** the first use moves `intakes.json` into the collection in one transaction and then deletes the
  file. A file that can't be read stays, and so do its photos.
- **A shown status can be newer than the API's:** `status` is what the pages show, `serverStatus` is the last answer. They
  differ while a change of status waits, so an answer of the API never hides it.
- **SQL++:** values are always parameters. Reserved words such as `$from` and `$limit` are refused as parameter names.

### Offline changes and the sync (Week 10)

Creating a shipment, changing a status and saving an intake never depend on the connection. `OutboxService` saves the
change and an outbox entry in one transaction; `SyncService` sends the entry.

| Field of an entry | Meaning |
| --- | --- |
| Document id | A new GUID, also the `Idempotency-Key` of the request |
| `operation`, `trackingNumber`, `payload` | What to send; the payload is the JSON of the request |
| `createdAtUtc`, `userName` | The order, and who made the change |
| `attempts`, `lastError`, `nextAttemptAtUtc` | How sending went and when it is tried again |
| `status` | `Waiting`, `Failed` or `Conflict`; an accepted entry is deleted |
| `serverShipment` | At a conflict, the version of the server with the same fields as a saved copy |

- **When it sends:** the connection returns, the app is resumed or started, somebody signs in, a change was saved, the
  next attempt is due, or the user taps Send now.
- **Order:** the oldest first, one at a time; a semaphore makes a second trigger wait. A change waits for the earlier
  ones of the same shipment, and an intake for the creation of its shipment. Other shipments go on.
- **Exactly once:** the entry is deleted after the answer. When the answer is lost or the app stops in between, the same
  key is sent again and the API repeats its first answer.
- **Versions:** a change of status has the version the user saw. After each accepted change, the next ones of that shipment
  get the version of the answer, because they were made on top of it.

| Answer | What happens |
| --- | --- |
| No answer, 408, 429, 5xx | It stays `Waiting`; the next attempt is after 2, 4, 8 seconds and so on, up to 5 minutes |
| 401 | Nothing is counted; sending pauses until the next sign-in |
| 409 | `Conflict`, with the version of the server |
| 400 and any other | `Failed` with the reason; it is not sent again by itself |

- **With a connection** the form still shows the answer of the API, as in Week 9: a refused change is taken back and the
  messages are on the form. After five seconds the form closes and the sending goes on.
- **Conflicts page:** opened from the dashboard when there is something to decide. "Keep server" gives up the change.
  "Send mine again" sends it with the version of the server and a new key, because the API would repeat its first
  answer to the old one. Refused changes are there too, with Remove and Send again.
- **Only the status offline:** the recipient and the weight can't be edited without a connection, because this device
  doesn't keep the full recipient. Deleting and the CSV import need a connection as well.
- **Personal data:** until a new shipment is sent, its entry has the name, the phone number and the address of the
  recipient, because the API needs them. They are deleted with the entry. This is the one exception to the list above.
- **Several users:** a key belongs to one user of the API, so each user sends only the own changes. Changes of somebody
  who signed out wait for that person and are not counted for others.
- **Intakes:** only those saved since this version are sent; those of Week 9 are not. The photo stays on the device. An
  intake whose time is more than two minutes ahead of the server is refused, so the clock of the device must be right.
- **In the background** nothing is sent: Android can stop the app, and the changes go when it is opened again.

**Dialogs** go through `IDialogService` (`Services/IDialogService.cs`). `DialogService` shows the question with
`DisplayAlertAsync` on the page that is shown now. `App` creates it once and passes it through constructors:
`App` → `AppShell` → `ShipmentsViewModel` → `ShipmentDetailsViewModel` and `ShipmentEditViewModel`, the two screens
that ask before a delete. No view model opens an alert itself, and a fake could answer the question in a test.

**Navigation** stays in the view models (`Navigation.PushAsync`), so they know the page classes. The brief asks for
the selected shipment to be passed through the page's constructor and rules out a navigation service and Shell query
parameters, so the view model that has the shipment creates the next page and its view model. The app has four pushes.

## 7. Navigation map

```mermaid
flowchart TD
    SignIn["Sign-in page"] -- "signed in" --> Shell["AppShell"]
    Shell -- "Sign out, or a 401" --> SignIn
    Shell --> Dashboard["//dashboard"]
    Shell --> Shipments["//shipments"]
    Shell --> New["//newshipment"]
    Shell --> Settings["//settings"]
    Shipments -- "push" --> Details["Shipment details"]
    Details -- "push" --> Edit["Edit shipment"]
    Shipments -- "push" --> Create["New shipment"]
    Details -- "IsVisible bindings" --> Overview["Overview or Scan history"]
```

| Kind | Where | How |
| --- | --- | --- |
| Window page | Sign-in ↔ main pages | `App` sets `Window.Page`; the Shell is the root and is never inside a `NavigationPage` |
| Flyout | Dashboard, Shipments, New shipment, Settings, Sign out | `FlyoutItem` with a route from `AppRoutes`; the header shows the signed-in user |
| Absolute routes | Quick actions and bottom bar | `GoToAsync("//shipments")` replaces the stack instead of adding to it |
| Stack | List → details → edit, list → new | `PushAsync` with the shipment in the view model's constructor; Save goes back one page, Delete goes back to the list |
| Content switching | Details: Overview and Scan history | The page stays. A `Grid` in its middle row holds `OverviewView` and `ScanHistoryView`; their `IsVisible` binds to `IsScanHistory` (the overview through the `InverseBool` converter), and `DataTrigger`s colour the selected header button |
| Bottom bar | Dashboard, Shipments, Settings | `ActiveRoute` highlights the current page; a tap on it does nothing |

A page loads its data each time it appears, so the list is up to date after Save and Delete. New shipment from the menu
has no page below it: Save and Cancel then open the list and empty the form.

## 8. Screens, endpoints and errors

Every call can also end with 401 (back to sign-in), no connection (Retry) or an unexpected answer ("Something went
wrong. Please try again."). The last column lists the other errors.

| Screen | Endpoints | Errors it handles |
| --- | --- | --- |
| Sign-in | `POST /dev/admin-token`; in Debug also `POST /dev/token` | 401 as wrong password, 429 |
| Any screen, after a 401 | `POST /dev/refresh-token`, then the same call again | 401 as expired session |
| Dashboard | `GET /api/v2/shipments`: once per status with `pageSize=1`, and all pages for "today" | – |
| Shipments | `GET /api/v2/shipments` with `page`, `pageSize`, `status`, `city`; `GET /api/v2/shipments/{trackingNumber}` for a number | 404 |
| Shipment details | `GET /api/v2/shipments/{trackingNumber}` and `…/scans`; `DELETE /api/v2/shipments/{trackingNumber}` | 403, 404, 409 |
| New shipment | `POST /api/v2/shipments`, through the outbox | 400 per field, 403, 409 |
| Receive at counter | `POST /api/v2/intakes`, through the outbox | On the Conflicts page |
| Edit shipment | `PUT /api/v2/shipments/{trackingNumber}` if the details changed, then `PATCH …/status` through the outbox if the status changed; `DELETE` | 400 per field, 403, 404, 409 |
| Settings | `POST /dev/refresh-token/revoke` on sign-out | – (the device signs out in any case) |

### How errors are shown

`ApiShipmentDataService` turns every failed call into an `ApexApiException` with the words for the user
(`ApiErrorMapper`, `ApiError`). `ViewModelBase.RunApiAsync` shows them, so no page handles a status code itself.

| Answer | What the user sees | How to produce it |
| --- | --- | --- |
| 400 | The API's message under each field, and "Please correct the marked fields." | Save a shipment with weight 99 |
| 401 at sign-in | "Wrong user name or password" | Sign in with a wrong password |
| 401 on any other call | The sign-in page with "Session expired. Please sign in again." | Settings → Expire session (test), then open Shipments |
| 403 | "You don't have permission" | Sign in as test courier (CR-101), then create, edit or delete |
| 404 | "Shipment not found" | Search for APX-99999999 |
| 409 | The `detail` of the API's ProblemDetails | Create APX-20000001 again, or move a delivered shipment back to Created |
| 429 | "Too many attempts" | Enter a wrong password six times within a minute |
| No answer | "Can't reach the server" and a Retry button that repeats the same call, on every screen that calls the API (sign-in included) | Stop the API |

Save and Sign in stay disabled while a required field is empty or a call is running, so an empty name never reaches
the API and a second tap sends nothing. The API still checks every field.

### Test actions in Debug builds

The branch account is an Admin and may do everything, and its sign-in lasts seven days, so a 403 and an expired
session do not occur by themselves. Three buttons produce them and a token refresh:

- **Sign in as test courier (CR-101)** on the sign-in page. `SignInAsTestCourierAsync` in the service layer asks
  `POST /dev/token` for a Courier token. A courier may read shipments and change their status, but not create, edit or
  delete them; the 403 comes from the API, not from the app.
- **Expire session (test)** on the settings page. It makes both stored tokens invalid, so the API refuses the next call
  and the refresh, as it does after seven days.
- **Expire access token (test)** on the settings page. It makes only the access token invalid. The next call renews it,
  and the user notices nothing.

The code of all three is inside `#if DEBUG` and is not part of a Release build. XAML has no `#if`, so the pages hide the
buttons there with `DebugActions.AreVisible`. The API has `/dev/token` in Development only.

## 9. What the API doesn't support

The back end was not changed for this app in Weeks 7–9. Week 10 added refresh tokens, among other things. These gaps are visible in it:

| Gap | What the app does |
| --- | --- |
| Sign-in is not in the typed client. `/dev/admin-token` exists in Development only, so the API's contract leaves it out | `ApiShipmentDataService` and `AuthTokenHandler` send these requests themselves; the app can only sign in to a Development API |
| A shipment has no branch | The branch picker on the form shows the ApexPost branches, but the choice is not saved, and the form says so |
| No call that lists the allowed next statuses | The status picker on the edit form shows every status, with the caption "The API decides which status changes are allowed."; a change the API refuses shows its 409 `detail` |
| No date filter, and so no "today" | The app reads all shipments, 50 at a time, and counts those created today. This gets slower as the number of shipments grows |
| No text search | The search box finds an exact city (upper or lower case doesn't matter), or one shipment by its full tracking number. Names can't be searched |
| No summary endpoint for the dashboard | One list call per status with a page size of 1; the app reads only the total |
| The courier sign-in has no password: `/dev/token` gives a token to any courier id | Used only for the test action in Debug builds, to show a 403 |
