# Debugging log – Week 6

Three investigations with the Visual Studio debugger, Visual Studio's profiling tools and the .NET diagnostic
CLI tools. Each has a reproducible scenario, a fix, and a regression test that fails while the bug is present.

| ID | Kind | Real or reproduced on purpose | Where to reproduce | Fix | Regression test |
| --- | --- | --- | --- | --- | --- |
| D-1 | Data-specific (conditional breakpoint, hit count, tracepoint) | **Real bug**, found in the existing code | `week6-debug-repro` (branched before the fix), or any commit before `cffbea3` | `cffbea3` | `PageSkipTests`, `PageBoundaryTests` |
| D-2 | Performance (CPU usage, database queries, events) | **Reproduced on purpose**: the real code never had this N+1 | `week6-debug-repro`, commit `7b28a4c` | The projected sub-query that was already in place (kept); guard `bf151ee` | `ShipmentListQueryCountTests` |
| D-3 | Memory dump (counters, dump, heap, GC roots) | **Reproduced on purpose**: the real code never had this cache | `week6-debug-repro`, commit `88cbdb4` | No leaking cache on `week6-security-admin`; guard `0a202ed` | `StaticStateTests` |

`week6-debug-repro` is a throw-away branch: it is pushed so the scenarios can be replayed, it is never merged, and no
pull request is opened for it. Its two planted bugs are marked `REPRO (week6-debug-repro, never merged)` in the code
and `repro:` in the commit messages.

**Set-up for every investigation:**

```powershell
git switch week6-debug-repro
dotnet run --project src/ApexPost.Api --launch-profile https       # or F5 in Visual Studio (Debug)
./docs/week6/debugging/load.ps1 -Scenario <page|list|upload>      # PowerShell 7; requests in debug.http
```

Dumps go to `./dumps/`, which is git-ignored (as is `*.dmp`). **Never commit a dump:** it holds the process memory,
which includes tokens and connection strings.

---

## D-1 Page offset overflows at a page-number boundary (real bug)

### Symptom

`GET /api/v2/shipments?page=42949674&pageSize=50` answered **500**, while `page=42949673` answered 200. The API
accepts any page from 1 to `int.MaxValue` (`[Range(1, int.MaxValue)]`), so a client (or a fuzzing tool) can send
it. The same request against the largest allowed page, `2147483647`, also gave 500.

### Hypothesis

The offset `(page - 1) * pageSize` is computed in `int`. (42949674 − 1) × 50 = 2 147 483 650, which is just above
`int.MaxValue` (2 147 483 647), so it wraps to a negative number. SQL Server refuses a negative `OFFSET`, the
exception becomes a 500, and only pages past that boundary fail.

### Tools

Conditional breakpoint, hit count and tracepoint in Visual Studio; the D-1 requests in
`docs/week6/debugging/debug.http`, or `load.ps1 -Scenario page`.

### Steps

1. On `week6-debug-repro`, start the API with **F5** (Debug).
2. **Conditional breakpoint:** in `src/ApexPost.Infrastructure/Tracking/SqlTrackingQueries.cs`, **line 34**
   (`var page = await shipments.OrderBy(...)`, the statement that contains `.Skip(filter.Skip)`):
   *Right-click the red dot → Conditions… → Conditional Expression, Is true:* `filter.Skip < 0`
   (equivalent: `filter.Page > 42949673 && filter.PageSize == 50`).
3. **Hit count:** add a second breakpoint on the same line, *Conditions → Hit Count, "Is equal to" 2*, with no other
   condition. Send the first two D-1 requests in order: the first hit (page 42949673) runs on, and the second
   (page 42949674) stops.
4. **Tracepoint:** on `src/ApexPost.Infrastructure/Tracking/SqlTrackingQueries.cs`, **line 30**
   (`var total = await shipments.CountAsync(...)`, which runs before line 34 for every request), *Actions → Show a
   message in the Output window:*
   `D-1 tracepoint: page {filter.Page} size {filter.PageSize} skip {filter.Skip} (64-bit offset {(long)(filter.Page - 1) * filter.PageSize})`,
   with "Continue code execution" ticked. (A tracepoint on the expression-bodied `ShipmentListFilter.Skip`, line 8,
   was hit, as the Breakpoints window shows, but printed nothing in Visual Studio 2026 18.12, so the recorded run
   uses line 30.)
5. Send the three D-1 requests (`debug.http`, or `./docs/week6/debugging/load.ps1 -Scenario page`).
6. At the stop, inspect `filter` in **Locals**. **Immediate Window:** `filter.Skip`, `(long)(filter.Page - 1) * filter.PageSize`.

### Evidence

Real output of the regression tests run against the code before the fix (this session, 2026-12-13):

```text
PageSkipTests.ShipmentListFilterSkip_PageAroundTheIntLimit_IsNeverNegative(page: 42949674, pageSize: 50 …)
  Expected: 2147483647   Actual: -2147483646
PageSkipTests.PageRequestSkip_PageAroundTheIntLimit_IsNeverNegative(number: 21474838, size: 100 …)
  Expected: 2147483647   Actual: -2147483596
PageBoundaryTests.ListShipments_PageNumberAtTheIntLimit_Returns200WithAnEmptyPage(page: 42949674)
  Expected: OK           Actual: InternalServerError
PageBoundaryTests.ListShipments_PageNumberAtTheIntLimit_Returns200WithAnEmptyPage(page: 2147483647)
  Expected: OK           Actual: InternalServerError
(page: 42949673 passed)
```

(Correction, 2026-12-15: this excerpt first showed `-2147483596` on the first line. That number belongs to the
`PageRequest` case (21474837 × 100); for page 42949674 × 50 the wrapped value is `-2147483646`, which is also what
the debugger shows below.)

**Visual Studio run, 2026-12-15** (Visual Studio Community 2026 18.12.2, `week6-debug-repro` @ `88cbdb4`, Debug, F5,
throw-away database `ApexPostDebug`). The three requests answered **200, 500, 500**:

| Screenshot | What it shows |
| --- | --- |
| [d1-conditional-breakpoint.png](docs/week6/debugging/d1-conditional-breakpoint.png) | Breakpoint Settings on line 34: *Conditional Expression, Is true,* `filter.Skip < 0` |
| [d1-locals.png](docs/week6/debugging/d1-locals.png) | The stop for page 42949674 (page 42949673 ran through): Locals `Page = 42949674`, `PageSize = 50`, **`Skip = -2147483646`** |
| [d1-sqlexception.png](docs/week6/debugging/d1-sqlexception.png) | After *Continue*: `$exception` and the Output window: `Microsoft.Data.SqlClient.SqlException` **"The offset specified in a OFFSET clause may not be negative."** |
| [d1-locals-maxpage.png](docs/week6/debugging/d1-locals-maxpage.png) | The stop for page 2147483647: **`Skip = -100`** |
| [d1-tracepoint-settings.png](docs/week6/debugging/d1-tracepoint-settings.png) | The tracepoint on line 30: *Actions*, the message, "Continue code execution" |
| [d1-tracepoint-output.png](docs/week6/debugging/d1-tracepoint-output.png) | The Output window, without stopping: `page 42949673 … skip 2147483600`, `page 42949674 … skip -2147483646 (64-bit offset 2147483650)`, `page 2147483647 … skip -100 (64-bit offset 107374182300)`, each bad one followed by the `SqlException` |
| [d1-breakpoints-window.png](docs/week6/debugging/d1-breakpoints-window.png) | The Breakpoints window: the condition `when 'filter.Skip < 0' is true` with hit count **2** (only the two bad pages), the tracepoints with their hit counts |

The 500 answer of the API (Development, so the stack trace is included) names the same error:
`Microsoft.Data.SqlClient.SqlException (0x80131904): The offset specified in a OFFSET clause may not be negative.`
… `at ApexPost.Infrastructure.Tracking.SqlTrackingQueries.ListAsync(…) in …\SqlTrackingQueries.cs:line 34` …
`Error Number:10742,State:1,Class:15`.

### Root cause

`ShipmentListFilter.Skip => (Page - 1) * PageSize` (the API) and `PageRequest.Skip => (Number - 1) * Size` (the Web
lists) multiply two `int`s without overflow checking. Validation allows every page up to `int.MaxValue`, but
nothing checked that the product fits in an `int`.

### Fix

Commit `cffbea3`: both properties compute the offset in 64 bits and cap it at `int.MaxValue`:
`(int)Math.Min((long)(Page - 1) * PageSize, int.MaxValue)`. A page far past the end is now an empty page (200).
Rejecting large page numbers with 400 would also be correct; an empty page matches how every other page past the
end already behaves.

### Regression test

- `tests/ApexPost.UnitTests/Services/PageSkipTests.cs`: both formulas at, below and above the boundary.
- `tests/ApexPost.Api.Tests/Endpoints/PageBoundaryTests.cs`: the three requests, end to end on SQL Server: 200 and
  an empty page.

---

## D-2 N+1 queries when listing shipments with their latest scan (reproduced on purpose)

### Symptom

On `week6-debug-repro`, `GET /api/v2/shipments?pageSize=50` is several times slower than on the main line. Under
`load.ps1 -Scenario list`, the API's CPU time and the SQL Server connection activity climb with the page size.

### Hypothesis

The list loads its page, then asks SQL Server for each shipment's latest scan separately: 1 count + 1 page + N scan
queries per request (an N+1). The cost grows with `pageSize`, not with the data volume.

### Tools

Visual Studio **Diagnostic Tools** (CPU Usage, Events), the **Performance Profiler** (Alt+F2: CPU Usage and
Database), a breakpoint with a hit count, and EF Core command logging.

### Steps

1. On `week6-debug-repro`, start the API with **F5**. *Debug → Windows → Show Diagnostic Tools.*
2. **Hit count:** in `SqlTrackingQueries.cs`, **line 42** (`var latest = await database.Scans…`), add a breakpoint
   with *Hit Count "Is a multiple of" 50*. Send one `pageSize=50` request from `debug.http`: it stops once per
   request, after 50 hits. That shows 50 scan queries for one page.
3. **Tracepoint** instead of stopping: same line, *Actions:* `Latest-scan query for {shipment.TrackingNumber}`, then
   *Continue*. The Output window prints one line per shipment.
4. In Diagnostic Tools, click **Record CPU Profile**, then run
   `./docs/week6/debugging/load.ps1 -Scenario list -Requests 500 -Parallel 8`. Stop recording. In *CPU Usage → Open
   details*, sort by *Total CPU*: the hot path runs through `SqlTrackingQueries.ListAsync` and EF Core query
   compilation and materialisation inside the `foreach`.
5. In the **Events** tab, filter to *ADO.NET* (Enterprise) or watch the request count. Alternatively, run once
   with `$env:Serilog__MinimumLevel__Override__Microsoft.EntityFrameworkCore.Database.Command = "Information"` and
   count the `Executed DbCommand` lines per request in the log.
6. Optional: Alt+F2, tick **CPU Usage** and **Database**, start, run the same load, stop. The Database tool lists
   one `SELECT TOP(1) … FROM TrackingScans` per shipment.
7. Take a **memory snapshot** (Diagnostic Tools → Memory Usage → Take Snapshot) before and after the load for the
   allocation comparison.

### Evidence

Real output of the regression test run against the reproduced N+1 (this session): `Expected: 2, Actual: 22` SQL
commands for a page of 20 (1 count + 1 page + 20 latest-scan queries).

**Run of 2026-12-15** (same Visual Studio session as D-1; throw-away database `ApexPostDebug` with 55 shipments,
one scan each). Full output: [d2-sql-and-load-output.txt](docs/week6/debugging/d2-sql-and-load-output.txt).

| Screenshot | What it shows |
| --- | --- |
| [d2-hit-count-settings.png](docs/week6/debugging/d2-hit-count-settings.png) | Breakpoint on line 42 with *Hit Count, Is a multiple of, 50* |
| [d2-hit-count.png](docs/week6/debugging/d2-hit-count.png) | The stop after **one** `pageSize=50` request: Locals `page` Count = 50, `items` Count = 49, so line 42 ran once per shipment |
| [d2-cpu-callers.png](docs/week6/debugging/d2-cpu-callers.png) | Diagnostic Tools CPU profile of 200 requests, Caller/Callee: `SqlTrackingQueries` is the top callee of our code (28.25 % of samples) |
| [d2-cpu-profile.png](docs/week6/debugging/d2-cpu-profile.png) | `SqlTrackingQueries.ListAsync()` 29.44 %, EF Core under it 20.43 %; the source view puts **25.25 % on line 42** (the per-shipment query) against 0.72 % for the page query on line 34 |

SQL Server's own statistics (`sys.dm_exec_query_stats`, executions before and after one `pageSize=50` request,
Release builds, three runs each):

| Build | SQL statements per request | 500 requests, 8 in parallel |
| --- | --- | --- |
| `week6-debug-repro` (N+1) | **53** (1 count + 1 page + 50 latest-scan queries, + 1) | 32.1 s, 31.1 s, 30.6 s |
| Main line (`0483d5f`) | **3** | 24.1 s, 26.1 s (a first 48.3 s round overlapped leftover requests and is not counted) |

On a local SQL Server the time difference is modest (about 20 %); the statement count shows the problem, and it
grows with `pageSize` and with the network round trip to a remote database server. `load.ps1` needs PowerShell 7,
which was not installed, so the load came from an equivalent bash + curl loop. No Database-tool or Events
screenshot was taken; the SQL Server statement counts above are the database-side evidence instead.

### Root cause

`ListAsync` materialises the page with `ToListAsync()` and then awaits one `FirstOrDefaultAsync()` per row for the
latest scan. Each await is a separate round trip and a separate query execution.

### Fix

The main line never had this bug. `SqlTrackingQueries.Project` selects the latest scan as a **correlated sub-query
inside the same projection**, so EF Core sends one `SELECT` for the page; the `(ShipmentId, ScannedAtUtc)` index
serves it. That code is kept as it is. Commit `bf151ee` adds the guard that keeps it that way.

### Regression test

`tests/ApexPost.IntegrationTests/Tracking/ShipmentListQueryCountTests.cs` creates 25 shipments with scans on SQL
Server, lists a page of 20 through a command-counting EF Core interceptor, and asserts **exactly 2 commands**. It
fails against the reproduced N+1 (22 commands) and passes on `week6-security-admin`.

---

## D-3 Static upload cache that never shrinks (reproduced on purpose)

### Symptom

On `week6-debug-repro`, the API's memory grows steadily under `load.ps1 -Scenario upload` and does not come down
after the load stops, even after garbage collections.

### Hypothesis

Something keeps a reference to every upload. A static collection that is only ever added to would explain it,
because a static field is a GC root for the life of the process.

### Tools

`dotnet-counters` (live GC and heap counters), `dotnet-dump` (collect and analyze: `dumpheap`, `gcroot`,
`clrthreads`, `clrstack`), and the Diagnostic Tools memory snapshots for comparison.

### Steps

```powershell
dotnet tool install -g dotnet-counters
dotnet tool install -g dotnet-dump

# 1. Run the API from the repro branch (Release shows the leak without debugger noise)
git switch week6-debug-repro
dotnet run --project src/ApexPost.Api -c Release --launch-profile https

# 2. Watch the heap live in a second terminal
dotnet-counters ps                                       # finds the process id of ApexPost.Api
dotnet-counters monitor -n ApexPost.Api --counters System.Runtime
#    watch the GC heap size (dotnet.gc.last_collection.heap.size) and gen 2 size

# 3. Baseline dump, then load, then a second dump
New-Item -ItemType Directory -Force dumps | Out-Null     # dumps/ is git-ignored
dotnet-dump collect -p <pid> -o ./dumps/api-before.dmp
./docs/week6/debugging/load.ps1 -Scenario upload -Requests 5000 -BatchSize 50 -Parallel 8
dotnet-dump collect -p <pid> -o ./dumps/api-after.dmp

# 4. Analyse the second dump
dotnet-dump analyze ./dumps/api-after.dmp
```

Inside `dotnet-dump analyze`:

```text
> dumpheap -stat                                         # biggest types by total size; compare with api-before.dmp
> dumpheap -type ApexPost.Application.Tracking.ScanUpload -stat
> dumpheap -mt <MethodTable of ScanUpload[]>             # list the arrays
> gcroot <address of one ScanUpload[]>                   # path to the root
> dumpheap -type System.Collections.Generic.Dictionary`2[[System.String, System.Private.CoreLib],[ApexPost.Application.Tracking.ScanUpload[], ApexPost.Application]]
> clrthreads                                             # the managed threads
> setthread <n>                                          # a thread-pool thread that was handling a request
> clrstack                                               # its managed stack
> exit
```

Expected on the repro branch:
- `dumpheap -stat` shows `ScanUpload` and `ScanUpload[]` counts close to 5000 × 50 and 5000, plus one very large
  `Entry<String, ScanUpload[]>[]`.
- `gcroot` ends at a **static** root of
  `ApexPost.Application.Tracking.ShipmentTrackingService.UploadedBatches`. That is the leak: nothing but the static
  field holds the batches, and nothing ever removes them.

### Evidence

**Run of 2026-12-15** (`week6-debug-repro` @ `88cbdb4`, Release, throw-away database `ApexPostDebug`, dotnet-dump
and dotnet-counters 10.0.750501, .NET 10.0.16; two rounds of 1000 uploads × 50 scans, 8 in parallel). The full,
unedited command output is in [d3-dotnet-dump-output.txt](docs/week6/debugging/d3-dotnet-dump-output.txt); the dumps
stayed outside the repository and were deleted afterwards.

| Evidence | Result |
| --- | --- |
| `dotnet-counters` (second round, 30 s steps) | Gen 2 grows 7.6 → 27.9 → 45.5 MB with each gen 2 collection during the load, then stays at **45.5 MB** for the 2 minutes after the load ended |
| `dumpheap -stat`, `api-before.dmp` → `api-after.dmp` (round 1) | `ScanUpload`: 0 → **49,950** (999 accepted batches × 50); `ScanUpload[]`: 0 → 1,611; heap 9.4 MB → 101.1 MB |
| Full dump after round 2, `dumpheap -stat -type …ScanUpload` | **99,900** `ScanUpload`: the count doubles with the second round |
| `dumpobj` on the `Dictionary<string, ScanUpload[]>` | `_count = 1998`: one entry per accepted batch, never removed |
| `dumpclass` on `ShipmentTrackingService` | Its only static field, `UploadedBatches`, holds **that same dictionary** (`00000282ac2878c0`) |
| `objsize` on the dictionary | **39.8 MB** kept alive by the static field (503,501 objects) |
| `clrthreads`, `clrstack` | 19 managed threads, idle; no request thread holds the batches, so the static field is the only root |
| [d3-memory-snapshots.png](docs/week6/debugging/d3-memory-snapshots.png) | Visual Studio Memory Usage, two snapshots around 200 uploads × 50 scans under the debugger: **`ScanUpload` +10,000**, +3.2 MB, after the forced GC of each snapshot |
| [d3-paths-to-root.png](docs/week6/debugging/d3-paths-to-root.png) | Paths To Root: `ScanUpload` → `ScanUpload[]` → `Dictionary Entry[]` → `Dictionary<String, ScanUpload[]>` **[Static variable ApexPost.Application.Tracking.ShipmentTrackingService.UploadedBatches]** |

Two things behaved differently from the steps above and are recorded as they happened. `gcroot` reported "Found 0
unique roots" in both the heap and the full dump (SOS did not resolve the static root here), so the root was proven
with `dumpclass`, which lists the static field and its value, and with Visual Studio's Paths To Root. Most likely
for the same reason, `dumpheap -stat -live` hid the cached objects, so the counts above come from `dumpheap -stat` without
`-live` (the full dump after round 2 confirms them). One of the 1000 requests per round answered 400 (the counters
show a `JsonException`); it was not investigated and does not change the counts.

### Root cause

`ShipmentTrackingService.UploadAsync` stores every batch in
`private static readonly Dictionary<string, ScanUpload[]> UploadedBatches` (repro, line 26, written at line 156)
and never removes an entry. A static field is a GC root, so every batch stays reachable for the life of the
process. It is also not a useful cache: idempotency already comes from the database (unique scan id), so the
entries are never read.

### Fix

The main line never had this cache. A re-sent batch is answered from the database
(`FindStoredScanIdsAsync` plus the unique scan-id index), so no in-memory state is kept between requests.
Commit `0a202ed` adds the guard that keeps it that way. If a cache were ever needed, it would be a DI singleton with
a size limit and expiry (for example `IMemoryCache` with `SizeLimit`), never a static collection.

### Regression test

`tests/ApexPost.UnitTests/Architecture/StaticStateTests.cs` reflects over Domain, Application, Infrastructure,
Observability and Admin. It fails on any static field that is a growable collection (`Dictionary`, `List`,
`HashSet`, concurrent collections), except caches keyed by `Type`, which are bounded by the number of types. It
fails against the reproduced service and passes on `week6-security-admin`. Limitation: `ApexPost.Api` and
`ApexPost.Web` are not referenced by that test project, so they are not scanned.

---

## Side finding during D-2: the main-line list query with a very long scan history (open, not fixed)

Found by accident on 2026-12-15, not planted. After the D-3 load, one shipment (`APX-20000005`) had 99,912 scans
in the throw-away database. On the **main line**, one `GET /api/v2/shipments?pageSize=50` then took about 30 s and
answered **500**, and `pageSize=10` took 27 s. SQL Server's statistics show the single list query averaging
**21.1 s and 142,123 logical reads** per execution, while the repro's per-shipment `TOP(1)` query averaged 22 ms on
the same data. The output is in [d2-sql-and-load-output.txt](docs/week6/debugging/d2-sql-and-load-output.txt).

Likely cause, not yet proven with an execution plan: the projection's `OUTER APPLY (SELECT TOP(1) … ORDER BY
ScannedAtUtc DESC, ScanId DESC)` has a tie-break column that `IX_TrackingScans_ShipmentId_ScannedAtUtc` does not
contain (and the index does not include the selected columns), so for a shipment with many scans SQL Server reads
and sorts all of them. In this run all of the shipment's scans also had the same `ScannedAtUtc`, which is the
worst case for the tie-break.

Real parcels have a handful of scans, but the API accepts any number of uploads per shipment, so one client could
slow the list endpoint for everyone. Possible fixes, each a production change that needs a decision: an index on
`(ShipmentId, ScannedAtUtc DESC, ScanId DESC)` that includes the projected columns, a limit on scans per shipment,
or a stored "latest scan" column. Next step: capture the actual execution plan and add a regression test with a
shipment that has many scans.
