# BlackFlowSpire（黑流尖塔）

《杀戮尖塔 2》Mod，将《明日方舟》黑流树海的探索玩法与界面移植到尖塔。消耗行动力探索五层地图，收集加工/自然/概念零件与藏品，应对实托邦与乌托邦理想域，在行动力耗尽后迎战追猎。

## 安装与游玩

1. 将完整的 RitsuLib（最低 `0.6.16`）放入游戏的 `mods/STS2-RitsuLib/` 并启用。本项目默认使用《杀戮尖塔 2》`0.114.0` API 构建。
2. 将 Mod 包的 `BlackFlowSpire/` 放入游戏的 `mods/`，确认 `mods/BlackFlowSpire/` 内有 `BlackFlowSpire.dll`、`BlackFlowSpire.pck` 和 `mod_manifest.json`，然后启用黑流尖塔。
3. 单人游戏在模式选择页选「黑流尖塔」（有未完成对局时需先结束该局或切换存档）；联机由房主在选角界面打开「黑流尖塔（联机）」。

联机请使用相同版本。每轮随机选一名在线玩家担任操作员，由其决定路线、处理共享事件和逛商店，离开节点后换人。

## 构建

1. 安装 .NET 9 SDK、Godot 4.5.1 .NET 和对应的 Windows 导出模板。
2. 将游戏目录的 `data_sts2_windows_x86_64/` 下的 `sts2.dll`、`0Harmony.dll`、`GodotSharp.dll` 复制到 `dll/`，并在其中创建空的 `.gdignore`。将完整 RitsuLib 包放入 `dll/STS2-RitsuLib/`，其根目录应包含 `RitsuLib.References.props`。
3. 用 Godot 打开 `project.godot`，选择 `BlackFlowSpire PCK` 预设导出 PCK 到 `artifacts/mods/BlackFlowSpire/`。如果 DLL 和清单尚未生成，在项目根目录运行 `dotnet build BlackFlowSpire.csproj -c ExportRelease -r win-x64`。

包含开发脚本和工具的本地工作区也可运行 `.\build.ps1 -GodotPath <Godot 控制台程序路径>` 自动构建、检查和打包。

## 协作开发

核心玩法内容（藏品、零件、理想域 `Topia`、不期而遇事件、关卡）均采用 **`BlackFlowSpireCode/Abstract/` 抽象基类 + 顶层目录 `Definitions/` 一物一类 + 反射自动注册** 的扩展架构，新增内容无需修改集中表。

开发入口：[项目结构与约定](AGENTS.md) · [各模块开发协议](docs/PROTOCOLS.md) · [素材来源与编辑入口](docs/ASSETS.md)
