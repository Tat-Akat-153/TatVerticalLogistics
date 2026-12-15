# Tat Vertical Logistics

**English** · [简体中文](README.zh-CN.md)

A three-mode conveyor-routing mod for **Dyson Sphere Program** using **BepInEx 5**.

Author: **Tat-Akat-153** · Version: **3.1.0** · License: MIT

## What it does

After **Super Magnetic Field Generator** (technology **1711**, the belt slope-limit unlock), you can choose three routing shapes:

| Mode | Profile |
|---|---|
| **Ramp** | The ordinary vanilla slope |
| **Vertical then horizontal** | Rise/fall near the start, then run at target height |
| **Horizontal then vertical** | Run at the starting height first, then rise/fall near the destination |

**The first install and the upgrade to 3.1 start with Ramp.** There is no automatic switching based on belt length, endpoint height or other geometry.

## Tab cycles and remembers

Press **Tab** during a belt drag:

```text
Ramp → Vertical then horizontal → Horizontal then vertical → Ramp
```

- The selected mode is **saved immediately** and shown in a notification.
- **The next belt drag automatically uses the selected mode.**
- It survives completed continuous-build segments, closing/reopening the tool and game restarts.
- Cycle back to **Ramp (remembered)** when you want ordinary slopes for future drags too.
- The active segment keeps its current mode until Tab or completion. Direct config edits apply to the next drag.
- **R** and other vanilla path controls are unchanged.

If a landing point fails collision, port direction, terrain or height rules, the game still shows its normal warning. Adjust the route or switch modes; invalid buildings are not forced through.

## Installation

### Mod manager

Install **TatVerticalLogistics** with a Thunderstore-compatible manager. Its only mod dependency is BepInEx 5.

### Manual installation

1. Install **BepInEx 5.4.x** (not BepInEx 6), then launch the game once.
2. Extract the release archive into the Dyson Sphere Program game directory and merge its `BepInEx` folder. The main DLL must be at:

   ```text
   Dyson Sphere Program/
   └─ BepInEx/
      └─ plugins/
         └─ TatVerticalLogistics/
            ├─ TatVerticalLogistics.dll
            ├─ info.json
            ├─ manifest.json
            ├─ README.md
            ├─ README.zh-CN.md
            ├─ CHANGELOG.md
            └─ icon.png
   ```

3. Start the game and look for this in `BepInEx/LogOutput.log`:

   ```text
   Tat Vertical Logistics 3.1.0 loaded.
   ```

**LDBTool, CommonAPI and DSPModSave are not required.** Do not put the source ZIP, test assemblies, `.pdb` files or NuGet caches into the plugins directory.

## Configuration

```text
BepInEx/config/io.github.tat-akat-153.tatverticallogistics.cfg
```

| Key | Default | Description |
|---|---:|---|
| `[General] RememberedMode` | `Ramp` | Mode used by the next drag; Tab updates it automatically. Allowed: `Ramp`, `VerticalThenHorizontal`, `HorizontalThenVertical` |
| `[Diagnostics] VerboseLogging` | `false` | More detailed compatibility/routing logs |

The old `DefaultMode`, `LongBeltDistance`, `MinimumHeightDifference`, `ToggleAutomaticRouting`, `ToggleVerticalFirst`, `CycleRouteMode` and `VerticalFirstByDefault` keys are **no longer read and have no effect**. Their old TOML values may remain as orphaned entries, but 3.1 starts at Ramp and subsequently remembers only the Tab selection.

## Implementation and compatibility

- **Vertical then horizontal** uses the native `forceVertical` solver directly.
- **Horizontal then vertical** calls that same native sampler with reversed endpoints, then restores point order to begin → end for the ordinary preview and construction pipeline.
- It does not invent an arbitrary full path or bypass collision, ports, reach, material cost, slope or height checks. Invalid/unsupported reverse sampling falls back to the ordinary forward native call.
- Game reference: `0.10.35.29659`; designed for `0.10.30.23272` and newer where the vertical solver exists.
- Loader: **BepInEx 5.4.17+**; built with BepInEx `5.4.21` and HarmonyX `2.10.2`.
- No custom items, buildings, recipes, saved game data, network protocol, telemetry or automatic updates. The remembered selection is stored only in the BepInEx plugin config.
- Intervention is limited to belt previews while `BuildTool_Path` is active. Blueprint paste, tower connections and unrelated direct sampler calls are outside its scope.
- **Nebula multiplayer is not live-verified.** No custom packets are sent; final construction follows the vanilla path.

## Saves and uninstall

- Existing belts are not rewritten and no custom save data is created.
- Remove the plugin folder to uninstall; existing saves remain usable.
- **Upgrading from 1.x:** version 1.x also contained an unrelated experimental load-bank building, removed in 2.0. If your save used that building, back up the save and read the [changelog](CHANGELOG.md) before upgrading. Belt-only saves do not depend on that content.

## Build from source

Requires .NET SDK 8.0+ and access to the BepInEx/NuGet feeds. Proprietary game assemblies are not distributed with this repository.

```bash
dotnet restore TatVerticalLogistics.sln
dotnet build src/TatVerticalLogistics/TatVerticalLogistics.csproj -c Release --no-restore
dotnet test tests/TatVerticalLogistics.Tests/TatVerticalLogistics.Tests.csproj -c Release --no-restore
dotnet run --project tools/PatchCheck/PatchCheck.csproj -c Release -- \
  src/TatVerticalLogistics/bin/Release/netstandard2.1/TatVerticalLogistics.dll \
  "$GAME_DLL" 3.1.0
python3 tools/package.py --version 3.1.0
```

To compile against a local game installation:

```bash
dotnet build src/TatVerticalLogistics/TatVerticalLogistics.csproj \
  -c Release -f net472 \
  -p:DSPGameDir="/path/to/Dyson Sphere Program/"
```

`DSPGameDir` must contain `DSPGAME_Data/Managed/Assembly-CSharp.dll`.

## Verification status

Checked in this release: both target-framework builds, 13 policy/memory/geometry/config-persistence tests, Harmony target and parameter binding, metadata validation, archive inspection and SHA-256 generation.

The build environment has no running copy of Dyson Sphere Program, so **live placement across every port shape, difficult terrain, continuous-build chain, blueprint workflow and mod combination has not been verified here**. When reporting a problem, include the game version, `BepInEx/LogOutput.log`, other installed mods and exact reproduction steps.

## Links

- Repository: <https://github.com/Tat-Akat-153/TatVerticalLogistics>
- Releases: <https://github.com/Tat-Akat-153/TatVerticalLogistics/releases>
- Issues: <https://github.com/Tat-Akat-153/TatVerticalLogistics/issues>

MIT © 2026 Tat-Akat-153. Dyson Sphere Program and related marks belong to their respective owners. This is an independent fan project and includes no game art or game assemblies.
