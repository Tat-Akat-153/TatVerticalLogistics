# Changelog / 更新日志

All notable changes to Tat Vertical Logistics are documented here.
本项目遵循语义化版本。

## [1.0.0] - 2026-12-15

### Added / 新增

- Vertical-first belt planning for eligible height-changing drags after Super Magnetic Field Generator (tech 1711) unlocks the belt slope limit.
- Native grid/terrain sampling for the horizontal portion, radial height transition near the start, and original port/collision/reach/material/height validation.
- `Ctrl+LeftAlt+V` toggle for subsequent belt previews; configuration options for technology requirement, sampling density and slope-check compatibility.
- Vertical Load Bank custom building with a real `PowerConsumerComponent` and no assembler, lab, storage, miner, logistics, generation or accumulator behavior.
- Per-entity target power from 0 W to a default 1 TW configurable maximum. Logarithmic slider, exact numeric input and W/kW/MW/GW/TW parsing.
- Persistent versioned per-planet/per-entity settings through DSPModSave, pending settings during factory load, stale-entry cleanup and idempotent power synchronization.
- Code-generated item/recipe icons, steel panel and emissive energy textures, plus power-responsive animation. No game art is redistributed.
- English and Chinese localization, complete `info.json`, Thunderstore `manifest.json`, build script, automated math/save tests and SHA-256 release checksums.

### Notes / 注意

- The game energy simulation uses integer joules per tick at 60 Hz. The smallest nonzero demand is 60 W (1 J/tick); lower positive inputs round up.
- Vertical construction height research still applies. `AllowBeforeUnlock` is a sandbox/accessibility option and does not bypass that separate height limit.
- Nebula multiplayer and blueprint copying have not been live-game verified in this release.
