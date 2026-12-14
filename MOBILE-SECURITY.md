# Mobile security – courier client

This is a security review of the courier client against OWASP MASVS v2: `src/Mobile/ApexPost.Courier` (MAUI app,
Android and Windows), `src/Mobile/ApexPost.Courier.ApiClient`, `src/Mobile/ApexPost.Courier.Presentation`, and the
offline store in `src/Courier/ApexPost.Courier.Offline`. It covers each area reviewed, the gaps found and their
fixes (each with a test that fails without the fix), and the risks that are accepted. The findings are also listed
in [SECURITY-FINDINGS.md](SECURITY-FINDINGS.md) section 6.

| ID | Finding | Severity | Status | Fix commit | Test |
| --- | --- | --- | --- | --- | --- |
| M-1 | `android:allowBackup="true"`: the offline database and the SecureStorage preferences could be copied to a cloud backup or a new device | Medium | fixed | `f561c09` | `MobileConfigurationTests` |
| M-2 | Cleartext HTTP not refused explicitly; the app supports Android 5 (API 21), where cleartext is allowed by default before API 28 | Low | fixed | `f561c09` | `MobileConfigurationTests` |
| M-3 | `android:debuggable` | – | no issue | – | `MobileConfigurationTests` (manifest must not set it) |
| M-4 | A 401 cleared the token only on the sync path; lookups kept the refused token in SecureStorage and kept sending it | Medium | fixed | `f1a688a` | `TokenClearingTests` |
| M-5 | Scan notes (recipient names, door codes) and locations stored in plain text in Couchbase Lite | Medium | fixed (fields); residual accepted | `af868b9` | `AesGcmScanFieldCipherTests`, `EncryptedScanStoreTests` |
| M-6 | Since the security analyzers became errors, CA5392 broke the Windows build on a native call without a safe DLL search path | Low | fixed | `26d434d` | Windows build (0 warnings), app starts |

## 1. Token storage

- **Where:** `src/Mobile/ApexPost.Courier/Security/SecureStorageTokenStore.cs` keeps the JWT in MAUI `SecureStorage`
  (Android: Keystore-backed encrypted shared preferences; Windows: DPAPI). There is no `Preferences`, no file and no
  static field. The rest of the app sees only `IAccessTokenStore`.
- **On screen:** a pasted token is typed into a password `Entry` (`IsPassword="True"`) and the property is cleared
  as soon as it is used (`LoginViewModel`). The Development sign-in (`/dev/token`) never shows the token.
- **On every call:** `AuthHeaderHandler` reads the token from the store per request, so a new sign-in or a sign-out
  applies immediately.
- **Logout:** "Sign out" calls `IAccessTokenStore.Clear()` (`SyncStatusViewModel.SignOutAsync`); tested by
  `SyncStatusViewModelTests.Sign_out_clears_the_token_keeps_the_scans_and_opens_sign_in`. The offline scans stay,
  so nothing recorded offline is lost.
- **401 (M-4, fixed):** before, only `CourierSync` cleared the token after a refused upload. Now
  `AuthHeaderHandler` clears the **stored** token whenever the API answers 401 to it, on every call path. A header
  set by the caller (a one-off token) and other statuses (403, 404, 5xx) keep it. `TokenClearingTests` fails
  without the fix.
- **Backup (M-1):** see section 5. SecureStorage's preferences must not be restored to another device anyway: the
  Keystore key that decrypts them never leaves the original device.

## 2. Offline store – what is persisted

`CouchbaseScanRepository` writes one JSON document per scan (`scan::{guid}`) to `AppDataDirectory/CouchbaseData`:

| Field | Personal or secret? | At rest after the fix |
| --- | --- | --- |
| `trackingNumber` | Identifier of a parcel | Plain (queried by an index) |
| `courierId` | Identifier of the courier (`CR-101`) | Plain (queried) |
| `scanType`, `syncStatus`, `scannedAtUtc`, `type` | No | Plain (queried or ordered) |
| `location` | Can be a street address | **AES-256-GCM** (`enc:v1:…`) |
| `notes` | Free text: recipient names, door codes, "left with neighbour …" | **AES-256-GCM** (`enc:v1:…`) |

No token, password or API key is ever stored there.

**The gap (M-5):** Couchbase Lite Community Edition has no database encryption; that is an Enterprise feature.
SQLCipher does not apply because the store is not SQLite. The options were:

1. Encrypt the whole database. This needs Couchbase Lite Enterprise, a licence.
2. Store less: drop notes and location. That would change the scan contract (`notes` is part of it) and lose data
   the courier needs.
3. **Encrypt the sensitive fields** with a key in SecureStorage. This is the option chosen.

**How it works (`af868b9`):**

- `AesGcmScanFieldCipher` encrypts `notes` and `location` with AES-256-GCM, using a random 96-bit nonce per value
  and a 128-bit tag. The same note never gives the same ciphertext, and any change is detected.
- The stored form is `enc:v1:` + Base64(nonce | tag | ciphertext).
- The key is 32 random bytes, created on first use and kept in SecureStorage by `SecureStorageScanKey`, never next
  to the database file.
- `CouchbaseScanRepository(database, keySource)` encrypts on every write and decrypts on every read path (by id,
  pending, failed, by tracking number, list all).
- The query fields stay readable, so the indexed SQL++ queries are unchanged.
- A document written before the fix (no prefix) is still read and gets encrypted the next time it is saved.
- The console harness and older tests use the constructor without a key source, which stores plain text. Only the
  courier app passes the SecureStorage key.

**Tests:** `AesGcmScanFieldCipherTests` (round trip, a new ciphertext every time, legacy plain text, tampering and a
wrong key rejected, key length) and `EncryptedScanStoreTests`. The latter runs on a real embedded Couchbase Lite
database with an in-memory key: the raw document holds `enc:v1:` and no clear text, every read path returns plain
text, and an old plain document stays readable.

**Residual risk (accepted):** tracking numbers, courier ids and timestamps are plain, so on a rooted device someone
could see which parcels a courier handled and when. Encrypting them would break the indexed queries. Full
encryption needs Couchbase Lite Enterprise. If SecureStorage is wiped (app data cleared), the key is gone and the
encrypted fields can no longer be read; the scans are then lost by design rather than readable.

## 3. HTTPS only and certificate validation

- `ApiBaseAddress.Choose` refuses any API address that is not absolute `https://`, so the app does not start with
  an `http://` URL. The embedded `appsettings.json` uses `https://10.0.2.2:7310/` (emulator) and
  `https://localhost:7310/`. `MobileConfigurationTests.AppSettings_ApiBaseUrls_AreHttps` checks both.
- **Certificate validation:** the only `ServerCertificateCustomValidationCallback` is `DevCertificateBypass`. It is
  compiled only in **Debug** (`#if DEBUG` around the whole file and around its single use in `MauiProgram`). Even
  there it accepts an invalid certificate only for `localhost` and `10.0.2.2` (`DevelopmentHosts`); a valid
  certificate is always accepted. Release builds use the platform's default validation.
  `MobileConfigurationTests.CertificateValidationBypass_ExistsOnlyInDebugBuilds` fails if the bypass loses its
  `#if DEBUG` or if any other file in `src/Mobile` or `src/Courier` sets the callback.
- **Cleartext (M-2):** `android:usesCleartextTraffic="false"` refuses `http://` on every Android version. On API 28+
  that is already the default, but the app supports API 21.

## 4. Logging

- `AuthHeaderHandler` never logs. The resilience logs (`ResilienceLog`) write method, path, attempt and reason,
  never headers or bodies. `ResilienceLoggingTests` asserts that the token does not appear in any log message.
- `CourierSync` logs only the trigger and success or failure. The offline store logs database open/close and scan
  ids.
- The Debug log provider is registered only in Debug builds (`#if DEBUG builder.Logging.AddDebug()`). Release
  builds log nothing to the device log.

## 5. Android platform settings

| Setting | Before | After | Why |
| --- | --- | --- | --- |
| `android:allowBackup` | `true` | `false` | No Auto Backup to Google Drive of the database or SecureStorage preferences (M-1) |
| `android:fullBackupContent` | – | `false` | The same for Android 6–11 full backup |
| `android:dataExtractionRules` | – | `@xml/data_extraction_rules` | Android 12+: `allowBackup=false` does not stop **device-to-device transfer**; the rules exclude `root`, `file`, `database`, `sharedpref` and `external` for both cloud backup and device transfer |
| `android:usesCleartextTraffic` | (default) | `false` | M-2 |
| `android:debuggable` | (set by the build) | (set by the build) | MAUI sets it for Debug only; the manifest must not force it. `MobileConfigurationTests` fails if it does (M-3) |

## 6. Windows build (M-6)

Since `AnalysisLevelSecurity=latest-all` (SECURITY-FINDINGS.md), the Windows build of the app failed with CA5392.
The Windows App SDK's generated bootstrap initializer calls a native function without a DLL search path, so Windows
could load that DLL from the current directory or PATH (DLL planting). The main solution does not contain the MAUI
project, so the main CI job did not see it. `Platforms/Windows/DllImportHardening.cs` adds
`[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]`: every native call in the app loads
only from the application folder, System32 and folders added with AddDllDirectory. This is a hardening, not a
suppression; `ApplicationDirectory` alone is itself flagged as unsafe (CA5393). The app builds with 0 warnings and
starts.

## 7. OWASP MASVS v2 mapping

| MASVS control | What the courier app does | Evidence |
| --- | --- | --- |
| **MASVS-STORAGE-1** Secure storage of sensitive data | Token in SecureStorage; notes and location AES-GCM encrypted with a SecureStorage key | §1, §2, M-5 |
| **MASVS-STORAGE-2** No leakage of sensitive data | No backup or device transfer; nothing sensitive in logs; pasted token not left on screen | §4, §5, M-1 |
| **MASVS-CRYPTO-1** Strong, current cryptography | AES-256-GCM with a random nonce per value; platform Keystore / DPAPI for keys | §2 |
| **MASVS-CRYPTO-2** Key management | Key generated with `RandomNumberGenerator`, kept only in SecureStorage, never hard-coded or stored with the data | `SecureStorageScanKey` |
| **MASVS-AUTH-1** Secure authentication | Bearer JWT from the API; Development sign-in only in Development | API side: SECURITY.md |
| **MASVS-AUTH-2** Local session state | Token cleared on sign-out and on any 401; read per request | §1, M-4 |
| **MASVS-AUTH-3** Sensitive operations need authentication | Scan upload needs a Courier token; the API checks the courierId claim | API side: SECURITY.md |
| **MASVS-NETWORK-1** Secure traffic | HTTPS only (address check, cleartext refused); default certificate validation in Release | §3, M-2 |
| **MASVS-NETWORK-2** Identity pinning | **Not done** (accepted): no certificate pinning; the API's public certificate would be pinned in production | §8 |
| **MASVS-PLATFORM-1** Secure IPC | No exported activities, content providers or deep links beyond the MAUI main activity | `AndroidManifest.xml` |
| **MASVS-PLATFORM-3** Secure UI | Password entry for the token; no sensitive data in notifications | §1 |
| **MASVS-CODE-1/2** Up-to-date platform and dependencies | .NET 10, NuGet audit on (high-severity advisories fail the build) | SECURITY-FINDINGS.md S-01 |
| **MASVS-CODE-4** Input validation | Tracking number and courier id patterns (`ScanRules`); SQL++ only with parameters | OFFLINE-DESIGN.md |
| **MASVS-RESILIENCE-1…4** Tampering, debugging, root detection | **Not done** (accepted): no root/jailbreak detection, obfuscation or anti-debugging. `debuggable` is off in Release | §8 |
| **MASVS-PRIVACY-1** Data minimisation | Only what a scan needs is stored; personal free text encrypted; nothing sent except to the API | §2 |

## 8. Accepted risks and follow-ups

| Risk | Why accepted | Follow-up |
| --- | --- | --- |
| No certificate pinning (MASVS-NETWORK-2) | A Development API with a dev certificate; pinning would need the production key | Pin the production API's public key (SPKI) when there is one |
| Tracking numbers, courier ids and times plain at rest | Needed by the indexed queries; Couchbase Lite CE has no database encryption | Couchbase Lite Enterprise encryption |
| No root/jailbreak detection, obfuscation or anti-debugging (MASVS-RESILIENCE) | Internal courier tool; the API enforces every rule server-side | Consider for a public release |
| 1-hour token, no refresh token | Development sign-in; the user signs in again after expiry | OIDC with refresh tokens in production |
