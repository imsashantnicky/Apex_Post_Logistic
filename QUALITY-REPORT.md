# Quality report – SonarQube static analysis (Week 6)

This report covers the SonarQube Community Edition analysis of `Apex_Post_Logistic.slnx`. It describes the baseline,
the quality gate, the fixes made and the issues explained as false positives. The numbers come from
the SonarQube dashboard, together with the screenshots in [docs/week6/sonar/](docs/week6/sonar/).

## 1. Tooling and how to run

| Part | File | Purpose |
| --- | --- | --- |
| Server | [docker-compose.sonar.yml](docker-compose.sonar.yml) | `sonarqube:community` on port 9000, data in named volumes |
| Scanner | [dotnet-tools.json](dotnet-tools.json) | `dotnet-sonarscanner` (begin/end around the build); `dotnet-coverage` for one-off coverage files |
| Coverage | [coverage.runsettings](coverage.runsettings) | coverlet writes `coverage.opencover.xml`; `Generated/`, `Migrations/` and `*.g.cs` excluded |
| Coverage collector | [tests/Directory.Build.props](tests/Directory.Build.props) | `coverlet.collector` for every test project |
| Scan scripts | [scripts/sonar-scan.ps1](scripts/sonar-scan.ps1), [scripts/sonar-scan.sh](scripts/sonar-scan.sh) | begin → build → tests with coverage → end |

```bash
docker compose -f docker-compose.sonar.yml up -d     # then create a token at http://localhost:9000
export SONAR_TOKEN="<token>"                          # PowerShell: $env:SONAR_TOKEN = "<token>"
./scripts/sonar-scan.sh -p:NuGetAudit=false           # PowerShell: ./scripts/sonar-scan.ps1 -BuildArgs '-p:NuGetAudit=false'
```

The project key is `ApexPost`. The token is only read from the environment and is never stored in a file.
`-p:NuGetAudit=false` is needed only while the NU1903 advisory on a transitive package blocks restore. README section
"Running SonarQube" has the details.

## 2. Baseline

First analysis of branch `week6-security-admin` at commit `b4a070e`, before any fix (SonarQube 26.11, 2026-12-13).
The raw issue list is saved in [docs/week6/sonar/baseline-issues.json](docs/week6/sonar/baseline-issues.json)
(git author fields blanked).

| Metric | Baseline |
| --- | --- |
| Lines of code | 19,003 |
| Coverage (overall / line / branch) | 93.5 % / 95.1 % / 87.5 % |
| Bugs (Reliability rating) | 0 (A) |
| Vulnerabilities (Security rating) | 5 (E) |
| Security hotspots | 0 |
| Code smells (Maintainability rating) | 51 (A) |
| Technical debt | 4 h 30 min (270 min) |
| Duplicated lines | 1.8 % |
| Quality gate (Sonar way) | Passed |

Open issues by rule in the baseline export (56 issues):

| Rule | Type | Severity | Count | Where |
| --- | --- | --- | --- | --- |
| S2699 | Code smell | Blocker | 1 | `tests/ApexPost.UnitTests/Measurements/GeneratedSqlMeasurements.cs` |
| S6418 | Vulnerability | Blocker | 2 | `ApexPostDbContextFactory.cs`, `TrackingDbContextFactory.cs` |
| S4502 | Vulnerability | Critical | 1 | `src/ApexPost.Web/Controllers/ErrorController.cs` |
| S2245 | Vulnerability | Major | 2 | `src/Courier/ApexPost.Courier.Offline/Outbox/FakeShipmentUploader.cs` |
| S6966 | Code smell | Major | 29 | `CourierHarness.cs` (23), `ShipmentDemo.cs` (4), consumer `Program.cs` (2) |
| S6845 | Code smell | Major | 14 | Razor views with a scrollable table wrapper |
| S6932 | Code smell | Major | 3 | `CatalogueController.cs` (2), v1 `ShipmentsController.cs` (1) |
| S1313 | Code smell | Minor | 1 | `src/Mobile/ApexPost.Courier.ApiClient/Http/DevelopmentHosts.cs` |
| xUnit1045 | Code smell | Info | 2 | `ProblemExceptionHandlerTests.cs`, `ApexJsonTests.cs` |
| AV0025 | Code smell | Info | 1 | `src/ApexPost.Api/OpenApi/ApiDocumentation.cs` |

The project used the default profile **Sonar way core**, in which S3776 (cognitive complexity) is **not active**. So the
baseline could not report complex methods. Section 5 explains how the scores were measured anyway.

## 3. Quality gate definition

The built-in **Sonar way** gate checks only *new code*: no new issues, new-code coverage ≥ 80 %, new duplication
≤ 3 % and all new security hotspots reviewed. A first analysis has no new code, so the baseline passed the gate
even with a Security rating of E. A gate for this project should therefore also check the *overall* code.
The proposed custom gate **ApexPost way** is set up in *Quality Gates → Create* (this needs an administrator, so it
is not scripted):

| Condition | Scope | Threshold | Why (risk) |
| --- | --- | --- | --- |
| Security rating | Overall | A | The API issues JWTs, checks partner API keys and stores identity-document digits (risk map R4, R8 in [TESTING-STRATEGY.md](TESTING-STRATEGY.md)). Any open vulnerability is either fixed or resolved with a written reason. |
| Security hotspots reviewed | New code | 100 % | Hotspots are code that needs a human check, such as auth or crypto. An unreviewed one is an open question in the security boundary. |
| Reliability rating | Overall | A | A bug in the status lifecycle or scan upload shows customers the wrong parcel state (R1, R3, R12). |
| Issues | New code | 0 | Keeps the baseline from growing. Each step fixes what it adds. |
| Coverage | New code | ≥ 80 % | Business rules carry the highest risk and are unit-tested; 80 % leaves room for glue code (`Program.cs`, console output). |
| Coverage | Overall | ≥ 85 % | The suite already exceeds this, so a drop means tests were lost, not that code is hard to test. |
| Duplicated lines | New code | ≤ 3 % | Copied validation or mapping code drifts apart. Each rule has one home (`ScanRules`, `TrackingFormats`). |
| Cognitive complexity (S3776, threshold 15) | Profile rule, via "Issues = 0" | active | Complex methods hide branches that tests miss. The profile must extend "Sonar way core" with S3776, or this guard is missing (section 2). |

## 4. Fixes made

| Rule | Severity | File(s) | Before | After | Commit |
| --- | --- | --- | --- | --- | --- |
| S2699 | Blocker | `tests/ApexPost.UnitTests/Measurements/GeneratedSqlMeasurements.cs` | The measurement wrote `docs/perf/ef-tostring.sql` and asserted nothing, so it could never fail | Asserts that each of the 4 sections contains a `SELECT` and that the file holds the generated text; the written file is unchanged | `b100cd9` |
| S6966 | Major | `src/Courier/ApexPost.Courier.Harness/CourierHarness.cs`, `src/ApexPost.Client.Consumer/ShipmentDemo.cs`, `src/ApexPost.Client.Consumer/Program.cs` | 29 blocking `TextWriter.WriteLine` calls inside async methods | `await ….WriteLineAsync(…)`, same text; harness tests (75) and `GeneratedClientTests` (7) pass | `7bfdd55` |
| xUnit1045 | Info | `tests/ApexPost.IntegrationTests/Middleware/ProblemExceptionHandlerTests.cs` | `TheoryData<Exception, int>`: instances cannot be serialized, so Test Explorer showed one test | `TheoryData<Type, int>`, exception created in the test; the 6 rows are listed one by one | `a81a014` |
| S3776 | Critical (when active) | `src/ApexPost.Application/Tracking/ShipmentTrackingService.cs` | `TryRecordAsync` cognitive complexity 11 | 2 (helpers 3, 1, 5) | `fb1fd46` |

The tooling commits before the fixes: `d9c408d` (server, tools, runsettings), `4693190` (layering guards ignore the
coverlet tracker type), `b4a070e` (scan scripts, README) and `626fc8f` (project key `ApexPost`, `-k:`/`-d:` arguments
for Git Bash).

Test run after all fixes (commit `fb1fd46`, Release, `--filter "Category!=Measurement"`, SQL Server reachable):
**1,992 passed, 0 failed, 0 skipped** in 9 test projects (1,979 before plus the 13 pinning cases of section 5).
Build: 0 warnings, 0 errors. The test changes have rows in the review table of [TESTING-STRATEGY.md](TESTING-STRATEGY.md) (5.2).

## 5. Cognitive complexity refactor

S3776 is not in the active profile (section 2). To score every method anyway, the SonarAnalyzer.CSharp the scanner
had downloaded (10.35) was run in a local build with S3776 switched on and its threshold set to 1. The analyzer then
reports the score of every method above 1. This was a one-off build with a scratch ruleset; nothing was committed.

- **No method reaches the threshold of 15.** The highest scores were 14 (a test helper,
  `EnumSchemaTests.cs:44`) and **11 in production code: `ShipmentTrackingService.TryRecordAsync`**, the per-scan
  decision of every scan upload.
- Because it was the most complex production method, it was refactored anyway (11 → 2) to make it easier to read,
  with no change in behaviour.

| Method | Before | After |
| --- | --- | --- |
| `TryRecordAsync` | 11 | 2 |
| `RejectionBeforeLoading` (new: format, shipment of the route, scan age) | – | 3 |
| `FindOnceAsync` (new: one load per shipment per batch) | – | 1 |
| `Apply` (new: transition check, stage scan, move status) | – | 5 |

Technique: extract method per stage, guard clauses, and early `return` of the first rejection reason. The checks run
in the same order and return the same messages.

**Tests that pin the behaviour** ([ScanRecordingPinTests.cs](tests/ApexPost.Tracking.UnitTests/Services/ScanRecordingPinTests.cs),
10 methods / 13 cases, committed in `d2ce742` and green **before** the refactor commit `fb1fd46`):

| Test | Pins |
| --- | --- |
| `UploadScansAsync_MalformedTrackingNumber_RejectsWithFormatReasonWithoutLoading` | Format reason; no repository read |
| `UploadShipmentScansAsync_ScanOfAnotherShipment_RejectsWithShipmentReason` | Shipment-of-the-route reason |
| `UploadShipmentScansAsync_OtherShipmentAndTooOld_ReportsShipmentReasonFirst` | Order of the checks |
| `UploadScansAsync_ScanOlderThanLimit_RejectsWithAgeReasonWithoutLoading` | Age reason before any load |
| `UploadScansAsync_UnknownTrackingNumber_RejectsAsUnknown` | Unknown tracking number |
| `UploadScansAsync_BackwardOrAfterFinalScan_RejectsWithTransitionReason` (4 rows) | Backward move, repeat of a final status, move after Delivered |
| `UploadScansAsync_ScanRepeatsCurrentStatus_AcceptsAndKeepsStatus` | Repeat of a non-final status is stored without a move |
| `UploadScansAsync_ForwardScan_AcceptsAndMovesShipment` | Forward move and one commit |
| `UploadScansAsync_MalformedCourierId_RejectsWithDomainMessageAndKeepsStatus` | `DomainException` message becomes the reason; nothing staged |
| `UploadScansAsync_TwoScansOfOneShipment_LoadsShipmentOnceAndAppliesBoth` | Per-batch cache; oldest scan first |

## 6. Suppressed rules and justification

**No rule is suppressed in code.** There is no `[SuppressMessage]`, no `.editorconfig` severity change for a Sonar
rule, no `#pragma` and no `NoWarn` (project rule). The issues below are not defects. They should be resolved in the
SonarQube UI (*Issues → status → False positive* or *Accept*) with the reason given here, so the decision stays
visible and reviewable on the server:

| Rule | Location | Resolution | Justification |
| --- | --- | --- | --- |
| S6418 (Blocker) | `ApexPostDbContextFactory.cs:13`, `TrackingDbContextFactory.cs:13` | False positive | `WebUserSecretsId` is the `UserSecretsId` GUID of the web project, the same value as in `ApexPost.Web.csproj`. It names the local secrets folder that the design-time factory reads. It is an identifier, not a credential; the connection string itself stays in user-secrets. |
| S4502 (Critical) | `ErrorController.cs:17` | Accept (by design) | `[IgnoreAntiforgeryToken]` is required: the error page is the re-execute target of failed requests and keeps their verb, so a POST rejected for a bad antiforgery token must render the 400 page instead of failing again. The controller changes no business state, and a direct visit records nothing (see its XML comment). |
| S2245 (Major) | `FakeShipmentUploader.cs:35` | False positive | `Random` only simulates upload failures in the offline harness and its tests. A seed makes the tests reproducible; no security decision uses it. |
| S6932 (Major) | `CatalogueController.cs:90-91` | Accept | `AfterFormError` is a hook that `DomainExceptionFilter` calls after the action has run. It has no action parameters, so reading the posted SKU from `Request.Form` is the only way to redirect back to the right form. |
| S6932 (Major) | v1 `ShipmentsController.cs:117` | Accept | The route value `version` decides whether `Location` points to `/api/v1/…` or the `/api/shipments` alias. Binding it as a parameter would add a parameter to the frozen v1 contract (`contracts/v1.json`). |
| S6845 (Major) | 14 Razor views (`<div class="table-wrap" tabindex="0" role="region">`) | False positive | The wrapper scrolls wide tables horizontally. `tabindex="0"` with a role and label lets keyboard users focus and scroll it (WCAG 2.1.1 Keyboard). Removing it would make the table unreachable by keyboard. |
| S1313 (Minor) | `DevelopmentHosts.cs:9` | Accept | `10.0.2.2` is the Android emulator's fixed alias for the host PC. The certificate bypass that uses it exists only under `#if DEBUG`. |
| xUnit1045 (Info) | `tests/Mobile/ApexPost.Courier.ApiClient.Tests/Json/ApexJsonTests.cs:30` | Accept | The rows are DTOs of 10 different types, and the test proves each one round-trips. Typed rows would need a factory per type for no extra assurance. |
| AV0025 (Info) | `ApiDocumentation.cs:49` | Accept | The document description is set by `ApexDocumentTransformer`. Adding an assembly description would change the committed OpenAPI contracts. |

## 7. After numbers

Second analysis after the fixes: `scripts/sonar-scan.sh` on commit `b2aa996`, same server and profile, 2026-12-13.
"Change" is after minus baseline.

| Metric | Baseline | After | Change |
| --- | --- | --- | --- |
| Open issues | 56 | 25 | −31 |
| Bugs | 0 (A) | 0 (A) | 0 |
| Vulnerabilities (open, not resolved) | 5 | 5 | 0 |
| Security rating | E | E | – |
| Code smells | 51 | 20 | −31 |
| Maintainability rating | A | A | – |
| Technical debt | 270 min | 115 min | −155 min (−57 %) |
| Coverage (overall / line / branch) | 93.5 / 95.1 / 87.5 % | 93.5 / 95.1 / 87.5 % | 0 |
| Duplicated lines | 1.8 % | 1.8 % | 0 |
| Lines of code | 19,003 | 19,019 | +16 |
| Quality gate (Sonar way) | Passed | Passed | – |

The measured drop matches the fixes exactly: S2699 −1, S6966 −29, xUnit1045 −1, so 31 fewer issues. No fix added
an issue, and coverage did not change. The 25 issues still open are exactly the ones in section 6: S6845 14, S6932 3,
S6418 2, S2245 2, S4502 1, S1313 1, xUnit1045 1 and AV0025 1. The Security rating stays E until the 5
vulnerabilities among them (S6418, S4502, S2245) are resolved in the UI as False positive or Accepted.

## 8. Screenshots

Screenshots of the SonarQube dashboard for project `ApexPost`, taken on 2026-12-13 (baseline at 18:45, after
the fixes at 19:12). The dashboard groups issues by software quality (Security, Reliability, Maintainability). One
issue can count in more than one quality, so the three numbers add up to more than the total.

| Software quality | Baseline | After | Change |
| --- | --- | --- | --- |
| Issues (total) | 56 | 25 | −31 |
| Security | 9 (E) | 9 (E) | 0 |
| Reliability | 46 (C) | 17 (C) | −29 (S6966 "Awaitable method should be used") |
| Maintainability | 21 (A) | 19 (A) | −2 |
| Coverage / Duplications | 93.5 % / 1.8 % | 93.5 % / 1.8 % | 0 |
| Quality gate (Sonar way) | Passed | Passed | – |

### Baseline (first analysis)

Project overview: gate Passed, 56 issues, 1.8 % duplication, 93.5 % coverage.

![Baseline overview](docs/week6/sonar/01-baseline-overview.png)

Summary, overall code: Security E (9), Reliability C (46), Maintainability A (21).

![Baseline summary](docs/week6/sonar/06-baseline-summary.png)

Security snapshot: 9 issues; top rules are model binding (3), pseudorandom numbers (2), secrets (2),
IP addresses (1) and CSRF protection (1).

![Baseline security](docs/week6/sonar/02-baseline-security.png)

![Baseline security closed](docs/week6/sonar/03-baseline-security-closed.png)

Reliability snapshot: 46 issues, 29 of them "Awaitable method should be used" (S6966).

![Baseline reliability](docs/week6/sonar/04-baseline-reliability.png)

Maintainability snapshot: 21 issues.

![Baseline maintainability](docs/week6/sonar/05-baseline-maintainability.png)

### After the fixes (second analysis)

Summary: gate still Passed, Reliability down from 46 to 17, Maintainability from 21 to 19.

![After summary](docs/week6/sonar/07-after-summary.png)

Activity graph: total issues falling from 56 to 25 between the two analyses.

![After activity](docs/week6/sonar/08-after-activity.png)

Project overview: 25 issues, coverage and duplication unchanged.

![After overview](docs/week6/sonar/09-after-overview.png)

![After security](docs/week6/sonar/10-after-security.png)

Reliability: 17 issues left (S6845 14, S6932 3); 29 reliability issues closed.

![After reliability](docs/week6/sonar/11-after-reliability.png)

![After maintainability](docs/week6/sonar/12-after-maintainability.png)

### Still to capture

- [ ] `docs/week6/sonar/13-false-positives.png` – an issue resolved as False positive with its comment
- [ ] `docs/week6/sonar/14-coverage.png` – the Coverage measure, drilled down to `src/`
- [ ] `docs/week6/sonar/15-apexpost-way-gate.png` – the custom ApexPost way gate of section 3, once created
