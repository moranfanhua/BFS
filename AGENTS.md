# BlackFlowSpire

BlackFlowSpire（黑流尖塔）是《杀戮尖塔 2》的 Mod，将《明日方舟》黑流树海的探索玩法与界面移植到尖塔。项目使用 Godot 4.5.1 .NET 和 C#（.NET 9）。

本项目处于早期开发中，尚未正式发布，因此不需要考虑旧版本存档迁移问题。

同理，仅在用户要求时，修改版本号。

commit时，严格遵循约定式提交+中文描述文本的方式写提交信息。如果在master分支，则用Release <版本号>作为提交信息。

本项目基于第三方 Mod 开发框架 **RitsuLib**。开发新功能时，可以复用框架提供的 API 来简化开发，例如局内存档、联机动作同步、本地化和音频。框架参考源码位于 `dllsrc/STS2-RitsuLib-main/`，本地依赖包位于 `dll/STS2-RitsuLib/`，由 `BlackFlowSpire.References.props` 统一引用。

## 项目结构

| 路径 | 来源 | 用途 |
| --- | --- | --- |
| `project.godot`、`BlackFlowSpire.csproj`、`BlackFlowSpire.sln` | 公开仓库 | Godot 工程、C# 主项目和解决方案。 |
| `BlackFlowSpireCode/` | 公开仓库 | Mod 的 C# 源码。`Entry.cs` 是入口；`Abstract/` 存放全部可扩展玩法域的抽象基类；五大玩法域独立位于顶层并采用反射自动注册：`Collectibles/`（藏品）、`Parts/`（零件）、`Topia/`（实托邦与乌托邦）、`Incidents/`（不期而遇事件）、`Stages/`（关卡）；`Map/` 负责地图生成、探索规则、表现与序列化；`Combat/`、`Shop/`、`Persistence/`、`Integration/`、`Ui/`、`Audio/`、`Commands/` 分别负责战斗、商店、存档、原版对接、UI、音频和调试命令。 |
| `BlackFlowSpire/` | 公开仓库 | Mod 的 Godot 资源。`Scenes/` 存放 `.tscn` 场景，`Scripts/`、`Shaders/`、`Materials/`、`Animations/` 支撑界面表现，`Images/`、`Fonts/`、`Audio/` 存放素材，`Data/` 和 `localization/` 存放数据与中英文案。 |
| `README.md`、`docs/PROTOCOLS.md`、`docs/ASSETS.md` | 公开仓库 | 安装和构建说明、各玩法模块扩展协议、素材索引。 |
| `dll/`、`dllsrc/` | 开发者本地准备 | `dll/` 存放构建必需的游戏 DLL 与 RitsuLib 依赖（按 `README.md` 准备）；`dllsrc/` 为可选的反编译与框架参考源码。 |

## 项目约定

1. **有原版 UI 可复用时，严格以解包的原 UI 为准，并核对实际反编译代码。** 先定位对应预制体或场景、贴图和动画，再找到原版对应的类与方法。布局和表现按原资源还原，显隐、状态切换、交互和数据绑定按反编译方法体的实际行为实现。在改动说明中注明对应的原资源、类与方法，以及本项目的实现位置。截图和静态素材不足以确认运行时行为。
2. **新增或修改可扩展玩法内容时，遵循 `Abstract/` + 顶层目录 `Definitions/` + 反射自动注册协议。** 藏品、零件、理想域（`Topia`）、不期而遇事件与关卡均按“一物一类”独立拆分，具体接口、约束与接入步骤见 `docs/PROTOCOLS.md`。
3. **工具仅供本地使用。** 不将 `tools/` 中的文件提交或上传到远程仓库，也不随 Mod 发布。
