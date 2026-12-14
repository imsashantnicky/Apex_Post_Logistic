# Security findings – static analysis (SAST), Week 6

This file reports the static application security testing of `Apex_Post_Logistic.slnx`. It covers the .NET
security analyzers, the vulnerable-package scan, and a manual review of SQL injection, XSS, insecure storage and
hardcoded secrets across `src/` and `sql/`. Each real finding is fixed and has a regression test. Each analyzer hit
that is not a real problem is explained.

Branch `week6-sast`, reviewed on 2026-12-13.

## 1. Tools and how to run them

| Tool | How | Result |
| --- | --- | --- |
| .NET analyzers (Roslyn) | `Directory.Build.props`: `EnableNETAnalyzers`, `EnforceCodeStyleInBuild`, `AnalysisLevelSecurity=latest-all`; then `dotnet build Apex_Post_Logistic.slnx -c Release` | 56 hits before triage: CA5394 ×40, CA2100 ×14, CA5405 ×2. All are false positives (S-05 to S-09); the build now has 0 warnings |
| NuGet vulnerability audit | `dotnet list Apex_Post_Logistic.slnx package --vulnerable --include-transitive` | 1 vulnerable package (S-01), fixed; output in [docs/week6/security/vulnerable-packages.txt](docs/week6/security/vulnerable-packages.txt) |
| SonarQube | [QUALITY-REPORT.md](QUALITY-REPORT.md) | Its 5 vulnerabilities are explained in QUALITY-REPORT.md section 6 |
| Manual review | `git grep` / ripgrep for the patterns in section 3, then reading each hit | 1 real finding (S-02), 2 accepted risks |
| Git history | `git log --all -p -G "<secret pattern>"` over all 331 commits, and `git log --all -S "Password"` / `-S "ApiKey"` / `-S "SigningKey"` | No real secret ever committed (section 3.4) |
| gitleaks | Not installed on the review machine | Not run. The `git log` searches above cover the same patterns by hand |

`AnalysisModeSecurity=All`, the first setting tried, has no effect in this repository: `AnalysisLevel` already carries a
mode (`latest-recommended`), and the level's mode wins. `AnalysisLevelSecurity=latest-all` is the setting that
switches on every security rule. This was checked by building `ApexPost.Courier.Offline` with each setting: only the
second reported CA5394.

## 2. Findings

| ID | Tool | Category | File:Line | Severity | Status | Fix commit | Reasoning |
| --- | --- | --- | --- | --- | --- | --- | --- |
| S-01 | NuGet audit (NU1903) | Vulnerable dependency | `src/ApexPost.Api/ApexPost.Api.csproj:23` (transitive `Microsoft.Bcl.Cryptography` 10.0.2 via SqlClient 6.1.7 → IdentityModel 8.19.2) | High (GHSA-jhxf-6qff-p2jg) | fixed | `a66f509`, test `26a317c` | The API pins the patched 10.0.16. After the fix, 21 of 21 projects report no vulnerable package, and restore works again with NuGetAudit on. Regression test: `PatchedDependencyTests` fails when the version drops below 10.0.0.16; checked by lowering the pin to 10.0.2. |
| S-02 | Manual review | XSS (content sniffing) | `src/ApexPost.Api/Program.cs:42` (pipeline had no `X-Content-Type-Options`) | Low | fixed | `d24e55a` | The API returns user-entered text (recipient name, address, scan notes) and echoes rule messages in ProblemDetails (`ApiExceptionHandler.cs:53`). Without `nosniff`, a browser may sniff a JSON body as HTML. `NoSniffHeader` set the header on response start, so it survives the exception handler. It was later merged into `ApiSecurityHeaders` (S-11, `19d9ca8`). Regression test: originally `NoSniffHeaderTests` (5 cases: 200, 400, 500, 404, 401), which all failed without the middleware; now `ApiSecurityHeadersTests`. |
| S-03 | Manual review | Insecure storage | `src/Courier/ApexPost.Courier.Offline/CourierDatabase.cs:42` | Low | partly fixed (see M-5); residual accepted | `af868b9` | The offline scan store (Couchbase Lite Community) has no database encryption. Since `af868b9` the personal free-text fields (`notes`, `location`) are AES-256-GCM encrypted with a key in SecureStorage (MOBILE-SECURITY.md M-5). Tracking numbers, courier ids and times stay plain because the indexed queries need them; full encryption would need Couchbase Lite Enterprise. Tokens are never stored there. |
| S-04 | Git history review | Hardcoded secret | `.github/workflows/ci.yml:21` | Low | accepted risk | – | The SQL Server password of the CI container is `Ci-<run id>-<attempt>-aA1!`. Anyone who can see the run can derive it. It only opens a throw-away container on the CI runner's localhost, which lives for one run and holds only test data. A random password would need a step before the service container starts, which GitHub Actions does not offer. |
| S-05 | CA5394 | Insecure randomness | `src/ApexPost.Infrastructure/Persistence/Seeding/DevelopmentHistory.cs:80` (14 hits, lines 80–210) | – | false positive | `bb17546` | A seeded `Random` builds fictional development history. It must be repeatable, so a cryptographic generator is wrong here. Seeding runs only in Development. Off in `.editorconfig` for this file only. |
| S-06 | CA5394 | Insecure randomness | `src/Courier/ApexPost.Courier.Offline/Outbox/FakeShipmentUploader.cs:61-62` | – | false positive | `bb17546` | Simulates upload delay and failure in the harness and tests; a seed keeps tests reproducible. Same reasoning as SonarQube S2245 in QUALITY-REPORT.md. Off for this file only. |
| S-07 | CA5394 | Insecure randomness | `tests/ApexPost.Api.Tests/Support/ApiClient.cs:26`, `tests/ApexPost.IntegrationTests/Tracking/TrackingRepositorySqlTests.cs:197,233`, `tests/ApexPost.IntegrationTests/Tracking/TrackingSqlTests.cs:134` | – | false positive | `bb17546` | Test code picks fictional tracking numbers and orders at random to avoid collisions; nothing secret. Off under `tests/**`. |
| S-08 | CA2100 | SQL injection | `tests/ApexPost.IntegrationTests/Support/RawSql.cs:12,22,36`, `Support/ImpersonatingInterceptor.cs:12,22`, `Support/LeastPrivilegeFactory.cs:68`, `Sql/LeastPrivilegeTests.cs:134` | – | false positive | `bb17546` | Test helpers run constant SQL: role set-up, `EXECUTE AS USER` with a constant user name, and permission probes from `[InlineData]`. No request or user input reaches them. Off for these four files only. |
| S-09 | CA5405 | Token validation | `tests/ApexPost.Api.Tests/Support/ApiFactory.cs:96` | – | false positive | `bb17546` | The test lifetime validator checks expiry and not-before against the fake clock and throws on failure. The analyzer only sees that every path that returns, returns `true`. Production uses the default validator. Off for this file only. |
| S-10 | Manual review (Burp plan B-H7) | Insecure cookie | `src/ApexPost.Web/Composition/WebRegistration.cs:38` (antiforgery cookie used the framework default) | Low | fixed | `10a2d5e` | The antiforgery cookie was `HttpOnly` and `SameSite=Strict` but **not `Secure`**, so a browser would also send it over plain HTTP. `AddAntiforgery` now sets `SecurePolicy=Always`, the same flags as the auth cookie. Regression test: `CookieFlagTests.LoginPage_AntiforgeryCookie_IsHttpOnlySecureAndSameSiteStrict` fails without the fix (`path=/; samesite=strict; httponly`). |
| S-11 | Manual review (Burp plan B-H2 to B-H4) | Missing security headers | `src/ApexPost.Api/Program.cs:42` | Low | fixed | `19d9ca8` | `SecurityHeadersMiddleware` exists only in the Web app; the API sent `nosniff` only. `ApiSecurityHeaders` adds `X-Frame-Options: DENY`, `Referrer-Policy: no-referrer` and `Content-Security-Policy: default-src 'none'; frame-ancestors 'none'`. Swagger UI, which exists in Development only, keeps every header except the CSP. Regression test: `ApiSecurityHeadersTests` (6 cases). |
| S-19 | Manual review (curl B-H7) | Insecure cookie | `src/ApexPost.Web/Composition/WebRegistration.cs:49` (TempData cookie used the framework default) | Low | fixed | `4d31a0b` | The TempData cookie `.AspNetCore.Mvc.CookieTempDataProvider` was sent **without `Secure`** and with `SameSite=Lax`. `RememberForm` stores posted form fields in it, so a browser could send them over plain HTTP. `CookieTempDataProviderOptions` now sets the name `.ApexPost.TempData`, `SecurePolicy=Always`, `SameSite=Strict` and `HttpOnly`. Regression test: `CookieFlagTests.InvalidForm_TempDataCookie_IsHttpOnlySecureAndSameSiteStrict` fails without the fix (`path=/; samesite=lax; httponly`, [s19-red.txt](docs/week6/security/s19-red.txt)). |

**No code suppressions:** there is no `[SuppressMessage]`, no `#pragma` and no `NoWarn`. Each false positive is turned
off in [.editorconfig](.editorconfig) for the narrowest set of files, with the reason as a comment. A new CA2100, CA3xxx
or CA5xxx anywhere else fails the build.

## 3. Manual review by category

### 3.1 SQL injection

| File:Line | Construct | Verdict |
| --- | --- | --- |
| `src/ApexPost.Infrastructure/Repositories/SqlStockAdjuster.cs:49` | `ExecuteSqlAsync($"EXEC dbo.usp_AdjustStock @BranchCode = {code}, …")` with typed `SqlParameter`s | Safe: parameterised |
| `src/ApexPost.Infrastructure/Repositories/Queries/SqlReportQueries.cs:45` | `SqlQuery<DailySalesProcedureRow>($"EXEC dbo.usp_DailyBranchSalesRange @From = {filter.From}, …")` | Safe: parameterised |
| `src/ApexPost.Infrastructure/Repositories/Queries/SqlReportQueries.cs:73` | `SqlQuery<LowStockProcedureRow>($"EXEC dbo.usp_LowStockReport @Threshold = {threshold}, @BranchCode = {code}")` | Safe: parameterised |
| `src/ApexPost.Infrastructure/Persistence/SqlDataStoreHealth.cs:20` | `SqlQuery<string>($"SELECT CONVERT(… DATABASEPROPERTYEX(DB_NAME(), 'Updateability'))")` | Safe: constant, no holes |
| `src/ApexPost.Infrastructure/Persistence/ProcedureScripts.cs:23` | `EXEC(N'…')` around an embedded `.sql` file, quotes doubled | Safe: migration-time, text comes from the assembly, never from a request |
| `sql/procedures/usp_AdjustStock.sql`, `usp_DailyBranchSales.sql:20`, `usp_DailyBranchSalesRange.sql`, `usp_LowStockReport.sql` | Static T-SQL; the only `EXEC` calls another procedure with its parameters | Safe: no `sp_executesql`, no `EXEC(@string)`, no concatenation |
| `sql/migrations/idempotent-migrations.sql:872` | `EXEC(N'ALTER TABLE [Counters] DROP CONSTRAINT ' + @var + ';')` | Safe: EF-generated; `@var` is `QUOTENAME` of a name from `sys.default_constraints` (line 868) |
| `sql/perf/ssms/w2a-plan-before-after.sql:31,36` | `sys.sp_executesql @Query, @Parameters, @branch = 'BR001', …` | Safe: measurement script, parameterised, run by hand |
| `src/Courier/ApexPost.Courier.Offline/Scans/CouchbaseScanRepository.cs:16-24, 124, 171, 182` | Constant SQL++ strings with `$name` placeholders and `query.Parameters` | Safe: values only through `Parameters` |
| `FromSqlRaw`, `ExecuteSqlRaw`, `SqlQueryRaw`, `new SqlCommand` in `src/` | – | None found |

**Already safe – why the interpolated calls are parameterised.** `ExecuteSqlAsync`, `SqlQuery<T>` and `FromSql` take a
`FormattableString`, not a `string`. EF Core turns each `{hole}` into a `DbParameter` (`@p0`, `@p1`, …), or uses the
`SqlParameter` placed in the hole as it is. The values never become part of the SQL text, so a branch code like
`BR001'; DROP TABLE Staff;--` stays a parameter value. The `Raw` variants accept a plain string and would concatenate.
None are used, and CA2100 (on in every build) flags any `string` built into a `SqlCommand`.

### 3.2 XSS

| File:Line | Construct | Verdict |
| --- | --- | --- |
| `src/ApexPost.Web/Views/**/*.cshtml` (43 views) | `@Model…` output | Safe: Razor HTML-encodes every `@` expression; no `Html.Raw`, `MarkupString` or `HtmlString` in `src/` |
| `src/ApexPost.Web/wwwroot/js/site.js` | DOM updates | Safe: no `innerHTML`, `insertAdjacentHTML` or `document.write` |
| `src/ApexPost.Web/Middleware/SecurityHeadersMiddleware.cs:9` | CSP without inline script/style, `nosniff` | Defence in depth for the web app |
| `src/ApexPost.Web/Views/Shared/Status.cshtml:7` | `@Model.Detail` of a ProblemDetails | Safe: encoded |
| `src/ApexPost.Api/Controllers/DevTokenController.cs:44` | 401 detail lists the fictional courier ids | Safe: constant text, the requested id is not echoed |
| `src/ApexPost.Api/Errors/ApiExceptionHandler.cs:53` | 4xx detail = `exception.Message`; 500 = constant | Safe in content: messages are built from validated formats (`APX-\d{8}`, enums), e.g. `ShipmentTrackingService.cs:55`, `TrackedShipment.cs:71,83`, `ShipmentStatusRules.cs:27`. Served as `application/problem+json`, now with `nosniff` (S-02) |

### 3.3 Insecure storage

| File:Line | What is stored or logged | Verdict |
| --- | --- | --- |
| `src/ApexPost.Api/appsettings.Development.json:4`, `src/ApexPost.Web/appsettings.Development.json:4` | `Microsoft.EntityFrameworkCore.Database.Command` at `Information` logs every SQL command | Safe: parameter values appear as `?` unless `EnableSensitiveDataLogging` is on. It is off explicitly in `src/ApexPost.Infrastructure/DependencyInjection.cs:97` and by default for `TrackingDbContext` (`Tracking/TrackingDependencyInjection.cs:30`). Production files log commands only at `Warning` |
| `src/ApexPost.Web/Middleware/RequestLoggingMiddleware.cs:28,34` | Method, path, status, duration | Safe: no query string, headers or body |
| `src/ApexPost.Web/Filters/AuditActionFilter.cs:71` | Audit entries | Safe: scalar route values only, through `AuditRedactor`; never passwords, document numbers or keys |
| `src/ApexPost.Infrastructure/Persistence/Records/IdentityVerificationRecord.cs:16` | Identity document | Safe: `DocumentLast4` only (CHECK `LEN = 4`) |
| `src/Mobile/ApexPost.Courier/Security/SecureStorageTokenStore.cs:17-29` | Courier JWT | Safe: MAUI `SecureStorage` (Android Keystore / Windows DPAPI), never `Preferences` or files |
| `src/Courier/ApexPost.Courier.Offline/Outbox/OutboxService.cs:157` | Failed upload: scan id, tracking number, server reason | Safe: no personal data, no token |
| `src/Courier/ApexPost.Courier.Offline/Scans/ScanChangeMonitor.cs:21` | `logs/listener.log`: scan ids and added/updated/deleted | Safe: no scan content |
| `src/Courier/ApexPost.Courier.Offline/CourierDatabase.cs:42` | Scans in Couchbase Lite | Accepted risk S-03 |

### 3.4 Hardcoded secrets

| Where | What was found | Verdict |
| --- | --- | --- |
| `src/**/appsettings*.json` (6 files) | Log levels, options; `src/ApexPost.Web/appsettings.json:19` "Passwords" holds hashing settings (iterations, minimum length) | Safe: no connection string, key or password |
| `src/*/Properties/launchSettings.json` (3 files) | URLs and environment names | Safe |
| `src/ApexPost.Api/ApexPost.Api.http:40,44,50` | `paste-the-output-of-…` placeholders; the courier token comes from the `/dev/token` response | Safe |
| `setup-secrets.bat:5,6,10` | Asks for the values (`set /p`) and stores them with `dotnet user-secrets` | Safe |
| `scripts/sonar-scan.sh:35`, `scripts/sonar-scan.ps1` | Token from `SONAR_TOKEN` | Safe |
| `tests/**` (e.g. `tests/ApexPost.IntegrationTests/Support/ApexFactory.cs:24`, `tests/ApexPost.UnitTests/Support/InfrastructureHost.cs:14`) | Fixed passwords such as `Demo-password-for-tests` for in-memory test hosts | Safe: test-only, fictional, not valid anywhere else. The JWT signing key is random per run (`tests/ApexPost.Api.Tests/Support/TestTokens.cs:22`) |
| Git history (331 commits, all branches) | Patterns: `Password=`, `ApiKey`, `SigningKey`, `ConnectionStrings`, `AccountKey=`, `-----BEGIN`, `sq[pua]_` tokens | Only test fixtures, documentation of the search itself, the `<password>` placeholder in `setup-secrets.bat` (`96fba31`) and the CI password of S-04. The first CI version (`1977382`) used `${{ secrets.MSSQL_SA_PASSWORD }}` |

**Already safe – secrets.** Real values live only in user-secrets or environment variables (`setup-secrets.bat`,
`SONAR_TOKEN`, CI env). `.gitignore` excludes `secrets.json`, `.env` and key files, and the API reads signing keys
from `dotnet user-jwts`.

## 4. Regression tests

| Finding | Test | Proof that it guards the fix |
| --- | --- | --- |
| S-01 | `tests/ApexPost.Api.Tests/Security/PatchedDependencyTests.cs` | Pin lowered to 10.0.2 → fails with "Microsoft.Bcl.Cryptography 10.0.0.2 is below 10.0.0.16"; restored → passes |
| S-02, S-11 | `tests/ApexPost.Api.Tests/Security/ApiSecurityHeadersTests.cs` (6 cases) | `UseApiSecurityHeaders()` removed → 6 failed; restored → 6 passed (the original `NoSniffHeaderTests` were checked the same way: 5 failed) |
| S-10 | `tests/ApexPost.IntegrationTests/Security/CookieFlagTests.cs` (2 cases) | Fix stashed → antiforgery case failed; restored → passed |
| S-19 | `tests/ApexPost.IntegrationTests/Security/CookieFlagTests.cs` (`InvalidForm_TempDataCookie_…`) | Before the fix → failed (`path=/; samesite=lax; httponly`); with the fix → passed |
| S-05 to S-09 | The build itself | Security rules are errors; a new hit outside the named files breaks `dotnet build` |

Full run after the fixes (Release, `--filter "Category!=Measurement"`, SQL Server reachable, NuGetAudit on): build 0 warnings,
**1,998 passed, 0 failed, 0 skipped** on `week6-sast` (1,992 before plus the 6 new security tests). On `week6-burp`, after
S-10, S-11 and the Burp tests: **2,014 passed, 0 failed, 0 skipped**. On `week6-final-evidence`, after S-19, the
Admin status-change fix and the 409 messages (2026-12-14, Windows, local SQL Server; `-warnaserror` build 0 warnings):
**2,141 passed, 0 failed, 0 skipped** in 10 test projects.

## 5. Burp testing

The plan, with the full requests, headers and bodies, is in
[docs/week6/burp/BURP-PLAN.md](docs/week6/burp/BURP-PLAN.md). It runs on localhost only:
API `https://localhost:7310`, Web `https://localhost:7242`.
"Vulnerable?" and "Re-test result" come from the code review and from the automated test named in the plan. Each was
run on branch `week6-burp` and passed after the fixes. "Actual" marked "(curl)" comes from the curl reference run in
[a3-http-transcripts.md](docs/week6/burp/a3-http-transcripts.md) (Claude Code, Linux container, 2026-12-14, this
repository's code). Rows that run did not cover stay TODO; the curl run's own "B-I5" tested `<script>` in the URL
(404, not reflected), not the scan payloads in the table's B-I5. "Screenshot" is filled in from the manual Burp run.

| Test ID | Request | Expected | Actual | Vulnerable? | Fix commit | Re-test result | Screenshot |
| --- | --- | --- | --- | --- | --- | --- | --- |
| B-A1 | API `GET /api/v2/shipments/APX-20000001`, no `Authorization` | 401 ProblemDetails, `WWW-Authenticate: Bearer` | 401, `www-authenticate: Bearer`, ProblemDetails (curl) | No | – | Pass (`AuthenticationTests`) | TODO |
| B-A2 | Same, expired token (`dotnet user-jwts … --expires-on <past>`) | 401 "token has expired" | 401, `www-authenticate: Bearer error="invalid_token"`, "The bearer token has expired." (curl) | No | – | Pass (`AuthenticationTests`) | TODO |
| B-A3 | Same, `alg=none` token with empty signature | 401 "not valid" | 401, `www-authenticate: Bearer error="invalid_token"`, "The bearer token is not valid." (curl) | No | – | Pass (`TokenTamperingTests`) | TODO |
| B-A4 | `POST /api/v1/shipments`, courier token with role edited to Admin, signature kept | 401, nothing created | 401, `error="invalid_token"`, nothing created; sent to `/api/v2/shipments` (curl) | No | – | Pass (`TokenTamperingTests`) | TODO |
| B-A5 | `GET /api/v2/shipments`, last signature character changed | 401 | 401, `www-authenticate: Bearer error="invalid_token"` (curl) | No | – | Pass (`AuthenticationTests`) | TODO |
| B-A6 | `GET /api/v2/partner/shipments/APX-20000001`, no `X-Api-Key` | 401, `WWW-Authenticate: ApiKey` | 401, `www-authenticate: ApiKey` (curl) | No | – | Pass (`PartnerApiKeyTests`) | TODO |
| B-A7 | Same, `X-Api-Key: wrong-key-123` | 401, key not echoed | 401, "The API key is not valid.", key not echoed (curl) | No | – | Pass (`PartnerApiKeyTests`) | TODO |
| B-A8 | Same, bearer token instead of the key | 401 | 401, "An API key is required." (curl) | No | – | Pass (`PartnerApiKeyTests`) | TODO |
| B-Z1 | `POST /api/v2/shipments/APX-20000002/scans` as CR-101 with a scan of `courierId` CR-102 | 403, nothing stored | 403 "Courier CR-101 cannot upload scan …, which was recorded by CR-102."; sent to APX-20000005 (curl) | No | – | Pass (`AuthorizationTests`) | TODO |
| B-Z2 | `GET /api/v2/shipments/APX-20000002/scans` as CR-101 (shipment scanned by CR-102) | 200 by design: shipments have no owning courier | 200 with the scans; run the other way round: CR-102 read APX-20000001 scanned by CR-101 (curl) | No (design) | – | Pass (`AuthenticationTests`) | TODO |
| B-Z3 | `POST /api/v1/shipments` with a Courier token | 403 | 403 "The role of your token does not allow this action."; sent to `/api/v2/shipments` (curl) | No | – | Pass (`AuthorizationTests`) | TODO |
| B-Z4 | `PUT /api/v1/shipments/APX-20000001` with a Courier token | 403 | TODO | No | – | Pass (`AuthorizationTests`) | TODO |
| B-Z5 | `DELETE /api/v2/shipments/APX-20000001` with a Courier token | 403 | 403; sent to APX-20000011 (curl) | No | – | Pass (`AuthorizationTests`) | TODO |
| B-Z6 | `PATCH /api/v2/shipments/APX-20000001/status` with an Admin token | 200 (Courier or Admin since the Week 6 fix; 403 before) | 403 before the fix; sent to APX-20000004 (curl) | No (design change) | `25d5d12` | Pass (`AuthorizationTests.PatchStatus_*`) | TODO |
| B-Z7 | Web as `clerk1.br001`: `/Catalogue?branch=BR002`, `/Transactions?branch=BR002`, `/?branch=BR002` | 403 page | TODO | No | – | Pass (`AuthorizationTests`) | TODO |
| B-Z8 | Web as `clerk1.br002`: `GET /Transactions/Details/{BR001 id}` | 403 | TODO | No | – | Pass (`AuthorizationTests`) | TODO |
| B-Z9 | Web as `manager.br002`: `POST /Transactions/Void/{BR001 id}` | 403, no void | TODO | No | – | Pass (`AuthorizationTests`) | TODO |
| B-Z10 | Web `POST` without `__RequestVerificationToken` | 400 | 400 ProblemDetails "The request could not be processed." (curl) | No | – | Pass (`AuthorizationTests`) | TODO |
| B-I1 | `GET /api/v2/shipments?city=' OR 1=1--` and `'; WAITFOR DELAY '0:0:5'--` | 200, `totalCount: 0`, < 5 s | 200, `"totalCount":0` for both payloads, 0.06 s and 0.01 s (curl) | No | – | Pass (`InjectionPayloadTests`) | TODO |
| B-I2 | `GET /api/v2/shipments/' OR 1=1--` | 404 (route constraint) | 404 (curl) | No | – | Pass (`InjectionPayloadTests`) | TODO |
| B-I3 | `GET /api/v2/shipments?status=<payload>&pageSize=<payload>` | 400 ValidationProblemDetails | 400 `application/problem+json`, errors for `status` and `pageSize` (curl) | No | – | Model binding (no own test) | TODO |
| B-I4 | `POST /api/v1/shipments` with `recipientName` `<script>alert(1)</script>` / `"><img src=x onerror=alert(1)>`, then `GET` | 201; 200 `application/json` + `nosniff`, value is JSON data | GET only: 200 `application/json`, `x-content-type-options: nosniff`, payload as JSON string (curl) | No (S-02 hardening) | `d24e55a` | Pass (`InjectionPayloadTests`) | TODO |
| B-I5 | `POST …/scans` with the payloads in `notes` and `location` | 200, stored as text, returned as JSON | TODO | No | – | Same JSON pipeline as B-I4 | TODO |
| B-I6 | Web `GET /Catalogue?search=<payload>` (all four payloads) | SQL: "No product matches this search."; script: HTML-encoded only | TODO | No | – | Pass (`SearchPayloadTests`) | TODO |
| B-I7 | Web as `auditor1`: `GET /Catalogue?branch=<payload>` | 400 | TODO | No | – | Pass (`AuthorizationTests`) | TODO |
| B-H1 | API any answer (200, 404, 401, 500) | `X-Content-Type-Options: nosniff` | `x-content-type-options: nosniff` on a 404 (curl) | Yes (before S-02) | `d24e55a` | Pass (`ApiSecurityHeadersTests`) | TODO |
| B-H2 | API any answer | `X-Frame-Options: DENY` | `x-frame-options: DENY` on a 404 (curl) | Yes (S-11) | `19d9ca8` | Pass (`ApiSecurityHeadersTests`) | TODO |
| B-H3 | API any answer | `Referrer-Policy: no-referrer` | `referrer-policy: no-referrer` on a 404 (curl) | Yes (S-11) | `19d9ca8` | Pass (`ApiSecurityHeadersTests`) | TODO |
| B-H4 | API any answer (not `/swagger`) | `Content-Security-Policy: default-src 'none'; frame-ancestors 'none'` | `content-security-policy: default-src 'none'; frame-ancestors 'none'` on a 404 (curl) | Yes (S-11) | `19d9ca8` | Pass (`ApiSecurityHeadersTests`) | TODO |
| B-H5 | API over HTTPS | HSTS 1 year + subdomains outside Development; absent in Development by design | 200, no HSTS header in Development (curl) | No | – | Pass (`HttpsTests`) | TODO |
| B-H6 | Web `POST /Account/Login` | `.ApexPost.Auth` cookie: `secure; samesite=strict; httponly` | TODO | No | – | Pass (`CookieFlagTests`, `SignInTests`) | TODO |
| B-H7 | Web `GET /Account/Login` | Antiforgery cookie: `secure; samesite=strict; httponly` | Antiforgery cookie `secure; samesite=strict; httponly`. New finding: the TempData cookie has no `secure` and `samesite=lax` (curl) | Yes (S-10: no `secure`; S-19: TempData cookie) | `10a2d5e`, `4d31a0b` | Pass (`CookieFlagTests`, 3 cases) | TODO |
| B-H8 | Web any page | CSP, `nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: strict-origin-when-cross-origin` | CSP `default-src 'self'; …; frame-ancestors 'none'`, `nosniff`, `DENY`, `strict-origin-when-cross-origin` (curl) | No | – | Pass (`PipelineHeadersTests`) | TODO |
| B-H9 | Web over HTTPS | HSTS outside Development only | TODO | No | – | Pass (`TransportSecurityTests`) | TODO |

**IDOR decision (B-Z2).** A courier may read any shipment and its scans. This is intended, not an IDOR: the data model
has no owning courier (parcels change hands at hubs), and SECURITY.md lists "Read shipments" for the Courier role.
What a courier cannot do is act in another courier's name: B-Z1 is refused with 403 before anything is read or
stored. If shipments ever get an assigned courier, the read endpoints would need the same ownership check.

## 6. Mobile (courier client)

Review of `src/Mobile/*` and `src/Courier/*` against OWASP MASVS v2. The details, including what is persisted, the
MASVS mapping and the accepted risks, are in [MOBILE-SECURITY.md](MOBILE-SECURITY.md).

| ID | Tool | Category | File:Line | Severity | Status | Fix commit | Reasoning |
| --- | --- | --- | --- | --- | --- | --- | --- |
| S-12 (M-1) | Manual review | Insecure storage (backup) | `src/Mobile/ApexPost.Courier/Platforms/Android/AndroidManifest.xml:9` | Medium | fixed | `f561c09` | `allowBackup` was true, so Auto Backup and device transfer could copy the offline database and the SecureStorage preferences off the device. Now `allowBackup` and `fullBackupContent` are false and `data_extraction_rules.xml` excludes every domain for cloud backup and device transfer. Regression test: `MobileConfigurationTests` |
| S-13 (M-2) | Manual review | Cleartext traffic | same manifest | Low | fixed | `f561c09` | The app supports Android 5 (API 21), where cleartext HTTP is allowed by default before API 28. `usesCleartextTraffic="false"`; API addresses must be `https://` (`ApiBaseAddress`, tested) |
| S-14 (M-4) | Manual review | Session handling | `src/Mobile/ApexPost.Courier.ApiClient/Auth/AuthHeaderHandler.cs` | Medium | fixed | `f1a688a` | Only the sync path cleared a token the API refused; a lookup kept the dead token in SecureStorage. `AuthHeaderHandler` now clears the stored token on any 401 for it. Regression test: `TokenClearingTests` (fails without the fix) |
| S-15 (M-5) | Manual review | Personal data at rest | `src/Courier/ApexPost.Courier.Offline/Scans/ScanDocumentMapper.cs` | Medium | fixed (fields); residual accepted | `af868b9` | Notes (recipient names, door codes) and locations were plain text in Couchbase Lite. Now AES-256-GCM per field with a SecureStorage key; query fields stay plain for the indexes. Regression tests: `AesGcmScanFieldCipherTests`, `EncryptedScanStoreTests` |
| S-16 (M-6) | CA5392 (.NET analyzers) | Native library loading | `src/Mobile/ApexPost.Courier/Platforms/Windows/DllImportHardening.cs` | Low | fixed | `26d434d` | Since `AnalysisLevelSecurity=latest-all`, the Windows build of the app failed on the Windows App SDK bootstrap P/Invoke, which had no DLL search path (DLL planting). An assembly-wide `DefaultDllImportSearchPaths(SafeDirectories)` hardens every P/Invoke, with no suppression; the app builds with 0 warnings and starts |
| S-17 | Manual review | Certificate validation | `src/Mobile/ApexPost.Courier/Security/DevCertificateBypass.cs` | – | no issue (guarded) | – | The only custom certificate callback is compiled in Debug only and accepts an invalid certificate only for `localhost` and `10.0.2.2`. `MobileConfigurationTests` fails if it loses `#if DEBUG` or if another callback appears |
| S-18 | Manual review | Identity pinning, root detection (MASVS-NETWORK-2, RESILIENCE) | – | Low | accepted risk | – | No certificate pinning and no root or tamper detection in this internal tool; the API enforces every rule. Follow-ups are in MOBILE-SECURITY.md section 8 |

Already safe: the token is in SecureStorage, never in Preferences, files or logs; it is cleared on sign-out
(`SyncStatusViewModelTests`). The resilience logs never contain the token (`ResilienceLoggingTests`).
`android:debuggable` is left to the build configuration (Debug only).
