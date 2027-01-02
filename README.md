# Apex_Post_Logistic

ApexPost Counter Platform is an ASP.NET Core MVC application (.NET 10, C# 14) for postal counters. One counter sells
retail goods together with parcel and letter shipping, money orders and identity verification in a single basket. A
clerk builds the basket and takes payment, a Branch Manager voids or refunds, an Auditor reads reports and the audit
log, and an Administrator manages staff and branches. Data is kept in SQL Server through EF Core 10, behind the
repository and query ports of the Application project.

The design and its reasoning are in [DESIGN.md](DESIGN.md). A sample of the audit log from a real run is in
[AUDIT-SAMPLE.json](AUDIT-SAMPLE.json).

## Solution layout

| Path | Purpose | References |
| --- | --- | --- |
| `src/ApexPost.Domain` | Entities, value objects, business rules and events | Nothing |
| `src/ApexPost.Application` | Use cases, ports, reports, settings and validation | Domain |
| `src/ApexPost.Infrastructure` | EF Core storage, audit store, password hashing, cache, simulated partners, seed data | Application |
| `src/ApexPost.Web` | MVC front end, middleware, filters and the composition root | Application, Infrastructure |
| `src/ApexPost.Branch` | The MAUI app for branch staff ([Weeks 7–8](#weeks-78--apexpost-branch-app)) | ApexPost.Client |
| `tests/ApexPost.UnitTests` | Rules, services, infrastructure, layering scans and measurements | Domain, Application, Infrastructure |
| `tests/ApexPost.IntegrationTests` | The real application through `WebApplicationFactory` | Web |
| `sql` | Migration script, report queries, stored procedures, transaction and blocking examples, the database role and performance scripts | |
| `docs/perf` | Performance evidence: raw measurements, `.sqlplan` files, query output | |
| `docs/evidence` | Verification evidence and the [requirement checklist](docs/evidence/CHECKLIST.md) | |
| `docs/screenshots` | The workflows of a real run | |
| `.github/workflows/ci.yml` | Restore, Release build and tests on every push and pull request | |

## Prerequisites

| Tool | Version | Used for |
| --- | --- | --- |
| .NET SDK | 10.0.100 or later ([global.json](global.json)); verified on 10.0.402 | Build, test, run |
| SQL Server | Verified on SQL Server 2025 here and SQL Server 2022 in CI | `ApexPostDb` and the temporary test databases |
| `sqlcmd` | Any current version | Only for the SQL scripts |
| `dotnet-ef` | 10.0.14, from [dotnet-tools.json](dotnet-tools.json) | Migrations; `dotnet tool restore` installs it |

Your login must be allowed to create databases. On Windows, clone to a short path: see [Troubleshooting](#troubleshooting).

## Run it

Everything secret stays outside the repository, in user-secrets: the demo password, the partner API key and the
connection string.

### 1. Store the secrets

On Windows, run [setup-secrets.bat](setup-secrets.bat). It asks for the three values; press Enter at the last question
for `ApexPostDb` on this computer with Windows sign-in. Anywhere else:

```bash
dotnet user-secrets set "Seed:DemoPassword" "<a password of your choice>" --project src/ApexPost.Web
dotnet user-secrets set "Integration:ApiKeys:AcmeCouriers" "<a long random key>" --project src/ApexPost.Web
dotnet user-secrets set "ConnectionStrings:ApexPostDb" "<your connection string>" --project src/ApexPost.Web
```

A local connection string looks like
`Server=localhost;Database=ApexPostDb;Integrated Security=True;Encrypt=True;TrustServerCertificate=True`.

### 2. Create ApexPostDb

The application never migrates by itself. Either let EF Core create the database and its tables:

```bash
dotnet tool restore
dotnet ef database update --project src/ApexPost.Infrastructure
```

Or create it yourself and run the [idempotent script](sql/migrations/idempotent-migrations.sql), which is safe to run
again. The `-I` is required, because `sqlcmd` otherwise turns `QUOTED_IDENTIFIER` off:

```bash
sqlcmd -S localhost -E -C -Q "CREATE DATABASE ApexPostDb"
sqlcmd -S localhost -E -C -I -b -d ApexPostDb -i sql/migrations/idempotent-migrations.sql
```

After a change to the model, add a migration and regenerate the script:

```bash
dotnet ef migrations add <Name> --project src/ApexPost.Infrastructure --output-dir Persistence/Migrations
dotnet ef migrations script --idempotent --project src/ApexPost.Infrastructure -o sql/migrations/idempotent-migrations.sql
```

### 3. Build and test

```bash
dotnet restore Apex_Post_Logistic.slnx
dotnet build Apex_Post_Logistic.slnx -c Release
dotnet test Apex_Post_Logistic.slnx -c Release --filter "Category!=Measurement"
```

The integration tests need a SQL Server, but never touch `ApexPostDb`. They use
`ConnectionStrings:ApexPostTestServer` from the environment, or else the server of `ConnectionStrings:ApexPostDb`. Each
test class creates, migrates and seeds a temporary `ApexPostTests_<guid>` database and drops it afterwards.
`DisposableDatabaseTests` proves both.

### 4. Run

```bash
dotnet dev-certs https --trust
dotnet run --project src/ApexPost.Web --launch-profile https
```

Open <https://localhost:7242>. The sign-in cookie is `Secure`, so use the HTTPS address. The first start in Development
fills an empty database; it is skipped while `Branches` has rows. The demo accounts keep the password that was set at
that moment, so changing `Seed:DemoPassword` later needs a new seed.

### Optional: volume data and measurements

[sql/perf/volume-seed.sql](sql/perf/volume-seed.sql) multiplies the demo data for performance tests, to about 200k
transactions and 600k retail lines of fictional data. Run it once, on a separate database, never on one you care about.

```bash
sqlcmd -S localhost -E -C -I -d ApexPostDb_Perf -b -i sql/perf/volume-seed.sql
dotnet test tests/ApexPost.UnitTests -c Release --filter "Category=Measurement" --logger "console;verbosity=detailed"
```

The reports, stored procedures and performance work are explained in [PERFORMANCE.md](PERFORMANCE.md). The procedures are
deployed by the migrations. The role for the running application is in
[sql/security/least-privilege-role.sql](sql/security/least-privilege-role.sql).

## Troubleshooting

Each of these was met during verification, except where the table says otherwise.

| Symptom | Cause | Fix |
| --- | --- | --- |
| `Msg 1934` from `sqlcmd`, and the script stops | `sqlcmd` runs with `QUOTED_IDENTIFIER` off | Add `-I` to the command |
| `Unable to load DLL 'Microsoft.Data.SqlClient.SNI.dll'` ... `filename or extension is too long` | The clone sits so deep that a build path passes the Windows limit of 260 characters | Clone to a short path such as `C:\src` |
| `Set ConnectionStrings:ApexPostTestServer, or run setup-secrets.bat` in all integration tests | No connection string was found | Run step 1, or set the environment variable |
| `Login failed` or `Cannot open database "ApexPostDb"` | The database does not exist yet | Run step 2 |
| `The certificate chain was issued by an authority that is not trusted` (not met here) | A local server has a self-signed certificate | Add `TrustServerCertificate=True`, and `-C` for `sqlcmd` |
| `'setup-secrets.bat' is not recognized` | The shell does not search the current folder | Run `.\setup-secrets.bat` from the repository root |
| `The demo password and the API key cannot be empty` | An answer was left blank, or the answers were piped | Answer at the prompts, or redirect from a file with `<` |
| Signing in does nothing on `http://` | The cookie is `Secure` | Use <https://localhost:7242> |
| 429 on the sign-in page | The limit is 5 attempts per address per minute | Wait a minute |
| The demo password is refused after you changed it | The seed runs only on an empty database | Drop the database and repeat steps 2 and 4 |

## Demo accounts

All accounts share the password you stored as `Seed:DemoPassword`. The seed holds 26 staff; other branches follow the
same pattern, such as `clerk1.br003@apexpost.test` and `manager.br004@apexpost.test`.

| Role | Email | Home branch | Can do |
| --- | --- | --- | --- |
| Counter Clerk | `clerk1.br001@apexpost.test` | BR001 | Open baskets, add items and services, verify identity, take payment |
| Branch Manager | `manager.br001@apexpost.test` | BR001 | Everything a clerk can, plus void, refund, adjust stock and read own-branch reports |
| Auditor | `auditor1@apexpost.test` | BR001 | Read reports for every branch, the audit log and its export |
| Administrator | `admin1@apexpost.test` | BR001 | Manage staff and branches, read reports and the audit log |
| Counter Clerk (inactive) | `clerk4.br002@apexpost.test` | BR002 | Nothing: sign-in is refused |
| Branch Manager (closed branch) | `manager.br006@apexpost.test` | BR006 | Sign in, but cannot start transactions while the branch is closed |

## Features

- **Branches and counters:** six seeded branches, opening hours, close and reopen, add and remove counter terminals.
- **Staff:** add, edit, set a password, deactivate with a reason and activate, in all four roles. A change of role or
  home branch applies to an open session on the next request, and deactivation ends it. Administrators cannot
  deactivate themselves or change their own role, so an active administrator always remains.
- **Catalogue and stock:** products with SKU, category, price and tax category, stock per branch, and manager stock
  adjustments with a reason. Administrators revise the prices of a category in one set-based update; baskets keep the
  prices they were built with.
- **Counter transaction:** one basket mixing retail items, shipments and money orders, with tax previewed while the
  basket is open and frozen at payment. Shipping label preview, and cash rounding to the nearest 0.05.
- **Business rules:** stock never goes negative, parcels over the limit for their service level are rejected, money
  orders above 300.00 need a passed identity verification in the same transaction, voids and refunds need a Branch
  Manager and a reason, and closed branches and inactive staff cannot transact.
- **A closed branch** takes no new work, including on baskets opened before it closed. Managers can still void those
  baskets and refund earlier sales.
- **Security:** own cookie authentication with PBKDF2 hashes, named policies, antiforgery, security headers, IP
  allowlists, API keys, rate limiting and a CORS rule for the partner widget.
- **Observability:** correlation IDs, structured request logs with timing, a slow-action warning, RFC 7807 errors,
  maintenance mode and `/health`.

### Reports and notifications

| Page | Shows | Filters |
| --- | --- | --- |
| `/Reports/DailySales` | Paid sales per day and branch, split into retail and services | Branch, dates |
| `/Reports/LowStock` | Items at or below `Stock:LowStockThreshold` right now | Branch |
| `/Reports/ShippingVolume` | Paid shipments by zone and service level | Branch, dates |
| `/Reports/MoneyOrders` | Money orders and identity checks per branch, with masked document numbers | Branch, dates |

Dates default to the last 14 days. Voided and refunded sales are not counted as sales or shipments. Branch Managers see
their own branch; Auditors and Administrators see any branch or all of them. Counter Clerks have no reports.

`/Notifications` lists the simulated alerts for low stock, high-value money orders, voids and refunds. Everyone sees
their own branch; Auditors and Administrators can see all branches. The dashboard shows the latest five.

### Audit log

Sign-ins, sales, money orders, identity verification, voids, refunds, stock adjustments, staff and branch changes and
denied access are written to the append-only `AuditEntries` table, after the business commit and in a transaction of
their own, so a failed audit write can neither break nor undo a sale. Each entry names the staff member, role, branch,
action, key route values, outcome, duration and correlation ID. Auditors and Administrators read it at `/Audit`
and download it from `/Audit/Export`, from an address on `Security:AdminAllowedIps`. Passwords and document numbers are
not recorded, and anything shaped like a document or card number is masked before it reaches the store.

## Sample requests

`GET /integration/parcel-status/{trackingNumber}` needs a partner key in the `X-Api-Key` header and a caller address on
`Security:IntegrationAllowedIps`. Each status below was observed against the running application; the responses of 2026-11-02 are in
[docs/evidence/http-problem-details.txt](docs/evidence/http-problem-details.txt). The exception is the 403, which cannot
be produced from localhost and is covered by the test `Integration_returns_403_from_blocked_ip`.

| Request | Expected status |
| --- | --- |
| `curl -k -H "X-Api-Key: <key>" https://localhost:7242/integration/parcel-status/APX123456` | 200 |
| `curl -k https://localhost:7242/integration/parcel-status/APX123456` | 401 |
| `curl -k -H "X-Api-Key: wrong" https://localhost:7242/integration/parcel-status/APX123456` | 401 |
| `curl -k -H "X-Api-Key: <key>" https://localhost:7242/integration/parcel-status/FAIL1` | 502 |
| `curl -k -H "X-Api-Key: <key>" https://localhost:7242/integration/parcel-status/SLOW1` | 504 |
| The first request, from an address not on the allowlist | 403 |
| `curl -k https://localhost:7242/health` | 200 |
| `curl -k -i -H "X-Correlation-Id: sample-run-001" https://localhost:7242/Account/Login` | 200, header echoed |
| The sixth `POST /Account/Login` from one address within a minute | 429 |

## Configuration

Settings live in `src/ApexPost.Web/appsettings.json`. Secrets belong in user-secrets or environment variables.

| Key | Meaning |
| --- | --- |
| `ConnectionStrings:ApexPostDb` | SQL Server database, from user-secrets |
| `ConnectionStrings:ApexPostTestServer` | SQL Server for the integration tests, from the environment |
| `Seed:Enabled`, `Seed:DemoPassword` | Demo data, in Development only; the password comes from user-secrets |
| `Passwords:Iterations`, `Passwords:MinimumLength` | PBKDF2 cost and the shortest allowed password |
| `Tax:StandardPercent`, `Tax:ReducedPercent`, `Tax:ExemptPercent` | Tax rates |
| `MoneyOrders:IdentityVerificationThreshold`, `MoneyOrders:HighValueAlertAmount` | Verification limit and alert amount |
| `Stock:LowStockThreshold` | Items at or below this quantity count as low stock |
| `Shipping:StandardMultiplier`, `Shipping:ExpressMultiplier`, `Shipping:RegisteredMultiplier` | Service level prices |
| `Courier:TimeoutMilliseconds`, `Courier:MaxConcurrentRequests` | Tracking lookup timeout and concurrency limit |
| `Catalog:CacheSeconds` | How long products and zones stay in memory |
| `Performance:SlowActionMs` | Actions slower than this are logged as a warning |
| `Maintenance:Enabled`, `Maintenance:RetryAfterSeconds` | Answers 503 except on `/health`; applies without a restart |
| `Security:AdminAllowedIps`, `Security:IntegrationAllowedIps` | Addresses allowed on `[IpRestricted]` endpoints |
| `Integration:AllowedOrigins` | Browser origins allowed by CORS on the partner endpoint |
| `Integration:ApiKeys:<Partner>` | One API key per partner, from user-secrets or the environment |
| `RateLimiting:LoginPermitsPerMinute` | Sign-in attempts per address per minute |
| `RateLimiting:PartnerPermitsPerMinute` | Partner calls per partner per minute |

## How the code is organised

Requests travel inwards: a controller in Web calls a service in Application, which works through ports
(`src/ApexPost.Application/Abstractions`) and applies the rules in Domain. Infrastructure implements the ports, and
only `src/ApexPost.Web/Program.cs` and `src/ApexPost.Web/Composition` wire it in. Layering tests scan the compiled code
to keep it that way.

- `src/ApexPost.Domain` is grouped by subject: `Branches`, `Catalogue`, `Inventory`, `Personnel`, `Pricing`, `Rules`,
  `Shipping`, `Transactions` and `Verification`.
- `src/ApexPost.Application` has one folder per kind of code, such as `Services`, `Reports` and `Validation`.
- `src/ApexPost.Infrastructure/Persistence` holds the EF Core model and migrations, and `Repositories` holds what the
  application calls: `UnitOfWork`, the repositories, `SqlStockAdjuster`, `Queries` for read screens and
  `Sql/SqlAuditStore`.
  `Persistence/Json` is the Week 2 file storage, which the web host no longer uses.
- `sql/migrations` holds the idempotent script generated from the migrations; `MigrationScriptTests` keeps it complete.
- `src/ApexPost.Web` holds `Controllers`, `Views`, `ViewModels`, `Middleware`, `Filters`, `Security` and `Health`.
- `sql/reports` holds the report queries, and `sql/procedures` the stored procedures that a migration deploys.

## Screenshots

### Interface

The interface uses a charcoal sidebar grouped into Counter, Insights and Administration, showing only the pages the
role may open. Red marks primary actions and yellow marks the current page. Every status is shown as a word plus a dot,
never by colour alone. All styling is in `wwwroot/css/site.css` and all behaviour is in `wwwroot/js/site.js`: the menu
drawer, the confirmation prompts and the guard against a second submit. Every page also works without JavaScript.
These images were captured in headless Edge on 2026-11-02 against a newly seeded database.

| Sign-in | Clerk dashboard | Catalogue |
| --- | --- | --- |
| ![Sign-in](docs/screenshots/ui/01-sign-in.png) | ![Clerk dashboard](docs/screenshots/ui/02-dashboard-clerk.png) | ![Catalogue with low and out-of-stock pills](docs/screenshots/ui/07-catalogue.png) |

| Basket that needs an identity check | Paid, identity masked | Manager void and refund |
| --- | --- | --- |
| ![Counter screen](docs/screenshots/ui/03-counter-basket.png) | ![Paid transaction](docs/screenshots/ui/04-counter-paid.png) | ![Manager actions](docs/screenshots/ui/05-manager-actions.png) |

| Shipping label | Audit log | Tablet, 820 px |
| --- | --- | --- |
| ![Shipping label](docs/screenshots/ui/06-shipping-label.png) | ![Audit log](docs/screenshots/ui/08-audit-log.png) | ![Tablet dashboard](docs/screenshots/ui/09-tablet-dashboard.png) |

| Phone, 390 px | Phone menu |
| --- | --- |
| ![Phone counter screen](docs/screenshots/ui/10-phone-counter.png) | ![Phone menu drawer](docs/screenshots/ui/11-phone-drawer.png) |

### Workflow run

All 30 steps were driven in headless Edge on 2026-11-02, against a new clone and a new database, with the fictional demo
data. [docs/evidence/mvc-workflows.txt](docs/evidence/mvc-workflows.txt) lists the status and message of each. These
images were taken before the interface redesign above. The steps and messages are the same, but the page looks older.

### The counter

| Mixed basket with tax preview | Paid, identity masked |
| --- | --- |
| ![Basket of retail, parcel and money order](docs/screenshots/04-mixed-basket-tax-preview.png) | ![Paid transaction](docs/screenshots/09-paid-transaction.png) |

| Payment refused without a check | Identity check recorded |
| --- | --- |
| ![Refused payment](docs/screenshots/07-payment-refused-no-identity-check.png) | ![Masked document number](docs/screenshots/08-identity-verified-masked.png) |

### Roles

| Clerk dashboard | Manager dashboard |
| --- | --- |
| ![Clerk dashboard](docs/screenshots/02-dashboard-clerk.png) | ![Manager dashboard](docs/screenshots/13-dashboard-manager.png) |

| Manager void | Refund |
| --- | --- |
| ![Voided transaction](docs/screenshots/16-voided.png) | ![Refunded transaction](docs/screenshots/17-refunded.png) |

### Validation and errors

| Rule message | 403 page | Stale form, 409 |
| --- | --- | --- |
| ![Parcel over the limit](docs/screenshots/05-validation-parcel-over-limit.png) | ![Access denied](docs/screenshots/11-403-clerk-on-staff-page.png) | ![Conflict message](docs/screenshots/28-409-stale-form-refused.png) |

### Reports and audit

| Daily sales | Money orders | Audit log |
| --- | --- | --- |
| ![Daily sales report](docs/screenshots/21-report-daily-sales-14-days.png) | ![Money order report](docs/screenshots/24-report-money-orders.png) | ![Audit log](docs/screenshots/25-audit-log.png) |

### Build, tests and database

These images are drawn from the saved text output in [docs/evidence/](docs/evidence/). SSMS is not installed on the test
machine, so they show `sqlcmd` and `dotnet` output, not SSMS windows.

| Build | Tests | Schema |
| --- | --- | --- |
| ![Build output](docs/screenshots/31-build.png) | ![Test output](docs/screenshots/32-tests.png) | ![Schema output](docs/screenshots/33-database-schema.png) |

| Data | Stored procedures | Concurrency | Performance |
| --- | --- | --- | --- |
| ![Data output](docs/screenshots/34-database-data.png) | ![Procedure output](docs/screenshots/35-stored-procedures.png) | ![Row version conflict](docs/screenshots/36-concurrency.png) | ![Before and after](docs/screenshots/37-performance.png) |

The rest of the 30 steps are in [docs/screenshots/](docs/screenshots/). The images in
[docs/screenshots/earlier-run/](docs/screenshots/earlier-run/) come from an earlier run.

## Running the tests

Every test class carries a `Category` trait, so the trait, not the project, decides the level
([TESTING-STRATEGY.md](TESTING-STRATEGY.md) section 5 lists each class; diagrams in
[docs/testing/TEST-STRATEGY-DIAGRAM.md](docs/testing/TEST-STRATEGY-DIAGRAM.md)). The commands work from the repository root:

```bash
# Build once: 0 warnings, 0 errors
dotnet build Apex_Post_Logistic.slnx -c Release

# Everything CI runs (all levels, measurements excluded)
dotnet test Apex_Post_Logistic.slnx -c Release --filter "Category!=Measurement"

# One level at a time
dotnet test Apex_Post_Logistic.slnx -c Release --filter "Category=Unit"
dotnet test Apex_Post_Logistic.slnx -c Release --filter "Category=Integration"
dotnet test Apex_Post_Logistic.slnx -c Release --filter "Category=Spec"

# Check that every test and every theory row is discovered, without running anything
dotnet test Apex_Post_Logistic.slnx -c Release --no-build --list-tests

# Evidence file: a TRX report plus the console log
dotnet test Apex_Post_Logistic.slnx -c Release --filter "Category!=Measurement" \
  --logger "trx;LogFileName=week5.trx" --logger "console;verbosity=normal"
```

The unit level needs nothing installed. `Category=Spec` runs the 12 Reqnroll scenario cases of `tests/ApexPost.Specs`
(`ShipmentCreation.feature` at API level needs SQL Server; `ScanSync.feature` at service level needs nothing);
[TESTING-STRATEGY.md](TESTING-STRATEGY.md) section 9 explains both levels.

**Visual Studio Test Explorer.** Open `Apex_Post_Logistic.slnx`, build, and open *Test > Test Explorer*. Choose
*Group By > Traits* to see the `Category` groups (Unit, Integration, Spec, Measurement), then run one group with its
context menu. Every `[Theory]` row appears as its own test, for example the 36 rows of
`CanMove_StatusPairOfTheLifecycleTable_ReturnsTheExpectedAnswer`. Typing `Trait:"Category=Unit"` in the search box
filters the same way.

**SQL Server and skipped tests.** Repository, query and API tests run against a throw-away SQL Server database. The
shared helper `tests/Common/SqlTestServer.cs` looks for a server in this order: the environment variable
`ConnectionStrings__ApexPostTestServer` (CI), the user-secrets `ConnectionStrings:ApexPostTestServer` or
`ConnectionStrings:ApexPostDb` (only the server part is used), and LocalDB `(localdb)\MSSQLLocalDB` on Windows. If
none answers, each SQL test is **skipped** with the message `SQL Server not available: …` and the list of what was
tried; unit tests still run. In CI (`CI=true`) a missing server fails the tests instead, so CI always reports
0 skipped. Every test class creates its own `ApexPostTests_<guid>` database and drops it afterwards; the development
database is never touched.

Week 5 run on 2026-11-15 (Windows 11, SQL Server reachable), Release build with 0 warnings:

| Filter | Passed | Failed | Skipped |
| --- | --- | --- | --- |
| `Category=Unit` | 1,103 | 0 | 0 |
| `Category=Integration` | 757 | 0 | 0 |
| `Category!=Measurement` (all of CI) | 1,860 | 0 | 0 |

## Running SonarQube

A local SonarQube Community Edition server analyses the solution together with test coverage. It needs Docker; the
scanner tools come from [dotnet-tools.json](dotnet-tools.json) (`dotnet-sonarscanner`, plus `dotnet-coverage` for
ad-hoc coverage files).

1. Start the server: `docker compose -f docker-compose.sonar.yml up -d`, then open <http://localhost:9000>
   (first sign-in `admin` / `admin`, SonarQube asks for a new password). Projects and settings survive restarts in
   named volumes.
2. Create a token under *My Account > Security* and put it in the `SONAR_TOKEN` environment variable of your shell
   only. The token is never written to a file in this repository.
3. Run the scan from the repository root:

```bash
# PowerShell:  $env:SONAR_TOKEN = "<token>";  ./scripts/sonar-scan.ps1
export SONAR_TOKEN="<token>"
./scripts/sonar-scan.sh
```

The script runs `sonarscanner begin` (project key `ApexPost`, host `http://localhost:9000`), builds the solution,
runs the tests with `--filter "Category!=Measurement"` and coverlet coverage, and ends with `sonarscanner end`; the
result is at <http://localhost:9000/dashboard?id=ApexPost>. [coverage.runsettings](coverage.runsettings) makes each
test project write `coverage.opencover.xml` and leaves out generated code (`*/Generated/*`, EF Core `Migrations`,
`*.g.cs`); `sonar.exclusions` skips the same folders plus `wwwroot/lib`. Extra build arguments are passed through,
for example `./scripts/sonar-scan.sh -p:NuGetAudit=false` (PowerShell: `-BuildArgs '-p:NuGetAudit=false'`) while a
NuGet advisory blocks restore. Without a reachable SQL Server the SQL tests are skipped, so coverage is lower.

## Observability

Both hosts log through Serilog (console, a daily JSON file in `logs/`, Seq when configured) with secrets and
recipient data masked as `***`, and trace with OpenTelemetry. That includes a `scans.upload` span and the
`apexpost.scans.uploaded` counter. `docker compose -f docker-compose.observability.yml up -d` starts the Aspire
dashboard (`http://localhost:18888`) and Seq (`http://localhost:8081`). Then set
`OTEL_EXPORTER_OTLP_ENDPOINT=http://localhost:4317` before `dotnet run`. Conventions, the "never logged" list and
the trace walkthrough are in [OBSERVABILITY.md](OBSERVABILITY.md).

## Run the Admin panel

`src/ApexPost.Admin` is a Blazor Web App (Interactive Server, MudBlazor). It works only through the API's typed
client and has no database access. Design and choices are in [ADMIN-PANEL.md](ADMIN-PANEL.md).

1. **Secrets, once.** These go in the API's user-secrets (never a file in the repository):

   ```bash
   dotnet user-jwts create --project src/ApexPost.Api        # JWT signing key, if not done yet
   dotnet run scripts/setup-admin-secret.cs                  # admin user name + password (stored as a PBKDF2 hash)
   ```

   The documented fictional admin is user name **`admin.demo`**, with a password **you** choose when the script asks.
   No password ships with the repository.
2. **Run the API** (SQL Server connection as in "Run it"):
   `dotnet run --project src/ApexPost.Api --launch-profile https` → `https://localhost:7310`
3. **Run the Admin panel** in a second terminal:
   `dotnet run --project src/ApexPost.Admin --launch-profile https` → `https://localhost:7148`
4. Open `https://localhost:7148`. You are sent to `/login`; sign in with `admin.demo` and your password. The header
   shows the session expiry, which is 30 minutes after sign-in.

The panel reads only `Api:BaseUrl` (`https://localhost:7310/`) from `src/ApexPost.Admin/appsettings.json`. To see one
trace run Admin → API → SQL, start `docker-compose.observability.yml` and set
`OTEL_EXPORTER_OTLP_ENDPOINT=http://localhost:4317` for both processes (OBSERVABILITY.md). Tests:
`dotnet test tests/ApexPost.Admin.Tests` (bUnit and unit tests, no API or database needed).

## Test results

Verified on 2026-11-02 after the evaluator fixes: Windows 11, .NET SDK 10.0.402, SQL Server 2025. The Release build
has 0 warnings and 0 errors.

| Project | Passed | Failed | Skipped |
| --- | --- | --- | --- |
| `ApexPost.UnitTests` (measurements excluded) | 534 | 0 | 0 |
| `ApexPost.IntegrationTests` (on SQL Server) | 440 | 0 | 0 |
| **Total** | **974** | **0** | **0** |

The 8 measurement tests are excluded from these counts and from CI. Run on their own on the same day, all 8 passed, so a
plain `dotnet test -c Release` runs 982. Their numbers are in
[DESIGN.md](DESIGN.md#8-async-taskwhenall-semaphoreslim-valuetask-and-measured-numbers).

The same steps passed from a new clone: [docs/evidence/fresh-clone.txt](docs/evidence/fresh-clone.txt). The checks and
what could not be verified are in the [checklist](docs/evidence/CHECKLIST.md).

## Week 4 Part A – courier offline store

A courier device saves shipment scans locally in Couchbase Lite (`apexpost_courier`) and uploads them later through
an outbox. Part A uses a fake uploader; Part D replaces it with the real API. The design is in
[OFFLINE-DESIGN.md](OFFLINE-DESIGN.md).

| Project | Purpose |
| --- | --- |
| `src/Courier/ApexPost.Courier.Domain` | `ShipmentScan`, `ScanRules` (`APX-########`, `CR-###`), enums and ports; no NuGet packages |
| `src/Courier/ApexPost.Courier.Offline` | `CourierDatabase`, key-value repository, parameterised SQL++ queries, outbox, change listener (`Couchbase.Lite` 3.4.2) |
| `src/Courier/ApexPost.Courier.Harness` | Console menu that runs the offline workflow |
| `tests/Courier/ApexPost.Courier.UnitTests`, `tests/ApexPost.Courier.Offline.Tests` | Unit and storage tests; each test opens its own temporary database folder |

### Run the harness

No SQL Server and no secrets are needed.

```bash
dotnet run --project src/Courier/ApexPost.Courier.Harness
```

The header shows the database name, its folder (`CouchbaseData/` under the build output) and the number of pending
scans. Choose **10 Seed Fictional Demo Data** once, then try the menu:

| Option | Action |
| --- | --- |
| 1 Add Scan | Saves a new scan as `Pending` |
| 2 Find by Tracking Number | All scans of one shipment, oldest first (index `idx_scan_trackingNumber`) |
| 3 List Pending | Scans waiting for upload (index `idx_scan_syncStatus`) |
| 4 Simulate Sync | Runs the outbox; `APX-99999999` always fails and becomes `Failed` |
| 5 Delete Scan | Deletes one scan by id |
| 6 Exit | Removes the listener token and closes the database |
| 7–11 | Scans per type for a courier, update notes, get by id, seed demo data, show query plans |

Every change is also written by the change listener to the console and to `logs/listener.log` in the folder the harness
was started from. `CouchbaseData/`, `*.cblite2/` and `logs/` are git-ignored.

### Run the Part A tests

```bash
dotnet test tests/Courier/ApexPost.Courier.UnitTests -c Release
dotnet test tests/ApexPost.Courier.Offline.Tests -c Release
```

Both projects are in `Apex_Post_Logistic.slnx`, so the solution-wide `dotnet test` and CI run them too. Screenshots of
the harness are listed in [docs/screenshots/week4-partA/](docs/screenshots/week4-partA/README.md).

## Week 4 Part B – shipment tracking API

`src/ApexPost.Api` is an ASP.NET Core Web API with minimal hosting in `Program.cs` (no `Startup.cs`). It registers the
Week 3 SQL persistence (`AddSqlPersistence`, `AddInfrastructureServices`) and the additive tracking module
(`AddShipmentTracking`). Every error is ProblemDetails with a `traceId`, written by the global `ApiExceptionHandler`:

| Exception | Status |
| --- | --- |
| `NotFoundException` | 404 |
| `DuplicateKeyException`, `InvalidStatusTransitionException`, `ShipmentLockedException`, `ConcurrencyException` | 409 |
| `ValidationFailedException` (with `errors` per field), `DomainException` | 400 |
| `ForbiddenException` | 403 |
| anything else | 500 with a generic detail |

The stack trace (`stackTrace`) is added in Development only. Endpoints, status codes, the status transition table and
the idempotency rules of the scan upload are in [API-NOTES.md](API-NOTES.md).

### Set up the user-secrets

The API shares the user-secrets store of `ApexPost.Web` (same `UserSecretsId`), so a connection string set by
`setup-secrets.bat` works for both. `appsettings.json` holds no connection string. To set it by hand:

```bash
dotnet user-secrets set ConnectionStrings:ApexPostDb "Server=localhost;Database=ApexPostDb;Trusted_Connection=True;TrustServerCertificate=True" --project src/ApexPost.Api
dotnet user-secrets list --project src/ApexPost.Api
```

### Run the API

```bash
dotnet run --project src/ApexPost.Api --launch-profile https
```

The API listens on `https://localhost:7310` and `http://localhost:5310`. In Development it applies the tracking
migrations (history table `__TrackingMigrationsHistory`, never the Week 3 migrations) and adds ten fictional shipments,
`APX-20000001` to `APX-20000010`, in ten cities and all six statuses. Existing shipments are left alone. Other
environments neither migrate nor seed.

Open [src/ApexPost.Api/ApexPost.Api.http](src/ApexPost.Api/ApexPost.Api.http) in Visual Studio or in VS Code with the
REST Client extension and send the requests top to bottom. Every endpoint has at least one success request and its
failure requests (400, 404, 409, 415). A quick check from the command line:

```bash
curl -k https://localhost:7310/api/shipments/APX-20000001
curl -k -i https://localhost:7310/api/shipments/APX-29999999
```

The first returns 200 with the shipment, the second 404 ProblemDetails.

### Run the Part B tests

```bash
dotnet test tests/ApexPost.Tracking.UnitTests -c Release
dotnet test tests/ApexPost.Api.Tests -c Release
```

The API tests start the API with `WebApplicationFactory` on a throw-away SQL Server database and drop it afterwards.
The server comes from `ConnectionStrings__ApexPostTestServer` (the CI container) or else from the user-secrets
connection string. Screenshots of the API are listed in
[docs/screenshots/week4-partB/](docs/screenshots/week4-partB/README.md).

## Week 4 Part C – API documentation

### OpenAPI, the built-in generator and Swagger UI

Three different things are often all called "Swagger":

| Name | What it is | In this repository |
| --- | --- | --- |
| OpenAPI specification | A vendor-neutral standard (JSON or YAML) that describes an HTTP API: paths, verbs, parameters, request and response bodies, status codes. Tools read it to show documentation or generate clients. | One document per version: `/openapi/v1.json` (deprecated) and `/openapi/v2.json`, committed as `contracts/v1.json` and `contracts/v2.json` |
| Built-in .NET OpenAPI generator | The `Microsoft.AspNetCore.OpenApi` package. `AddOpenApi("v1")` and `AddOpenApi("v2")` (called for each API Explorer group by `Asp.Versioning.OpenApi`) read the controllers, routes and response types at runtime and write an OpenAPI document; `MapOpenApi()` serves it. Document transformers change the result. | `AddApexOpenApi()` and `ApexDocumentTransformer` (title, description with the v1 deprecation notice, version, contact) in `src/ApexPost.Api/OpenApi` |
| Swagger UI | A web page that only renders an existing OpenAPI document and offers "Try it out". It generates nothing. | `Swashbuckle.AspNetCore.SwaggerUi` at `/swagger`; the drop-down offers "v2" (`/openapi/v2.json`) and "v1 (deprecated)" (`/openapi/v1.json`). The full `Swashbuckle.AspNetCore` package and `AddSwaggerGen` are not used. |

Run the API in Development (`dotnet run --project src/ApexPost.Api --launch-profile https`) and open:

- `https://localhost:7310/openapi/v2.json` and `https://localhost:7310/openapi/v1.json` – the OpenAPI documents
- `https://localhost:7310/swagger` – Swagger UI on both documents

### Versions and contract tracking

`/api/v2/shipments` is the current contract. `/api/v1/shipments` and the Part B alias `/api/shipments` are deprecated
and answer with `Deprecation`, `Sunset` and `Link` headers. [VERSIONING.md](VERSIONING.md) lists every v1 → v2 change,
the deprecation policy and the sunset plan. [API-NOTES.md](API-NOTES.md) compares the v1 and v2 shapes, and
[src/ApexPost.Api/ApexPost.Api.http](src/ApexPost.Api/ApexPost.Api.http) has a success and a failure request for every
endpoint in both versions. Screenshots of Part C are listed in
[docs/screenshots/week4-partC/](docs/screenshots/week4-partC/README.md).

`contracts/v1.json` and `contracts/v2.json` are the published contracts. `ContractTrackingTests` fails when the live
documents differ from them, so every contract change shows up as a reviewed diff. After an intended change, export
them again. The API starts in Development, so the user-secret connection string is needed:

```bash
./scripts/export-contracts.sh      # Linux, macOS, Git Bash
```

```powershell
./scripts/export-contracts.ps1     # Windows PowerShell
```

Both scripts build the API, start it on `http://127.0.0.1:5199`, download both documents, pretty-print them with
`scripts/format-json.cs` (the same bytes on every OS) and stop the API.

### Generated C# client and console consumer

`src/ApexPost.Client` is a typed C# client for v2, generated by NSwag from `contracts/v2.json`. The generator
settings are in `src/ApexPost.Client/nswag.json` (System.Text.Json, an `IApexPostApiClient` interface, an injected
`HttpClient`, `System.DateTime` for UTC times). The output `Generated/ApexPostApiClient.g.cs` is committed and marked
`<auto-generated>`, so a normal build does not need NSwag. Never edit it by hand: additions go into partial classes
in `src/ApexPost.Client/Extensions/` (for example `ApexPostApiClient.Partial.cs` reads and writes enums by name).
`Generated/.editorconfig` turns analyzers off for that folder only; hand-written code keeps warnings as errors.

Regenerate after exporting a changed contract. The scripts run the pinned NSwag CLI (`nswag.consolecore` 14.7.1)
through `dotnet tool exec`, so nothing is installed:

```bash
./scripts/generate-client.sh       # Linux, macOS, Git Bash
```

```powershell
./scripts/generate-client.ps1      # Windows PowerShell
```

The exact command in both is `dotnet tool exec nswag.consolecore@14.7.1 --yes -- run src/ApexPost.Client/nswag.json`.

`src/ApexPost.Client.Consumer` is a console app that uses only the generated client. It registers it with
`services.AddHttpClient<IApexPostApiClient, ApexPostApiClient>()` and reads the base URL from `ApexPostApi:BaseUrl` in
its `appsettings.json` (default `http://localhost:5310/`, the API's `http` launch profile). It creates a shipment,
reads it back, uploads two scans with new `scan::{Guid}` ids (Pickup, then InTransit), and asks for the unknown
`APX-00000000`: the client throws `ApiException` with `StatusCode` 404, and the consumer prints a friendly message.

Since Part D the API needs a bearer token. The demo creates shipments and uploads CR-101 scans, so give it a token
with both roles through the environment variable `ApexPostApi__AccessToken` (never in `appsettings.json`):

```bash
dotnet run --project src/ApexPost.Api --launch-profile http        # terminal 1
export ApexPostApi__AccessToken=$(dotnet user-jwts create --project src/ApexPost.Api \
  --role Admin --role Courier --claim courierId=CR-101 --output token)
dotnet run --project src/ApexPost.Client.Consumer                  # terminal 2
dotnet run --project src/ApexPost.Client.Consumer -- --ApexPostApi:BaseUrl=http://localhost:5199/
```

`GeneratedClientTests` runs the same scenario against the test host and checks that the client has one method per
operation in `contracts/v2.json`.

### Development only, and why that is not security

`MapApexDocumentationInDevelopment()` maps both only when the environment is Development. In every other environment
`/openapi/v1.json` and `/swagger` answer 404; `ProductionDocumentationTests` proves this. Leaving the documentation out
of Production keeps the surface small and avoids publishing internal details, but it is **not** a security measure:
anyone can still call the endpoints, guess routes or read a copy of the contract. The endpoints must protect themselves
with authentication and authorization (Part D adds JWT roles and a partner API key).

## Week 4 Part D – security and the courier app

### JWT bearer authentication and roles

`ApexPost.Api` accepts only requests with a valid JWT (`AddAuthentication().AddJwtBearer()` in
`Composition/ApiSecurityRegistration.cs`). Issuer, audience, lifetime (30 seconds clock skew) and signing key are all
validated. Issuer and audiences are read from `Authentication:Schemes:Bearer` in `appsettings.json` (Development:
`appsettings.Development.json`, issuer `dotnet-user-jwts`). The signing key is only in user-secrets, where
`dotnet user-jwts` creates and keeps it; it is never in a committed file.

| Endpoint (v1, v1 alias and v2) | Who may call it |
| --- | --- |
| `GET` shipments, one shipment, scans | any valid token |
| `POST .../scans` (upload) | role `Courier`, and only scans whose `courierId` equals the token's `courierId` claim |
| `PATCH .../status` | role `Courier` or `Admin` |
| `POST` shipments, `PUT` shipment, `DELETE` shipment | role `Admin` |

401 (no token, expired, bad signature, wrong issuer or audience) and 403 (wrong role) are ProblemDetails with a
`traceId`, written by `Security/BearerProblemEvents.cs`. The courierId rule is checked in
`ShipmentTrackingService` (through the `ICurrentCourier` port), not in the controller: a batch with a scan of
another courier is refused as a whole with 403 and nothing is stored. The OpenAPI documents declare the Bearer scheme,
so Swagger UI shows an **Authorize** button.

Create tokens for local testing (the first run also creates the signing key in user-secrets):

```bash
dotnet user-jwts create --project src/ApexPost.Api --role Courier --claim courierId=CR-101
dotnet user-jwts create --project src/ApexPost.Api --role Admin
dotnet user-jwts list --project src/ApexPost.Api
```

In Development, `POST /dev/token` with `{ "courierId": "CR-101" }` (or `CR-102`) returns a one-hour Courier token,
signed with the same key, for the MAUI login. It is not part of the OpenAPI documents, and outside Development the
controller is not registered, so the route answers 404. `ApexPost.Api.http` starts with these requests and sends
`{{courierToken}}` or `{{adminToken}}` with every call.

**Admin sign-in for the Admin panel (Development only).** `POST /dev/admin-token` with
`{ "username": "…", "password": "…" }` returns a 30-minute Admin token
(`{ accessToken, tokenType, expiresAtUtc, username }`), signed with the same key. With `"includeRefreshToken": true`
the answer also has a refresh token for `POST /dev/refresh-token` ([SECURITY.md](SECURITY.md), section 1). Wrong credentials get one generic
401, and more than 5 attempts a minute from one address get 429 with `Retry-After`. The account lives only in the
API's user-secrets (`Admin:Username`, `Admin:PasswordHash`). Set it once from the repository root:

```bash
# Asks for a user name and a password (not echoed, at least 12 characters), hashes the password with the API's
# PBKDF2 hasher and stores both values with dotnet user-secrets. No password is written to a file or a command line.
dotnet run scripts/setup-admin-secret.cs

# Or print only the hash and store it yourself:
dotnet run scripts/setup-admin-secret.cs -- --hash-only
dotnet user-secrets set "Admin:Username" "<user name>" --project src/ApexPost.Api
dotnet user-secrets set "Admin:PasswordHash" "<printed hash>" --project src/ApexPost.Api
```

Like `/dev/token`, the endpoint is not in the OpenAPI documents, so the contracts and the NSwag client are
unchanged. Outside Development it answers 404.

The tests in `tests/ApexPost.Api.Tests/Security` cover 401 (missing, expired, bad signature, wrong issuer or audience,
malformed), 403 (wrong role, other courierId, no courierId claim), success for each role and `/dev/token`.

### Partner API key, HTTPS and HSTS

Partners track parcels at `GET /api/v2/partner/shipments/{trackingNumber}` (v2 only, read-only). They send a key in
the `X-Api-Key` header instead of a user token. `[PartnerApiKey]` runs `Security/PartnerApiKeyFilter.cs`, which
looks the key up in the `PartnerKeys` configuration section (`PartnerKeys:<PartnerName> = <key>`, user-secrets or
environment variables only). The comparison is constant time (SHA-256 + `CryptographicOperations.FixedTimeEquals`
against every configured key). A missing or unknown key gets 401 ProblemDetails with `WWW-Authenticate: ApiKey`. Only
the partner name is logged, never the key. The answer holds status, destination city and the latest scan, never the
recipient's name, phone or address.

```bash
dotnet user-secrets set "PartnerKeys:ParcelTrackDemo" "<a long random value>" --project src/ApexPost.Api
```

`UseHttpsRedirection()` runs in every environment, and `UseHsts()` (one year, subdomains included) runs outside
Development. Both OpenAPI documents declare the `Bearer` scheme; v2 also declares `ApiKey` (header `X-Api-Key`), and
the partner operation requires only that one. In Swagger UI, **Authorize** therefore offers a token field and, in v2,
a key field. [SECURITY.md](SECURITY.md) explains the design, the OAuth 2.0 flows a real identity provider would use,
why API keys are weaker, HTTPS/HSTS and the Debug-only localhost certificate exception of the courier app.

### Resilience of the courier app

The typed `ApexApiClient` of the courier app runs every call through a `Microsoft.Extensions.Http.Resilience`
pipeline (`AddApexResilience()` in `MauiProgram`): total timeout 30 s → retry (3 retries, exponential backoff with
jitter) → circuit breaker (50 % failures of at least 4 attempts in 30 s, open for 15 s) → attempt timeout 8 s.
Only network errors, timeouts, 408 and 5xx are retried, never another 4xx, and only for GET/PUT/DELETE and the scan
upload, which is safe to repeat because the server de-duplicates by scan id. While the circuit is open the app shows
"Server unavailable – working offline" and scans keep saving locally. Every retry and state change is logged without
tokens or bodies. [RESILIENCE.md](RESILIENCE.md) explains the values; the tests are in
`tests/Mobile/ApexPost.Courier.ApiClient.Tests/Resilience`:

```bash
dotnet test tests/Mobile/ApexPost.Courier.ApiClient.Tests -c Release
```

### Offline sync in the courier app

The app opens **Sign in** when no token is stored. While the API runs in Development, **Sign in** asks
`POST /dev/token` for a CR-101 or CR-102 token; any courier token can also be pasted. The token is kept only in
`SecureStorage`. On the **New Scan** tab the courier records scans (saved on the device as `Pending` first), and the
**Pending** tab shows the live pending count from the Part A change listener. `HttpShipmentUploader` replaces the fake uploader in the app: the outbox
sends pending scans in batches of 20 per tracking number. Accepted and duplicate scans become `Synced`, rejected
scans `Failed`, and a network failure or an open circuit leaves them `Pending`. A sync starts at start-up, after
sign-in, when the device gets Internet access again, after a new scan and from **Sync now**. A 401 clears the token
and returns to Sign in. [OFFLINE-DESIGN.md](OFFLINE-DESIGN.md#part-d-batches-through-the-real-api) has the table of
outcomes.

Run it (Windows; the API must run in Development on `https://localhost:7310`):

```bash
dotnet run --project src/ApexPost.Api --launch-profile https
dotnet build src/Mobile/ApexPost.Courier -f net10.0-windows10.0.19041.0 -t:Run
```

`tests/ApexPost.Courier.Offline.Tests/Outbox/BatchOutboxTests.cs` covers batching and every outcome, and
`tests/ApexPost.Api.Tests/Sync/HttpUploaderEndToEndTests.cs` runs the real uploader against the API host and its
SQL Server database.

### Courier app screens (Shell + MVVM)

`AppShell` has a sign-in route and three tabs. Each page is XAML with compiled bindings (`x:DataType`) and a small
code-behind that only sets its `BindingContext`. The view models live in `src/Mobile/ApexPost.Courier.Presentation`,
a plain `net10.0` library without MAUI types, so the ubuntu CI job tests them.

| Page | View model | What it does |
| --- | --- | --- |
| Sign in | `LoginViewModel` | `POST /dev/token` for a demo courier or a pasted token; the token goes only to SecureStorage |
| New Scan | `NewScanViewModel`, `ShipmentLookupViewModel` | Checks `APX-########` and the location before saving; courier id from the token; saves as `Pending`; shipment look-up |
| Pending | `PendingScansViewModel` | Pending scans, oldest first, with a live count from the change listener |
| Sync Status | `SyncStatusViewModel` | Last sync time and counts, circuit breaker state, last 5 problems, refused scans, **Sync now**, **Sign out** |

`ConnectionBannerViewModel` is one shared instance. Every page shows its banner "Server unavailable – working
offline" while the circuit is open. API errors are shown with the friendly ProblemDetails text of the client plus
"Reference: <traceId>", and never with server internals. Events from background threads (listener, circuit breaker,
outbox) reach the view models through `IUiDispatcher`. The app has its own ports: `IAppNavigator` (Shell routes),
`ISyncRunner` (`CourierSync`) and `IPendingCountSource` (the listener).

Run it on the Android emulator (start an emulator first; the app uses `https://10.0.2.2:7310/`):

```bash
dotnet build src/Mobile/ApexPost.Courier -f net10.0-android -t:Run
```

Tests: `dotnet test tests/Mobile/ApexPost.Courier.Presentation.Tests -c Release`. The steps for recording the demo
are in [docs/DEMO-SCRIPT.md](docs/DEMO-SCRIPT.md), and the screenshot list is in
[docs/screenshots/week4-partD/README.md](docs/screenshots/week4-partD/README.md).

## Weeks 7–8 – ApexPost Branch App

`src/ApexPost.Branch` is a .NET MAUI app for branch staff, for Android and Windows. They sign in, see the numbers of the
day, and search, create, edit and delete shipments through the API v2. [MAUI-DESIGN.md](MAUI-DESIGN.md) explains how it
is built, and [docs/week7-8](docs/week7-8/README.md) has the screenshots. The project is in `ApexPost.Mobile.slnx`.

### 1. Prepare once

- Install the MAUI workload: `dotnet workload install maui`.
- Store the API's secrets: the [connection string](#set-up-the-user-secrets), and the signing key and the admin password
  from step 1 of [Run the Admin panel](#run-the-admin-panel). The app signs in with the same admin user, `admin.demo`.
- Trust the development certificate, otherwise the Windows app can't reach the API:

  ```bash
  dotnet dev-certs https --trust
  ```

### 2. Start the API

Each platform has a fixed address in its own part of the `ApiSettings` class; `Services/ApiSettings.cs` holds the
shared part. Start the API with the matching profile, and stop it before starting the other one, because both use
port 5310.

| App on | Base address | Defined in | Start the API with |
| --- | --- | --- | --- |
| Windows | `https://localhost:7310` | `Platforms/Windows/ApiSettings.Windows.cs` | `dotnet run --project src/ApexPost.Api --launch-profile https` |
| Android | `http://localhost:5310` | `Platforms/Android/ApiSettings.Android.cs` | `dotnet run --project src/ApexPost.Api --launch-profile http` |

On Android, `localhost` is the phone or emulator itself. After connecting it, run `adb reverse tcp:5310 tcp:5310` once, which
leads the port to your PC. Android doesn't trust the development certificate, so the app uses HTTP there: a Debug build
allows it for this address only, a Release build for none. The `https` profile doesn't work for Android, because it
redirects HTTP to HTTPS. Use the `http` profile for development only.

### 3. Run the app

In a second terminal, for Windows:

```bash
dotnet run --project src/ApexPost.Branch -f net10.0-windows10.0.19041.0
```

For Android, connect a phone or start an emulator first:

```bash
dotnet build src/ApexPost.Branch -f net10.0-android -t:Run
```

In Visual Studio, open `ApexPost.Mobile.slnx`, make `ApexPost.Branch` the startup project and choose **Windows Machine**
or an Android device. If the app says "Can't reach the server", check that the API runs with the profile from the table.

## Week 9 – Branch Operations Toolkit

Week 9 adds the tools of the counter to `src/ApexPost.Branch`: scanning, receiving a parcel with a photo and a location,
dispatch bags, parcel labels, CSV import, a branch finder and a day report. [WEEK9-DESIGN.md](WEEK9-DESIGN.md) explains
how it is built, and [docs/week9](docs/week9/README.md) has the screenshots.

Repository: <https://github.com/imsashantnicky/Apex_Post_Logistic>

### Run it on an Android device or emulator

1. Prepare and start the API as in [Weeks 7–8](#weeks-78--apexpost-branch-app), with the `http` profile.
2. Connect a phone with USB debugging switched on, or start an emulator. `adb devices` must list it.
3. Lead the port of the API to the device. Repeat this after every reconnect:

   ```bash
   adb reverse tcp:5310 tcp:5310
   ```

4. Install and start the app:

   ```bash
   dotnet build src/ApexPost.Branch -f net10.0-android -t:Run
   ```

- **Camera:** the app asks when the scanner opens or a photo is taken. On a phone, open the label page of a shipment on the
  PC and point the phone at it.
- **Camera of an emulator:** in the Device Manager, edit the virtual device and set the back camera to **VirtualScene**.
  Under **Extended controls > Camera**, add an image of a label to the scene. Then open the scanner, hold Shift
  (Alt in older emulators), and move with the mouse and W, A, S, D until the label is in view.
- **Location:** switch it on in the device settings. In an emulator, set a point under **Extended controls > Location**.
- **After a permanent refusal**, the app offers to open its settings, where the permission can be allowed again.

### What works on Windows

| Feature | On Windows |
| --- | --- |
| Scanner, dispatch bag | The tracking number is typed; the barcode library has no live scanning there |
| Receive at counter | Without a camera, an image file is chosen. The location is an estimate of Windows |
| Label, CSV import, day report | The same as on Android |
| Branch finder | Sorted by the estimated location, or unsorted with "Location isn't available" |

To try the import, sign in as administrator and choose `samples/shipments.csv`. A courier may not
create shipments, so every row is then refused.

### Packages

Week 9 adds only the three allowed packages:

| Package | Version | Used for |
| --- | --- | --- |
| `CommunityToolkit.Mvvm` | 8.4.2 | Observable properties and commands from source generators |
| `CommunityToolkit.Maui` | 16.0.0 | `EventToCommandBehavior`, converters, `FileSaver` |
| `ZXing.Net.Maui.Controls` | 0.10.4 | Scanning, and drawing the QR code |

## AI usage (Week 6)

The AI tool was **Claude Code** (Anthropic), used inside **VS Code**.

**What Claude Code was used for**

- **Scaffolding:** the SonarQube compose file and scan scripts, `ApexPost.Observability`, the Admin panel project
  (`src/ApexPost.Admin`) and its test project, the debugging repro branch, `/dev/admin-token`, and the mobile
  field encryption.
- **Analysis:** reading the code for SAST categories (SQL injection, XSS, storage, secrets), the git-history secret
  search, triaging analyzer and SonarQube findings, finding the page-offset overflow (DEBUGGING-LOG.md D-1), and the
  mobile security review.
- **Tests:** unit, integration and bUnit tests for every fix, plus the regression guards. It also ran the builds,
  the tests and the command-line scans (`scripts/sonar-scan.sh`, `dotnet list package --vulnerable`) while
  developing.
- **Drafting docs:** QUALITY-REPORT.md, SECURITY-FINDINGS.md, BURP-PLAN.md, OBSERVABILITY.md, DEBUGGING-LOG.md,
  ADMIN-PANEL.md, MOBILE-SECURITY.md, commit messages and pull-request text.
- **Evidence capture:** ran the app in a Linux container on 2026-12-14 and captured the Admin panel screenshots
  04–11 (Playwright), the observability screenshots 04 and 06, and the curl A3 transcripts
  ([a3-http-transcripts.md](docs/week6/burp/a3-http-transcripts.md)), the first reference for SECURITY-FINDINGS.md §5.
- **Burp Suite run (2026-12-15):** at my request, Claude Code drove Burp Suite Community on my Windows machine
  (screen capture and simulated clicks, proxy `127.0.0.1:8081`). It sent every request of BURP-PLAN.md through
  the proxy, re-sent each one in Repeater, took the 34 screenshots in `docs/week6/burp/` and filled in the
  "Actual" and "Screenshot" columns of SECURITY-FINDINGS.md §5. I installed and opened Burp and set the listener.
- **Debugging runs (2026-12-15):** at my request, Claude Code ran the three DEBUGGING-LOG.md investigations on my
  Windows machine against a throw-away database: it drove Visual Studio 2026 (breakpoints, tracepoint, hit count,
  CPU profile, memory snapshots) by screen capture and simulated clicks, ran `dotnet-counters` and `dotnet-dump`,
  and took the screenshots and command output in `docs/week6/debugging/`. It also found the side finding at the end
  of DEBUGGING-LOG.md.

**What I did myself**

- Ran SonarQube, reviewed its findings in the web UI and took the screenshots in `docs/week6/sonar/`.
- Took the Admin panel screenshots 01–03 and 09.
- Reviewed every change before merging.

Claude Code was told never to invent results: every number in the docs comes from a command that was actually
run, and what still has to be captured by hand is marked TODO.

## AI usage (Weeks 7–8)

The AI tool was **Claude Code** (Anthropic), used in VS Code with computer use. It got the brief and a prompt per step.

**What Claude Code did**

- Wrote the code of `src/ApexPost.Branch`: pages, styles, handler customisations, view models, navigation, API access.
- Built the app for Windows and Android after each step and fixed the errors and warnings.
- Started the API and operated the app with scripts: on Windows through UI Automation, on the Android emulator through
  `adb`. It went through every page and produced the error cases listed in MAUI-DESIGN.md.
- Took the screenshots in `docs/week7-8`.
- Wrote MAUI-DESIGN.md, the Weeks 7–8 sections of this README, the commit messages and the pull-request text.
- Did a final polish pass after a review of the app against the brief (branch `week7-8-final-polish`): moved the API
  address into the platform files `ApiSettings.Android.cs` and `ApiSettings.Windows.cs`; switched the details content
  with bindings instead of code-behind; moved the delete confirmation into `IDialogService`; disabled Save and Sign in
  while a call runs; added Retry to the sign-in page; made the dashboard cards follow the window width; added the
  caption under the status picker; completed MAUI-DESIGN.md sections 3, 4 and 9. It then retook the Windows
  screenshots against the live API, including the narrow dashboard and sign-in with Retry.

**What I reviewed and changed**

- **Review:** I merged every pull request of the app myself on GitHub (#108, #110 and #111). The finished app was
  reviewed against the Weeks 7–8 brief, and that review gave the list of ten fixes for the final polish.
- **Changes I asked for:** I gave Claude Code the brief and one prompt per step. After the review I asked for the ten
  polish fixes: platform files instead of `#if`, no logic in code-behind, dialogs through a service, Save and Sign in
  disabled during a call, Retry on sign-in, a dashboard that follows the window width, the status caption and a
  complete MAUI-DESIGN.md. I asked for every step to be committed and pushed, because the trainer marks the work from
  the Git repository. I stopped the Android emulator runs during development, so Android has one screenshot.
- **Runs:** the Windows and Android runs were done by Claude Code at my request: on Windows through UI Automation,
  on the Android emulator through `adb`, both against the live API. The results are the screenshots in
  `docs/week7-8`.

## AI usage (Week 9)

The AI tool was **Claude Code** (Anthropic), used in VS Code. It got the brief and a prompt per step.

**What Claude Code did**

- Wrote the code of the Week 9 features and moved the view models to CommunityToolkit.Mvvm.
- Built the app for Windows and Android after each step and fixed the errors and warnings.
- Operated the Windows app with scripts (UI Automation) to test each feature. Some failures, such as a refused permission,
  were tested with a temporary code change that was removed again.
- Operated the app on the Android emulator with `adb`, and took all the screenshots in `docs/week9`.
- Wrote WEEK9-DESIGN.md, the Week 9 section of this README, the commit messages and the pull-request text.

**What I reviewed and changed**

- TODO: what I reviewed.
- **Changes I asked for:** the progress text of the CSV import in XAML, deleting photos after 30 days, a check of the
  scanned number with the API before an intake, refusing a number that is repeated in a CSV file, and more CSV file types
  on Android.
- **Phone:** not tested. No phone can be connected to the development PC, which is a virtual machine; the Android
  emulator was used instead. The measurements that need a phone are marked open in `DECISIONS.md`.

`DECISIONS.md` and `docs/week9/decisions-summary.txt`, which replaces the handwritten summary, were drafted by Claude Code
from the code and the screenshots, with the permission of the trainer.

## Known limitations

- The allowlists see the address of the direct connection. Behind a proxy that is the proxy, so all callers would
  share one address; forwarded headers are not trusted because a client can forge them.
- The partner tracking widget runs in end users' browsers, whose addresses are not on the integration allowlist, so a
  browser call only works from an allowed address. CORS does not replace the API key or the allowlist.
- A call refused by the IP allowlist, the API key or the rate limiter is logged but not audited: it stops in middleware,
  before any action filter runs. A failed sign-in is audited without the email that was typed.
- `StockGate` and the rate limiter work within one application instance; between servers the row versions decide.
- A failed audit write is only logged, so that action has no row in `AuditEntries`. See
  [ADR-016](DESIGN.md#adr-016-audit-store-versus-unit-of-work).
- A counter with past transactions cannot be removed, because the database keeps the history.
- A price revision clears the catalogue cache of one server; another server shows the old price for up to
  `Catalog:CacheSeconds`.
- During maintenance the stylesheet is also blocked, so the 503 page shows unstyled.
- Notifications are kept in memory: the newest 200 survive until the application restarts, and the seeded history
  raises none.
- Setting a new password does not end the member's open sessions; deactivating the account does.
- The audit log is append-only through its interface, but anyone with write access to the database can edit the table.
- What was not verified, such as a real sign-in with the application login, is listed in
  [PERFORMANCE.md](PERFORMANCE.md#not-verified) and [docs/evidence/CHECKLIST.md](docs/evidence/CHECKLIST.md).
