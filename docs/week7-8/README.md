# Weeks 7–8: screenshots of ApexPost Branch

All screenshots show the app (`src/ApexPost.Branch`, Debug build) against the live ApexPost API v2 on 19 December 2026.
The data is fictional. [MAUI-DESIGN.md](../../MAUI-DESIGN.md) explains how the error cases are produced.

## Android (emulator, API 36)

| Image | What it proves |
| --- | --- |
| [01-shipments-list](android/01-shipments-list.png) | The same app runs on Android and reads the API through `10.0.2.2`: one column of cards, round touch-sized buttons and the floating bottom bar |

## Windows, light theme

| Image | What it proves |
| --- | --- |
| [01-sign-in](windows-light/01-sign-in.png) | The sign-in page; Sign in is disabled while the fields are empty |
| [02-dashboard](windows-light/02-dashboard.png) | The four numbers, counted from the API's list endpoint, and the quick actions |
| [03-flyout](windows-light/03-flyout.png) | The Shell flyout with the signed-in user and the four routes |
| [04-shipments-list](windows-light/04-shipments-list.png) | The list in two columns with status badges, filter chips and paging |
| [05-shipments-empty](windows-light/05-shipments-empty.png) | The empty view after a search without a result |
| [06-details-overview](windows-light/06-details-overview.png) | The Overview content of the details page |
| [07-details-scan-history](windows-light/07-details-scan-history.png) | The Scan history content of the same page |
| [08-create](windows-light/08-create.png) | The form for a new shipment, with Save enabled |
| [09-edit](windows-light/09-edit.png) | The form with an existing shipment, its status and Delete |
| [10-delete-confirm](windows-light/10-delete-confirm.png) | The confirmation before a delete |
| [11-settings](windows-light/11-settings.png) | The theme switch is off, and the API address in use |

## Windows, dark theme

The theme was switched with the switch on the Settings page while the app was running.

| Image | What it proves |
| --- | --- |
| [01-sign-in](windows-dark/01-sign-in.png) | The sign-in page is outside the Shell; Sign in is disabled while the fields are empty |
| [02-dashboard](windows-dark/02-dashboard.png) | The same page as in the light theme, with the colours of the dark theme |
| [03-flyout](windows-dark/03-flyout.png) | The Shell flyout: header with the signed-in user, the four routes and Sign out |
| [04-shipments-list](windows-dark/04-shipments-list.png) | The list in two columns with status badges, filter chips, paging and the active page in the bottom bar |
| [05-shipments-empty](windows-dark/05-shipments-empty.png) | A search for a city without shipments shows the empty view |
| [06-details-overview](windows-dark/06-details-overview.png) | The details page with the Overview content |
| [07-details-scan-history](windows-dark/07-details-scan-history.png) | The same page after the header switched the content to the scan history |
| [08-create](windows-dark/08-create.png) | The form for a new shipment; Save is enabled because every required field is filled |
| [09-edit](windows-dark/09-edit.png) | The same form with an existing shipment: the status can be chosen and Delete is available |
| [10-delete-confirm](windows-dark/10-delete-confirm.png) | Deleting asks for a confirmation first |
| [11-settings](windows-dark/11-settings.png) | The theme switch, the API address, Sign out and the test action of Debug builds |
| [12-error-400-validation](windows-dark/12-error-400-validation.png) | 400: the API's messages appear below the matching fields |
| [13-error-409-conflict](windows-dark/13-error-409-conflict.png) | 409: the detail of the API's answer for a tracking number that already exists |
| [14-error-403-forbidden](windows-dark/14-error-403-forbidden.png) | 403: courier CR-101 tried to delete a shipment |
| [15-session-expired](windows-dark/15-session-expired.png) | 401: the app returned to the sign-in page and says why |
