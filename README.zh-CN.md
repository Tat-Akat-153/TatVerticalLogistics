# Tat Vertical Logistics

[English](README.md) · **简体中文**

戴森球计划 **BepInEx 5** 传送带垂直优先模组。

作者：**Tat-Akat-153** · 当前版本：**2.0.0** · 许可：MIT

## 这个模组做什么

研究 **超级磁场发生器**（科技 **1711**，解锁“传送带坡度限制”）后，只要传送带起点和终点存在明显高度差，模组就默认使用游戏内置的垂直布线模式：

1. 在起点附近完成上升或下降；
2. 到达目标高度后，再沿水平路径继续延伸；
3. 而不是让整条长距离拖拽变成斜坡。

它不会自行拼接路径点，也不会关闭任何建造检查。最终能否建造，仍由原版的碰撞、端口连接、建造距离、材料、垂直建造高度等规则决定。

## 操作

| 操作 | 效果 |
|---|---|
| 选择传送带并拖拽不同高度的端点 | 解锁后自动请求垂直优先 |
| 建造拖拽中按 **Tab** | 本次拖拽由你手动切换垂直/斜坡模式，模组不再覆盖 |
| **Ctrl + 左Alt + V** | 开关后续传送带预览的自动垂直优先 |
| **R** 及其他原版路径快捷键 | 保持原版行为 |

开始新的一段拖拽、取消、关闭建造工具或完成当前连续建造后，会重新采用配置的默认值。已经铺好的传送带不会被修改。

> 如果某个位置因端口方向、碰撞或高度限制无法垂直建造，游戏会照常显示原因。请调整落点或高度，或在本次拖拽中按 Tab 切回斜坡。模组不会强制生成无效建筑。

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
   Tat Vertical Logistics 2.0.0 loaded.
   ```

无需安装 LDBTool、CommonAPI、DSPModSave。不要把源码 ZIP、测试 DLL、`.pdb` 或 NuGet 缓存放进插件目录。

## 配置

首次启动后生成：

```text
BepInEx/config/io.github.tat-akat-153.tatverticallogistics.cfg
```

| 配置项 | 默认值 | 说明 |
|---|---:|---|
| `[General] VerticalFirstByDefault` | `true` | 是否启用自动垂直优先 |
| `[General] MinimumHeightDifference` | `0.35` | 触发高度差阈值，单位米；范围 0.05–20 |
| `[Controls] ToggleVerticalFirst` | `Ctrl+LeftAlt+V` | 开关自动默认的快捷键 |
| `[Diagnostics] VerboseLogging` | `false` | 输出详细诊断日志 |

## 兼容性

- 游戏：建议 **0.10.35.29659** 或更新；最低按引入垂直模式的 **0.10.30.23272** 设计。
- 加载器：**BepInEx 5.4.17+**。
- 构建参考：游戏 `0.10.35.29659`、BepInEx `5.4.21`、HarmonyX `2.10.2`。
- 无自定义物品、建筑、配方、存档字段、网络同步或后台网络请求。
- 只在 `BuildTool_Path.DeterminePreviews` 生成传送带预览期间管理原生模式；蓝图粘贴、物流塔连接和其他直接调用采样器的逻辑不在干预范围内。
- 与修改同一路径方法的模组共存时，本模组只修改 `forceVertical` 状态，不使用 IL 转译器。仍建议遇到问题时附带日志和模组列表反馈。
- **Nebula 联机尚未实机验证。** 本模组不发送自定义网络包；最终建造仍走原版流程。

## 存档与卸载

- 不修改已有传送带，不写入自定义存档数据。
- 删除插件文件夹即可卸载；旧存档可继续使用。
- 从 1.x 升级到 2.x 时，1.x 的额外负载设备属于另一项实验内容，2.0 已将其移除。若你的存档使用过该设备，请先阅读 [2.0 更新说明](CHANGELOG.md) 并备份存档；仅使用传送带功能的存档不受影响。

## 从源码构建

需要 .NET SDK 8.0+。仓库不分发游戏专有程序集；默认从 BepInEx NuGet 源获取公开参考库，也可用 `DSPGameDir` 指定本机游戏。

```bash
dotnet restore TatVerticalLogistics.sln
dotnet build src/TatVerticalLogistics/TatVerticalLogistics.csproj -c Release
dotnet test tests/TatVerticalLogistics.Tests/TatVerticalLogistics.Tests.csproj -c Release --no-restore
python3 tools/package.py --version 2.0.0
```

指定本机游戏：

```bash
dotnet build src/TatVerticalLogistics/TatVerticalLogistics.csproj \
  -c Release -f net472 \
  -p:DSPGameDir="/path/to/Dyson Sphere Program/"
```

`DSPGameDir` 下应包含 `DSPGAME_Data/Managed/Assembly-CSharp.dll`。

## 验证范围

已进行：双目标框架编译、单元测试、Harmony 目标绑定检查、元数据/压缩包内容与 SHA-256 校验。

当前构建环境没有运行中的戴森球计划，因此**尚未完成实机放置、所有端口形状、蓝图和 Nebula 的组合验证**。本模组复用原版垂直求解器与全部建造条件，但不同游戏版本和模组组合仍可能产生兼容问题。反馈时请附上 `BepInEx/LogOutput.log`、游戏版本和复现步骤。

## 链接

- 仓库：<https://github.com/Tat-Akat-153/TatVerticalLogistics>
- 下载：<https://github.com/Tat-Akat-153/TatVerticalLogistics/releases>
- 问题反馈：<https://github.com/Tat-Akat-153/TatVerticalLogistics/issues>

MIT © 2026 Tat-Akat-153。戴森球计划是其各自权利人的商标；本项目为独立非官方模组，未包含游戏美术或游戏程序集。
