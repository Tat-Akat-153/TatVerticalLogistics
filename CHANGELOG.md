# Changelog / 更新日志

All notable changes to Tat Vertical Logistics are documented here.
本项目遵循语义化版本。

## [3.1.0] - 2026-12-16

### Changed / 变更

- **Ramp is the initial and fallback mode / 初始与回退模式改为斜坡。** Belt length, endpoint height and AutoLong no longer change the route automatically.
- **Tab selection is remembered / 记住 Tab 选择。** Every cycle updates `[General] RememberedMode` immediately. The next drag, the next continuous-build segment, a reopened tool and future game sessions all reuse that mode.
- Removed `AutoLong`, fixed `DefaultMode`, `LongBeltDistance`, `MinimumHeightDifference`, `ToggleAutomaticRouting`, `ToggleVerticalFirst` and `CycleRouteMode`. Tab is now the fixed three-state cycle; Ctrl+LeftAlt+V no longer toggles automatic routing.
- Old automatic-mode configuration keys are inert. The new behavior intentionally starts from Ramp after upgrading to 3.1, then persists subsequent Tab selections.

### Verification / 验证

- Both target frameworks compile with zero warnings; 13 policy/memory/geometry/config-persistence tests pass, including real BepInEx config reloads for all three modes.
- Offline Harmony binding checks still cover preview, segment completion, sampler, Tab input and tool lifecycle. Live in-game verification remains unavailable in the build environment.

## [3.0.0] - 2026-12-16

### Added / 新增

- **Horizontal-then-vertical routing / 先水平后升降**：long belt drags can run horizontally at the starting height before completing the height transition near the destination. The implementation requests the native vertical solver with reversed endpoints and restores forward point order for normal preview and construction processing.
- **Three-state Tab cycle / Tab 三态循环**：Ramp → Vertical then horizontal → Horizontal then vertical → Ramp, with bilingual on-screen feedback and per-drag manual ownership.
- **AutoLong default / 智能长条默认**：short drags use vertical-first; routes reaching `LongBeltDistance` (24 m by default) use horizontal-last. The automatic decision is fixed after valid route geometry is available for the current drag.
- Fixed default modes for AutoLong, VerticalThenHorizontal, HorizontalThenVertical, Ramp and Disabled; configurable `CycleRouteMode`; route reversal geometry tests.

### Changed / 变更

- `DefaultMode` replaces the boolean `VerticalFirstByDefault`. Legacy `false` migrates to `Disabled`; legacy `true` migrates to `AutoLong`, and the old key is removed after one migration.
- Automatic state is rearmed for new drags and released on stage changes, tool close and non-belt path items. The native forceVertical value is restored when the mod relinquishes control.
- Expanded `info.json` with route-mode definitions, all new config/control keys, migration mapping, package contents, compatibility and verification details.

### Verification / 验证

- Both `net472` and `netstandard2.1` release builds complete without warnings; 16 tests pass.
- Offline Harmony checks cover DeterminePreviews, SnapLineNonAlloc, the Tab input getter, tool open/close, special parameters and native signatures.
- No live Dyson Sphere Program session was available. Horizontal-last geometry across all ports, terrain, continuous-build chains, blueprints and Nebula remains to be verified in game; invalid reverse sampling falls back to the ordinary forward native call.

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
