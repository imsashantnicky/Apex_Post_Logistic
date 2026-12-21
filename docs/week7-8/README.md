# Weeks 7–8: screenshots of ApexPost Branch

All screenshots show the app (`src/ApexPost.Branch`, Debug build) against the live ApexPost API v2, started with the
`https` profile. The data is fictional. [MAUI-DESIGN.md](../../MAUI-DESIGN.md) explains how the error cases are produced.

- **Windows, light theme:** all images taken on 21 December 2026, after the final polish (platform `ApiSettings`,
  content switching in XAML, `IDialogService`, Retry on sign-in, the width-adaptive dashboard, the status caption).
- **Windows, dark theme:** 01, 02, 06–09, 12, 13, 16 and 17 were retaken on 21 December 2026 because those screens
  changed; the others are from 19 December 2026 and look the same today.
- **Android:** one image from 19 December 2026.

The window is 1100 × 800 unless a row says otherwise.

## Android (emulator, API 36)

| Image | What it proves |
| --- | --- |
| [01-shipments-list](android/01-shipments-list.png) | The same app runs on Android and reads the API through `10.0.2.2`: one column of cards, round touch-sized buttons and the floating bottom bar |

## Windows, light theme

| Image | What it proves |
| --- | --- |
| [01-sign-in](windows-light/01-sign-in.png) | The sign-in page; Sign in is disabled while the fields are empty |
| [02-dashboard](windows-light/02-dashboard.png) | A page at least 900 wide shows the four cards in one row; the numbers come from the API's list endpoint |
| [03-flyout](windows-light/03-flyout.png) | The Shell flyout with the signed-in user, the four routes and Sign out |
| [04-shipments-list](windows-light/04-shipments-list.png) | The list in two columns with status badges, filter chips, paging, the floating "+ New shipment" button and the bottom bar |
| [05-shipments-empty](windows-light/05-shipments-empty.png) | A search for a city without shipments shows the empty view |
| [06-details-overview](windows-light/06-details-overview.png) | The details page with the Overview content visible (bound to `IsScanHistory`, no code-behind) |
| [07-details-scan-history](windows-light/07-details-scan-history.png) | The same page after the header switched to the scan history; the selected header button is filled |
| [08-create](windows-light/08-create.png) | The form for a new shipment; Save is enabled because every required field is filled |
| [09-edit](windows-light/09-edit.png) | The form with an existing shipment: all statuses in the picker, the caption "The API decides which status changes are allowed." and Delete |
| [10-delete-confirm](windows-light/10-delete-confirm.png) | Delete asks first; the question comes from `IDialogService` (it was cancelled) |
| [11-settings](windows-light/11-settings.png) | The theme switch is off, and the API address comes from `Platforms/Windows/ApiSettings.Windows.cs` |
| [12-error-400-validation](windows-light/12-error-400-validation.png) | 400 for weight 99: the API's message below the weight field and "Please correct the marked fields." |
| [13-error-409-conflict](windows-light/13-error-409-conflict.png) | 409: the detail of the API's answer for a tracking number that already exists |
| [14-error-403-forbidden](windows-light/14-error-403-forbidden.png) | 403: test courier CR-101 tried to delete a shipment, and the app says "You don't have permission" |
| [15-session-expired](windows-light/15-session-expired.png) | 401: after Expire session (test), the next call brings the user back to sign-in with the reason |
| [16-dashboard-narrow](windows-light/16-dashboard-narrow.png) | Window 820 wide: the same dashboard switches to two by two, so the layout follows the width and not only the device |
| [17-sign-in-retry](windows-light/17-sign-in-retry.png) | The API was stopped: sign-in shows "Can't reach the server" and Retry. After the API was started again, Retry signed in and opened the dashboard |

## Windows, dark theme

The theme was switched with the switch on the Settings page while the app was running.

| Image | What it proves |
| --- | --- |
| [01-sign-in](windows-dark/01-sign-in.png) | The sign-in page is outside the Shell and follows the theme; Sign in is disabled while the fields are empty |
| [02-dashboard](windows-dark/02-dashboard.png) | The four cards in one row, with the colours of the dark theme |
| [03-flyout](windows-dark/03-flyout.png) | The Shell flyout: header with the signed-in user, the four routes and Sign out |
| [04-shipments-list](windows-dark/04-shipments-list.png) | The list in two columns with status badges, filter chips, paging and the active page in the bottom bar |
| [05-shipments-empty](windows-dark/05-shipments-empty.png) | A search for a city without shipments shows the empty view |
| [06-details-overview](windows-dark/06-details-overview.png) | The details page with the Overview content |
| [07-details-scan-history](windows-dark/07-details-scan-history.png) | The same page after the header switched the content to the scan history |
| [08-create](windows-dark/08-create.png) | The form for a new shipment; Save is enabled because every required field is filled |
| [09-edit](windows-dark/09-edit.png) | The same form with an existing shipment: the status picker with its caption, and Delete |
| [10-delete-confirm](windows-dark/10-delete-confirm.png) | Deleting asks for a confirmation first |
| [11-settings](windows-dark/11-settings.png) | The theme switch, the API address, Sign out and the test action of Debug builds |
| [12-error-400-validation](windows-dark/12-error-400-validation.png) | 400: the API's messages appear below the matching fields |
| [13-error-409-conflict](windows-dark/13-error-409-conflict.png) | 409: the detail of the API's answer for a tracking number that already exists |
| [14-error-403-forbidden](windows-dark/14-error-403-forbidden.png) | 403: courier CR-101 tried to delete a shipment |
| [15-session-expired](windows-dark/15-session-expired.png) | 401: the app returned to the sign-in page and says why |
| [16-dashboard-narrow](windows-dark/16-dashboard-narrow.png) | Window 820 wide: two by two in the dark theme |
| [17-sign-in-retry](windows-dark/17-sign-in-retry.png) | With the API stopped, sign-in shows "Can't reach the server" and the Retry button |
