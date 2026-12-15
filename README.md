# Tat Vertical Logistics

**English** · [简体中文](README.zh-CN.md)

A focused **BepInEx 5** conveyor-routing mod for **Dyson Sphere Program**.

Author: **Tat-Akat-153** · Version: **2.0.1** · License: MIT

## What it does

After **Super Magnetic Field Generator** (technology **1711**, the belt slope-limit unlock), belt drags with a meaningful height difference default to the game's built-in **vertical-first** routing:

1. Complete the rise or fall near the start.
2. Continue horizontally at the target height.
3. Avoid turning the entire long drag into a ramp.

The mod does not invent path points or relax construction rules. Collision, ports, reach, item cost, vertical construction height and all other native checks still decide whether the final route is valid.

## Controls

| Control | Behavior |
|---|---|
| Drag a belt between different heights | Vertical-first is requested automatically after the unlock |
| **Tab** during a drag | Take manual control and toggle the native vertical/ramp mode for this drag only |
| **Ctrl + LeftAlt + V** | Toggle the automatic default for future previews |
| **R** and other path controls | Unchanged vanilla behavior |

A new drag, cancellation, closing the tool or finishing the current continuous build restores the configured default. Existing belts are never modified.

If a particular landing point cannot satisfy collision, port direction or height rules, the game still shows its normal warning. Adjust the route or press Tab for the ordinary ramp; invalid buildings are not forced through.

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
   Tat Vertical Logistics 2.0.1 loaded.
   ```

**LDBTool, CommonAPI and DSPModSave are not required.** Do not put the source ZIP, test assemblies, `.pdb` files or NuGet caches into the plugins directory.

## Configuration

After the first launch:

```text
BepInEx/config/io.github.tat-akat-153.tatverticallogistics.cfg
```

| Key | Default | Description |
|---|---:|---|
| `[General] VerticalFirstByDefault` | `true` | Enable the automatic vertical-first default |
| `[General] MinimumHeightDifference` | `0.35` | Endpoint height threshold in metres; range 0.05–20 |
| `[Controls] ToggleVerticalFirst` | `Ctrl+LeftAlt+V` | Shortcut for toggling the automatic default |
| `[Diagnostics] VerboseLogging` | `false` | More detailed compatibility/routing logs |

## Compatibility

- Game: **0.10.35.29659** reference API recommended; designed for **0.10.30.23272** and newer where the native vertical solver exists.
- Loader: **BepInEx 5.4.17+**.
- Build references: DSP `0.10.35.29659`, BepInEx `5.4.21`, HarmonyX `2.10.2`.
- No custom items, buildings, recipes, saved mod data, network protocol, telemetry or automatic updates.
- The mod manages native routing state while `BuildTool_Path.DeterminePreviews` generates a belt preview. It does not use an IL transpiler and does not alter blueprint paste, tower connections or unrelated direct sampler calls.
- **Nebula multiplayer is not live-verified.** No custom packets are sent; final construction follows the vanilla path.
- If another mod also controls `forceVertical`, Tab/manual input takes precedence for the current drag.

## Saves and uninstall

- Existing belts are not rewritten and no custom save data is created.
- Remove the plugin folder to uninstall; existing saves remain usable.
- **Upgrading from 1.x:** version 1.x also contained an unrelated experimental load-bank building. Version 2.0 removes it to focus on belts. If your save used that building, back up the save and read the [2.0 changelog](CHANGELOG.md) before upgrading. Belt-only saves do not depend on that content.

## Build from source

Requires .NET SDK 8.0+ and access to the BepInEx/NuGet feeds. Proprietary game assemblies are not distributed with this repository.

```bash
dotnet restore TatVerticalLogistics.sln
dotnet build src/TatVerticalLogistics/TatVerticalLogistics.csproj -c Release
dotnet test tests/TatVerticalLogistics.Tests/TatVerticalLogistics.Tests.csproj -c Release --no-restore
python3 tools/export_art.py --output assets
python3 tools/package.py
```

To compile against a local game installation:

```bash
dotnet build src/TatVerticalLogistics/TatVerticalLogistics.csproj \
  -c Release -f net472 \
  -p:DSPGameDir="/path/to/Dyson Sphere Program/"
```

`DSPGameDir` must contain `DSPGAME_Data/Managed/Assembly-CSharp.dll`.

## Verification status

The release is checked with both target-framework builds, unit tests, Harmony target binding, metadata validation, archive inspection and SHA-256 generation.

The build environment has no running copy of Dyson Sphere Program, so **live placement across every port shape, blueprint workflow and mod combination has not been verified here**. The implementation delegates geometry and validation to the game, but game-version or mod conflicts remain possible. When reporting a problem, include the game version, `BepInEx/LogOutput.log`, other installed mods and exact reproduction steps.

## Links

- Repository: <https://github.com/Tat-Akat-153/TatVerticalLogistics>
- Releases: <https://github.com/Tat-Akat-153/TatVerticalLogistics/releases>
- Issues: <https://github.com/Tat-Akat-153/TatVerticalLogistics/issues>

MIT © 2026 Tat-Akat-153. Dyson Sphere Program and related marks belong to their respective owners. This is an independent fan project and includes no game art or game assemblies.
