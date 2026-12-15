# Tat Vertical Logistics

[English](README.md) · **简体中文**

戴森球计划 **BepInEx 5** 传送带三模式布线模组。

作者：**Tat-Akat-153** · 当前版本：**3.1.0** · 许可：MIT

## 这个模组做什么

研究 **超级磁场发生器**（科技 **1711**，解锁传送带坡度限制）后，可以在三种传送带走线方式间切换：

| 模式 | 路径形态 |
|---|---|
| **斜坡 Ramp** | 游戏原版斜坡 |
| **先升降，后水平** | 在起点附近上升/下降，到达目标高度后水平前进 |
| **先水平，后升降** | 先沿起点高度水平前进，接近终点时再上升/下降 |

**第一次使用或升级到 3.1 后，默认是斜坡。** 不会根据长条距离、端点高度或其他条件自动切换模式。

## Tab 切换并记住

在传送带拖拽过程中按 **Tab**：

```text
斜坡 → 先升降后水平 → 先水平后升降 → 斜坡
```

- 切换后的模式**立即保存**，并显示当前模式。
- **下一次拖拽自动使用这次切换后的模式**。
- 连续建造完成一段、重新打开建造工具或重启游戏后，仍然记住该选择。
- 想恢复普通斜坡，继续按 Tab 直到提示“斜坡（已记住）”。
- 当前这一段在按 Tab 前保持原模式；直接修改配置则从下一段拖拽生效。
- **R** 及其他原版建造快捷键保持原行为。

如果某个位置因端口方向、碰撞、地形或高度限制无法建造，游戏会照常显示原因。请调整路线或切换模式；模组不会强制生成无效建筑。

## 安装

### 模组管理器

使用支持戴森球计划的 Thunderstore / r2modman 类管理器安装 **TatVerticalLogistics**。唯一的模组依赖是 BepInEx 5。

### 手动安装

1. 安装 **BepInEx 5.4.x**（不是 BepInEx 6），启动一次游戏以生成目录。
2. 解压发布包，把其中的 `BepInEx` 文件夹合并到游戏根目录。主 DLL 应位于：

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

3. 启动游戏，在 `BepInEx/LogOutput.log` 中确认：

   ```text
   Tat Vertical Logistics 3.1.0 loaded.
   ```

无需 LDBTool、CommonAPI、DSPModSave。不要把源码 ZIP、测试 DLL、`.pdb` 或 NuGet 缓存放进插件目录。

## 配置

配置文件：

```text
BepInEx/config/io.github.tat-akat-153.tatverticallogistics.cfg
```

| 配置项 | 默认值 | 说明 |
|---|---:|---|
| `[General] RememberedMode` | `Ramp` | 下一段拖拽使用的模式；Tab 会自动更新。可选 `Ramp`、`VerticalThenHorizontal`、`HorizontalThenVertical` |
| `[Diagnostics] VerboseLogging` | `false` | 输出详细诊断日志 |

旧版的 `DefaultMode`、`LongBeltDistance`、`MinimumHeightDifference`、`ToggleAutomaticRouting`、`ToggleVerticalFirst`、`CycleRouteMode` 和 `VerticalFirstByDefault` **不再读取，也不再影响路由**。旧值可能作为孤立配置保留，但不会生效；3.1 按需求从斜坡开始，之后只记住 Tab 的选择。

## 实现与兼容性

- **先升降后水平**：直接使用游戏原生 `forceVertical` 求解器。
- **先水平后升降**：反向调用同一个原版采样器，再将节点顺序恢复为从起点到终点，交给原版预览和建造流程。
- 不凭空生成整条路径，不跳过碰撞、端口、距离、材料、坡度或垂直高度检查；反向采样无效或异常时回退到普通正向原版调用。
- 游戏参考版本：`0.10.35.29659`；最低按引入垂直模式的 `0.10.30.23272` 设计。
- 加载器：**BepInEx 5.4.17+**；构建参考 BepInEx `5.4.21`、HarmonyX `2.10.2`。
- 无自定义物品、建筑、配方、存档字段、网络同步、遥测或自动更新。
- 只在 `BuildTool_Path` 的传送带预览期间生效；蓝图粘贴、物流塔连接和其他直接采样调用不在干预范围内。
- **Nebula 联机尚未实机验证。** 本模组不发送自定义网络包，最终建造仍走原版流程。

## 存档与卸载

- 不修改已有传送带，不写入自定义存档数据；“记住模式”只保存在 BepInEx 插件配置中。
- 删除插件文件夹即可卸载；旧存档可继续使用。
- 从 1.x 升级到 2.x/3.x 时，1.x 的额外负载设备属于另一项已移除的实验内容。若存档使用过该设备，请先阅读 [更新说明](CHANGELOG.md) 并备份存档；仅使用传送带功能的存档不受影响。

## 从源码构建

需要 .NET SDK 8.0+。仓库不分发游戏专有程序集；默认从公开参考库获取，也可用 `DSPGameDir` 指定本机游戏。

```bash
dotnet restore TatVerticalLogistics.sln
dotnet build src/TatVerticalLogistics/TatVerticalLogistics.csproj -c Release --no-restore
dotnet test tests/TatVerticalLogistics.Tests/TatVerticalLogistics.Tests.csproj -c Release --no-restore
dotnet run --project tools/PatchCheck/PatchCheck.csproj -c Release -- \
  src/TatVerticalLogistics/bin/Release/netstandard2.1/TatVerticalLogistics.dll \
  "$GAME_DLL" 3.1.0
python3 tools/package.py --version 3.1.0
```

指定本机游戏：

```bash
dotnet build src/TatVerticalLogistics/TatVerticalLogistics.csproj \
  -c Release -f net472 \
  -p:DSPGameDir="/path/to/Dyson Sphere Program/"
```

`DSPGameDir` 下应包含 `DSPGAME_Data/Managed/Assembly-CSharp.dll`。

## 验证范围

已进行：`net472` 与 `netstandard2.1` 编译、13 项策略/记忆/几何/配置持久化测试、Harmony 目标与参数绑定检查、元数据/压缩包内容及 SHA-256 校验。

当前构建环境没有运行中的戴森球计划，因此**尚未完成实机放置、所有端口形状、复杂地形、连续建造链、蓝图和 Nebula 的组合验证**。不同游戏版本和模组组合仍可能产生兼容问题。反馈时请附上 `BepInEx/LogOutput.log`、游戏版本、模组列表和复现步骤。

## 链接

- 仓库：<https://github.com/Tat-Akat-153/TatVerticalLogistics>
- 下载：<https://github.com/Tat-Akat-153/TatVerticalLogistics/releases>
- 问题反馈：<https://github.com/Tat-Akat-153/TatVerticalLogistics/issues>

MIT © 2026 Tat-Akat-153。戴森球计划是其各自权利人的商标；本项目为独立非官方模组，未包含游戏美术或游戏程序集。
