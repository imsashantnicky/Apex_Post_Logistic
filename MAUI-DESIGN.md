# ApexPost Branch – design notes

The branch staff app: `src/ApexPost.Branch`, .NET MAUI for Android and Windows, on the ApexPost API v2.

## How errors are shown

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
| No answer | "Can't reach the server" and, after sign-in, a Retry button that repeats the same call | Stop the API |

Save stays disabled while a required field is empty, so an empty name never reaches the API. The API still checks it.

## Test actions in Debug builds

The branch account is an Admin and may do everything, and its token lasts 30 minutes, so a 403 and an expired session
do not occur by themselves. Two buttons produce them:

- **Sign in as test courier (CR-101)** on the sign-in page. `SignInAsTestCourierAsync` in the service layer asks
  `POST /dev/token` for a Courier token. A courier may read shipments and change their status, but not create, edit or
  delete them; the 403 comes from the API, not from the app.
- **Expire session (test)** on the settings page. It drops the token but keeps the user, so the next call goes out
  without a token and the API answers 401, as it does for an expired one.

The code of both is inside `#if DEBUG` and is not part of a Release build. XAML has no `#if`, so the pages hide the
buttons there with `DebugActions.AreVisible`. The API has `/dev/token` in Development only.
