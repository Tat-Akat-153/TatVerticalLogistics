#!/usr/bin/env bash
set -euo pipefail
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$ROOT"
DOTNET="${DOTNET:-dotnet}"
"$DOTNET" restore
"$DOTNET" build src/TatVerticalLogistics/TatVerticalLogistics.csproj -c Release
"$DOTNET" test tests/TatVerticalLogistics.Tests/TatVerticalLogistics.Tests.csproj -c Release --no-restore
python3 tools/export_art.py --output assets
python3 tools/package.py --version 1.0.0 "$@"
