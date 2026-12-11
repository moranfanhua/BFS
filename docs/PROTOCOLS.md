# BlackFlowSpire 模块开发协议

本文档面向协作者，说明项目五大可扩展玩法域（藏品、零件、理想域、不期而遇事件、关卡）以及原版对接、本地化与测试的统一开发协议。

---

## 0. 通用架构与开发约束

### 0.1 分层原则

- **抽象契约层（`BlackFlowSpireCode/Abstract/`）**：存放全部可扩展玩法域的抽象基类。抽象基类尽量只依赖纯 C# 领域模型，不直接耦合 Godot 场景或《杀戮尖塔 2》运行时类型，保持玩法规则与引擎桥接清晰分层。
- **玩法内容域（顶层目录 + `Definitions/`）**：五大内容域统一采用 **“抽象基类 + 反射自动注册 + 一物一类”**：

| 玩法域 | 目录与命名空间 | 抽象基类（`Abstract/`） | 注册表 | 子类目录 |
| --- | --- | --- | --- | --- |
| 藏品 | `Collectibles/` (`BlackFlowSpire.Collectibles`) | `BlackFlowSpireCollectibleBehavior` | `BlackFlowSpireCollectibleRegistry` | `Collectibles/Definitions/` |
| 零件 | `Parts/` (`BlackFlowSpire.Parts`) | `BlackFlowSpirePartBehavior` 及 3 个子基类 | `BlackFlowSpirePartRegistry` | `Parts/Definitions/{Processed,Natural,Concept}/` |
| 理想域 | `Topia/` (`BlackFlowSpire.Topia`) | `BlackFlowSpireTopiaBehavior` 及 3 个子基类 | `BlackFlowSpireTopiaRegistry` | `Topia/Definitions/{Practopia,SubPractopia,Utopia}/` |
| 不期而遇 | `Incidents/` (`BlackFlowSpire.Incidents`) | `BlackFlowSpireIncidentBehavior` | `BlackFlowSpireIncidentRegistry` | `Incidents/Definitions/` |
| 关卡 | `Stages/` (`BlackFlowSpire.Stages`) | `BlackFlowSpireStageDefinition` 及 `Paired`/`Boss` 基类 | `BlackFlowSpireStageRegistry` | `Stages/Definitions/` |

- **引擎对接层（`Integration/`、`Ui/`、`Persistence/`）**：Harmony 补丁、联机同步、RitsuLib 存档与 Godot 场景控制器。所有规则判断尽量下沉到纯 C# 领域层，`Integration/` 只做薄桥接。

### 0.2 反射注册与确定性规则

1. **无参构造要求**：所有 `Definitions/` 下的具体子类必须具备无参构造函数（`public` 或 `internal`/`private` 均可，注册表通过 `Activator.CreateInstance(type, nonPublic: true)` 实例化）。
2. **唯一性校验**：各注册表在静态初始化时自动扫描当前程序集内的所有非抽象子类，并对唯一键（编号、`Kind`、`Id`、`Order`、`IconId` 等）做防重校验；重复会在初始化阶段立即抛异常。
3. **确定性随机**：所有地图生成、抽选与战斗外随机逻辑必须使用 `StableRandom(map.Seed, map.ActIndex, streamKey)`，禁止使用 `System.Random.Shared` 或无序集合遍历导致联机/读档漂移。
4. **本地化与文本**：玩法类只保存语义键或由基类按约定拼装键，中文与英文文案统一写入 `BlackFlowSpire/localization/{zhs,eng}/*.json`，不要在 C# 代码中硬编码展示文案。
5. **不依赖旧存档迁移**：项目尚处早期开发阶段，无需编写旧版本存档迁移代码；未经明确要求不要修改版本号。

---

## 1. 藏品协议（`Collectibles`）

- **抽象基类**：`BlackFlowSpireCode/Abstract/BlackFlowSpireCollectibleBehavior.cs`
- **注册表与规则**：`BlackFlowSpireCode/Collectibles/BlackFlowSpireCollectibleRegistry.cs`、`BlackFlowSpireCollectibleRules.cs`
- **数据表**：`BlackFlowSpire/Data/collectibles.json`、`BlackFlowSpire/localization/{zhs,eng}/collectibles.json`
- **调试命令**：`blackflowspire_collectible`（示例：`blackflowspire_collectible list`、`blackflowspire_collectible give 1`）

### 新增或修改藏品步骤

1. 在 `BlackFlowSpireCode/Collectibles/Definitions/` 新建或编辑 `Collectible<NNN>.cs`（继承 `BlackFlowSpireCollectibleBehavior`，命名空间 `BlackFlowSpire.Collectibles`）。
2. 实现必填属性 `public override int Number => <编号>;`，并按需重写虚属性/虚方法：
   - **获取与升级**：`SupportsGradedUpgrades`、`IsSpecialSource`、`CanAcquire(...)`、`OnAcquired(...)`（可使用基类辅助方法 `GradeAmount(owned, basic, alpha, beta, gamma)` 处理分档数值）。
   - **手牌/能量/机制**：`GetHandSizeBonus`、`GetFirstTurnEnergy`、`GetFirstTurnDrawPenalty`、`GetMaxEnergyBonus`、`GetEnergyCostDiscount`、`ShufflesCardCosts`、`GetOtherBondStacks`、`GetDeploymentBuffer`、`AllyTargetCardBonus`、`StunsOnKnockdown`。
   - **恢复与格挡**：`GetAllyTurnHealing`、`GetAllyTurnHealingFraction`、`GetKillHealingFraction`、`UnhurtTurnBlock`、`LowLifeTurnBlock`、`GetHealingBonus`。
   - **攻防与速度**：`GetAllySpeedBonus`、`GetGoldSpeedBonus`、`GetAllyAttackBonus`、`GetAllyDefenseBonus`、`GetAllyLifeBonus`、`GetLowLifeAllyAttackBonusPerAlly`、`GetHighLifeAllyDefenseBonusPerAlly`、`GetBlockedAllyAttackBonus`、`GetEnemyDefenseReduction`、`GetEnemyLifeReduction`、`GetEnemyLifeMultiplier`、`GetSpecialEnemyLifeMultiplier`、`GetSpecialVictoryAttackSpeed`、`GetPlayerBonuses`、`GetEmployDeploymentMultiplier`。
   - **经济与探索**：`ModifyBattleGold`、`ModifyShopPrice`、`ModifyEmployHirePrice`、`GetWishOfferBonus`、`GetChessboxRecruits`、`GetFloorEntryRelics`、`CanReenterFloor`、`ModifyGenerationOptions`、`RevealsEntireMap`、`RevealMap`、`GetSurveyReward`。
   - **零件联动**：`MakesLastPartUseFree`、`OnProcessedPartExhausted`、`ReimbursesPartDiscard`、`GetPartDiscardGold`。
3. 如为全新编号，在 `BlackFlowSpire/Data/collectibles.json`、`BlackFlowSpire/localization/{zhs,eng}/collectibles.json` 补齐目录与文案，并将图标放入 `BlackFlowSpire/Images/Collectibles/`。
4. 若引入了新的战斗/引擎触发点，在 `BlackFlowSpireCollectibleBehavior` 新增虚方法、在 `BlackFlowSpireCollectibleRules` 增加聚合方法，并在 `Integration/BlackFlowSpireCollectiblePatches.cs` 接入一次即可复用。

---

## 2. 零件协议（`Parts`）

- **抽象基类**：
  - 公共基类：`BlackFlowSpireCode/Abstract/BlackFlowSpirePartBehavior.cs`（`IconId`、`PurchaseOriginium`、`IsSoldAtTrader`、`GrantTo`）
  - 加工零件：`BlackFlowSpireProcessedPartBehavior`
  - 自然零件：`BlackFlowSpireNaturalPartBehavior`
  - 概念零件：`BlackFlowSpireConceptPartBehavior`
- **注册表与目录**：`BlackFlowSpireCode/Parts/BlackFlowSpirePartRegistry.cs`（`BlackFlowSpireProcessedParts`、`BlackFlowSpireNaturalParts`、`BlackFlowSpireConceptParts`、`BlackFlowSpireShopParts` 全部由注册表派生，单一数据源）
- **调试命令**：`blackflowspire_part`（示例：`blackflowspire_part list`、`blackflowspire_part give <kind>`）

### 三类零件的扩展契约

1. **加工零件（`Parts/Definitions/Processed/`）**：
   - 在 `BlackFlowSpireProcessedPartKind` 声明枚举项，继承 `BlackFlowSpireProcessedPartBehavior`。
   - 指定 `Kind`、`IconId`、`Uses`、`Range`、`PurchaseOriginium`（`null` 表示非商店出售），按需重写 `Destination`、`Distance`、`ActionPointCost`、`ActionPointGain`、`HopeGain`、`OriginiumGain`、`ExpiresOnFloorChange`、`RandomDestination`、`RequiresObservedTarget`、`ConvertsIncidentToShop`，或重写 `IsTargetInRange`、`MatchesDestination`、`OnArrived`。
2. **自然零件（`Parts/Definitions/Natural/`）**：
   - 在 `BlackFlowSpireNaturalPartKind` 声明枚举项，继承 `BlackFlowSpireNaturalPartBehavior`。
   - 指定 `Kind`、`IconId`、`BaseAppraisal`、`PurchaseOriginium`，按需重写 `RefreshesTraderOnSale`、`MovementPaymentOriginium`/`MovementPaymentAppraisalGain`，以及生命周期钩子：
     - `OnSelfObtained`、`OnOtherPartObtained`、`OnNodesRevealed`、`OnDistanceMoved`、`OnJourneyFinished`、`OnNodeEntered`、`OnCardObtained`、`OnCombatFinished`、`OnFloorChanged`。
3. **概念零件（`Parts/Definitions/Concept/`）**：
   - 在 `BlackFlowSpireConceptPartKind` 声明枚举项，继承 `BlackFlowSpireConceptPartBehavior`。
   - 指定 `Kind`、`IconId`、`Trigger`、`PurchaseOriginium`，按需重写 `Activations`（`null` 表示无限次）、`AttackSpeed`、`VictoryRelics`、`Relics`、`RareRelics`、`Shield`、`ProcessedParts`、`RevealAll`，或自定义 `MatchesArrival`、`MatchesNaturalSale`、`ApplyEffects`。
4. **资源与本地化**：新增零件还需将图标放入 `BlackFlowSpire/Images/Parts/<IconId>.png`，并在 `BlackFlowSpire/localization/{zhs,eng}/parts.json` 添加对应的名称和说明文案。
5. **约束**：每个枚举值必须有且仅有一个对应子类，`IconId` 全局唯一，否则注册表初始化会直接报错。

---

## 3. 理想域协议（`Topia`：实托邦与乌托邦）

- **抽象基类**：
  - 公共基类：`BlackFlowSpireCode/Abstract/BlackFlowSpireTopiaBehavior.cs`（实现 `IBlackFlowSpireTopiaEffect`：`EffectId`、`Order`、`OnFloorEntered`、`OnAffectedNodePassed`、`OnNodeCompleted`、`OnTopiaCleared`）
  - 主实托邦：`BlackFlowSpirePractopiaBehavior`（按系列定义，自动生成早期/中期/晚期 1/2/3 级 `BlackFlowSpirePractopiaDefinition`）
  - 方针副词条：`BlackFlowSpireSubPractopiaBehavior`
  - 乌托邦：`BlackFlowSpireUtopiaBehavior`
- **注册表、规则与钩子**：`BlackFlowSpireTopiaRegistry.cs`、`BlackFlowSpireTopiaCatalog.cs`、`BlackFlowSpireTopiaRules.cs`、`Integration/BlackFlowSpireTopiaPatches.cs`
- **资源与本地化**：`BlackFlowSpire/Images/Map/Topia/`、`BlackFlowSpire/Scenes/Map/BlackFlowSpire*Topia*.tscn`、`BlackFlowSpire/Scripts/Map/BlackFlowSpire*Topia*.gd`、`BlackFlowSpire/Shaders/Map/BlackFlowSpire_topia_*.gdshader`、`BlackFlowSpire/localization/{zhs,eng}/topia.json`（键前缀 `BLACK_FLOW_SPIRE.TOPIA.*`）
- **调试命令**：`blackflowspire_topia`（示例：`blackflowspire_topia`、`blackflowspire_topia utopia utopia_01`）

### 生效范围与刷新约束

1. **实托邦（`Practopia` + `SubPractopia`）**：
   - 仅在 `map.Topia is { Cleared: false } topia && topia.AffectedNodeIds.Contains(nodeId)` 时生效；理想源节点被破坏后实托邦立即消除，不再产生效果。
   - 主实托邦方法统一接收 `int level`（`1`=早期、`2`=中期、`3`=晚期），例如 `GetEnemyAttackMultiplier(level)`、`GetEnemyLifeMultiplier(level)`、`GetSandstormAttackPenalty(level, isSinglePlayer)`、`GetDrawPenaltyIntervalTurns(level)`、`GetAllyDamageTakenMultiplier(level)`、`GetPartSaleMultiplier(level)`、`GetShopSlotReduction(level)`、`GetCombatStartAllyLifeLossFraction(level)`、`GetEnergyLossIntervalTurns(level)`、`GetAllyAttackMultiplier(level)`、`GetAllyLifeMultiplier(level)`、`GrantsRandomPartOnVictory(level)`、`MasksNodeInfo`、`HidesAllyVisualsInCombat`。
   - 方针副词条通过 `TransitOriginiumDelta`、`TransitShieldDelta`、`TransitLifeDelta`、`TransitNaturalAppraisalDelta` 声明途经受影响节点时的变更，由 `SettleTopiaTransit` 统一结算并同步联机金币。
2. **乌托邦（`Utopia`）**：
   - **仅在误入奇境/黑潭特殊地图（`BlackFlowSpireGenerationOptions.IsPortalMap == true`）随机刷新**；普通楼层不会随机刷乌托邦（但可通过 `blackflowspire_topia utopia <id>` 手动挂载调试）。
   - 随机池通过 `IsEligibleForRandomPool(bool isMultiplayer)` 过滤（例如 `Utopia04` 在单人模式下自动排除）。
   - 覆盖当前层所有节点；战后牌库锁定（如 `Utopia08`）记录在 `BlackFlowSpireExplorationProgress.UtopiaLockedDeckIndexes`，随换层自动清空，并在中途增删牌库时通过 `UpdateLockedDeckIndexes` 保持索引同步。
3. **动态覆盖范围**：`BlackFlowSpireTopiaRegistry` 支持通过 `Register`/`Unregister` 注册等级级或系列级覆盖效果，派发优先级为 **具体等级覆盖 > 系列覆盖 > 内置子类行为**。**注意**：该动态覆盖机制仅作用于生命周期回调（`IBlackFlowSpireTopiaEffect`：`OnFloorEntered`、`OnAffectedNodePassed`、`OnNodeCompleted`、`OnTopiaCleared`）；攻防/生命倍率、零件售价倍率、商店槽位缩减等数值规则直接读取内置子类行为，不会被 `Register` 替换。

---

## 4. 不期而遇事件协议（`Incidents`）

- **抽象基类**：`BlackFlowSpireCode/Abstract/BlackFlowSpireIncidentBehavior.cs`
- **注册表、模型与规则**：`BlackFlowSpireCode/Incidents/BlackFlowSpireIncidentRegistry.cs`、`BlackFlowSpireIncidentModels.cs`、`BlackFlowSpireIncidentRules.cs`
- **运行时与存档**：`Integration/BlackFlowSpireIncidentRuntime.cs`、`Persistence/BlackFlowSpireIncidentSave.cs`

### 新增事件步骤

1. 在 `BlackFlowSpireCode/Incidents/Definitions/` 新建 `<Name>Incident.cs`（继承 `BlackFlowSpireIncidentBehavior`，命名空间 `BlackFlowSpire.Incidents`）。
2. 指定必填属性：
   - `Id`：全局唯一事件 ID（与本地化表对应）。
   - `Order`：全局唯一整数顺序号（**不要修改已有事件的 `Order`**，以免破坏确定性种子抽选回归）。
   - `Background`：事件背景贴图 ID。
   - `Stages`：`IReadOnlyDictionary<int, IncidentChoice[]>`。`Stage 0` 为入口阶段；无选项的阶段自动展示通用结果确认按钮；选项的 `NextStages` 为空数组时直接结束事件。
3. 按需重写 `MinAct`、`MaxAct`、`Repeatable`、`Weight`、`GuideTarget`、`IncludedInIncidentPool`，或重写 `IsEligible`、`GetOptions`、`CanChoose`、`FindDestination` 实现自定义条件。
4. 如为特殊触发事件（不进常规随机池，如 `surprise`），设 `IncludedInIncidentPool => false` 与 `Weight => 0`。
5. 在 `BlackFlowSpire/localization/{zhs,eng}/incidents.json` 补齐对应事件与选项文案。

---

## 5. 关卡协议（`Stages`）

- **抽象基类**：
  - `BlackFlowSpireCode/Abstract/BlackFlowSpireStageDefinition.cs`
  - `BlackFlowSpireCode/Abstract/BlackFlowSpirePairedStageDefinition.cs`（常规关卡，包含 `Normal` 与 `Emergency` 两个版本）
  - `BlackFlowSpireCode/Abstract/BlackFlowSpireBossStageDefinition.cs`（Boss 关卡，仅含 `Boss` 版本）
- **注册表与目录**：`BlackFlowSpireCode/Stages/BlackFlowSpireStageRegistry.cs`、`BlackFlowSpireStageCatalog.cs`

### 新增关卡步骤

1. 在 `BlackFlowSpireCode/Stages/Definitions/` 新建 `<Name>Stage.cs`（命名空间 `BlackFlowSpire.Stages.Definitions`），继承 `BlackFlowSpirePairedStageDefinition`（普通/紧急成对关卡）或 `BlackFlowSpireBossStageDefinition`（Boss 关卡）。
2. 填写唯一的家族 `Id`、所属 `Region` 以及各 `BlackFlowSpireStageVersionDefinition`（唯一 `Id`、`SourceEncounterId`、本地化键、血量/攻击曲线 `Balance`、`MonsterRules` 等）。
   - **Boss 匹配约束**：新增 Boss 关卡时，`SourceEncounterId` 必须唯一匹配游戏实际选中的 Boss 遭遇 ID；复用已有 Boss 的 `SourceEncounterId` 会导致地图生成阶段找不到唯一关卡。
3. `BlackFlowSpireStageRegistry` 会自动发现当前程序集内所有非抽象关卡子类并校验家族 `Id` 与版本 `Id` 唯一性，无需手动维护列表。
4. 外部扩展或测试程序集仍可通过 `BlackFlowSpireStageCatalog.Register(...)` 在初始化阶段显式注册额外关卡。

### 增援波次

- 关卡版本可以重写 `BuildWaves(seed)`，按出场顺序返回 `BlackFlowSpireBattleWave`。开场阵容仍由 `BuildFormation` 决定。随机编成在生图时用传入的种子确定，最终波次随关卡快照保存和同步。
- 波次默认在清空主要敌人后进入。定时增援设置 `EarliestRound` 和 `WaitForClear: false`。Boss 转阶段等事件可以配置 `Signal`，由敌人在同步的战斗逻辑里调用 `SignalBattleWave`。如果为同一波填写多个条件，需同时满足。后续波次依照声明顺序执行。
- 通用布局的增援槽位填写 `null`，尖塔复用原生排布。专用布局可以写明遭遇槽位，或填写 `null` 让系统按槽位表顺序找空位。当前没有足够的空位时，整波等待下一次战斗检查。

### 敌人定义（`Enemies`）

- 在 `BlackFlowSpireCode/Enemies/Definitions/` 为每种敌人建立一个具体类，继承 [`BlackFlowSpireEnemyModel`](../BlackFlowSpireCode/Abstract/BlackFlowSpireEnemyModel.cs)，提供公开无参构造并标注 `[RegisterMonster]`。RitsuLib 在启动时自动注册到尖塔 `ModelDb`。
- `SourceEnemyId` 记录黑流树海敌人表的原始 ID。关卡编成使用 `ModelDb.GetId<TMonster>()` 取得尖塔模型 ID。
- 子类实现 `MinInitialHp`、`MaxInitialHp` 和 `GenerateMoveStateMachine()`，需要自定义形象时通过 `AssetProfile` 指定场景。尖塔会在预加载时构建行动状态机来读取意图，构建时应允许战斗尚未开始。关卡负责出场时机和本关数值覆盖。
- 单目标招式通过 `SingleTargetAttack(moveId, damage, rule, hits)` 创建 `MoveState`。规则可以锁定随机或当前生命最低的玩家，也可以允许召唤物成为目标。显示意图时绑定的目标会用于所有攻击段数，目标失效时这次攻击落空。联机随机以战斗种子和双方共用的 `CombatId` 为依据。
- `AdjacentSplashAttack(moveId, damage, splashDamage)` 会在生成意图时锁定一名随机玩家，以及队伍席位中紧邻左右两席的可受击玩家。队伍席位顺序由联机共同的玩家列表决定。主目标失效时整发落空，邻位空缺或失效时跳过该侧。
- 空植体的开场编成和增援条目可选填 `DisguiseMonsterId`，取 `ModelDb.GetId<TMonster>().ToString()`。省略时伪装成 R-11。若本关随机选择伪装对象，在 `BuildFormation` 或 `BuildWaves` 中用关卡种子确定目标并写入快照。
- 可供伪装的敌人继承 `BlackFlowSpireDisguiseTarget`，用 `BuildDisguiseMoves(actor)` 为传入的作战单位构建每场战斗独立的行动和意图。行动中的攻击、锁定和状态都归到 `actor`。空植体使用所选目标的外观，并在第一次即将损失生命时吸收该次伤害和切换到本体待机。

---

## 6. 联机、UI 与验证清单

### 6.1 联机同步约定

- 所有会修改共享状态（地图、行动力、源石锭/金币、零件、藏品、事件进度、理想域状态）的操作，均须经由房主/当前操作员执行并通过 RitsuLib 存档槽与联机动作同步（参考 `Integration/BlackFlowSpireTeam.cs` 与 `Persistence/BlackFlowSpireGenerationService.cs`）。
- 战斗中涉及随机数或金币变动时，遵循项目现有的 `StableRandom` / `run.Rng` 与 `BlackFlowSpireTeam.RecordGold` 约定，避免客机与房主状态分叉。

### 6.2 UI 与资源约定

- 复用《明日方舟》原版 UI 时，布局、贴图、动画和交互状态应以原版实际表现为准；新增的纯尖塔交互界面（如选牌弹窗）优先贴合《杀戮尖塔 2》原生 UI 风格。
- 新增或替换资源后同步维护 `docs/ASSETS.md` 中的素材索引；Godot 场景与脚本应保留稳定的 `.uid` 文件，避免断链。

### 6.3 提交前验证清单

1. **C# 编译**：按 `README.md` 配置好 `dll/` 后运行 `dotnet build BlackFlowSpire.csproj -c ExportRelease -r win-x64`，确认 0 错误。
2. **Godot PCK 导出**：用 Godot 4.5.1 .NET 打开 `project.godot`，使用 `BlackFlowSpire PCK` 预设导出 `BlackFlowSpire.pck`，确认导出过程无报错、无缺失资源或脚本错误。
3. **游戏内联调验证**：将导出的 `BlackFlowSpire.dll`、`BlackFlowSpire.pck`、`mod_manifest.json` 放入游戏 `mods/BlackFlowSpire/` 目录，可使用内置调试命令快速验证新增内容（均继承 `BlackFlowSpireConsoleCmd`，统一前缀 `blackflowspire_`）：
   - `blackflowspire_collectible list` / `blackflowspire_collectible give 1`
   - `blackflowspire_part list` / `blackflowspire_part give <kind>`
   - `blackflowspire_topia` / `blackflowspire_topia utopia utopia_01`
   - `blackflowspire_hope +10`
   - `blackflowspire_reveal` / `blackflowspire_free_move on`
4. **本地化核对**：确认 `BlackFlowSpire/localization/zhs/` 与 `eng/` 下新增或修改的键名一致、JSON 格式合法。
