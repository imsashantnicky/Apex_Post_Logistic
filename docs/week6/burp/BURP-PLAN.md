# Burp Suite test plan – ApexPost.Api and ApexPost.Web (localhost only)

This plan lists every request to send through Burp Suite Community, the expected answer, and the automated test that
already checks the same thing. Results go into the "Burp testing" table in
[SECURITY-FINDINGS.md](../../../SECURITY-FINDINGS.md) (section 5). Screenshots go in this folder.

**Scope:** only `https://localhost:7310` (API) and `https://localhost:7242` (Web). Never point Burp at another host,
and never use real data: all couriers (`CR-101`, `CR-102`), tracking numbers (`APX-2000000x`) and accounts
(`@apexpost.test`) are fictional.

## 1. Set-up

1. Start both apps in Development:
   `dotnet run --project src/ApexPost.Api --launch-profile https` and
   `dotnet run --project src/ApexPost.Web --launch-profile https`.
   The API seeds the shipments `APX-20000001` to `APX-20000010`; the Web app seeds the demo staff of README.md.
2. Burp: *Proxy → Options*: listener `127.0.0.1:8080` (the recorded run used `127.0.0.1:8081`, because another
   program held 8080). Install Burp's CA certificate in the test browser profile only.
   *Target → Scope*: add `https://localhost:7310` and `https://localhost:7242`, and tick "Drop all out-of-scope
   requests".
3. Tokens and keys. Create them once in a terminal; they come from user-secrets and are never committed. Paste them
   into Burp Repeater only.

   | Name used below | How to get it |
   | --- | --- |
   | `{{courier101}}` | `POST https://localhost:7310/dev/token` with body `{"courierId":"CR-101"}`; copy `accessToken` |
   | `{{courier102}}` | Same with `{"courierId":"CR-102"}` |
   | `{{admin}}` | `dotnet user-jwts create --project src/ApexPost.Api --role Admin --output token` |
   | `{{expired}}` | `dotnet user-jwts create --project src/ApexPost.Api --role Courier --claim courierId=CR-101 --not-before 2026-01-01 --expires-on 2026-01-02 --output token` (any end date in the past; the API allows 30 s clock skew) |
   | `{{partnerKey}}` | The value you stored with `dotnet user-secrets set "PartnerKeys:ParcelTrackDemo" "<long random value>" --project src/ApexPost.Api` |

4. Web accounts: sign in through the proxied browser. Use `clerk1.br001@apexpost.test` (BR001),
   `clerk1.br002@apexpost.test` and `manager.br002@apexpost.test` (BR002), with the demo password from your
   user-secrets.

Every API request below also sends `Accept: application/json`. JSON bodies send `Content-Type: application/json`.

## 2. Authentication (API)

| ID | Request | Expected | Automated test |
| --- | --- | --- | --- |
| B-A1 | `GET /api/v2/shipments/APX-20000001` with **no** `Authorization` header | 401 ProblemDetails, detail "A bearer token is required…", `WWW-Authenticate: Bearer` | `AuthenticationTests.Missing_token_returns_401_problem_details_with_a_bearer_challenge` |
| B-A2 | Same with `Authorization: Bearer {{expired}}` | 401, detail "The bearer token has expired…" | `AuthenticationTests.Expired_token_returns_401_with_the_expired_detail` |
| B-A3 | Same with an **alg=none** token. In Burp *Decoder* (or the JWT Editor extension), take `{{courier101}}`, replace the header with `{"alg":"none","typ":"JWT"}` (Base64URL), keep the payload, and leave the signature empty (`header.payload.`) | 401, detail "The bearer token is not valid." | `TokenTamperingTests.GetShipments_UnsignedAlgNoneToken_Returns401` |
| B-A4 | `POST /api/v1/shipments` with a **tampered payload**: decode the payload of `{{courier101}}`, change `"role":"Courier"` to `"role":"Admin"`, encode it again, and keep the original header and signature. Body: see B-Z3 | 401 (signature no longer matches), and nothing is created | `TokenTamperingTests.PostShipment_CourierTokenWithRoleEditedToAdmin_Returns401AndCreatesNothing` |
| B-A5 | `GET /api/v2/shipments` with `{{courier101}}` whose **last signature character** was changed in Repeater | 401 | `AuthenticationTests.Token_signed_with_another_key_returns_401` |
| B-A6 | `GET /api/v2/partner/shipments/APX-20000001` with **no** `X-Api-Key` | 401 ProblemDetails, `WWW-Authenticate: ApiKey` | `PartnerApiKeyTests.Missing_key_returns_401_problem_details_with_an_ApiKey_challenge` |
| B-A7 | Same with `X-Api-Key: wrong-key-123` | 401, the key is not echoed in the body | `PartnerApiKeyTests.Invalid_key_returns_401_and_is_not_echoed` |
| B-A8 | Same with `Authorization: Bearer {{admin}}` and no key | 401: a user token does not replace the partner key | `PartnerApiKeyTests.A_user_token_does_not_replace_the_partner_key` |
| B-A9 | Same with `X-Api-Key: {{partnerKey}}` (control) | 200 with status, city and latest scan only | `PartnerApiKeyTests.Valid_key_returns_200_with_status_city_and_latest_scan_only` |

## 3. Authorization (API and Web)

| ID | Request | Expected | Automated test |
| --- | --- | --- | --- |
| B-Z1 | **IDOR, scan upload.** `POST /api/v2/shipments/APX-20000002/scans` with `Authorization: Bearer {{courier101}}`, body `{"scans":[{"scanId":"scan::6f1c2d3e-0000-4000-8000-000000000001","trackingNumber":"APX-20000002","scanType":"InTransit","courierId":"CR-102","location":"Hub","scannedAtUtc":"<now, ISO-8601 UTC>"}]}` | 403 ProblemDetails "Courier CR-101 cannot upload scan … recorded by CR-102."; nothing stored | `AuthorizationTests.Courier_cannot_upload_a_scan_of_another_courier_and_nothing_is_stored`, `PostScansV2_ScanOfAnotherCourierId_Returns403` |
| B-Z2 | **IDOR, read.** `GET /api/v2/shipments/APX-20000002/scans` with `{{courier101}}`, for a shipment CR-102 scanned | 200 **by design**: shipments are not owned by a courier (parcels change hands at hubs), and every signed-in courier may read every shipment (SECURITY.md: the Courier client may "Read shipments"). The protected action is *writing* in someone else's name (B-Z1) | `AuthenticationTests.Any_authenticated_role_may_read_in_v1_and_v2` |
| B-Z3 | **Role escalation.** `POST /api/v1/shipments` with `{{courier101}}`, body `{"trackingNumber":"APX-30000001","recipientName":"Ava Example","recipientPhone":"+44 20 7946 0101","recipientAddress":"12 Quay Street","recipientCity":"Harbour Point","weightKg":2.5}` | 403 "The role of your token does not allow this action." | `AuthorizationTests.Courier_cannot_create_replace_or_delete_shipments` |
| B-Z4 | `PUT /api/v1/shipments/APX-20000001` with `{{courier101}}` and the same body without `trackingNumber` | 403 | same test |
| B-Z5 | `DELETE /api/v2/shipments/APX-20000001` with `{{courier101}}` | 403 | same test |
| B-Z6 | `PATCH /api/v2/shipments/APX-20000001/status` with `{{admin}}`, body `{"status":"InTransit"}` | 200 since the Week 6 fix: Courier and Admin may both move a status (the Admin panel uses an Admin token). Before the fix: 403. A token with neither role still gets 403 | `AuthorizationTests.PatchStatus_AdminToken_Returns200`, `AuthorizationTests.PatchStatus_TokenWithNeitherRole_Returns403` |
| B-Z7 | **Web, other branch.** Signed in as `clerk1.br001`: `GET https://localhost:7242/Catalogue?branch=BR002`, then `/Transactions?branch=BR002` and `/?branch=BR002` | 403 page "403 – Access denied" | `AuthorizationTests.Clerk_gets_403_when_naming_another_branch` |
| B-Z8 | **Web, other branch's record.** As `clerk1.br001`, open a transaction and copy its URL `/Transactions/Details/{id}`. Then, as `clerk1.br002`, send that `GET` from Repeater with the BR002 cookie | 403 | `AuthorizationTests.Staff_of_another_branch_get_403_on_a_transaction` |
| B-Z9 | As `manager.br002`, `POST /Transactions/Void/{BR001 id}` with a valid antiforgery token from a BR002 page and `reason=test` | 403 and no void | same test |
| B-Z10 | Any Web `POST` replayed in Repeater **without** `__RequestVerificationToken` | 400 | `AuthorizationTests.Post_without_antiforgery_token_is_rejected` |

## 4. Injection (Intruder or Repeater)

Payload list (Intruder → *Simple list*): `' OR 1=1--`, `'; WAITFOR DELAY '0:0:5'--`, `<script>alert(1)</script>`,
`"><img src=x onerror=alert(1)>`. Watch the status, the length and the **response time** (a 5 s answer means the
WAITFOR ran).

| ID | Request | Expected | Automated test |
| --- | --- | --- | --- |
| B-I1 | `GET /api/v2/shipments?city=§payload§` with `{{courier101}}` | 200, `totalCount: 0`, no SQL error, answer well under 5 s | `InjectionPayloadTests.ListShipments_SqlInCityFilter_IsAValueThatMatchesNothing` |
| B-I2 | `GET /api/v2/shipments/§payload§` | 404 (the route accepts only `APX-` + 8 digits; the database is never asked) | `InjectionPayloadTests.GetShipment_SqlAsTrackingNumber_Returns404WithoutReachingTheDatabase` |
| B-I3 | `GET /api/v2/shipments?status=§payload§&pageSize=§payload§` | 400 ValidationProblemDetails (enum and integer binding) | Model binding; no separate test |
| B-I4 | `POST /api/v1/shipments` with `{{admin}}`, body of B-Z3 with `"recipientName":"§payload§"` and a fresh tracking number; then `GET /api/v2/shipments/<that number>` | 201, then 200 `application/json` with the payload as a JSON string value; `X-Content-Type-Options: nosniff`. Not executed when the URL is opened in a browser | `InjectionPayloadTests.CreateThenGet_ScriptInRecipientName_IsReturnedAsJsonDataWithNoSniff` |
| B-I5 | `POST /api/v2/shipments/APX-20000003/scans` with `{{courier101}}`, scan with `"notes":"§payload§"` and `"location":"§payload§"` | 200; stored as text, returned JSON-encoded by `GET …/scans` | Covered by the JSON pipeline above |
| B-I6 | Web, signed in: `GET /Catalogue?search=§payload§` | 200; SQL payloads show "No product matches this search."; script payloads appear only HTML-encoded (`&lt;script&gt;`, `&quot;&gt;&lt;img …`) in the search box value | `SearchPayloadTests` |
| B-I7 | Web, as `auditor1`: `GET /Catalogue?branch=§payload§` | 400: a branch code must be BR + 3 digits, so the value never reaches a query | `AuthorizationTests.Bad_branch_code_is_a_bad_request` |

## 5. Headers and cookies

Send one request of each kind and read the response headers in Repeater (*Response → Headers*).

| ID | Request | Expected | Automated test |
| --- | --- | --- | --- |
| B-H1 | API `GET /api/v2/shipments` (200), `/api/v2/nope` (404), no token (401) | `X-Content-Type-Options: nosniff` | `ApiSecurityHeadersTests` |
| B-H2 | same | `X-Frame-Options: DENY` | `ApiSecurityHeadersTests` |
| B-H3 | same | `Referrer-Policy: no-referrer` | `ApiSecurityHeadersTests` |
| B-H4 | same | `Content-Security-Policy: default-src 'none'; frame-ancestors 'none'`. `/swagger/index.html` (Development only) has no CSP | `ApiSecurityHeadersTests` |
| B-H5 | API over HTTPS | `Strict-Transport-Security: max-age=31536000; includeSubDomains` **outside Development only**. On localhost in Development it is absent on purpose, so a developer's localhost is never pinned. To see it, run the API with `ASPNETCORE_ENVIRONMENT=Production` and a database connection | `HttpsTests.Production_https_answer_carries_hsts_for_a_year_with_subdomains` |
| B-H6 | Web: sign in (`POST /Account/Login`) | `Set-Cookie: .ApexPost.Auth=…; secure; samesite=strict; httponly` | `CookieFlagTests.SignIn_AuthCookie_IsHttpOnlySecureAndSameSiteStrict`, `SignInTests` |
| B-H7 | Web: `GET /Account/Login`, and a form that fails validation (TempData) | `Set-Cookie: .AspNetCore.Antiforgery.…=…; secure; samesite=strict; httponly` and `Set-Cookie: .ApexPost.TempData=…; secure; samesite=strict; httponly`. Before fix `10a2d5e` the antiforgery cookie had no `secure`; before the S-19 fix the TempData cookie (`.AspNetCore.Mvc.CookieTempDataProvider`) had no `secure` and `samesite=lax` | `CookieFlagTests.LoginPage_AntiforgeryCookie_IsHttpOnlySecureAndSameSiteStrict`, `CookieFlagTests.InvalidForm_TempDataCookie_IsHttpOnlySecureAndSameSiteStrict` |
| B-H8 | Web: any page | `Content-Security-Policy: default-src 'self'; object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'`, `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: strict-origin-when-cross-origin` | `PipelineHeadersTests.Security_headers_are_present` |
| B-H9 | Web over HTTPS | HSTS outside Development only (same reason as B-H5) | `TransportSecurityTests.Hsts_is_sent_outside_development` |

## 6. Screenshots to take

Save them here as `docs/week6/burp/<ID>.png`, for example `B-A3.png`: the Repeater request on the left, the
response on the right, with the status code and the relevant header or body line visible.

The screenshots of the run on 2026-12-15 are in this folder, one per test ID. `B-H1.png` covers B-H1 to B-H4;
B-I6 and B-H7 have a second picture. The "Actual" and "Screenshot" columns in SECURITY-FINDINGS.md section 5 are
filled in from that run.

## 7. Reference run with curl

[a3-http-transcripts.md](a3-http-transcripts.md) holds the real requests and responses for 23 of these IDs, sent
with `curl` (not Burp) by Claude Code on 2026-12-14 against this repository's code: 22 PASS, 1 FAIL (B-H7/H8, the
Web TempData cookie is not `Secure` and uses `SameSite=Lax`). The Burp Repeater run on 2026-12-15
(SECURITY-FINDINGS.md section 5) gave the same answers, and shows B-H7/H8 fixed by S-19 (`4d31a0b`).
