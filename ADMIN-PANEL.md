# Admin panel – ApexPost.Admin

`src/ApexPost.Admin` is the back-office UI for shipments: a Blazor Web App on .NET 10 with MudBlazor. It is
**frontend-only**. It has no database, no EF Core and no reference to Infrastructure, and it does everything through
the API's generated typed client (`src/ApexPost.Client`). How to run it is in README.md, "Run the Admin panel".

| Area | Where |
| --- | --- |
| Pages | `Pages/` – Login, Logout, Home (dashboard), Shipments (list), ShipmentDetails, ShipmentCreate, ShipmentEdit |
| Components | `Components/` – ShipmentForm, StatusChip, ConfirmDialog, ProblemAlert |
| Auth | `Auth/` – AdminSession, AdminAuthenticationStateProvider, BearerTokenHandler, AdminLoginClient, RedirectToLogin, SessionExpiryRedirect |
| Services | `Services/` – AdminApiService (wraps `IApexPostApiClient`), ProblemDetailsParser, ApiErrorHandler, AdminPanelRegistration |
| Tests | `tests/ApexPost.Admin.Tests` (bUnit + unit), `tests/ApexPost.UnitTests/Architecture/AdminLayeringTests.cs` |

## 1. Render mode

**Interactive Server for the whole app, with prerendering switched off**
(`new InteractiveServerRenderMode(prerender: false)` on `<Routes>` in `App.razor`).

- **Why Server and not WebAssembly or Auto:** with Server, the admin token never leaves the server. The browser
  only holds the SignalR connection, and the calls to the API go server-to-server, so there is no CORS and no token
  in browser storage. WebAssembly (and Auto) would run the HTTP calls in the browser, so the JWT would have to live
  there, where any XSS could read it.
- **Why no prerendering:** the token lives in the circuit (section 3), not in a cookie. A prerendered page is built
  by a plain HTTP request that has no circuit yet, so it could only show the signed-out state and would flash a
  login redirect. Without prerendering, the HTTP response is just the empty app shell, and the real page appears
  once the circuit has started and knows the user.
- **Cost:** every user keeps a server connection (memory per circuit). A lost connection shows the reconnect
  dialog, and a page reload starts a new circuit, which means signing in again. For an internal admin tool with a
  few users, that is acceptable.

## 2. Component library: MudBlazor (not Bootstrap)

| Need | MudBlazor | Bootstrap |
| --- | --- | --- |
| Table with server paging | `MudTable` with `ServerData` (page, page size and total from the API) | Hand-written table and pager |
| Confirm dialog | `IDialogService` + `MudDialog` | Bootstrap's modal needs its JavaScript |
| Success / error toasts | `ISnackbar` | Bootstrap's toast needs its JavaScript |
| Status chips, spinners, alerts | `MudChip`, `MudProgressCircular`, `MudAlert` | CSS classes only |
| Form inputs with validation | `MudTextField For=…` shows the EditContext messages under the field | `InputText` + `ValidationMessage` + CSS |

MudBlazor is written for Blazor: its components are C#, they render from the same component tree and read the same
`EditContext`, and the app writes no JavaScript of its own. Bootstrap is only CSS in Blazor. Its interactive parts
(modal, toast) are jQuery-free JavaScript that Blazor does not control, so they would need JS interop or
re-implementation. MudBlazor is MIT-licensed and needs no CDN; its CSS and JS are served from
`_content/MudBlazor/`.

The cost: one more package to keep up to date. Its dependency `Microsoft.AspNetCore.Components.Web` 10.0.1 brings
`Microsoft.Extensions.Validation` 10.0.1, which has a high-severity advisory. Inside the app the shared framework
replaces it, and the two test projects pin 10.0.16.

## 3. Token storage and expiry

**Where the token lives:** in `AdminSession`, a **scoped** service. In Blazor Server, "scoped" means one instance per
circuit (one browser tab). The JWT is a field in server memory:

- **never** in `localStorage` or `sessionStorage`, where any script on the page could read it;
- **not** in `ProtectedSessionStorage` either. That store encrypts the value, but still sends it to the browser
  and back. It would only buy surviving a page reload, which this panel does not need;
- **not** in a cookie, so there is no CSRF surface and no cookie to protect.

**Lifecycle:**

1. *Sign-in:* `Login.razor` posts user name and password to the API's `POST /dev/admin-token` (`AdminLoginClient`).
   The password is sent once and not kept; the field is cleared. The API answers with a 30-minute Admin JWT.
2. *Reading the token:* `TokenClaims.Read` decodes the payload (sub, role, exp) **without checking the signature**.
   The panel uses these claims only to show the user and to know when the session ends. Only the API's checks on
   every call decide what is allowed, so a forged token gets nothing.
3. *User:* `AdminAuthenticationStateProvider` builds the `ClaimsPrincipal` (name, role claims, `exp`).
   `<AuthorizeRouteView>` uses it to enforce `[Authorize(Roles = "Admin")]` on every page except Login/Logout/Error.
   A signed-out visitor sees `<RedirectToLogin>`, which goes to `/login?returnUrl=…`. After signing in, only a local
   path is followed, so `//evil.example` and absolute URLs land on the dashboard instead.
4. *Every API call:* `BearerTokenHandler` adds `Authorization: Bearer …`.
5. *Expiry:* there are two triggers, and both call `AdminSession.Expire()`.
   - Before sending, the handler refuses a token that expires within **60 seconds** (`ExpiryMargin`). That avoids a
     call failing half-way, and avoids clock-skew surprises.
   - After sending, any **401** from the API (expired, revoked, or the signing key changed).

   `SessionExpiryRedirect`, which sits in the layout, then navigates to `/login?expired=true`, and the login page
   says "Your session expired, please sign in again".
6. *Header:* `MainLayout` shows "admin.demo · session expires 14:30 UTC" from the `exp` claim.
7. *Sign-out:* `/logout` forgets the token. Closing the tab ends the circuit, and the token is gone with it.

**How `[Authorize]` works without a cookie:** Blazor puts a page's `[Authorize]` attribute on its HTTP endpoint too.
The server cannot know the user on that first request (no cookie), so `ComponentAuthorizationResultHandler` lets
the request through. It only returns the empty shell, which holds no data, and the check happens in the circuit.
This is safe because the panel holds no data of its own: everything comes from the API, which validates the token
on every call.

**Why not refresh tokens:** the API issues none. A 30-minute session followed by a new sign-in is the simplest
correct behaviour for a Development admin. In production, an identity provider (OIDC) would replace
`/dev/admin-token`.

## 4. Error handling

```text
typed client throws ApiException ──► ProblemDetailsParser.Parse ──► ApiProblem(Kind, Message, Detail, FieldErrors, Reference)
                                                          │
                                   ApiErrorHandler.Handle ┤ 401  → AdminSession.Expire() → /login?expired=true
                                                          │ 5xx, network → snackbar "… Reference: <trace id>"
                                                          └ returns the problem → page shows <ProblemAlert> / field errors
```

| API answer | Kind | What the user sees |
| --- | --- | --- |
| 400 `ValidationProblemDetails` with errors | Validation | Each message under its input (`ValidationMessageStore` on the form's `EditContext`), plus the `<ValidationSummary>` and "Please correct the highlighted fields." |
| 400 without field errors | BadRequest | The API's rule text, for example "Weight must be above 0 and at most 30 kg." |
| 401 | Unauthorized | Redirect to the login page with "Your session expired, please sign in again" |
| 403 | Forbidden | "You don't have permission to do this." |
| 404 | NotFound | "Shipment not found." with a "Back to shipments" link |
| 409 | Conflict | Chosen from the API's detail: a taken tracking number shows "A shipment with this tracking number already exists."; an edit of, or a move out of, a Delivered or Failed shipment shows "This shipment can no longer be changed."; anything else (a backward status move, deleting a non-Created shipment) keeps "Changed by someone else – reload.". The API's detail is shown below, and the details page adds a Reload button. `PUT` has no version check (no `If-Match`, no rowversion), so an edit never gets a concurrency 409: the last save wins |
| 429 | TooManyRequests | "Too many requests. Wait a minute and try again." |
| 5xx | Server | Snackbar "Something went wrong on the server. Reference: <traceId>" |
| No answer (connection refused, timeout) | Network | Snackbar with the panel's own trace id. Because traceparent flows to the API, it is the same id the API logs |

Mapping field errors: the API sends keys like `Recipient.Name`, `recipientName` or `$.recipient.name`.
`ApiErrorHandler.ShowFieldErrors` removes `$.`, dots and underscores and compares the result case-insensitively
with the form's properties, so each of these lands on `RecipientName`. A key that matches no input appears in the
summary only.

While a call runs, a spinner shows, and the Save and Change-status buttons are disabled (`_saving`). A successful
create, save, status change or delete shows a green snackbar.

## 5. Typed client reuse

- The panel uses the same **NSwag client** as the console consumer (`IApexPostApiClient`, generated from
  `contracts/v2.json`), so any contract change shows up in both through the client.
- `AdminApiService` is the only class that touches the client. It maps the form to `CreateShipmentRequest` and
  `UpdateShipmentRequest` and builds the dashboard counts. Pages depend on `IAdminApiService`, which the bUnit tests
  mock.
- **Building the client per circuit:** a `DelegatingHandler` registered with `AddHttpMessageHandler` runs in the
  HttpClientFactory's **own DI scope**, so it would never see the circuit's `AdminSession`. The panel therefore
  builds the typed client per circuit (`AdminPanelRegistration`): the circuit's `BearerTokenHandler`, in front of
  a **pooled** primary handler from `IHttpMessageHandlerFactory`, so connections are still reused.
- The one call outside the contract is `POST /dev/admin-token`. It exists only in Development and is not in the
  OpenAPI documents, so it goes through a small typed `HttpClient` (`AdminLoginClient`).
- `AdminLayeringTests` fails the build if the Admin assembly, or anything its project file reaches, references
  ApexPost.Infrastructure, EF Core or SqlClient. This was checked by adding an Infrastructure reference: the test
  listed it and failed.

## 6. Paging and search

- **List:** server paging. `MudTable.ServerData` sends `page`/`pageSize` (10, 20 or 50; the API's maximum is 50) and
  the status filter and city filter to `GET /api/v2/shipments`, and shows `totalCount`. Client paging would have to
  download every shipment.
- **Search by tracking number:** the API has no partial search; it looks a shipment up by its full number. The
  search box therefore accepts a full `APX-########` and opens that shipment, or says "Shipment not found." A partial
  search would need a new API query, which was not part of this step.
- **Dashboard:** counts by status use six parallel `GET /api/v2/shipments?status=X&pageSize=1` calls
  (`Task.WhenAll`), each reading `totalCount`. A dedicated counts endpoint would be one call; with six statuses,
  six small calls are cheap.

## 7. Observability

The panel uses the shared setup (OBSERVABILITY.md): Serilog from its own "Serilog" section (file
`logs/apexpost-admin-<date>.json`) and OpenTelemetry with service name `ApexPost.Admin`. Every call through the
typed client is an HttpClient span with a W3C `traceparent`, so a trace in the Aspire dashboard runs
**Admin → API → SQL**. The reference in an error snackbar is that trace id.

## 8. Left out, and why

| Not built | Why |
| --- | --- |
| Partner shipment view (`GET /api/v2/partner/shipments/{tn}`) | It accepts only a partner `X-Api-Key`; an Admin token is refused there by design (Burp plan B-A8). The panel would have to hold a partner key, which is the partner's secret, not the admin's. The details page already shows more than the partner view |
| Uploading scans | Scan upload is Courier-only, and the courier's id must match the scan. An Admin token gets 403. Scans are read-only in the panel |
| Changing a tracking number | The API identifies a shipment by it and does not allow changing it; the edit form shows it read-only |
| Prerendering, `ProtectedSessionStorage`, refresh tokens | See sections 1 and 3: each would move the token towards the browser or keep it beyond the circuit |
| Partial search, bulk actions, user management | Not offered by the API; out of scope for this step |

## 9. Tests

| Test | Proves |
| --- | --- |
| `ProblemDetailsParserTests` (19) | 401/403/404/409/429/5xx messages and trace ids; the 409 message chosen from the detail (duplicate, final status, other); ValidationProblemDetails field errors; 400 rule text; raw JSON bodies; network errors use the panel's trace id |
| `BearerTokenHandlerTests` (7) | Token attached; 401 ends the session; a token within 60 s of expiry is not sent (59 s, 0 s, expired) but 61 s is; a non-JWT is not kept |
| `SessionExpiryTests` (2, bUnit) | A 401 through the handler redirects to `/login?expired=true`; the login page shows the expired message |
| `LoginRedirectTests` (5, bUnit) | Signed-out visitors go to `/login?returnUrl=…`; every page except the public ones needs Admin; sign-in keeps the token and returns only to local paths |
| `ShipmentFormTests` (3, bUnit) | ValidationProblemDetails errors under the inputs and in the summary; 409 message; client rules stop the call |
| `ShipmentDetailsTests` (2, bUnit) | 404 shows "Shipment not found." with a back link; a found shipment shows recipient, scans and a disabled Delete |
| `AdminLayeringTests` (3, ApexPost.UnitTests) | No Infrastructure, EF Core or SqlClient, directly or through any reference |

## 10. Screenshots

Saved in [docs/week6/admin/](docs/week6/admin/):

- [x] `01-login.png` – the sign-in page
- [ ] `01b-login-expired.png` – the sign-in page with the expired message
- [x] `02-dashboard.png` – counts by status, user and session expiry in the header
- [x] `03-shipments-list.png` – the shipments list with the tracking-number, status and city filters (no filter applied)
- [x] `04-details-scans.png` – a shipment with its scans and the status change
- [x] `05-validation-errors.png` – field errors under the inputs plus the summary (form-side validation in the panel,
  not an API 400)
- [x] `06-conflict-409.png` – before the fix: a real API 409 for a duplicate tracking number, where the panel showed
  "Changed by someone else – reload." above the API message. It now shows "A shipment with this tracking number
  already exists."
- [x] `07-delete-confirm.png` – the confirm dialog (cancelled, nothing deleted)
- [x] `08-trace-admin-api-sql.png` – one trace Admin → API → SQL in the Aspire dashboard (trace `c9b4d03…`)
- [x] `09-new-shipment.png` – the empty New shipment form
- [x] `10-status-change-403.png` – before the fix: the status change refused with 403, because the PATCH endpoint
  was Courier-only and the panel signs in as Admin. Since the fix, Courier and Admin may both change the status
- [x] `11-xss-payload-rendered-as-text.png` – a stored `<script>` / `onerror` payload shown as plain text

Screenshots 04–08, 10 and 11 were taken with Playwright/Chromium by Claude Code on 2026-12-14, in a Linux container
running this repository's code (Development, fictional seed data). 01–03 and 09 were taken by hand on Windows.

| Sign-in | Dashboard |
| --- | --- |
| ![Sign-in page](docs/week6/admin/01-login.png) | ![Dashboard](docs/week6/admin/02-dashboard.png) |
| **Shipments** | **New shipment** |
| ![Shipments list](docs/week6/admin/03-shipments-list.png) | ![New shipment form](docs/week6/admin/09-new-shipment.png) |
| **Details and scans** | **Validation errors** |
| ![Shipment details with scans](docs/week6/admin/04-details-scans.png) | ![Validation errors](docs/week6/admin/05-validation-errors.png) |
| **409 duplicate (before the fix)** | **Delete confirm** |
| ![409 duplicate tracking number](docs/week6/admin/06-conflict-409.png) | ![Delete confirm dialog](docs/week6/admin/07-delete-confirm.png) |
| **Trace Admin → API → SQL** | **Status change 403 (before the fix)** |
| ![Trace Admin to API to SQL](docs/week6/admin/08-trace-admin-api-sql.png) | ![Status change 403 before the fix](docs/week6/admin/10-status-change-403.png) |
| **XSS payload as text** | |
| ![XSS payload rendered as text](docs/week6/admin/11-xss-payload-rendered-as-text.png) | |
