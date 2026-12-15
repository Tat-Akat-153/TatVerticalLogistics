#!/usr/bin/env bash
set -euo pipefail
ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$ROOT"
DOTNET="${DOTNET:-dotnet}"
VERSION="${VERSION:-2.0.1}"
"$DOTNET" restore TatVerticalLogistics.sln
"$DOTNET" build src/TatVerticalLogistics/TatVerticalLogistics.csproj -c Release --no-restore
"$DOTNET" test tests/TatVerticalLogistics.Tests/TatVerticalLogistics.Tests.csproj -c Release --no-restore
GAME_DLL="${DSPGameDir:-}/DSPGAME_Data/Managed/Assembly-CSharp.dll"
if [[ ! -f "$GAME_DLL" ]]; then
  GAME_DLL="$(find "$HOME/.nuget/packages/dysonsphereprogram.gamelibs" -path '*/lib/netstandard2.0/Assembly-CSharp.dll' | sort -V | tail -n 1)"
fi
if [[ -n "${GAME_DLL:-}" && -f "$GAME_DLL" ]]; then
  "$DOTNET" run --project tools/PatchCheck/PatchCheck.csproj -c Release -- \
    src/TatVerticalLogistics/bin/Release/netstandard2.1/TatVerticalLogistics.dll "$GAME_DLL"
else
  echo "Skipping offline patch check: Assembly-CSharp.dll not found."
fi
python3 tools/export_art.py --output assets
python3 tools/package.py --version "$VERSION" "$@"
