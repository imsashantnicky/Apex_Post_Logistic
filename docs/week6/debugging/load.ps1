#Requires -Version 7
<#
.SYNOPSIS
    Drives load against the local API while Visual Studio Diagnostic Tools, dotnet-counters or dotnet-dump watch it
    (DEBUGGING-LOG.md). Local, fictional data only.
.PARAMETER Scenario
    list   - GET /api/v2/shipments?pageSize=50 in a loop (D-2, CPU profile and SQL events).
    upload - POST batches of InTransit scans for APX-20000005 (D-3, memory growth).
    page   - the D-1 page boundary requests once.
.EXAMPLE
    ./docs/week6/debugging/load.ps1 -Scenario list -Requests 500 -Parallel 8
    ./docs/week6/debugging/load.ps1 -Scenario upload -Requests 5000 -BatchSize 50
#>
[CmdletBinding()]
param(
    [ValidateSet('list', 'upload', 'page')]
    [string]$Scenario = 'list',
    [int]$Requests = 500,
    [int]$Parallel = 4,
    [int]$BatchSize = 50,
    [string]$BaseUrl = 'https://localhost:7310'
)

$ErrorActionPreference = 'Stop'
$token = (Invoke-RestMethod -Method Post -Uri "$BaseUrl/dev/token" -ContentType 'application/json' `
        -Body '{"courierId":"CR-101"}').accessToken
$headers = @{ Authorization = "Bearer $token" }
$watch = [Diagnostics.Stopwatch]::StartNew()

switch ($Scenario) {
    'page' {
        foreach ($page in 42949673, 42949674, 2147483647) {
            try {
                $null = Invoke-WebRequest -Uri "$BaseUrl/api/v2/shipments?page=$page&pageSize=50" -Headers $headers
                Write-Host "page=$page -> 200"
            }
            catch {
                Write-Host "page=$page -> $($_.Exception.Response.StatusCode.value__)"
            }
        }
    }
    'list' {
        1..$Requests | ForEach-Object -ThrottleLimit $Parallel -Parallel {
            $null = Invoke-RestMethod -Uri "$($using:BaseUrl)/api/v2/shipments?page=1&pageSize=50" `
                -Headers $using:headers
        }
    }
    'upload' {
        1..$Requests | ForEach-Object -ThrottleLimit $Parallel -Parallel {
            $now = [DateTime]::UtcNow.ToString('o')
            $scans = 1..$using:BatchSize | ForEach-Object {
                @{
                    scanId         = "scan::$([guid]::NewGuid())"
                    trackingNumber = 'APX-20000005'
                    scanType       = 'InTransit'
                    courierId      = 'CR-101'
                    location       = 'Central Hub'
                    scannedAtUtc   = $now
                }
            }
            $body = @{ scans = @($scans) } | ConvertTo-Json -Depth 4
            $null = Invoke-RestMethod -Method Post -Uri "$($using:BaseUrl)/api/v2/shipments/APX-20000005/scans" `
                -Headers $using:headers -ContentType 'application/json' -Body $body
        }
    }
}

Write-Host "$Scenario finished: $Requests request(s) in $([int]$watch.Elapsed.TotalSeconds) s"
