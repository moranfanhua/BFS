# BlackFlowSpire（黑流尖塔）

《杀戮尖塔 2》Mod，将《明日方舟》黑流树海的探索玩法与界面移植到尖塔。消耗行动力探索五层地图，收集加工/自然/概念零件与藏品，应对实托邦与乌托邦理想域，在行动力耗尽后迎战追猎。

## 安装与游玩

> 本项目尚处于早期开发阶段。可从 [GitHub Releases](https://github.com/moranfanhua/BlackFlowSpire/releases) 下载已发布的安装包，或按下方「构建」步骤本地产出 `artifacts/mods/BlackFlowSpire/`。
>
> **版本要求**：最低游戏版本和默认编译目标均为《杀戮尖塔 2》公开测试分支的 `0.115.0`。

1. 前往 [RitsuLib Releases](https://github.com/BAKAOLC/STS2-RitsuLib/releases) 下载包含多版本支持的 `STS2-RitsuLib.<version>.variant-pack.zip`（最低 `0.6.18`），解压放入游戏的 `mods/STS2-RitsuLib/` 并启用。RitsuLib `0.6.18` 在游戏 `0.115.0` 上会自动选用包内的 `0.114.0` 变体。
2. 将构建好的 `BlackFlowSpire/` 放入游戏的 `mods/`，确认 `mods/BlackFlowSpire/` 内包含 `BlackFlowSpire.dll`、`BlackFlowSpire.pck` 和 `mod_manifest.json`，然后启用黑流尖塔。
3. 单人游戏在模式选择页选「黑流尖塔」（有未完成对局时需先结束该局或切换存档）；联机由房主在选角界面打开「黑流尖塔（联机）」。

联机请使用相同版本。每轮随机选一名在线玩家担任操作员，由其决定路线、处理共享事件和逛商店，离开节点后换人。

## 构建

1. 安装 .NET 9 SDK、Godot 4.5.1 .NET 和对应的 Windows 导出模板。
2. 将游戏目录的 `data_sts2_windows_x86_64/` 下的 `sts2.dll`、`0Harmony.dll`、`GodotSharp.dll` 复制到 `dll/`，并在其中创建空的 `.gdignore`。将完整 RitsuLib 包（如 `variant-pack.zip` 解压内容）放入 `dll/STS2-RitsuLib/`，其根目录应包含 `RitsuLib.References.props`。
3. 先在项目根目录运行 `dotnet build BlackFlowSpire.csproj -c ExportRelease -r win-x64` 编译 DLL；成功后会自动创建 `artifacts/mods/BlackFlowSpire/` 并复制 `BlackFlowSpire.dll` 与 `mod_manifest.json`（先单独跑这一步更易定位 C# 编译或依赖问题）。
4. 再用 Godot 4.5.1 .NET 打开 `project.godot`，选择 `BlackFlowSpire PCK` 预设，使用「导出 PCK/ZIP」将 `BlackFlowSpire.pck` 导出到 `artifacts/mods/BlackFlowSpire/`。

包含开发脚本和工具的本地工作区也可运行 `.\build.ps1 -GodotPath <Godot 控制台程序路径>` 自动构建、检查和打包。

## CI 构建与发布

CI 从公开 NuGet 还原 `lamali.StS2.RefLib` 里的 `sts2`、`0Harmony` 和 `GodotSharp` 编译引用，以及 `STS2.RitsuLib` 编译依赖。版本固定在 [`BlackFlowSpire.References.props`](BlackFlowSpire.References.props)。本地可设置 `$env:BlackFlowSpireUseNuGetReferences = 'true'` 后运行同一条 `dotnet build` 命令。

1. 推送 `master` 后，GitHub 托管 runner 会安装 .NET 9 SDK 和 Godot 4.5.1 .NET 并打包。安装包可在 Actions 的 `BlackFlowSpire-package` 中下载。
2. 发布时，给 `master` 上的发布提交打上与 `mod_manifest.json` 一致的 `v<版本号>` 标签并推送，例如 `v0.7.13`。构建成功后，GitHub Release 会附上 `BlackFlowSpire-0.7.13.zip`。

## 协作开发

核心玩法内容（藏品、零件、理想域 `Topia`、不期而遇事件、关卡）均采用 **`BlackFlowSpireCode/Abstract/` 抽象基类 + 顶层目录 `Definitions/` 一物一类 + 反射自动注册** 的扩展架构，新增内容无需修改集中表。

开发入口：[项目结构与约定](AGENTS.md) · [各模块开发协议](docs/PROTOCOLS.md) · [素材来源与编辑入口](docs/ASSETS.md)
