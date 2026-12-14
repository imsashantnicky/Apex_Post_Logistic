# Week 3 submission checklist

**Read this first.** The official Week 3 brief and its assessment rubric were not available for this check: the files are
not in the repository or on the test machine. This list is therefore built from the project rules and the Phase 5
requirements, not from the rubric, and no score is claimed. Compare it with the rubric before submitting.

| Status | Meaning |
| --- | --- |
| Done | Done, and the evidence was produced by running it |
| Deviation | Works, but differs from the written rule on purpose; the reason is recorded |
| Open | Could not be verified here |

Results at the end of the work (2026-11-02, Windows 11, .NET SDK 10.0.402, SQL Server 2025):

| Check | Result | Evidence |
| --- | --- | --- |
| `dotnet restore` | Succeeded | [build-and-test.txt](build-and-test.txt) |
| `dotnet build -c Release` | 0 warnings, 0 errors | [build-and-test.txt](build-and-test.txt) |
| `dotnet test -c Release` | 972 passed, 0 failed, 0 skipped (542 unit, 430 integration) | [build-and-test.txt](build-and-test.txt) |
| The same without the 8 measurement tests | 964 passed | [fresh-clone.txt](fresh-clone.txt) |
| New clone, following the README | Passed, including the batch file, migrations, build, tests and a first start | [fresh-clone.txt](fresh-clone.txt) |
| CI on GitHub: Ubuntu, SQL Server 2022 | All steps succeeded, tests in 69 seconds | [Run 41399500671](https://github.com/imsashantnicky/Apex_Post_Logistic/actions/runs/41399500671). Its log needs a GitHub sign-in, so the test counts of that run were not read |

After the evaluator's remarks (same day, same machine): Release build 0 warnings, 0 errors; 974 passed, 0 failed,
0 skipped without the measurement tests (534 unit, 440 integration), and the 8 measurement tests passed on their own.

## Evaluator remarks

| Remark | Status | Evidence |
| --- | --- | --- |
| Deadlock avoidance section: table order, single-statement stock update, short transactions, retry on 1205 | Done | [PERFORMANCE.md, Deadlock avoidance](../../PERFORMANCE.md#deadlock-avoidance). `WriteOrderTests` records the real write order; `DeadlockTests` produces a real 1205 and checks the retry strategy; [deadlock-tests.txt](../perf/deadlock-tests.txt) |
| Week 4 scaffold on the Week 3 branch | Done | The merge of `week4-partA` (PR #19) was undone on the default branch, and the `week4-partA` branch was deleted. The tree equals commit `58bd25f`, the last Week 3 commit, plus the fixes below. Tag `week3-submission` marks the submitted commit |
| Procedure signatures as in the brief | Done | `usp_DailyBranchSales @BranchCode, @Date` is a thin wrapper over the measured `usp_DailyBranchSalesRange`; `usp_AdjustStock` takes `@Delta` and `@ChangedBy`. Migration `MatchBriefProcedureSignatures`, `StoredProcedureTests`, [procedure-checks.txt](../perf/procedure-checks.txt), [ADR-012](../../DESIGN.md#adr-012-stored-procedures-versus-linq) |
| Real SSMS screenshots: W2a plan before and after, two-window blocking | Open | SSMS is installed now, and [sql/perf/ssms/w2a-plan-before-after.sql](../../sql/perf/ssms/w2a-plan-before-after.sql) produces both W2a plans in one run ([reads](../perf/w2a-before-after.txt)). The screenshots themselves still have to be taken by hand |

## Requirements of Phase 5

| # | Requirement | Status | Evidence |
| --- | --- | --- | --- |
| 1 | Unit tests for stock, identity verification, weight limits, voids and refunds | Done | `tests/ApexPost.UnitTests/Rules`, with `TransactionLifecycleRuleTests` for what spans several steps |
| 1 | Service tests with fake repositories and a spy Unit of Work: one commit on success, none on failure | Done | `UnitOfWorkBoundaryTests`, `UnitOfWorkSpy`. Three deliberate code changes (a second commit, a dropped commit, a commit in a repository) each made tests fail |
| 2 | SQL Server tests on a disposable database, never the development one | Done | `DisposableDatabaseTests`: the host is on `ApexPostTests_<guid>`, and the database is gone afterwards. 0 left behind in [fresh-clone.txt](fresh-clone.txt) |
| 2 | EF mappings | Done | `EfMappingTests`: model against migrations, all 17 tables, column types, a mixed basket read back, stored values, constraints, delete behaviour |
| 2 | Query translation | Done | `QueryTranslationTests` compares each query service with hand-written SQL; `GeneratedSqlTests` |
| 2 | Atomic rollback | Done | `AtomicSaleTests` |
| 2 | Stock concurrency conflicts | Done | `StockConcurrencyTests` (two servers on one database), [rowversion-conflict.txt](rowversion-conflict.txt) |
| 2 | Stored procedure results | Done | `StoredProcedureTests`, [stored-procedures.txt](stored-procedures.txt) (first run, old signatures), [procedure-checks.txt](../perf/procedure-checks.txt) (brief signatures) |
| 3 | MVC tests: sale persistence | Done | `SaleToReportTests.A_sale_leaves_every_row_it_should` |
| 3 | MVC tests: Branch Manager authorization for voids | Done | `SaleToReportTests`, `ReversalTests`, `BusinessRulesOnSqlTests` |
| 3 | MVC tests: report totals | Done | `The_daily_sales_report_grows_by_exactly_the_sale` checks the exact change against arithmetic done by the test |
| 3 | MVC tests: Problem Details | Done | `SaleToReportTests` (400, 403, 404), `ErrorMappingTests` (400, 404, 409), [http-problem-details.txt](http-problem-details.txt) |
| 4 | Week 2 business-rule tests unchanged | Done | [week2-tests-unchanged.txt](week2-tests-unchanged.txt): 0 of 33 files changed, and their 395 tests pass |
| 4 | Those rules proved with SQL persistence enabled | Deviation | The Week 2 unit tests run on fakes by design, so they do not touch SQL. The same rules and boundaries run through the real application on SQL Server instead: `BusinessRulesOnSqlTests` and 3 other suites, 52 tests. Some Week 2 integration test files were adapted when their factory moved to SQL Server; the list is in the same file |
| 5 | Nullable enabled, zero warnings | Done | `Directory.Build.props`, [build-and-test.txt](build-and-test.txt) |
| 5 | All database access asynchronous, with `CancellationToken` where supported | Done | `PortContractTests` reads the compiled code. A cancelled token is tested in `QueryTranslationTests`. `ApexFactory` migrates synchronously, because the host override it runs in is synchronous; that is test code |
| 6 | At least seven new ADRs | Done | ADR-010 to ADR-017 in [DESIGN.md](../../DESIGN.md): eight |
| 7 | README: prerequisites, database, secrets, migrations, build, test, run, demo accounts, screenshots, troubleshooting | Done | [README.md](../../README.md) |
| 8 | DESIGN: architecture and dependency diagrams, ER diagram, normalization anomalies, ADRs, SOLID | Done | Sections 2, 6, 7 and 14 of [DESIGN.md](../../DESIGN.md). The 6 diagrams were opened on GitHub: all rendered, no error text, and the ER diagram was inspected by eye |
| 9 | PERFORMANCE: plans, measurements, index trade-offs, generated SQL | Done | [PERFORMANCE.md](../../PERFORMANCE.md). All 105 cells of its main table were compared with the raw files, and 3 workloads were measured again ([perf-recheck.txt](perf-recheck.txt)) |
| 10 | Idempotent migration script; SQL scripts, migrations and seed data committed | Done | `sql/migrations/idempotent-migrations.sql`, run twice on a blank database ([idempotent-migration-check.txt](idempotent-migration-check.txt)); `MigrationScriptTests` |
| 11 | Build and test evidence | Done | [build-and-test.txt](build-and-test.txt), images 31 and 32 |
| 11 | Major MVC workflows | Done | 30 steps: [mvc-workflows.txt](mvc-workflows.txt), [docs/screenshots/](../screenshots/) |
| 11 | Validation and error handling | Done | Images 05, 06, 07, 11, 12, 15, 28; [http-problem-details.txt](http-problem-details.txt) |
| 11 | Database schema and data | Done | [database-schema.txt](database-schema.txt), [database-data.txt](database-data.txt), images 33 and 34 (`sqlcmd` output, not SSMS) |
| 11 | Concurrency behaviour | Done | [rowversion-conflict.txt](rowversion-conflict.txt), image 28 for the 409 in the browser, `docs/perf/blocking` |
| 11 | Stored procedures | Done | [stored-procedures.txt](stored-procedures.txt), image 35 |
| 11 | Performance comparisons | Done | [perf-before-after.txt](perf-before-after.txt), image 37, `docs/perf/plans` |
| 12 | `.gitignore`, secrets, connection strings, machine names, personal data, database files, in the tree and the history | Done | [security-scan.txt](security-scan.txt). Nothing was exposed, so no history rewrite or rotation was needed. `.gitignore` now also covers database and key files |
| 13 | Fresh clone by the README | Done | [fresh-clone.txt](fresh-clone.txt). It found real problems, listed below |
| 13 | Meaningful commits and feature branches | Done | `test/week3-verification`, `chore/week3-submission` |

## Rules of the project, where the code differs

| Rule | Status | Reason |
| --- | --- | --- |
| Domain references nothing; Application defines ports; only Infrastructure uses EF Core | Done | `LayeringTests`, `ControllerLayeringTests` |
| Only EF Core packages added | Deviation | `System.Security.Cryptography.Pkcs` is pinned as well: without it the build fails on NU1902 and NU1903, because `SqlClient` brings a vulnerable 9.0.11. Tried and confirmed. Recorded in DESIGN section 2 |
| 17 tables, types, constraints, delete behaviour | Done | `EfMappingTests`, [database-schema.txt](database-schema.txt) |
| Repositories include `IMoneyOrderRepository` | Deviation | It does not exist. A money order is a line of the aggregate and is stored with it, so the port would have no caller, and the project rules forbid an interface without a use. See ADR-013 |
| `ShipmentRecord` and `MoneyOrderRecord`, keyed 1:1 by `TransactionLineId` | Deviation | The line kinds are mapped table-per-concrete-type, so there is no shared parent table and no record for them. See ADR-014 |
| `Address` owned by `Branch` | Deviation | The domain gives a branch no address; `Address` is owned by `Shipment`. See ADR-014 |
| Role and ProductCategory as domain entities | Deviation | They are enums in the domain, stored as lookup tables through records. See ADR-014 |
| Audit store commits separately and never throws | Done | ADR-016, `AuditPersistenceTests` |
| Forms cannot set fields they do not offer | Done | [OverPostingTests.cs](../../tests/ApexPost.IntegrationTests/Sql/OverPostingTests.cs) reads the rows back. It found that a posted `Id` overrode the URL, now fixed with `[FromRoute]` on every POST |
| No invented numbers | Done | Every figure links to saved output |

## What the verification found and fixed

| Problem | Fix |
| --- | --- |
| `Counters.BranchCode` allowed NULL, so a counter could exist without a branch | Required, in migration `RequireCounterBranch` |
| A JSON caller of a form POST with invalid input got a redirect, not a 400 | `ValidationFilter` now honours the `Accept` header, like `DomainExceptionFilter` |
| `setup-secrets.bat` wrote a placeholder over any real connection string | It asks now, and defaults to the local database |
| An empty answer to `setup-secrets.bat` ended in a misleading project error | It stops with a clear message |
| `CommandCountTests` depended on the order of the tests, which only a new clone showed | The test clears the catalogue cache first |
| The idempotent script fails under plain `sqlcmd` (Msg 1934) | `-I` is documented in the README |
| The README claimed that no screenshots exist, and CI never ran on the branch in use | Both corrected |
| The first CI run on that branch stalled in the tests for over 20 minutes. The likely cause is a missing repository secret, so that SQL Server never started; the log could not be read to confirm it | The container now gets a password made per run, with a health check and a 20-minute limit. The next run passed |

## Open items

| Item | Why it is open |
| --- | --- |
| The official rubric | Not available. Items it adds, or weighs differently, are not covered here |
| Performance on SQL Server 2022 | The tests pass there in CI, but the measurements come from SQL Server 2025 and were not repeated |
| SSMS screenshots and two SSMS sessions | SSMS is installed now and the scripts are ready, but the screenshots have not been taken yet; until then the evidence is the `sqlcmd` output |
| Signing in as `apexpost_app_login` | The server accepts Windows logins only. The role was tested by impersonation |
| Load, disk performance | No test ran many users at once, and all runs were served from memory |

---

# Week 6 checklist – security, quality, observability and admin panel

**Read this first.** The Week 6 brief is not in the repository. The part labels below come from the task prompts:
"A5" is named there for observability, and B1–B4 are the Admin panel parts as listed in its prompt. A1–A4 follow the
order of the work. Compare this with the official rubric; no score is claimed.

Results at the end of the work (2026-12-14, Windows 11, .NET 10, SQL Server reachable):

| Check | Result |
| --- | --- |
| `dotnet build Apex_Post_Logistic.slnx -c Release -warnaserror --no-incremental` | 0 warnings, 0 errors |
| `dotnet test Apex_Post_Logistic.slnx -c Release --filter "Category!=Measurement"` | 2,130 passed, 0 failed, 0 skipped |
| MAUI courier app (`net10.0-android`, `net10.0-windows10.0.19041.0`) | 0 warnings, 0 errors |
| Secrets, dumps, `.env` and logs in the tree and all of git history | None found (accepted: CI per-run SQL password, SECURITY-FINDINGS.md S-04) |

| Part | Requirement | Status | Evidence |
| --- | --- | --- | --- |
| A1 | SonarQube: server, scanner, coverage, baseline, quality gate, fixes, complexity refactor | Done (12 dashboard screenshots added; false-positive, coverage drill-down and custom gate still open) | [QUALITY-REPORT.md](../../QUALITY-REPORT.md), [docker-compose.sonar.yml](../../docker-compose.sonar.yml), [scripts/sonar-scan.ps1](../../scripts/sonar-scan.ps1), [baseline-issues.json](../week6/sonar/baseline-issues.json) |
| A2 | SAST: .NET security analyzers, vulnerable packages, SQLi/XSS/storage/secrets review, fixes with tests | Done | [SECURITY-FINDINGS.md](../../SECURITY-FINDINGS.md) §1–4, [vulnerable-packages.txt](../week6/security/vulnerable-packages.txt) |
| A2 | Vulnerability demo for scanner evidence (branch `week6-vuln-demo`, never merged) | Open | Demo commit `1a4000b` exists on the local branch only (not pushed); the fix commit waits for the user's Sonar and analyzer screenshots |
| A2 | Mobile security review (MASVS), fixes with tests | Done | [MOBILE-SECURITY.md](../../MOBILE-SECURITY.md), SECURITY-FINDINGS.md §6 |
| A3 | Burp plan, API security headers, cookie flags, tests per case | Done (manual run open) | [BURP-PLAN.md](../week6/burp/BURP-PLAN.md), SECURITY-FINDINGS.md §5 |
| A4 | Debugging: data-specific, performance, memory dump; fixes and regression tests | Done (screenshots and dump output open) | [DEBUGGING-LOG.md](../../DEBUGGING-LOG.md), [debug.http](../week6/debugging/debug.http), [load.ps1](../week6/debugging/load.ps1), branch `week6-debug-repro` |
| A5 | Observability: Serilog with masking, OpenTelemetry, custom span and metric, back-ends | Done (screenshots open) | [OBSERVABILITY.md](../../OBSERVABILITY.md), [docker-compose.observability.yml](../../docker-compose.observability.yml) |
| B1 | Admin auth: login via /dev/admin-token, server-side token, AuthorizeRouteView, 401/expiry redirect | Done | [ADMIN-PANEL.md](../../ADMIN-PANEL.md) §3, `tests/ApexPost.Admin.Tests` |
| B2 | Admin CRUD: list/search/filter/paging, details with scans, create, PUT, PATCH, delete, dashboard | Done (partner view left out, reason in ADMIN-PANEL.md §8) | [ADMIN-PANEL.md](../../ADMIN-PANEL.md) §6 |
| B3 | Admin errors: ProblemDetails parser, field errors, 401/403/404/409/5xx handling, spinners and toasts | Done | ADMIN-PANEL.md §4, `ProblemDetailsParserTests`, `ShipmentFormTests` |
| B4 | Admin structure: typed client only, architecture test, Serilog/OTel, bUnit tests, README, ADMIN-PANEL.md | Done | ADMIN-PANEL.md §5, `AdminLayeringTests`, [README "Run the Admin panel"](../../README.md#run-the-admin-panel) |
| – | AI usage note | Done | [README "AI usage (Week 6)"](../../README.md#ai-usage-week-6) |

## Week 6 open items (need the user)

| Item | Where |
| --- | --- |
| Screenshots still missing | `docs/week6/sonar/` (3 of 15: false positive, coverage, custom gate), `docs/week6/admin/` (6 of 10: expired login, details with scans, validation errors, 409, delete confirm, trace; login, dashboard, list and new-shipment form are added), `docs/week6/observability/` (5), `docs/week6/debugging/` (7), `docs/week6/burp/` (one per test ID `B-A1`…`B-H9`) |
| Burp "Actual" and "Screenshot" columns (34 TODO cells) | SECURITY-FINDINGS.md §5 |
| `docs/week6/burp/a3-*` and `a5-*` files: added as supplied, but captured on a separate run (ports 7241/7141/7341, tables `Parcels`/`ParcelScans`, couriers `courier-007`/`courier008`, code commits `5669fe5`/`ad85572` that are not in this repository). They are not linked as results for this code. Decide: re-run against this repository, or keep them labelled as a separate run | `docs/week6/burp/` |
| B-07 in that run is a courier filter on `GET …/scans`; this repository keeps B-Z2 (any courier may read scans, by design). Changing it is a behaviour decision | SECURITY-FINDINGS.md §5 B-Z2 |
| Debugging evidence (13 TODO items: screenshots, counters and dump output) | DEBUGGING-LOG.md |
| Sample log line (2 TODO) | OBSERVABILITY.md §6 |
| `week6-vuln-demo`: take the demo screenshots, then Claude commits the fix and pushes the branch (no PR) | local branch `week6-vuln-demo` |
