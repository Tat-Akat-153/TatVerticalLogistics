# Tat Vertical Logistics 3.0.0

传送带三模式布线 / Three-mode conveyor routing for Dyson Sphere Program.

## 中文

**3.0 新增：先水平，后升降。** 默认 `AutoLong` 对短拖拽使用“先升降后水平”，对达到 24 米的长拖拽使用“先水平后升降”。

- 拖拽中按 **Tab**，在 **斜坡 → 先升降后水平 → 先水平后升降 → 斜坡** 之间循环，并显示当前模式。
- **Ctrl+左Alt+V** 开关后续拖拽的自动默认；`DefaultMode` 可固定任意模式或关闭自动接管。
- `LongBeltDistance` 可调整长条阈值（默认 24 米）；`CycleRouteMode` 可改三态循环键。
- 旧版 `VerticalFirstByDefault` 自动迁移：`false` → `Disabled`，`true` → `AutoLong`。
- 反向调用原版垂直采样器并恢复正向节点顺序；保留碰撞、端口、距离、材料、坡度和高度校验，异常时回退到普通原版采样。
- 只需 BepInEx 5，无额外内容框架依赖，不修改已有传送带或存档。

### 安装

安装 BepInEx 5.4.x，将 ZIP 内的 `BepInEx` 文件夹解压到游戏根目录。主 DLL：

`BepInEx/plugins/TatVerticalLogistics/TatVerticalLogistics.dll`

### 验证与注意

双目标框架编译、16 项测试、离线 Harmony 绑定检查、元数据和 ZIP 校验通过。构建环境没有运行中的游戏，**尚未完成实机、全部端口、复杂地形、连续建造、蓝图和 Nebula 验证**。若遇到问题，请在 Issues 中附上游戏版本、`BepInEx/LogOutput.log`、模组列表和复现步骤。

从 1.x 升级且存档使用过实验性负载设备前，请先备份存档并阅读 CHANGELOG。

## English

**3.0 adds horizontal-then-vertical routing.** The default `AutoLong` uses vertical-first for short drags and horizontal-last for routes at least 24 metres long.

- Press **Tab** during a drag to cycle **Ramp → Vertical then horizontal → Horizontal then vertical → Ramp**, with an on-screen mode notification.
- **Ctrl+LeftAlt+V** toggles the automatic default for future drags. `DefaultMode` can pin any mode or disable automatic takeover.
- `LongBeltDistance` adjusts the long-route threshold (24 m by default); `CycleRouteMode` rebinds the three-state cycle.
- Legacy `VerticalFirstByDefault` migrates from `false` to `Disabled` and from `true` to `AutoLong`.
- Uses reversed native vertical sampling and restores forward point order. Collision, port, reach, material, slope and height validation remain active; invalid reverse sampling falls back to ordinary native sampling.
- Only BepInEx 5 is required. Existing belts and save data are not rewritten.

### Installation

Install BepInEx 5.4.x and extract the archive's `BepInEx` folder into the Dyson Sphere Program game directory.

### Verification

Both target frameworks compile; 16 tests, offline Harmony binding checks, metadata validation and archive checksum verification pass. Live placement, all port shapes, difficult terrain, continuous-build chains, blueprints and Nebula remain unverified in this build environment. Please attach the game version, `BepInEx/LogOutput.log`, mod list and reproduction steps when reporting an issue.

SHA-256 checksums are attached. Source and full documentation: https://github.com/Tat-Akat-153/TatVerticalLogistics
