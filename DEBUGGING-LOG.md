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
4. **Tracepoint:** on `src/ApexPost.Application/Tracking/ShipmentListFilter.cs`, **line 8**
   (`public int Skip => (Page - 1) * PageSize;`), *Actions → Show a message in the Output window:*
   `Page {Page} size {PageSize} skip {(Page - 1) * PageSize}`, with "Continue code execution" ticked.
5. Send the three D-1 requests (`debug.http`, or `./docs/week6/debugging/load.ps1 -Scenario page`).
6. At the stop, inspect `filter` in **Locals**. **Immediate Window:** `filter.Skip`, `(long)(filter.Page - 1) * filter.PageSize`.

### Evidence

Real output of the regression tests run against the code before the fix (this session, 2026-12-13):

```text
PageSkipTests.ShipmentListFilterSkip_PageAroundTheIntLimit_IsNeverNegative(page: 42949674, pageSize: 50 …)
  Expected: 2147483647   Actual: -2147483596
PageSkipTests.PageRequestSkip_PageAroundTheIntLimit_IsNeverNegative(number: 21474838, size: 100 …)
  Expected: 2147483647   Actual: -2147483596
PageBoundaryTests.ListShipments_PageNumberAtTheIntLimit_Returns200WithAnEmptyPage(page: 42949674)
  Expected: OK           Actual: InternalServerError
PageBoundaryTests.ListShipments_PageNumberAtTheIntLimit_Returns200WithAnEmptyPage(page: 2147483647)
  Expected: OK           Actual: InternalServerError
(page: 42949673 passed)
```

- [ ] TODO screenshot `docs/week6/debugging/d1-conditional-breakpoint.png`: the breakpoint settings with the condition
- [ ] TODO screenshot `docs/week6/debugging/d1-locals.png`: Locals at the stop, `filter.Page = 42949674`, `Skip` negative
- [ ] TODO screenshot `docs/week6/debugging/d1-tracepoint-output.png`: the Output window with the three tracepoint lines
- [ ] TODO paste: the `SqlException` text from the API log (`logs/apexpost-api-<date>.json`), which mentions `OFFSET`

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

- [ ] TODO screenshot `docs/week6/debugging/d2-hit-count.png`: the hit-count breakpoint stopping after 50 hits
- [ ] TODO screenshot `docs/week6/debugging/d2-cpu-profile.png`: the CPU Usage details with the hot path
- [ ] TODO screenshot `docs/week6/debugging/d2-database-or-events.png`: the repeated scan queries (Database tool or Events)
- [ ] TODO numbers: `load.ps1 -Scenario list -Requests 500 -Parallel 8` duration on `week6-debug-repro` vs `week6-security-admin`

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

- [ ] TODO paste `dotnet-counters` output: heap size before, during and 2 minutes after the load
- [ ] TODO paste `dumpheap -stat` (top 15 lines) from `api-before.dmp` and `api-after.dmp`
- [ ] TODO paste `gcroot <addr>`, which should end at the `UploadedBatches` static field
- [ ] TODO paste `clrthreads` and one `clrstack`
- [ ] TODO screenshot `docs/week6/debugging/d3-memory-snapshots.png`: Diagnostic Tools snapshot diff (count of `ScanUpload` grows)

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
