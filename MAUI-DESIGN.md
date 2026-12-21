# ApexPost Branch – design notes

The branch staff app: `src/ApexPost.Branch`, .NET MAUI for Android and Windows, on the ApexPost API v2. Staff sign in,
see the numbers of the day, and search, create, edit and delete shipments. How to run it is in the
[README](README.md#weeks-78--apexpost-branch-app); the screenshots are in [docs/week7-8](docs/week7-8/README.md).

## 1. Project structure

One project builds both apps. `ApexPost.Client`, the typed client of Week 4, is the only back-end project it references.

| Folder or file | Content |
| --- | --- |
| `App.xaml`, `App.xaml.cs` | Loads the resources, creates the services once, and shows the sign-in page or the Shell |
| `AppShell.xaml`, `AppRoutes.cs` | The flyout with the four main pages, and their route names |
| `Views/` | The pages, and the two contents of the details page (`OverviewView`, `ScanHistoryView`) |
| `Views/Controls/` | `StatusBadge`, `StatCard`, `BottomBar`, and `AppearingBehavior`, which loads a page when it appears |
| `ViewModels/`, `ViewModels/Base/` | One view model per page; `ObservableObject`, the relay commands and `ViewModelBase` |
| `Services/` | `IShipmentDataService` with its two versions, the session, the theme and the error mapping |
| `Models/` | `ShipmentQuery`, `DashboardSummary`, `UserSession`; shipments and scans use the DTOs of the typed client |
| `Converters/`, `MarkupExtensions/` | Value converters and the `StatusColor` extension |
| `Handlers/` | `HandlerCustomisations`, the changes to native controls |
| `Resources/` | Styles, themes, fonts, icon, splash screen and logo |
| `Platforms/Android`, `Platforms/Windows` | What only one platform needs: the API address (`ApiSettings.Android.cs`, `ApiSettings.Windows.cs`) and the Android network security file |
| `DebugActions.cs` | Whether the two test actions are visible (section 8) |

**Platform code without `#if`.** `Services/ApiSettings.cs` is a `static partial class` with the shared part
(`BaseUri`, which the data service uses). Each platform adds its `BaseAddress` constant in its own file:
`Platforms/Android/ApiSettings.Android.cs` (`http://10.0.2.2:5310`) and `Platforms/Windows/ApiSettings.Windows.cs`
(`https://localhost:7310`). MAUI's multi-targeting compiles each `Platforms/` folder only for its own target, so the
Android build never sees the Windows address and the other way round. The settings page shows the address with
`{x:Static services:ApiSettings.BaseAddress}`.

`App.xaml.cs` creates the objects with `new` and passes them on through constructors. There is no container: the app has
four services (data, session, theme and dialogs), and all of them live as long as the app.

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

| Markup extension | Used for |
| --- | --- |
| `StaticResource` | Values that never change: styles, brand colours, converters |
| `DynamicResource` | Theme colours |
| `Binding` | View model data and commands; inputs say `Mode=TwoWay`, read-only labels `Mode=OneWay` |
| `x:Static` | Constants from C#: the routes and the API address |
| `x:Reference`, `RelativeSource` | A binding to the page or to the control itself instead of the view model |
| `OnPlatform` | Touch-sized, round buttons on Android; smaller, flatter ones on Windows |
| `OnIdiom` | The width of the label column in the label/value grids, and the number of columns in the shipments list, for phone or desktop |
| `ext:StatusColor` | Our own extension: the colour of a shipment status, from the same table as the badge |

## 4. Layout of each screen

| Screen | Layout and why |
| --- | --- |
| Sign-in | A `VerticalStackLayout` in the middle, at most 440 wide: a short form read from top to bottom |
| Dashboard | A wrapping `FlexLayout` for the cards: four in a row when the page is at least 900 wide, two by two when it is narrower (an `AdaptiveTrigger` in the `VisualStateManager` sets each card's `FlexLayout.Basis` to 20 % or 40 %), so it follows the window width and not only the device; a second `FlexLayout` lets the quick actions wrap |
| Shipments | An `AbsoluteLayout`, so the New shipment button and the bottom bar float above a `Grid` with the search, the `FlexLayout` of filters, the list and the paging |
| Shipments list | A `CollectionView` with a `GridItemsLayout`: one column on a phone, two on a desktop; only visible rows are created |
| Shipment details | A `Grid` whose middle row takes the remaining height and holds the content that the header selects |
| Create and edit | A `Grid` with a label and an input column, so all inputs line up; a `ScrollView` keeps Save reachable on a phone |
| Settings | A `Grid` with name and value inside a card, like the details |

## 5. Handler customisations

All are in `Handlers/HandlerCustomisations.cs`, called once from `MauiProgram`. `AppendToMapping` runs after MAUI's own
action, so it applies to every control of that type and again when the theme changes.

| Control | Android | Windows | Why |
| --- | --- | --- | --- |
| `Entry` | The underline of the edit text gets a transparent tint | The `TextBox` has no border and rounded corners | The app draws the same outline around every input (`FieldBorder`); the native one would be a second one. While a field has the focus, WinUI still draws its own line |
| `Button` | The state animation, which raises the button and draws a shadow, is removed | At least 6 pixels corner radius | Flat buttons that match the inputs |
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
- **SessionContext:** the user and the token, in memory only. Nothing is written to the device, so closing the app
  signs out.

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
| Dashboard | `GET /api/v2/shipments`: once per status with `pageSize=1`, and all pages for "today" | – |
| Shipments | `GET /api/v2/shipments` with `page`, `pageSize`, `status`, `city`; `GET /api/v2/shipments/{trackingNumber}` for a number | 404 |
| Shipment details | `GET /api/v2/shipments/{trackingNumber}` and `…/scans`; `DELETE /api/v2/shipments/{trackingNumber}` | 403, 404, 409 |
| New shipment | `POST /api/v2/shipments` | 400 per field, 403, 409 |
| Edit shipment | `PUT /api/v2/shipments/{trackingNumber}` if the details changed, then `PATCH …/status` if the status changed; `DELETE` | 400 per field, 403, 404, 409 |
| Settings | None | – |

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

The branch account is an Admin and may do everything, and its token lasts 30 minutes, so a 403 and an expired session
do not occur by themselves. Two buttons produce them:

- **Sign in as test courier (CR-101)** on the sign-in page. `SignInAsTestCourierAsync` in the service layer asks
  `POST /dev/token` for a Courier token. A courier may read shipments and change their status, but not create, edit or
  delete them; the 403 comes from the API, not from the app.
- **Expire session (test)** on the settings page. It drops the token but keeps the user, so the next call goes out
  without a token and the API answers 401, as it does for an expired one.

The code of both is inside `#if DEBUG` and is not part of a Release build. XAML has no `#if`, so the pages hide the
buttons there with `DebugActions.AreVisible`. The API has `/dev/token` in Development only.

## 9. What the API doesn't support

The back end was not changed for this app. These gaps are visible in it:

| Gap | What the app does |
| --- | --- |
| Sign-in is not in the typed client. `/dev/admin-token` exists in Development only, so the API's contract leaves it out | `ApiShipmentDataService` sends this one request itself; the app can only sign in to a Development API |
| A shipment has no branch | The branch picker on the form shows the ApexPost branches, but the choice is not saved, and the form says so |
| No call that lists the allowed next statuses | The status picker on the edit form shows every status, with the caption "The API decides which status changes are allowed."; a change the API refuses shows its 409 `detail` |
| No date filter, and so no "today" | The app reads all shipments, 50 at a time, and counts those created today. This gets slower as the number of shipments grows |
| No text search | The search box finds an exact city (upper or lower case doesn't matter), or one shipment by its full tracking number. Names can't be searched |
| No summary endpoint for the dashboard | One list call per status with a page size of 1; the app reads only the total |
| The courier sign-in has no password: `/dev/token` gives a token to any courier id | Used only for the test action in Debug builds, to show a 403 |
