#!/usr/bin/env bash
# Builds both package variants: the dev zip (debug logging defaults on) and
# the release zip. Release is built last so bin/ ends on the release DLL.
set -euo pipefail
cd "$(dirname "$0")/.."

dotnet build TerminusSurvivor.csproj -c Release --no-restore -p:Dev=true
dotnet build TerminusSurvivor.csproj -c Release --no-restore

ls -la dist
