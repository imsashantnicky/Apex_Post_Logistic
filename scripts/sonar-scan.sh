#!/usr/bin/env bash
# Runs a SonarQube analysis of Apex_Post_Logistic.slnx with test coverage.
# Steps: restore local tools -> sonarscanner begin -> build -> tests with coverage (OpenCover) -> sonarscanner end.
# The token is read from the SONAR_TOKEN environment variable and is never written to a file.
# Start the server first: docker compose -f docker-compose.sonar.yml up -d
#
# Usage:   export SONAR_TOKEN=<token from My Account > Security>
#          ./scripts/sonar-scan.sh [extra dotnet build arguments, e.g. -p:NuGetAudit=false]
# Env:     SONAR_HOST_URL (default http://localhost:9000)
# Arguments use the "-k:" / "-d:" form: Git Bash on Windows rewrites arguments that start with "/" as paths.
set -euo pipefail

PROJECT_KEY="ApexPost"
HOST_URL="${SONAR_HOST_URL:-http://localhost:9000}"
SOLUTION="Apex_Post_Logistic.slnx"
RESULTS_DIR="TestResults/sonar"

if [ -z "${SONAR_TOKEN:-}" ]; then
  echo "SONAR_TOKEN is not set. Create a token in SonarQube (My Account > Security) and export it." >&2
  exit 1
fi

cd "$(dirname "$0")/.."

# Old reports would otherwise be picked up by the **/coverage.opencover.xml pattern.
rm -rf "$RESULTS_DIR"

echo "==> Restore local tools"
dotnet tool restore

echo "==> Begin analysis"
dotnet dotnet-sonarscanner begin \
  -k:"$PROJECT_KEY" \
  -d:sonar.host.url="$HOST_URL" \
  -d:sonar.token="$SONAR_TOKEN" \
  -d:sonar.cs.opencover.reportsPaths="**/coverage.opencover.xml" \
  -d:sonar.exclusions="**/Generated/**,**/Migrations/**,**/wwwroot/lib/**"

echo "==> Build"
dotnet build "$SOLUTION" -c Release "$@"

echo "==> Test with coverage"
dotnet test "$SOLUTION" -c Release --no-build --filter "Category!=Measurement" \
  --collect:"XPlat Code Coverage" --settings coverage.runsettings --results-directory "$RESULTS_DIR"

echo "==> End analysis"
dotnet dotnet-sonarscanner end -d:sonar.token="$SONAR_TOKEN"

echo "Done. Open $HOST_URL/dashboard?id=$PROJECT_KEY"
