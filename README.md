# Tat Vertical Logistics

**Dyson Sphere Program / 戴森球计划 · BepInEx 5 mod**

Vertical-first conveyor routing and a pure, widely adjustable electrical load bank.  
传送带垂直优先布线 + 每台独立调功、无任何产出的电力负载。

[![Release](https://img.shields.io/github/v/release/Tat-Akat-153/TatVerticalLogistics)](https://github.com/Tat-Akat-153/TatVerticalLogistics/releases)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)
[![Author](https://img.shields.io/badge/Author-Tat--Akat--153-blue)](https://github.com/Tat-Akat-153)

## Features / 功能

### 1. Vertical-first belts / 传送带垂直优先

- After **Super Magnetic Field Generator / 超级磁场发生器（科技 1711）** unlocks removal of the belt slope limit, a long drag with a height difference prefers a vertical rise/fall near the start, followed by horizontal routing at the target height.
- The horizontal section still uses the game's grid/terrain path sampling; the start/end use normal belt port connection data.
- Vertical construction height research, build reach, collision, item consumption, port conflicts and other native checks remain active.
- Same-height connections, very short building-to-building connections and native near-vertical mode automatically retain vanilla behavior.
- **Ctrl + Left Alt + V** toggles vertical-first for subsequent previews. Existing belts are never modified.
- Config can require tech 1711, allow sandbox use before unlock, change height sampling density, or restore stricter slope handling.

### 2. Vertical Load Bank / 垂直负载电网模拟器

- A standalone building found in the power/build category and made in the replicator. It has **no manufacturing recipe, input/output item slots or any item production**.
- Consumes real power from the connected network. It does not generate electricity and has no hidden output.
- Click a placed load bank to open its own control window:
  - logarithmic power slider for a wide adjustment range;
  - exact numeric input with `W`, `kW`, `MW`, `GW`, `TW` suffixes;
  - quick presets: `0`, `60 W`, `1 MW`, `1 GW`, maximum;
  - live target demand, actual demand and network supply ratio.
- Default range: **0 W–1 TW**. The default for new buildings is **1 MW**; maximum and default are configurable.
- Every entity has a separate saved value. Settings survive save/load and use the vanilla building copy/paste parameter channel. Blueprint/prebuild application is hooked as well, but its full round-trip remains untested in-game.
- Animated cyan energy cells, cooling ribs and generated steel/emissive textures react to power supply.
- All icons and textures are drawn by code at runtime. PNG exports are original and included only as previews/package icons; no Factorio or DSP art is copied.

## Requirements / 运行环境

| Component | Version used for build / 构建版本 | Notes |
|---|---:|---|
| Dyson Sphere Program | 0.10.35.29659 reference API or newer | Older versions may work only if the patched methods retain compatible signatures |
| BepInEx | 5.4.x | BepInEx 5 plugin, not BepInEx 6 |
| LDBTool | 3.0.0+ | Required for custom content |
| CommonAPI | 1.6.5+ | Required for item/model/tech registration and localization |
| DSPModSave | 1.2.0+ | Recommended/required for persistent per-entity power data |

Nebula multiplayer has **not been live verified**. This release is intended for single-player; the power simulation is host/local-factory state and no custom network synchronization is claimed.

## Installation / 安装

### Automatic / 自动安装

Use a Thunderstore-compatible mod manager and install **TatVerticalLogistics** together with its dependencies. Then launch the game through the mod manager.

### Manual / 手动安装

1. Install BepInEx 5 into the Dyson Sphere Program game directory and launch once.
2. Install LDBTool, CommonAPI and DSPModSave into `BepInEx/plugins/` according to their own instructions. If a dependency ships a `patchers` folder, install that too.
3. Extract this release so the DLL is at:

   ```text
   Dyson Sphere Program/
   └─ BepInEx/
      └─ plugins/
         └─ TatVerticalLogistics/
            ├─ TatVerticalLogistics.dll
            ├─ info.json
            ├─ manifest.json
            ├─ icon.png
            └─ ...
   ```

4. Start the game. Confirm `Tat Vertical Logistics 1.0.0 initialized` appears in `BepInEx/LogOutput.log`.

Do not put the source `.zip`, `.pdb`, test project or NuGet cache into the plugins folder.

## Usage / 使用

### Belts

1. Research vertical construction levels as needed for the intended height.
2. Research **Super Magnetic Field Generator** if `RequireSuperMagneticFieldGenerator` is enabled.
3. Select a belt and drag between points with different heights. The preview uses the vertical-first profile when applicable.
4. Press **Ctrl+LeftAlt+V** if you want the next paths to use vanilla ramps.

If a particular route cannot satisfy collision or port rules, the game still displays the relevant warning. The mod does not force invalid construction. Adjust the landing point, height, or use the vanilla route toggle.

### Load bank

1. Replicate the **Vertical Load Bank**. Its recipe costs 10 iron ingots, 6 magnets and 4 electric motors and takes 1 second.
2. Place it within normal power-network coverage. The consumer draws through the factory power system; it does not need a logistics connection.
3. Click it and adjust power. `0 W` means zero demand; a nonzero value is continuously demanded regardless of whether a production recipe is running.
4. High demand can and will overload your grid. Use it for generator tests, dump surplus, or create a controlled load.

## Configuration / 配置

After first launch, edit:

```text
BepInEx/config/io.github.tat-akat-153.tatverticallogistics.cfg
```

Main options:

| Section | Key | Default | Meaning |
|---|---|---:|---|
| Belts | `VerticalFirstByDefault` | `true` | Enable vertical-first planning |
| Belts | `RequireSuperMagneticFieldGenerator` | `true` | Require tech 1711 / its saved slope flag |
| Belts | `AllowBeforeUnlock` | `false` | Sandbox override; does not bypass vertical height research |
| Belts | `RelaxSlopeChecks` | `true` | Permit steep internal height transitions while retaining other checks |
| Belts | `VerticalSegmentLength` | `1.1` | Height sample spacing; lower = smoother/more segments |
| PowerLoad | `DefaultPowerWatts` | `1000000` | Initial power for a new entity |
| PowerLoad | `MinimumNonZeroPowerWatts` | `60` | Minimum nonzero slider value |
| PowerLoad | `MaximumPowerWatts` | `1000000000000` | Slider/input upper bound |
| Interface | `UiScale` | `1` | Control-window scale, 0.75–2.0 |
| Diagnostics | `VerboseLogging` | `false` | Detailed route/power diagnostics |

Configuration changes to power limits are applied to existing entities on the next synchronization tick. Saving always clamps values to the current configured maximum.

## Power precision / 功率精度

DSP energy consumers store **64-bit integer joules per tick**, and the simulation runs at 60 ticks/s:

```text
power (W) = energy per tick (J/tick) × 60
energy per tick = ceil(power W / 60)
```

Therefore 1 J/tick corresponds to **60 W**. Positive values below 60 W round up to 60 W. Large values are supported up to the safer subset of the game's 64-bit range; the default UI stops at 1 TW. Actual demand during brownouts depends on the native network supply ratio.

## Build from source / 从源码构建

Requirements: .NET SDK 8.0+ and internet access to NuGet/BepInEx feeds. On Windows, the project can also resolve game DLLs from a standard Steam install or `DSPGameDir`.

```bash
dotnet restore
dotnet build src/TatVerticalLogistics/TatVerticalLogistics.csproj -c Release -f netstandard2.1
dotnet test tests/TatVerticalLogistics.Tests/TatVerticalLogistics.Tests.csproj -c Release
python3 tools/export_art.py --output assets
python3 tools/package.py --version 1.0.0
```

Set the game directory explicitly if auto-detection fails:

```bash
dotnet build src/TatVerticalLogistics/TatVerticalLogistics.csproj \
  -c Release -f netstandard2.1 \
  -p:DSPGameDir="/path/to/Dyson Sphere Program/"
```

`DSPGameDir` must contain `DSPGAME_Data/Managed/Assembly-CSharp.dll`. The repository does not distribute proprietary game assemblies.

## Verification status / 验证范围

The release includes:

- successful compilation against the DSP reference API;
- pure unit tests for power conversion, formatting, save round-trips and route geometry;
- metadata validation and archive contents/checksum verification.

A live copy of Dyson Sphere Program was not available in the build environment, so in-game placement, animation, every belt connector shape, blueprint paste and Nebula synchronization remain **needs game validation**. The implementation fails safe where method signatures are unavailable and leaves vanilla routing active rather than blocking the game.

## Privacy and saves / 隐私与存档

- No network requests, telemetry or auto-update code.
- No game files are modified on disk.
- Per-entity power settings are stored by DSPModSave in its separate mod-save data.
- Removing a load bank removes its setting. Loading another save clears pending state.
- Uninstalling this mod makes its custom item/building unavailable; vanilla belt state is unaffected. As with any mod that adds buildings, back up saves before removing content.

## License / 许可

MIT © 2026 **Tat-Akat-153**. See [LICENSE](LICENSE).

Dyson Sphere Program and Factorio are trademarks of their respective owners. This is an independent fan project and is not affiliated with either game's publisher.
