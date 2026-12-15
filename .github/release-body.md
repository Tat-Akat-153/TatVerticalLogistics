# Tat Vertical Logistics 2.0.1

垂直优先传送带 / Vertical-first conveyor routing for Dyson Sphere Program.

**2.0.1 修复：** 关闭传送带工具或禁用自动默认时，恢复模组介入前的原版模式；玩家已按 Tab 手动选择的模式保留。

**2.0.1 fix:** Restore the pre-mod native toggle when the belt tool closes or automatic mode is disabled, unless Tab manual control was used.

## 中文

- 解锁超级磁场发生器（科技 1711）后，有高度差的传送带拖拽默认使用原版垂直布线：先在起点附近升降，再水平前进，而不是长斜坡。
- 拖拽中按 **Tab** 可临时切换本次建造的垂直/斜坡模式；下一段恢复默认。
- **Ctrl+左Alt+V** 开关自动默认；配置可调整最小高度差和日志。
- 保留原版碰撞、端口、距离、材料与垂直高度检查；不修改已有传送带或存档。
- 2.0 移除了 1.x 中无关的实验性负载设备及 CommonAPI/LDBTool/DSPModSave 依赖，只需 BepInEx 5。

### 安装

安装 BepInEx 5.4.x，将 ZIP 内的 `BepInEx` 文件夹解压到游戏根目录。主 DLL 应为：

`BepInEx/plugins/TatVerticalLogistics/TatVerticalLogistics.dll`

### 注意

构建环境没有运行中的游戏，尚未完成实机、全部端口形状、蓝图和 Nebula 联机验证。若遇到问题，请在 Issues 中附上游戏版本、`BepInEx/LogOutput.log`、模组列表和复现步骤。

从 1.x 升级且存档使用过实验性负载设备前，请先备份存档并阅读 CHANGELOG。

## English

- After the Super Magnetic Field Generator unlock, height-changing belt drags default to the native vertical-first solver: rise/fall near the start, then run horizontally at target height.
- Press **Tab** during a drag for manual vertical/ramp control; the next drag restores the default.
- **Ctrl+LeftAlt+V** toggles the automatic default. Minimum height threshold and logging are configurable.
- Native collision, port, reach, material and height validation remain active. Existing belts and save data are not rewritten.
- 2.0 removes the unrelated experimental load bank and all content-framework dependencies. Only BepInEx 5 is required.

### Installation

Install BepInEx 5.4.x and extract the archive's `BepInEx` folder into the Dyson Sphere Program game directory.

### Verification

Compilation, five policy tests, offline Harmony target/signature checks, metadata validation and archive checksum verification pass. Live placement, blueprint workflows and Nebula multiplayer remain unverified in this build environment.

SHA-256 checksums are attached. Source and full documentation: https://github.com/Tat-Akat-153/TatVerticalLogistics
