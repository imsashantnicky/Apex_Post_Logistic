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
| S-02 | Manual review | XSS (content sniffing) | `src/ApexPost.Api/Program.cs:42` (pipeline had no `X-Content-Type-Options`) | Low | fixed | `d24e55a` | The API returns user-entered text (recipient name, address, scan notes) and echoes rule messages in ProblemDetails (`ApiExceptionHandler.cs:53`). Without `nosniff`, a browser may sniff a JSON body as HTML. `NoSniffHeader` now sets the header on response start, so it survives the exception handler. Regression test: `NoSniffHeaderTests` (5 cases: 200, 400, 500, 404, 401) all fail without the middleware. |
| S-03 | Manual review | Insecure storage | `src/Courier/ApexPost.Courier.Offline/CourierDatabase.cs:42` | Low | accepted risk | – | The offline scan store (Couchbase Lite Community) is not encrypted. Encryption is an Enterprise feature. A scan holds a tracking number, courier id, location, scan time and optional notes. Tokens are never stored there: they are in `SecureStorage` (`src/Mobile/ApexPost.Courier/Security/SecureStorageTokenStore.cs:25`). The data sits in the app's private folder, which other apps cannot read on a non-rooted device. Synced scans stay on the device until deleted. Adding a purge of old synced scans would reduce the exposure (follow-up). |
| S-04 | Git history review | Hardcoded secret | `.github/workflows/ci.yml:21` | Low | accepted risk | – | The SQL Server password of the CI container is `Ci-<run id>-<attempt>-aA1!`. Anyone who can see the run can derive it. It only opens a throw-away container on the CI runner's localhost, which lives for one run and holds only test data. A random password would need a step before the service container starts, which GitHub Actions does not offer. |
| S-05 | CA5394 | Insecure randomness | `src/ApexPost.Infrastructure/Persistence/Seeding/DevelopmentHistory.cs:80` (14 hits, lines 80–210) | – | false positive | `bb17546` | A seeded `Random` builds fictional development history. It must be repeatable, so a cryptographic generator is wrong here. Seeding runs only in Development. Off in `.editorconfig` for this file only. |
| S-06 | CA5394 | Insecure randomness | `src/Courier/ApexPost.Courier.Offline/Outbox/FakeShipmentUploader.cs:61-62` | – | false positive | `bb17546` | Simulates upload delay and failure in the harness and tests; a seed keeps tests reproducible. Same reasoning as SonarQube S2245 in QUALITY-REPORT.md. Off for this file only. |
| S-07 | CA5394 | Insecure randomness | `tests/ApexPost.Api.Tests/Support/ApiClient.cs:26`, `tests/ApexPost.IntegrationTests/Tracking/TrackingRepositorySqlTests.cs:197,233`, `tests/ApexPost.IntegrationTests/Tracking/TrackingSqlTests.cs:134` | – | false positive | `bb17546` | Test code picks fictional tracking numbers and orders at random to avoid collisions; nothing secret. Off under `tests/**`. |
| S-08 | CA2100 | SQL injection | `tests/ApexPost.IntegrationTests/Support/RawSql.cs:12,22,36`, `Support/ImpersonatingInterceptor.cs:12,22`, `Support/LeastPrivilegeFactory.cs:68`, `Sql/LeastPrivilegeTests.cs:134` | – | false positive | `bb17546` | Test helpers run constant SQL: role set-up, `EXECUTE AS USER` with a constant user name, and permission probes from `[InlineData]`. No request or user input reaches them. Off for these four files only. |
| S-09 | CA5405 | Token validation | `tests/ApexPost.Api.Tests/Support/ApiFactory.cs:96` | – | false positive | `bb17546` | The test lifetime validator checks expiry and not-before against the fake clock and throws on failure. The analyzer only sees that every path that returns, returns `true`. Production uses the default validator. Off for this file only. |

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
| S-02 | `tests/ApexPost.Api.Tests/Security/NoSniffHeaderTests.cs` (5 cases) | `UseNoSniffHeader()` removed → 5 failed; restored → 5 passed |
| S-05 to S-09 | The build itself | Security rules are errors; a new hit outside the named files breaks `dotnet build` |

Full run after the fixes (Release, `--filter "Category!=Measurement"`, SQL Server reachable, NuGetAudit on): build 0 warnings,
**1,998 passed, 0 failed, 0 skipped** (1,992 before plus the 6 new security tests).
