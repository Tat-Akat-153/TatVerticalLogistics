# Tat Vertical Logistics 3.1.0

记住选择的传送带三模式布线 / Remembered three-mode belt routing.

## 中文

**3.1 行为调整：默认斜坡，只在按 Tab 时切换，并记住你的选择。**

- 初始模式为 **斜坡**；不再根据长条距离或高度自动切换，AutoLong 已移除。
- 拖拽中按 **Tab**：**斜坡 → 先升降后水平 → 先水平后升降 → 斜坡**。
- 切换后的模式立即保存，**下一次拖拽自动使用**；连续建造新段、重开工具和重启游戏后仍然记住。
- 想恢复普通斜坡，按 Tab 循环到“斜坡（已记住）”即可。
- 配置只保留 `[General] RememberedMode` 与 `[Diagnostics] VerboseLogging`。旧的 AutoLong、长度/高度阈值和 Ctrl+Alt+V 自动开关不再生效。
- 保留原版碰撞、端口、距离、材料、坡度和高度校验；反向采样异常时回退到普通原版采样。
- 只需 BepInEx 5，不修改已有传送带或游戏存档。

### 安装

安装 BepInEx 5.4.x，将 ZIP 内的 `BepInEx` 文件夹解压到游戏根目录。

主 DLL：`BepInEx/plugins/TatVerticalLogistics/TatVerticalLogistics.dll`

### 验证与注意

双目标框架编译、13 项测试（含真实 BepInEx 配置重载）、离线 Harmony 绑定检查、元数据和 ZIP 校验通过。构建环境没有运行中的游戏，**尚未完成实机、全部端口、复杂地形、连续建造、蓝图和 Nebula 验证**。遇到问题请附上游戏版本、`BepInEx/LogOutput.log`、模组列表和复现步骤。

## English

**3.1 behavior update: starts at Ramp, changes only when Tab is pressed, and remembers the selection.**

- The initial mode is **Ramp**. AutoLong and automatic length/height switching have been removed.
- Press **Tab** during a drag: **Ramp → Vertical then horizontal → Horizontal then vertical → Ramp**.
- The selected mode is saved immediately and **used automatically by the next drag**. It survives continuous-build segments, tool reopen and game restarts.
- Cycle back to **Ramp (remembered)** for ordinary slopes on future drags.
- Active config keys are only `[General] RememberedMode` and `[Diagnostics] VerboseLogging`. Old AutoLong, distance/height thresholds and the Ctrl+Alt+V automatic toggle no longer apply.
- Native collision, port, reach, material, slope and height validation remain active; invalid reverse sampling falls back to ordinary native sampling.
- Only BepInEx 5 is required. Existing belts and save data are not rewritten.

### Installation

Install BepInEx 5.4.x and extract the archive's `BepInEx` folder into the Dyson Sphere Program game directory.

### Verification

Both target frameworks compile; 13 tests including real BepInEx config reloads, offline Harmony binding checks, metadata validation and archive checksum verification pass. Live placement, all port shapes, difficult terrain, continuous-build chains, blueprints and Nebula remain unverified in this build environment. Attach the game version, `BepInEx/LogOutput.log`, mod list and reproduction steps when reporting an issue.

SHA-256 checksums are attached. Source and full documentation: https://github.com/Tat-Akat-153/TatVerticalLogistics
