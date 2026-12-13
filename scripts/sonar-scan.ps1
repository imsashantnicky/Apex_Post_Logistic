<#
.SYNOPSIS
    Runs a SonarQube analysis of Apex_Post_Logistic.slnx with test coverage.
.DESCRIPTION
    Steps: restore local tools -> sonarscanner begin -> build -> tests with coverage (OpenCover) -> sonarscanner end.
    The token is read from the SONAR_TOKEN environment variable and is never written to a file.
    Start the server first: docker compose -f docker-compose.sonar.yml up -d
.PARAMETER HostUrl
    SonarQube server address. Default http://localhost:9000.
.PARAMETER BuildArgs
    Extra arguments passed to dotnet build, for example -p:NuGetAudit=false.
.EXAMPLE
    $env:SONAR_TOKEN = '<token from My Account > Security>'; ./scripts/sonar-scan.ps1
#>
[CmdletBinding()]
param(
    [string]$HostUrl = 'http://localhost:9000',
    [string[]]$BuildArgs = @()
)

$ErrorActionPreference = 'Stop'
$ProjectKey = 'apexpost'
$Solution = 'Apex_Post_Logistic.slnx'
$ResultsDir = 'TestResults/sonar'

function Invoke-Step([string]$Name, [scriptblock]$Command) {
    Write-Host "==> $Name"
    & $Command
    if ($LASTEXITCODE -ne 0) { throw "$Name failed with exit code $LASTEXITCODE." }
}

if ([string]::IsNullOrWhiteSpace($env:SONAR_TOKEN)) {
    throw 'SONAR_TOKEN is not set. Create a token in SonarQube (My Account > Security) and set the variable.'
}

Push-Location (Join-Path $PSScriptRoot '..')
try {
    # Old reports would otherwise be picked up by the **/coverage.opencover.xml pattern.
    if (Test-Path $ResultsDir) { Remove-Item -Recurse -Force $ResultsDir }

    Invoke-Step 'Restore local tools' { dotnet tool restore }

    Invoke-Step 'Begin analysis' {
        dotnet dotnet-sonarscanner begin `
            /k:$ProjectKey `
            /d:sonar.host.url=$HostUrl `
            /d:sonar.token=$env:SONAR_TOKEN `
            '/d:sonar.cs.opencover.reportsPaths=**/coverage.opencover.xml' `
            '/d:sonar.exclusions=**/Generated/**,**/Migrations/**,**/wwwroot/lib/**'
    }

    Invoke-Step 'Build' { dotnet build $Solution -c Release @BuildArgs }

    Invoke-Step 'Test with coverage' {
        dotnet test $Solution -c Release --no-build --filter 'Category!=Measurement' `
            --collect:'XPlat Code Coverage' --settings coverage.runsettings --results-directory $ResultsDir
    }

    Invoke-Step 'End analysis' { dotnet dotnet-sonarscanner end /d:sonar.token=$env:SONAR_TOKEN }

    Write-Host "Done. Open $HostUrl/dashboard?id=$ProjectKey"
}
finally {
    Pop-Location
}
