# Observability – logs, traces and metrics

This document describes how ApexPost.Api and ApexPost.Web write logs, traces and metrics, what is never logged and
how that is enforced, and how to follow one request from a caller through the API into SQL Server. The code lives
in `src/ApexPost.Observability` (shared by both hosts) and `src/ApexPost.Application/Tracking/ScanTelemetry.cs`.

| Signal | Library | Where it goes |
| --- | --- | --- |
| Logs | Serilog (provider for `ILogger`) | Console, daily rolling JSON file in `logs/`, Seq (optional) |
| Traces | OpenTelemetry | Azure Monitor (Application Insights) or OTLP (Aspire dashboard / Jaeger), only when configured |
| Metrics | OpenTelemetry (`System.Diagnostics.Metrics`) | Same exporter as the traces |

## 1. Logging conventions

- **Code logs through `ILogger<T>`**, never through the static `Serilog.Log`. Serilog is registered as the logging
  provider (`ApexLogging.AddApexLogging`), so every `ILogger` entry, scope and EF Core event goes through it.
- **Message templates only.** Every log call uses `[LoggerMessage]` source generation or a constant template with
  named holes (`"Upload of scan {ScanId} ({TrackingNumber}) failed: {Reason}"`). String interpolation,
  concatenation and `string.Format` in a log call are not allowed. A search of `src/` at the time of writing found
  34 log definitions, all templates and none interpolated, so nothing had to be converted.
- **Property names are PascalCase** and identical everywhere: `CorrelationId`, `TraceId`, `SpanId`, `CourierId`,
  `StaffId`, `TrackingNumber`, `ScanId`, `StatusCode`, `Elapsed`.
- **Ids, not people.** Log an id (`CourierId = CR-101`, `StaffId`, `TrackingNumber`), never a name, email, phone or
  address. Objects are logged with `{@Value}` only when their type is safe or marked `[SensitiveData]` (section 5).
- **One request, one request-log line.** The API writes it with `UseSerilogRequestLogging`:
  `"{RequestMethod} {RequestPath} answered {StatusCode} in {Elapsed:0} ms"`, with the path only and never the query
  string or a body. The Web app keeps its tested `RequestLoggingMiddleware` (same template, plus the
  `X-Response-Time-Ms` header). Its correlation scope (`CorrelationIdMiddleware`) becomes a Serilog property, so
  both apps produce the same fields. The Web middleware was kept rather than replaced because Web integration tests
  read that log line and scope through `ILogger`.

## 2. Levels

| Level | Used for | Example |
| --- | --- | --- |
| Verbose / Debug | Not written by default | – |
| Information | One line per request; expected refusals (4xx); client cancellations; start-up | `POST /api/v2/shipments/APX-20000001/scans answered 200 in 42 ms` |
| Warning | Something refused or slow that an operator may want to see | Blocked IP (Web), refused partner API key (API), slow action (Web `PerformanceFilter`) |
| Error | A request failed with 5xx; an exception the code did not expect | `ProblemExceptionHandler` / `ApiExceptionHandler` failures |
| Fatal | The host could not start or stopped unexpectedly | `ApexPost.Api stopped during start-up or shutdown` (bootstrap logger) |

`MinimumLevel` in the "Serilog" section: `Default` Information, `Microsoft.AspNetCore` Warning (the framework's own
request lines are replaced by ours), `Microsoft.EntityFrameworkCore.Database.Command` Warning (SQL text only on
failure). The older "Logging" section stays the outer filter of `ILogger`. In Development it lets EF command lines
reach test log providers; Serilog's `MinimumLevel` decides what the sinks write.

## 3. Enrichers

| Enricher | Property | Source |
| --- | --- | --- |
| `FromLogContext` | Scope properties, such as `CorrelationId` from the Web correlation scope | config |
| `WithMachineName`, `WithEnvironmentName` | `MachineName`, `EnvironmentName` | config (Serilog.Enrichers.Environment) |
| `WithThreadId` | `ThreadId` | config (Serilog.Enrichers.Thread) |
| `WithProcessId` | `ProcessId` | config (Serilog.Enrichers.Process) |
| `Properties` | `Application` (`ApexPost.Api` / `ApexPost.Web`) | config |
| `TraceContextEnricher` | `TraceId`, `SpanId` of the current W3C activity | code, always on |
| `SensitiveDataEnricher` | Replaces sensitive values with `***` (section 5) | code, always on, runs last |
| Request log (API) | `CorrelationId` (safe `X-Correlation-Id` header, else the trace id), `CourierId` (the token's `courierId` claim, never a name), `TraceId`, `SpanId`, `RequestMethod`, `RequestPath`, `StatusCode`, `Elapsed` | `UseApexRequestLogging` in `src/ApexPost.Api/Program.cs` |

## 4. Sinks

| Sink | Configuration | Notes |
| --- | --- | --- |
| Console | `WriteTo[0]`, template `[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj} {CorrelationId} {TraceId}` | For the developer terminal |
| File | `WriteTo[1]`: `logs/apexpost-api-.json` / `logs/apexpost-web-.json`, `rollingInterval: Day`, 14 files kept, `shared: true`, Compact JSON | One file per day, such as `apexpost-api-20261213.json`, in a `logs/` folder below the working directory. `logs/` is git-ignored |
| Seq | Optional third sink, added by environment variables (below) | `docker-compose.observability.yml` runs Seq on `http://localhost:5341` (UI `http://localhost:8081`) |
| Bootstrap | Console, in code (`ApexLogging.CreateBootstrapLogger`) | Used until the configuration is read; logs a failed start-up as Fatal. It has the same masking rules |

Seq is off by default, so tests and CI never try to reach it. Switch it on for one run:

```powershell
$env:Serilog__WriteTo__2__Name = "Seq"
$env:Serilog__WriteTo__2__Args__serverUrl = "http://localhost:5341"
```

## 5. Never logged – and how it is enforced

| Never logged | Examples | Enforced by |
| --- | --- | --- |
| Bearer tokens and the `Authorization` header | `Authorization`, `Token`, `AccessToken`, `refresh_token` | `SensitiveNames` (exact names, and names ending in `token`) |
| Passwords | `Password`, `NewPassword` | `SensitiveNames` (ends with `password`); `LoginCommand` / `PasswordCommand` are `[SensitiveData]` and override `ToString` |
| API keys | `ApiKey`, `X-Api-Key`, `partnerApiKey` | `SensitiveNames` (`-` `_` `.` `:` ignored, ends with `apikey`) |
| Signing keys and secrets | `SigningKey`, `Secret`, `ConnectionString` | `SensitiveNames` |
| Recipient personal data | `RecipientName`, `RecipientAddress`, `RecipientPhone`, `RecipientEmail`, `Email`, `Phone`; v2 `Name`/`Phone`/`Address` | `SensitiveNames` plus `[SensitiveData]` on the v2 recipient properties |
| Request bodies and query strings | – | The request log writes the path only; no middleware reads bodies |
| SQL parameter values | – | `EnableSensitiveDataLogging` is off (SECURITY-FINDINGS.md 3.3); EF commands are logged at Warning only |
| Identity document numbers | – | Only `DocumentLast4` is stored; the Web `AuditRedactor` covers the audit log |

**How it works** (`src/ApexPost.Observability/Logging`):

1. `SensitiveNames` holds the list above. A name matches when, ignoring case and `- _ . :`, it is listed or ends
   with a secret word.
2. `SensitiveDataDestructuringPolicy` handles every `{@Object}` whose type is `[SensitiveData]` or has a sensitive
   member. It writes each member separately and puts `***` in the sensitive ones, so such an object is never
   logged whole.
3. `SensitiveDataEnricher` runs after every other enricher, just before the sinks. It masks top-level properties
   (`ForContext`, scopes, template holes) and looks inside structures, dictionaries and lists.
4. `ApplyApexPolicies` adds the policy and the enricher **in code**, for the host logger and the bootstrap logger.
   Editing the "Serilog" configuration section cannot remove them.
5. DTOs marked `[SensitiveData]`: v1 `CreateShipmentRequest`, `UpdateShipmentRequest`, `ShipmentResponse`; v2
   `RecipientRequest`, `RecipientResponse`; `DevTokenResponse`; `ShipmentCommand`, `ShipmentView`, `LoginCommand`,
   `PasswordCommand`.
6. Tests: `tests/ApexPost.UnitTests/Infrastructure/SensitiveDataMaskingTests.cs` runs a real Serilog pipeline into
   an in-memory sink. An object with a token, password, API key and recipient name comes out as `***` four times;
   so do top-level and scope properties, nested dictionaries and lists, a `[SensitiveData]` type, and 11 name
   cases. With the masking removed from `ApplyApexPolicies`, 5 of these tests fail.

Not covered by masking: free text inside exception messages. The API never puts a token or recipient detail into
an exception message (SECURITY-FINDINGS.md 3.2).

## 6. Sample log line

TODO: paste one request line from `logs/apexpost-api-<date>.json` (Compact JSON) after a scan upload, and the same
line as Seq shows it. It should carry `CorrelationId`, `CourierId`, `TraceId`, `SpanId`, `StatusCode` and `Elapsed`,
and no token or recipient data.

```json
TODO
```

## 7. Tracing

`ApexTelemetry.AddApexTelemetry` (both hosts) registers:

- **Traces:** ASP.NET Core (incoming requests), HttpClient (outgoing calls, `traceparent` added), SqlClient (every
  EF Core command as a span with the SQL text; parameter values are not recorded) and the `ApexPost.Scans` source.
- **Metrics:** ASP.NET Core and HttpClient request metrics, the .NET runtime meter `System.Runtime` (GC, thread
  pool, exceptions) and the `ApexPost.Scans` meter.
- **Exporter, chosen by environment variable:**
  - `APPLICATIONINSIGHTS_CONNECTION_STRING` set → Azure Monitor (traces and metrics).
  - Else `OTEL_EXPORTER_OTLP_ENDPOINT` set → OTLP (Aspire dashboard or Jaeger).
  - Else nothing is exported. The activities still exist, so every log line keeps its `TraceId`.

  The connection string is a secret: set it as an environment variable or in user-secrets, never in a file.

### 7.1 Walkthrough: caller → API → SQL with one trace id

The Admin panel does not exist yet. When it is added, its HttpClient must come from `IHttpClientFactory` in a host
that calls `AddApexTelemetry`. `TracePropagationTests` proves that such a client sends the W3C `traceparent` of the
current trace. Until then, the caller is Burp, curl or the `.http` file, sending the header itself:

1. `docker compose -f docker-compose.observability.yml up -d`, then start the API with
   `$env:OTEL_EXPORTER_OTLP_ENDPOINT = "http://localhost:4317"` (and the Seq variables of section 4).
2. Send a scan upload with a fixed trace id, the way the Admin panel's HttpClient will:

   ```http
   POST https://localhost:7310/api/v2/shipments/APX-20000003/scans
   Authorization: Bearer {{courier101}}
   Content-Type: application/json
   traceparent: 00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01

   {"scans":[{"scanId":"scan::7d1c2d3e-0000-4000-8000-000000000001","trackingNumber":"APX-20000003","scanType":"InTransit","courierId":"CR-101","location":"Hub","scannedAtUtc":"<now, ISO-8601 UTC>"}]}
   ```

3. In the Aspire dashboard (`http://localhost:18888`, *Traces*), open trace `4bf92f3577b34da6a3ce929d0e0e4736`. It
   shows:
   - the ASP.NET Core span of `POST api/v{version:apiVersion}/shipments/…/scans` (parent = the caller's span
     `00f067aa0ba902b7`)
     - `scans.upload` (`ApexPost.Scans`: `apexpost.batch.size`, `apexpost.batch.size_bucket`,
       `apexpost.scans.accepted/duplicates/rejected`)
       - SQL spans for the shipment lookup, the stored-scan-id check and the `SaveChanges` batch
4. In Seq (`http://localhost:8081`), search `TraceId = '4bf92f3577b34da6a3ce929d0e0e4736'`. The request line and
   every other line of that request carry the same `TraceId`, with `CourierId = CR-101`.
5. Screenshots: see section 10.

### 7.2 Custom span and metric

| Name | Kind | Tags | Where |
| --- | --- | --- | --- |
| `scans.upload` | Span, source `ApexPost.Scans` | `apexpost.batch.size`, `apexpost.batch.size_bucket`, `apexpost.scans.accepted`, `apexpost.scans.duplicates`, `apexpost.scans.rejected`; status Error and `error.type` when the batch is refused (403, 400, 404, 500) | `InstrumentedShipmentTrackingService`, around `UploadScansAsync` and `UploadShipmentScansAsync` |
| `apexpost.scans.uploaded` | Counter (`{scan}`), meter `ApexPost.Scans` | `apexpost.batch.size_bucket` (`0`, `1`, `2-10`, `11-50`, `51-100`, `101+`), `apexpost.result` (`accepted`, `duplicate`, `rejected`, `failed`) | Same |

The decorator sits in front of the real `ShipmentTrackingService` (registered in `AddShipmentTracking`), so the
business rules and their tests do not change. Tags never contain personal data, and the size buckets keep the
metric's cardinality small. Tests: `tests/ApexPost.Tracking.UnitTests/Services/ScanTelemetryTests.cs` (counts per
result, span tags and error status, pass-through of other calls, every bucket boundary).

In the Aspire dashboard: *Metrics → ApexPost.Api → apexpost.scans.uploaded*, split by `apexpost.result`.

## 8. Configuration excerpts

`src/ApexPost.Api/appsettings.json` (the Web file is the same, with `ApexPost.Web` and `apexpost-web-`):

```json
"Serilog": {
  "Using": [ "Serilog.Sinks.Console", "Serilog.Sinks.File", "Serilog.Sinks.Seq",
             "Serilog.Enrichers.Environment", "Serilog.Enrichers.Thread", "Serilog.Enrichers.Process" ],
  "MinimumLevel": {
    "Default": "Information",
    "Override": {
      "Microsoft.AspNetCore": "Warning",
      "Microsoft.EntityFrameworkCore.Database.Command": "Warning"
    }
  },
  "WriteTo": [
    { "Name": "Console", "Args": { "outputTemplate": "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj} {CorrelationId} {TraceId}{NewLine}{Exception}" } },
    { "Name": "File", "Args": { "path": "logs/apexpost-api-.json", "rollingInterval": "Day", "retainedFileCountLimit": 14,
      "shared": true, "formatter": "Serilog.Formatting.Compact.CompactJsonFormatter, Serilog.Formatting.Compact" } }
  ],
  "Enrich": [ "FromLogContext", "WithMachineName", "WithEnvironmentName", "WithThreadId", "WithProcessId" ],
  "Properties": { "Application": "ApexPost.Api" }
}
```

`src/ApexPost.Api/Program.cs`:

```csharp
Log.Logger = ApexLogging.CreateBootstrapLogger();          // masking console logger until config is read
try
{
    builder.AddApexLogging();                               // Serilog from "Serilog" + masking in code
    builder.Services.AddApexTelemetry(builder.Configuration, "ApexPost.Api");
    ...
    app.UseApiSecurityHeaders();
    app.UseApexRequestLogging((diagnostics, context) =>     // CorrelationId, CourierId (+ TraceId, SpanId)
    {
        diagnostics.Set(RequestCorrelation.Property, RequestCorrelation.IdOf(context));
        if (context.User.FindFirst(ApiClaims.CourierId)?.Value is { } courierId)
        {
            diagnostics.Set("CourierId", courierId);
        }
    });
    app.UseExceptionHandler();
    ...
}
catch (Exception exception) when (exception is not HostAbortedException) { Log.Fatal(...); throw; }
finally { await Log.CloseAndFlushAsync(); }
```

Environment variables (never committed):

| Variable | Effect |
| --- | --- |
| `APPLICATIONINSIGHTS_CONNECTION_STRING` | Export traces and metrics to Azure Monitor |
| `OTEL_EXPORTER_OTLP_ENDPOINT` | Export to an OTLP collector, for example `http://localhost:4317` |
| `Serilog__WriteTo__2__Name=Seq`, `Serilog__WriteTo__2__Args__serverUrl=http://localhost:5341` | Add the Seq sink |

## 9. Back-ends for local work

`docker-compose.observability.yml` starts the **Aspire dashboard**, which shows traces, metrics and OTLP logs in one
UI: `http://localhost:18888`, OTLP on `localhost:4317`/`4318`. It also starts **Seq** (UI `http://localhost:8081`,
ingestion `5341`). Both bind to 127.0.0.1 only and keep no data. Jaeger can replace the Aspire dashboard on the
same OTLP port when only traces are needed.

## 10. Screenshots

Saved in [docs/week6/observability/](docs/week6/observability/):

- [ ] `01-seq-request-line.png` – Seq: the request line with `CorrelationId`, `CourierId`, `TraceId`, and a masked value (`***`)
- [ ] `02-trace-api-sql.png` – Aspire dashboard: trace `4bf92f35…` with the ASP.NET Core span, `scans.upload` and the SQL spans
- [ ] `03-same-traceid.png` – the same `TraceId` in Seq and in the trace view, side by side
- [x] `04-scans-metric.png` – Aspire dashboard: `apexpost.scans.uploaded` (graph over the last 15 minutes)
- [ ] `05-log-file.png` – a line of `logs/apexpost-api-<date>.json`
- [x] `06-trace-admin-api-sql.png` – Aspire dashboard: trace `c9b4d03…` from the Admin panel through the API to SQL

04 and 06 were taken with Playwright/Chromium by Claude Code on 2026-12-14, in a Linux container running this
repository's code (Development, fictional data).

![apexpost.scans.uploaded metric](docs/week6/observability/04-scans-metric.png)

![Trace Admin to API to SQL](docs/week6/observability/06-trace-admin-api-sql.png)
