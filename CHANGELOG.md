# Changelog / 更新日志

All notable changes to Tat Vertical Logistics are documented here.
本项目遵循语义化版本。

## [2.0.1] - 2026-12-15

### Fixed / 修复

- Restore the pre-mod native `forceVertical` value when the belt tool closes or automatic routing is disabled, unless the player manually pressed Tab during the current drag. This prevents a mod-written toggle state from lingering outside an automatic session.
- Clarify that Tab manual ownership lasts for the current path segment; new segments and continuous-build chains re-arm the configured default.

### Verification / 验证

- Release builds, five policy tests, offline Harmony binding checks, metadata validation and published ZIP checksum verification pass. Live game testing remains unavailable in the build environment.

## [2.0.0] - 2026-12-15

### Changed / 变更

- **Rebuilt belt routing on the game's native `forceVertical` solver.** Instead of replacing sampled path points, the mod now requests the built-in vertical-first profile: complete the height transition near the start, then continue at target height.
- Removed the unrelated experimental adjustable load-bank building and its item, recipe, UI, power simulation, DSPModSave integration and code-generated machine textures. The mod is now a single-purpose belt-routing quality-of-life plugin.
- Removed the unnecessary LDBTool, CommonAPI and DSPModSave dependencies. Only BepInEx 5 is required.
- Replaced the old sampling transpiler and slope-check transpiler with minimal prefix/postfix patches. No path geometry is fabricated and no native collision, port, reach, material or height validation is bypassed.

### Added / 新增

- Automatic vertical-first default for eligible height-changing belt drags after the slope-limit unlock, while leaving flat and same-height calls untouched.
- Tab manual takeover for the current drag; a new drag or continuous-build segment restores the configured default.
- `MinimumHeightDifference` configuration, native tech/saved-unlock detection, feature-disable state restoration, and a no-IL-transpiler compatibility design.
- Complete bilingual `info.json` metadata, corrected Thunderstore dependencies, dedicated belt icon, expanded installation/compatibility/uninstall documentation, stronger package validation and release checksums.

### Upgrade notes / 升级注意

- Version 1.x's load-bank content is removed in 2.0. Back up any save containing that experimental building before upgrading. Saves that only use belts do not gain or require custom data.
- Existing conveyor geometry is never rewritten by this mod.

### Verification / 验证

- `net472` and `netstandard2.1` release builds complete without warnings.
- Five routing-policy unit tests pass.
- Harmony patch-target binding and package metadata/contents are checked in CI.
- No live game, blueprint or Nebula multiplayer session was available in the build environment; those scenarios remain user-verification items.

## [1.0.0] - 2026-12-15

### Added / 新增

- Initial vertical-first belt experiment based on replacing native sampled path points and relaxing slope checks for generated segments.
- Experimental per-entity adjustable electrical load bank with saved power settings, custom visuals and DSPModSave persistence.
- Bilingual documentation, metadata, build workflow and initial release packages.

### Known limitations / 已知限制

- The custom path replacement depended on unverified internal assumptions and had not completed live-game validation.
- The load-bank blueprint round trip and Nebula synchronization were not verified.
- This release is superseded by 2.0.0 for belt-only use.
