# 素材来源与编辑入口

## 动画与音效

| 界面 | 原资源与运行入口 | Mod 实现 |
| --- | --- | --- |
| 跨区与理想域 | `main_transition_view` 中的 `rl6_main_trans_enter`、`rl6_main_trans_exit`。`RL06MainTransitionView._RenderBgObj` 启动区域背景，`_GenerateEntryTween` 将天气片段接在共用入场之后。 `RL06TransitionWeatherView.Render` 绑定图标和文案。 | [共用曲线](../BlackFlowSpire/Data/Presentation/zone-transition.json)、[过场顺序](../BlackFlowSpireCode/Ui/BlackFlowSpireZoneEntryUi.cs)、[好坏天气与树洞](../BlackFlowSpire/Scripts/Map/BlackFlowSpireTopiaTransition.gd)。巡游前五层共用背景、区域名和转场索引。 |
| 战果与战利品 | `RoguelikeRewardEntryView.EffectPart` 调度 `rl_reward_state_entry`、`show`、`show2`、`show3` 及生命变化分支。`RoguelikeRewardState.OnListClick` 检查演出完成，`RoguelikeRewardListView._ApplyAnimation` 播放 `showCard` 和弹出音效。 | [原曲线](../BlackFlowSpire/Data/Presentation/battle-settlement.json)、[数值演出](../BlackFlowSpireCode/Ui/BlackFlowSpireBattleSettlementArt.cs)、[输入锁和卡片入场](../BlackFlowSpireCode/Ui/BlackFlowSpireBattleSettlementScreen.cs)。保留恢复战果时直接显示数值的入口。 |
| 进战与战后 | 原作由关卡 BGM 与战斗结果返回地牢的流程交接；商店通过 `RoguelikeShopState._TriggerBGMSignal` 和插件选曲。 | [音乐调度](../BlackFlowSpireCode/Audio/BlackFlowSpireMusicDirector.cs) 在尖塔战斗准备完成时进入战斗曲，在终局战利品界面建立时回到地区曲。商店跟随实际界面显隐。 |
| 地图与追猎 | `grid_zone_node_container_enter_anim`、`rl06_node_change_effect_show`、`grid_zone_path_finding_grow_anim`、`entry_node_detail_*`。移标音效来自 `RL06DungeonZoneNodeAspectBuilder.CustomRenderAspect`，追猎与离开奇境提示音来自 `RL06ResUtil.ShowStepZeroDialog`。 | [地图曲线](../BlackFlowSpire/Data/Presentation/map.json)、[节点触发](../BlackFlowSpireCode/Ui/BlackFlowSpireMapUi.cs)、[寻路高亮](../BlackFlowSpire/Scripts/Map/BlackFlowSpireMapRoad.gd)、[提示窗](../BlackFlowSpireCode/Ui/BlackFlowSpireHuntUi.cs)。`panel_leave_hole` 的四条箭头填充在[奇境画面](../BlackFlowSpire/Scripts/Map/BlackFlowSpirePortalStepZeroArtwork.gd)中播放。 |
| 事件和商店 | `RoguelikeChoiceView._IntroCoroutine` 先等正文打字，再等待点击或超时，最后移动正文与选项。商店使用 `shop_switch`、`shop_batch_recycle_view_show`、`select_item_view_show` 和 `plant_tree_result`。 | [事件正文与选项](../BlackFlowSpire/Scripts/Events/BlackFlowSpireEventChoice.gd)、[事件退场](../BlackFlowSpire/Scripts/Events/BlackFlowSpireExitArtwork.gd)、[买卖切换](../BlackFlowSpireCode/Ui/BlackFlowSpireShopSaleUi.cs)、[批量出售](../BlackFlowSpireCode/Ui/BlackFlowSpireShopBatchSaleScreen.cs)、[培育结算](../BlackFlowSpireCode/Ui/BlackFlowSpireCultivationScreen.cs)。 |
| 零件、藏品与留存券 | `RL06ScrapDetailDialog._GenerateNextAnim` 和 `_GeneratePrevAnim` 调度详情切换，`RL06WarehouseEyeView._GenerateChangeAnim` 播放超载恢复。底栏与弹窗使用 `relic_object_show`、`popup_gain_relic`、`popup_stash_ticket` 和 `rl6_stashed_ticket_use_exit_check`。 | [零件详情](../BlackFlowSpire/Scripts/Ui/BlackFlowSpireWarehouseDetail.gd)、[零件箱球体](../BlackFlowSpire/Scripts/Ui/BlackFlowSpireWarehouseEye.gd)、[藏品底栏与获得提示](../BlackFlowSpireCode/Ui/BlackFlowSpireCollectibleBar.cs)、[留存弹窗](../BlackFlowSpireCode/Ui/BlackFlowSpireCardPackRarityScreen.cs)、[用券](../BlackFlowSpireCode/Ui/BlackFlowSpireStashedTicketUi.cs)。 |
| R-11突击动力装甲与两种汉科 | 暂用尖塔本体 `scenes/creature_visuals/axebot.tscn` 和 `scenes/creature_visuals/flail_knight.tscn`，沿用 `Axebot.GenerateAnimator` 与 `FlailKnight.GenerateAnimator` 的攻击动画。 | [R-11](../BlackFlowSpireCode/Enemies/Definitions/R11AssaultArmor.cs)、[汉科](../BlackFlowSpireCode/Enemies/Definitions/Hanko.cs)、[“大总统”汉科](../BlackFlowSpireCode/Enemies/Definitions/PresidentHanko.cs)。 |

Mod 自带素材在游戏运行时只使用 `BlackFlowSpire/` 中随 PCK 打包的资源（界面代码同时也会加载《杀戮尖塔 2》原版的 UI 场景与图集）；下表记录各界面与素材对应的原作预制体/类参考及 Mod 内的编辑入口。

| 用途 | 原始资料 | Mod 中的入口 |
| --- | --- | --- |
| 战后二选一 | `battle-victory-ui/18_reward_relic_select_item`、`20_reward_scrap_select_item`：`RoguelikeRewardRelicSelectView.Render` / `RL06RewardScrapSelectView.Render` 使用固定入口图而非候选图。点选后，`RoguelikeRewardSelectView.OnRender` 和 `Adapter.RenderView` 按主题配置选择候选卡：藏品用 `11_reward_select_item` 的 `RenderCard`，零件（showType 33）用 `19_reward_scrap_item` 的 `RL06RewardScrapView.Render`，嵌入 `25_details_scrap`。 | [入口和候选数据绑定](../BlackFlowSpireCode/Ui/BlackFlowSpireBattleSettlementScreen.Choice.cs)；[选择页](../BlackFlowSpireCode/Ui/BlackFlowSpireBattleSettlementScreen.cs) 对应 `03_reward_select` 的居中横排、50 单位间距与 `05_reward_const_text` 分隔层。`RoguelikeRewardSelectState._InitIfNot` 启用 `28_navigation` 的 return（左上角退出图标），本项目返回时不领取奖励。 |
| 战利品领取与离开确认 | `battle-victory-ui/02_reward_list`、`09_reward_item_holder`、`10_reward_leave`。`RoguelikeRewardListLayout.InnerLayouter.RemoveViewTransition` 将领走的卡在 0.3 秒内上移 50 并淡出（正弦缓入缓出）；`GetMoveDelay/Duration/Ease` 让后续槽位延迟 0.2 秒，再线性移动 0.2 秒。`RoguelikeRewardLeaveView.OnClick/OnCancelClick/OnConfirmClick` 和 `RoguelikeRewardLeaveSwitch.GenerateTweenOfShow/Hide` 控制离开卡内的确认层（10 单位位移与 0.2 秒淡变）。 | [战利品界面](../BlackFlowSpireCode/Ui/BlackFlowSpireBattleSettlementScreen.cs) 的 `FadeClaimedCard`、`LayoutRewardRow`、`BuildLeaveCard` 与 `SetConfirmation`；指示三角、确认和取消都使用 `reward_leave` 的[原贴图](../BlackFlowSpire/Images/Ui/BattleSettlement/)。 |
| 区域背景与道路 | `map-background-lines/` 的 `backgrounds.json`、`01_backgrounds/`、`02_connections/`、`03_path_finding/` | [地图场景](../BlackFlowSpire/Scenes/Map/BlackFlowSpireMapScreen.tscn)、[道路场景](../BlackFlowSpire/Scenes/Map/BlackFlowSpireMapRoad.tscn)。道路纹理的 RGB 通道由 Shader 合成，`BlackFlowSpireMapRoad.gd` 播放原展开曲线。 |
| 当前位置与选中标记 | `map-node-markers/` 的原预制体与曲线；选中光圈使用原 Sprite，人体使用流体贴图与遮罩 | [当前位置](../BlackFlowSpire/Scenes/Map/BlackFlowSpireMapCurrentMarker.tscn)、[选中标记](../BlackFlowSpire/Scenes/Map/BlackFlowSpireMapSelection.tscn)、[动画数据](../BlackFlowSpire/Data/MapMarkers/) |
| 节点图标与详情 | `node-ui-catalog/` 的 `01_node_icons/`、`03_detail_ui/`、`08_map_parts/`；险路恶敌沿用尖塔 Boss 图标 | [详情场景](../BlackFlowSpire/Scenes/Map/BlackFlowSpireNodeDetails.tscn)、[节点视觉配置](../BlackFlowSpireCode/Map/Presentation/BlackFlowSpireNodeVisuals.cs) |
| 行动力和前往按钮 | `screenshot-assets/` 的 `rl06_zone_action_view_hierarchy.json`、`focus_view_hierarchy.json`；`movement-core-theme/native-dump/` 的 `RL06FocusConfirmButtonPlugin` 反编译记录 | [行动力](../BlackFlowSpire/Scenes/Map/BlackFlowSpireActionPoints.tscn)、[前往按钮](../BlackFlowSpire/Scenes/Map/BlackFlowSpireMoveButton.tscn)、[旋涡特效](../BlackFlowSpire/Scenes/Map/BlackFlowSpireMovementVfx.tscn) |
| 追猎 | `hunt-ui/` 的原层级、动画轨道及材质；[贴图来源清单](../BlackFlowSpire/Images/Map/Hunt/provenance.json) | [追猎场景](../BlackFlowSpire/Scenes/Map/Hunt/)、[入场轨道](../BlackFlowSpire/Data/Hunt/entry.json) |
| 失与得 | `event-choice-ui/` 的 `choice_view`、`choice_item`、`choice_scene_anim`；`sacrifice-ui/` 的 `sacrifice_view`、`sacrifice_item`、`sacrifice_item_icon` 和 `judge_dialog`；事件 CG 为 `pic_rogue_6_24` | [事件视图](../BlackFlowSpireCode/Ui/BlackFlowSpireSacrificeUi.cs)、[交换场景](../BlackFlowSpire/Scenes/Events/BlackFlowSpireSacrificePicker.tscn)、[选物和确认绑定](../BlackFlowSpireCode/Ui/BlackFlowSpireSacrificePicker.cs) |
| 不期而遇 | `event-choice-ui/01_event_view` 的 `choice_view`、`02_scene_animation` 的 `choice_scene_anim` 和 `03_choice_card` 的 `choice_item`。对应 `RoguelikeChoiceView._RefreshView`、`_IsOnlyLeaveOption` 以及 `RoguelikeChoiceItemView.SetChoiceActive`、`OnActiveButtonPressed`、`OnSelectButtonPressed`。 | [地图事件绑定](../BlackFlowSpireCode/Ui/BlackFlowSpireIncidentUi.cs)通过 [BlackFlowSpireEventView](../BlackFlowSpireCode/Ui/BlackFlowSpireEventView.cs) 复用 [事件预制体](../BlackFlowSpire/Scenes/Events/BlackFlowSpireEventChoice.tscn)及其入场、展开和结果离开表现。 |
| 先行一步 | `rogue_6.ab` 的 `expedition_view`、`expedition_char_card`、`expedition_selecting_char`、`panel_exped_return_dialog` 和 `entry_expedition`。派遣贴图来自 `rglktp_rogue_6.ab`，事件 CG 为 `pic_rogue_6_22` | [事件视图](../BlackFlowSpireCode/Ui/BlackFlowSpireExpeditionUi.cs)、[选牌场景](../BlackFlowSpire/Scenes/Events/BlackFlowSpireExpeditionPicker.tscn)、[归队场景](../BlackFlowSpire/Scenes/Events/BlackFlowSpireExpeditionReturn.tscn) |
| 诡意行商 | `shop-ui/`、`shop-extended-ui/`；零件按原 ID 取自 `images/05_entry/ui_roguelike_topic_item_h1_rogue_6_0/`（M 加工品、G 自然物、P 概念体） | [商店场景](../BlackFlowSpire/Scenes/Shop/BlackFlowSpireShopScreen.tscn)、[零件图](../BlackFlowSpire/Images/Parts/) |
| 秘境行商 | `secret-merchant-ui/`；[贴图来源清单](../BlackFlowSpire/Images/Shop/Secret/source-catalog.json) | [商店场景](../BlackFlowSpire/Scenes/Shop/BlackFlowSpireSecretShopScreen.tscn)、[种子培育曲线](../BlackFlowSpire/Animations/Shop/cultivation.json) |
| 应急助力 | `employ-ui/sprites/`，目标文件名保留 Sprite 名。背景、NPC、剪影、按钮、余量、刷新成本和候选遮罩对应 `rogue_6_employ_shop_controller.prefab`、`roguelike_employ_shop_char_card.prefab`、`cost_panel.prefab`。 | [贴图](../BlackFlowSpire/Images/Shop/Employ/)、[招募场景](../BlackFlowSpire/Scenes/Shop/BlackFlowSpireEmployScreen.tscn)、[卡牌货位](../BlackFlowSpire/Scenes/Shop/BlackFlowSpireEmploySlot.tscn) |
| 零件箱 | `scrap-box-ui/` 的底栏入口、仓库、球体、卡片、容量与详情分组 | [底栏](../BlackFlowSpire/Scenes/Ui/BlackFlowSpirePartsBar.tscn)、[仓库](../BlackFlowSpire/Scenes/Ui/BlackFlowSpireWarehouse.tscn) |
| 理想域（实托邦/乌托邦） | `panel_menu`、`panel_weather_window`、`weather_icon_item`、`weather_area_view`、`weather_clear_tip`、`main_transition_view`；对应 `RL06MenuWeatherWindow.Render`、`RL06MenuWeatherView.Render`、`RL06MenuVariationView.Render`、`RL06MainTransitionView._RenderWeatherView` | [顶栏](../BlackFlowSpire/Scenes/Ui/BlackFlowSpireTopBar.tscn)、[总览弹窗](../BlackFlowSpire/Scenes/Map/BlackFlowSpireTopiaHud.tscn)、[进层转场](../BlackFlowSpire/Scenes/Map/BlackFlowSpireTopiaTransition.tscn)、[素材目录](../BlackFlowSpire/Images/Map/Topia/)、[UI 绑定](../BlackFlowSpireCode/Ui/BlackFlowSpireTopiaUi.cs) |

不期而遇的 CG 与下列本地解包 PNG 逐一一致。事件与场景 ID 参照 `node-ui-catalog/source/cn_roguelike_topic_table.json` 中 `details.rogue_6.choiceScenes` 和 `choices`，分支在 [各事件定义](../BlackFlowSpireCode/Incidents/Definitions/) 中定义。

| 事件 ID | 解包来源 | Mod 资源 |
| --- | --- | --- |
| `res1` | `images/01_story/pic_rogue_6_7/pic_rogue_6_7.png` | [pic_rogue_6_7.png](../BlackFlowSpire/Images/Events/Incident/pic_rogue_6_7.png) |
| `res2` | `images/01_story/pic_rogue_6_8/pic_rogue_6_8.png` | [pic_rogue_6_8.png](../BlackFlowSpire/Images/Events/Incident/pic_rogue_6_8.png) |
| `res3` | `images/01_story/pic_rogue_6_9/pic_rogue_6_9.png` | [pic_rogue_6_9.png](../BlackFlowSpire/Images/Events/Incident/pic_rogue_6_9.png) |
| `res4` | `images/01_story/pic_rogue_6_10/pic_rogue_6_10.png` | [pic_rogue_6_10.png](../BlackFlowSpire/Images/Events/Incident/pic_rogue_6_10.png) |
| `res5` | `images/01_story/pic_rogue_6_11/pic_rogue_6_11.png` | [pic_rogue_6_11.png](../BlackFlowSpire/Images/Events/Incident/pic_rogue_6_11.png) |
| `relic1` 血衣之下 | `images/01_story/pic_rogue_6_12/pic_rogue_6_12.png` | [pic_rogue_6_12.png](../BlackFlowSpire/Images/Events/Incident/pic_rogue_6_12.png) |
| `relic2` 擒与缚 | `images/01_story/pic_rogue_6_13/pic_rogue_6_13.png` | [pic_rogue_6_13.png](../BlackFlowSpire/Images/Events/Incident/pic_rogue_6_13.png) |
| `normal1` | `images/01_story/pic_rogue_6_14/pic_rogue_6_14.png` | [pic_rogue_6_14.png](../BlackFlowSpire/Images/Events/Incident/pic_rogue_6_14.png) |
| `normal4` 被歌颂的影子 | `images/01_story/pic_rogue_6_17/pic_rogue_6_17.png` | [pic_rogue_6_17.png](../BlackFlowSpire/Images/Events/Incident/pic_rogue_6_17.png) |
| `normal5` 愈创之心 | `images/01_story/pic_rogue_6_18/pic_rogue_6_18.png` | [pic_rogue_6_18.png](../BlackFlowSpire/Images/Events/Incident/pic_rogue_6_18.png) |
| `hire1` | `images/01_story/pic_rogue_6_19/pic_rogue_6_19.png` | [pic_rogue_6_19.png](../BlackFlowSpire/Images/Events/Incident/pic_rogue_6_19.png) |
| `task1` | `images/01_story/pic_rogue_6_20/pic_rogue_6_20.png` | [pic_rogue_6_20.png](../BlackFlowSpire/Images/Events/Incident/pic_rogue_6_20.png) |
| `task2` 独活 | `images/01_story/pic_rogue_6_21/pic_rogue_6_21.png` | [pic_rogue_6_21.png](../BlackFlowSpire/Images/Events/Incident/pic_rogue_6_21.png) |
| `surprise` | `images/01_story/pic_rogue_6_34/pic_rogue_6_34.png` | [pic_rogue_6_34.png](../BlackFlowSpire/Images/Events/Incident/pic_rogue_6_34.png) |

新增事件沿用上表的 `choice_view`、`choice_scene_anim` 和 `choice_item`。场景刷新、唯一离开选项及可用状态对应 `RoguelikeChoiceView._RefreshView`、`_IsOnlyLeaveOption` 和 `RoguelikeChoiceItemView.SetChoiceActive`，选项确认对应 `RoguelikeChoiceState._SelectChoice`。「愈创之心」的五项列表沿用 `choice_view/choice_scroll` 的纵向滚动、20 单位间距及 30 单位上下留白。实现见[共用事件脚本](../BlackFlowSpire/Scripts/Events/BlackFlowSpireEventChoice.gd)、[地图事件界面](../BlackFlowSpireCode/Ui/BlackFlowSpireIncidentUi.cs)、[事件运行时](../BlackFlowSpireCode/Integration/BlackFlowSpireIncidentRuntime.cs)和[事件存档](../BlackFlowSpireCode/Persistence/BlackFlowSpireIncidentSave.cs)。

「被歌颂的影子」沿用原场景编号和八轮分支。可查资料列出随机结果及分支走向，Mod 使用确定性等权抽选。第六轮的携带上限奖励在尖塔中换算为战斗手牌上限 +1。 [原版调查记录](https://wiki.biligame.com/arknights/沉沦者的黑流树海/调查记录#被歌颂的影子)

[字体目录](../BlackFlowSpire/Fonts/) 中的 `.tres` 随 PCK 打包，由场景和 [BlackFlowSpireFonts](../BlackFlowSpireCode/Ui/BlackFlowSpireFonts.cs) 共用：

| 资源 | 原字体与用途 |
| --- | --- |
| `Body` / `Title` | NotoSansHans-Medium 正文 / SourceHanSansCN-Bold 标题 |
| `Numbers` / `NumbersNormal` | Novecentowide-Medium 商品价格 / Novecentowide-Normal 仓库总估价 |
| `Bender` / `Estimate` | Bender 零件容量 / AEwide 底栏估价 |
| `ActionPoints` | NumFont 位图数字，字形指标从原 Unity fontsettings 转为 BMFont |

[音乐 bank 和 GUID 表](../BlackFlowSpire/Audio/) 由 FMOD Studio 2.03.06 生成；曲目分配在 [BlackFlowSpireMusicDirector](../BlackFlowSpireCode/Audio/BlackFlowSpireMusicDirector.cs)，沿用游戏音乐通道。

先行一步的事件正文对应 `scene_ro6_scout_enter`、`scene_ro6_scout_1`、`scene_ro6_scout_2` 和 `choice_ro6_scout_1/2`。`RoguelikeDungeonPage._JumpToExpeditionInChoiceScene` 对应从事件进入选牌页。`RoguelikeExpeditionModel.UpdateSelectingCharId` 在再次点击已选对象时清空选择，`RoguelikeExpeditionView.OnValueChanged` 与 `RoguelikeExpeditionConfirmView.Render` 按选择刷新详情和按钮。`BlackFlowSpireExpeditionPicker` 将这些状态绑定到尖塔牌组，保留原预制体的五列、105×105 槽位和 8 像素间距。升级预览复用尖塔 `NUpgradePreview.Reload` 的卡牌克隆与升级流程，选牌预览和归队结算均按 `CardModel.IsUpgradable` 判断能否再升一级。

原版 `RoguelikeExpeditionState._OnConfirmExpedition` 提交派遣，`RL06ExpeditionReturnDialog.RenderSingle` 绑定归队文本并播放入场动画。Mod 在 [派遣存档](../BlackFlowSpireCode/Persistence/BlackFlowSpireExpeditionSave.cs) 暂存卡牌，在换层时归还并发放加工品。归队场景的主要图层和 23 条入场曲线来自 `panel_exped_return_dialog` 的 `entry_expedition`。奖励池采用原版物品表中七件标为 `NORMAL` 的加工品。

联机沿用 `expedition_view` 的选牌页和 `panel_exped_return_dialog` 的归队页，每台客户端绑定本人的牌组和归队结果。[事件交互](../BlackFlowSpireCode/Integration/BlackFlowSpireExpeditionRuntime.cs)按玩家确认派遣或留下，[队伍派遣记录](../BlackFlowSpireCode/Persistence/BlackFlowSpireExpeditionParty.cs)保存各自的卡牌，并在换层时统一结算奖励。

失与得的事件正文和选项对应原表 `scene_ro6_sacrifice*`、`choice_ro6_sacrifice*`。`RoguelikeChoiceState._SelectChoice` 和 `RoguelikeDungeonPage._JumpToSacrificeInChoiceScene` 对应事件页进入交换页；`RoguelikeSacrificeView.OnValueChanged`、`_UpdateSacrificeTypePanels` 和 `RoguelikeSacrificeConfirmView._RenderCost` 对应列表、选中详情及确认按钮的显隐；`RoguelikeSacrificeViewModel.SelectItem` 对应再次点击同一物品时取消选择。`RL06SacrificeModelParamBuilder.Build`、`RL06SacrificeSelectedView.RenderCustomInfo` 和 `RL06SacrificeConfirmBehaviour.OnConfirmClick` 对应可用零件、估价及卸下在用加工品前的确认。原版选物后由 `RoguelikeSacrificeState._OnConfirmSacrifice` 提交服务端。Mod 使用[本地交换规则](../BlackFlowSpireCode/Map/Exploration/BlackFlowSpireSacrificeRules.cs)决定产物和深层分支条件；「焚毁文明」可获得，原作 Boss 专属效果未移植。

`sacrifice_item/img_icon` 的列表图标容器为 100×100，`sacrifice_view/left_part/panel_icon/item_icon_container` 的详情容器为 160×160。`RL06SacrificeListItem.RenderItemIcon` 和 `RL06SacrificeSelectedView.RenderSelectedItemIcon` 分别让 `RL06ItemIconWithScrap.RenderScrap` 显示 `sacrifice_item_icon` 的普通零件图或大图。Godot 在 `BlackFlowSpireSacrificePicker.AddIcon` 按对应容器缩放原预制体的图层和剩余次数星标，详情场景沿用 `panel_sell_price` 的位置、字号和叠放顺序。


普通行商的藏品沿用原资源 `shop-ui/02_goods_card/prefab.json` 中的商品卡和售罄图层，图标来自 [藏品图集](../BlackFlowSpire/Images/Collectibles/)。原作 `RL06ScrapShopController._OnGoodsClicked` 调用 `RoguelikeShopDetailView.Render` 展示商品详情，购买入口为 `_OnBuyGoods`。Mod 复用[商品卡场景](../BlackFlowSpire/Scenes/Shop/BlackFlowSpireShopGoodsTile.tscn)，由[商店界面](../BlackFlowSpireCode/Ui/BlackFlowSpireShopUi.cs)绑定藏品名、图标、说明、价格和售罄状态。[藏品货位](../BlackFlowSpireCode/Shop/BlackFlowSpireShopCollectibleEntry.cs)沿用尖塔 `MerchantEntry.OnTryPurchaseUnsynchronized` 检查库存和金币，购买后登记到队伍藏品栏。

联机购买的删牌和升级复用尖塔 `NDeckCardSelectScreen.Create` 和 `NDeckUpgradeSelectScreen.ShowScreen`。卡包和药水包沿用现有选择页，[个人领取界面](../BlackFlowSpireCode/Ui/BlackFlowSpireShopClaims.cs)为每名玩家展示自己的候选项并提交选择。

应急助力的[招募绑定](../BlackFlowSpireCode/Ui/BlackFlowSpireEmployUi.cs)的选中切换、详情和按钮两态参考 `RL06EmployShopController._OnGoodsClicked/_OnCharDetailClicked` 与 `RL06EmployShopConfirmBtnView.OnRender`。刷新价格、余量和确认弹窗参考 `RoguelikeShopLineupBuyAddonView._RenderCostInfoPanel` 及 `RoguelikeShopControllerBase.OnRefreshBtnClick/OnConfirmShopRefresh`。[布局脚本](../BlackFlowSpire/Scripts/Shop/BlackFlowSpireEmployLayout.gd)在 1280×720 画布上等比缩放，按 `RoguelikeShopLeaveBtnView.OnBtnConfirmLeaveShow/OnBtnConfirmLeaveHide` 实现 0.20 秒离开确认过渡。界面使用独立构图和两列纵向滚动货位，卡面和详情采用 `NGridCardHolder` 与 `NInspectCardScreen`，金币图标沿用行商的 `currency-icon.png`。

「采样金色泉水」对应原表 `choice_ro6_rest_2` 和 `scene_ro6_rest_2`，沿用 `choice_view.prefab`、`choice_item.prefab`、`pic_rogue_6_33` 和 `rglktopic` 包内的 `member` 图标。原版 `RoguelikeChoiceItemView.Setup` 绑定功能图标，`RoguelikeChoiceState._SelectChoice` 提交选项。Mod 通过[休息点界面](../BlackFlowSpireCode/Ui/BlackFlowSpireRestUi.cs)展示奖励，并在[巡游存档](../BlackFlowSpireCode/Persistence/BlackFlowSpireGenerationService.cs)中累计泉水奖励。藏品的 `rogue_6_squad_capacity` 与 `level_char_limit_add` 都换算为战斗手牌上限。藏品、指挥等级和泉水的手牌加成合计最多 +10，由 [RitsuLib 手牌上限钩子](../BlackFlowSpireCode/Integration/BlackFlowSpireCollectiblePatches.cs)应用到本局每名玩家。

卡牌招募券留存取自 `rogue_6.ab` 的 `panel_stash_ticket_button`、`stash_ticket_dialog`、`panel_stashed_ticket_window`、`stashed_ticket_item`、`stashed_ticket_title_item`、`stashed_ticket_use_view`、`stashed_ticket_use_item` 和 `panel_menu`。`RoguelikeSelectCharStashTicketButton.Render` 通过 `CheckCanStashTicket` 切换可用和满额图层，`EventOnClickStash` 打开确认，`RoguelikeStashTicketDialog.EventOnConfirmClicked` 再检查容量。库存按 `RL06MenuStashedTicketObject._Render` 和 `RL06MenuStashedTicketWindow.Render` 绑定数量及券项。用券的选中、确认和取消对应 `RoguelikeStashedTicketUseState._OnItemClicked`、`_OnConfirmUseStashedTicket`、`_OnLeaveBtnClick` 和 `_OnCancelLeaveClick`。

Godot 界面沿用原图、确认区、库存列表和两列用券布局，采用 `popup_stash_ticket` 的主要淡入和位移关键帧，以及 `rl6_stashed_ticket_use_view_entry_anim` 的入场时序。弹窗背景采用原贴图图层。券面复用黑流尖塔战利品页的券图，最终候选牌由尖塔卡牌组件显示。[场景](../BlackFlowSpire/Scenes/Ui/StashedTickets/) · [战斗留存入口](../BlackFlowSpireCode/Ui/BlackFlowSpireCardPackRarityScreen.cs) · [用券界面](../BlackFlowSpireCode/Ui/BlackFlowSpireStashedTicketUi.cs) · [用券结算](../BlackFlowSpireCode/Integration/BlackFlowSpireStashedTicketService.cs)
