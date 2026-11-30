实测（2026-11-30 确定性 EYC `TestResults/20261130-164701`）：同伴腿在 7.806 的交互上限生效后约 30 秒完成（上一轮同一条腿花掉 404 个原生动作）；单次村落间移动窗口实测 **0.49 战役日 / 约 6.7 分钟**（`StoppableFastForward` 全程生效、`agent-travel-pace|fastForward=true`，mod 无 skip 日志即为生效），即约 0.073 日/分钟。声望每胜 +2.2，20→50 需约 14 场、每场含 1–2 日行程 ≈ 15–25 分钟——阶段① 的时间量级是数小时 soak，不是十几分钟一局；这是行程时间成本，不是挂起（同期进程 6 秒吃 23 秒 CPU、`agent-live-status.json` 持续更新、代理仍在 issue `move`）。
实测（2026-11-30 `TestResults/20261130-184832`）：父循环在 `native-visible-hostile-bandit-interrupted-settlement-move` 后冻结，读到的 Native 状态是 `MapState` + `timeControlMode=FastForwardStop` + `isMoving=true` + 回合目标仍在——即 Host 停表后没有恢复，而 mod 的 `ChronicleAgentTravelPace.Tick` 在 `FastForwardStop` 下不推快进（约定 7.802），`StopFastForward` 因 `_fastForward=false` 直接返回、也不会清掉这个停表标记，于是日期不动、派系不动、观察窗口空等（mod 日志停在 10:51:09Z）。下一步：租约到期且无 modal/遭遇时，mod 应把遗留的 `FastForwardStop` 恢复为 `StoppablePlay` 再重算快进。
零模型交易探针事实（`TestResults/_tmp/probe-trade-settle.ps1`，存档 ChronicleW7P-manual-20261101-eyc-complete，2026-11-30）：`tradeOptions` 的 `data.playerGold` 是主角真实金币（2277），粮的 `inventoryLogicUnitPrice` 为 12；draft（`trade`）已经会让 `party.food` 上涨（12.5→17.5）但金币不动；`tradeConfirm` 返回 **completed** 并带完整后置条件（playerCount 5→10、marketCount 268→263、playerGold 2277→2217），确认后 state 自己回到 `MapState`+城镇菜单、背包界面关闭；随后的 `tradeCancelChanges` 被拒（没有可取消的草稿），不影响结果。结论：小额成交是同步可验的，`accepted` 只出现在大额/被环境影响时；买多少必须用这个 `playerGold` 与单一报价的单位价相除取整。
契约 7.846 事实：判据自测已进 CI（`agenthost-build.yml` 构建后跑 `--provider-self-test`，失败即红），此前只在本地手动跑。
契约 7.845 事实：`--provider-self-test` 曾长期红着（CI 无该步骤）：已修 `PurchaseCap` 多扣一单位、买入金额候选断言、`IsSafeObjectiveRouteUnavailable` 里 partySize 遮蔽导致整套安全停机码失效、追击夹具缺 `healthyMemberCount`；现绿（486 场景，退出码 0）。
契约 7.844 事实（推翻 7.843 的一半）：城镇菜单实测含 `town_arena`（`TestResults/20261201-050112`，`town_ES3` 16 项、`hasArenaEntry=true`，由交易切片 `menuSelect` 分支的 `town-menu-options` 诊断记录）。缺口是没人去点它：锦标赛切片要求 `gameState==MissionState`+`tournament.available`，父循环不发 `menuSelect{town_arena}`。下一步：金币低于阈值且停在城镇时开竞技场、交给现有切片、结束回原菜单。
契约 7.843 事实：锦标赛切片只在 `MissionState` 且有可用锦标赛时才有动作目录（AgentHostTournamentLoop.cs:197-205），EYC 没有“进城→竞技场”入口，因此竞技场奖金暂不可作为收入来源。
契约 7.842 事实：供给实花 310 金（12 份×26，1000→690），募兵约 68 金/人吃掉 680，金币落到 10；补粮预算限制为钱包 35%（饥荒除外）。结论：10→20 人还需约 680 金，当前无战斗外收入。
契约 7.841 事实：敌≤8 且我方≥敌时也算可打（Host `SmallBandFightThreshold` 与 provider 同规则），解开“找不到可打目标→永不升级”的死结。自测 ALL PASS；真机 20261201-043208 队伍 10 人。未验证：是否真打到小股土匪并获胜。
契约 7.840 事实：确定性 provider 的 `Test-ShouldAttack` 改为 `members+1 >= 1.5*enemy+2`（与 Host 3:2 一致），自测 ALL PASS；真机 20261201-042606 队伍 10 人。未验证：强制遭遇是否改选离开。
契约 7.839 事实：狩猎窗口遇可见土匪且无一支可打（3:2）时立即返回 `hunt-blocked-by-stronger-bandit`（trace `renown-hunt-blocked-by-stronger-bandit`），并列入 renown/partySize 安全集合。真机 20261201-042150 供给成交。未验证：交回与绕行链路。
契约 7.838 事实：移动被可见土匪打断且该土匪不可追击时，父循环直接 `TryDisengageFromVisibleBanditAsync` 绕行（trace `native-bandit-avoided-move`/`native-bandit-avoid-unavailable`）而非等待。真机 20261201-041126 正常推进但该分支未触发。
契约 7.837 事实：1:1 对等开打让十人新兵队打到只剩 1 人（20261201-040129 battle-and-captivity-resolved）；判据改为 3:2（own≥1.5×enemy）。真机 20261201-040714 队伍 10 人，未发生战斗。
契约 7.836 事实：追击子流程墙钟 4→8 分钟；追击未完成时把可见土匪 id 记入 `abandonedBanditIds`（`HasPursuableVisibleHostileBandit` 过滤，trace 带 abandonedBanditCount），`FirstVisibleHostileBanditId` 取 id。真机 20261201-040129 供给与同伴正常。未验证：8 分钟内是否打出战斗。
契约 7.835 事实：追击判据由 4:3 优势改为 1:1（`BanditFightAdvantageNumerator/Denominator`=1/1），因为 4:3 让十人队无仗可打。真机 20261201-034944 供给成交、同伴推进，未发生战斗。
契约 7.834 事实：同伴导航对同一 heroId+AgentIndex 连发 6 次即排除并重新规划（`MaxCompanionNavigationRepeats`、trace `companion-navigation-repeat-excluded`）。真机 20261201-034529 中 companions 在 53 决策内完成，不再空走。
契约 7.833 事实：`context.encounteredPartyMembers`（遭遇队伍健康人数，无遭遇 -1）由 mod 发布；确定性 provider 的 `Test-ShouldAttack` 在 nearby 缺该队伍时回退读它。自测 ALL PASS，mod 编译通过；真机 20261201-033840 供给成交。未验证：遭遇战是否据此避战。
契约 7.832 事实：20261201-032432 里十人队被二十人匪帮团灭（9 人全灭、金币 10、食物 7.95）；`IsWinnableBanditTarget` 改为要求 ownHealthy*3 >= enemyHealthy*4（`BanditFightAdvantageNumerator/Denominator`）。真机 20261201-032909 队伍回到 10 人但尚未打，判据未实战触发。
契约 7.831 事实：MinimumPartyFoodDays 5→8，与 RecruitmentFoodFloorDays 对齐，消除不能募兵也不补粮的死锁。真机 20261201-032432：供给成交、食物 13.95 天、队伍 1→10。未验证：金币 10 下的可持续性。
契约 7.830 事实：`mod/AgentProtocol.cs` 在分发前写 `agent-protocol-command-start|action=…|commandId=…`；冻结时 mod 日志最后一行即挂住的动作。真机已看到连续心跳行。
契约 7.829 事实：成长步骤所有原生调用带 25 秒上限（超时记 hero-growth-native-timeout），换装在遭遇/询问/牢狱态直接跳过；起因是 20261201-025959 卡死在 issuing one Native action。真机 20261201-030535 供给照常成交并继续推进。未验证：具体挂住的调用。
契约 7.828 事实：`tradeConfirm` 的 accepted 回执没有计数，所以 `acceptedSettlementUnverified` 恒为 true，结算观测写入 `claimedGoldInverse`。真机 20261201-025959：供应 completed，金币 1000→690（12 份×26），食物 13.95 天，无 commit-unverified。
契约 7.827 事实：交易确认被原生询问挡住时，`AgentHostTownTradeLoop` 先用 `respondInquiry{token, choice:affirmative}` 回答（trace `town-trade-confirm-inquiry-answered`）再等结算；`TownTradeActions` 已含 `respondInquiry`。真机 20261201-025433：金币 510→10、食物 1.95→13.95 天、人数 2→10——买入首次真正成交。遗留：单次 `town-trade-native-commit-unverified`。
契约 7.826 事实：追击目录只放行 healthyMemberCount <= 我方健康人数*2 的土匪（MaxBanditStrengthRatio / IsWinnableBanditTarget），未实战触发。当前最大拦路石：供应买入恒 one-native-buy-accepted-settlement-deferred-to-caller、金币不动，父循环被 recruitment-food-floor-kept-for-provisions 打回原地，renown/战斗/成长都够不到。夹具 ChronicleEycDev-opening-20261126 金币实测 1000（probe-trade-inquiry.ps1），此前 0 金读数作废。
契约 7.825 事实：面板成长行含 `换装 +N`（`progress.growth.gearEquipped`），未验证可读性。存档金币实测：saveauto1/2/3 与 EYC 开局夹具 `state.economy.gold` 均为 0（1000 金要剧情推进后才到手）；saveauto3 散装装备（鞋 111/头巾 138/布衣 98）均劣于已穿。
契约 7.824 事实：装备提交回路真机打通——`inventoryOpen → heroEquipmentOptions → unequipHeroItem → inventoryConfirm` 后槽位变空，再 `equipHeroItem → inventoryConfirm` 后重读槽位仍是同一件（saveauto3，槽 0 小圆盾 v969）。市场装备类报价的 `nativeTooltipType` 词表为 Weapon/Shield/HeadArmor/Cape/BodyArmor/HandArmor/LegArmor/HorseHarness/Animal，货物为 Goods；saveauto3 与开局夹具读数 playerGold=0，未发起购买。
契约 7.823 事实：`rightItems[].itemType` 是 SPItemVM 界面枚举、`equipmentSlots[].itemTypeValue` 是 `ItemObject.ItemTypeEnum`，两者不可比；`AppendItem` 另发 `itemObjectTypeValue`，Host 换装比较改用它。真机 saveauto3 槽位类型读数为 8/2/4/15/16/24/1/25，背包读数当次为空。未验证：真实换装提交。
契约 7.822 事实：装备现在有可比数值——`heroEquipmentOptions` 的 `rightItems[]` 带 `itemValue`、`equipmentSlots[]` 带 `itemValue`/`itemTypeValue`；Host 成长步骤会开背包换最多 2 件（回执 `gearEquipped`），`ValidateCampaignAction` 放行 `inventoryOpen/heroEquipmentOptions/equipHeroItem/inventoryConfirm/inventoryCancel`。真机 probe-gear 读出各槽价值（盾 969、剑 1304、皮甲 494…）且 saveauto2 无散装候选；20261201-014223 成长回执 gearEquipped=0 且未打断循环。未验证：真实换装提交。
契约 7.821 事实：`AgentHostGrowthRecord` 保存最近成长回执 → `AgentHostLiveStatus.progress.growth` → 面板 `GrowthLine` 渲染【成长】等级/专精/属性/Perk/升兵；真机 agent-live-status.json 已含 growth 对象。未验证：面板实际渲染（未抓帧）。
契约 7.820 事实：成长步骤还会从 `partyUpgradeOptions` 挑可负担的 `upgradeTroop`（上限 3，回执 `troopsUpgraded`）；`ValidateCampaignAction` 放行 `partyUpgradeOptions`/`upgradeTroop`。真机 20261201-011754 报 troopsUpgraded=0（开局无可升级兵种）。未验证：真实升级路径。
契约 7.819 事实：父 EYC 循环在分派目标前跑 `RunHeroGrowthIfDueAsync`（属性点→专精点→Perk，上限 4/8/4，失败只记 rejection），进度事件 `hero-growth-applied`；真机 20261201-011141 首圈 focusSpent=1 focusRemaining=0 即生效。未验证：属性点与 Perk 分支（夹具 0 属性点、无可用 Perk）。
契约 7.818 事实：主角成长原生面首次完整——`spendHeroAttribute`（`HeroDeveloper.AddAttribute(attribute,1)`，回执要求属性值 +1 且点数 -1）与 `selectPerk`（`HeroDeveloper.AddPerk(perk)`，验证 `GetPerkValue`）在 mod 落地并在 CLI 暴露；真机 `saveauto2` 上 `spendSkillFocus Athletics×1` 提交成功（focus 2→3、unspentFocus 1→0、learningRate 4.75→6），`spendHeroAttribute` 在 0 属性点时被拒。未验证：selectPerk 无可用 perk 夹具、属性点提交路径；Host 尚未有任何成长子流程。
契约 7.817 事实：供应 `maxSpendGold = gold - floor`（floor 80，粮 <2 天时 40），买粮不动用最后行动能力；招募在 `party.food < 8 天` 时直接返回 `recruitment-food-floor-kept-for-provisions`（`RecruitmentFoodFloorDays = 8`），因为 15–16 人 10 天需 ~195 金而当时只有 68 金（20261130-234317/235830）。
契约 7.816 事实：`party.food` 是**剩余天数**（`party.foodInventory` 才是份数，`party.foodChange` 是日耗；20261130-233905 实测 1.95 天 / 1 份 / -0.05 每天）；供应目标份数改为 `ceil(10 天 × 人数 × 0.05)`，观察补 `partyFoodInventory`。真机 20261130-234444：16 人买到 6 份后 food 升到 6.2 天（此前恒为 0.2/-0.95）。
契约 7.815 事实：`AgentOwnsInputForPace` 增加 `HasLiveHostSession()`（`agent-live-status.json` 或 `agent-pace.json` 在 90 秒内被写过即为真），因为 20261130-231118 里 Host 活着却 `hostOwnsInput=False`，快进从不生效、地图 1 倍速爬行。
契约 7.814 事实：EYC 供应请求带 `requireFood: true`，交易切片的报价过滤要求 `isFood`（此前只按 `nativeTooltipType == Goods` 过滤，买回黏土/兽皮，金币逆差照样验证）。同时待查：`party.food` 与 `party.TotalFoodAtInventory` 语义不一致——20261130-225540/231118 里多次 `gold-inverse-verified` 成交后 `party.food` 仍为 -1 / 0.2。
契约 7.813 事实：供应请求带 `maxSpendGold = floor(gold*0.5)`（父级），`PurchaseCap` 的一个单位余量只在 `rawAffordable >= 2` 时保留（否则小额钱包算出 0 份，报 `town-trade-no-safe-native-action`，20261130-223756 gold 75/food 0.2；saveauto2 曾出现 gold 2/food -1.25）。
契约 7.812 事实：`AgentHostTownTradeLoop.PurchaseCap` 用 `max(inventoryLogicUnitPrice, nativeItemCost)` 作单价并可负担份数减一（`playerGold / unitPrice - 1`），因为 20261130-220153 里 20 份×25.5 的报价被 Native 判为超过 510 金；修后 `town-trade-quote-rejected-detail` 计数为 0（20261130-220820）。
契约 7.811 事实：集市报价的可用金币优先取交易屏回执的 `playerGold`（= `Hero.MainHero.Gold`），因为集市打开时 Campaign state 的 `economy.gold` 滞后；交易目录只发布“上限最大的那个商品 + 它自己的上限”这一组，避免“第一个商品 + 全局最大数量”拼出的越额报价（20261130-205906 的 `The Native Trade quote exceeds MainHero's current Gold`）。
契约 7.810 事实：EYC 父循环在分派任何子流程前清掉遗留界面——`InventoryState`/`inventoryScreen` 用 `CloseTradeInventoryAsync`（依序 `tradeCancelChanges`/`tradeCancel`/`inventoryDone`），菜单用 `menuOptions`/`availableMenuOptions` 中 `isLeave` 或 id 以 `leave` 结尾的项，成功则记 `native-stray-inventory-screen-closed`/`native-stray-menu-left` 并 continue。起因 TestResults/20261130-203916：gold-sale 在集市界面失败后界面留在原地，之后每个子流程都拒绝该状态，父循环空转 15 分钟。
契约 7.809 事实：`ChronicleAgentTravelPace.Tick` 在 `FastForwardStop` + 无 `TimeControlModeLock` + 无遭遇/询问 + 不在定居点 + Host 租约到期时，把模式恢复成 `StoppablePlay` 并记 `agent-travel-pace|resume-from-fast-forward-stop|moving=`；此前的 `StopFastForward` 只撤销自己设过的快进，留下别人写的停表请求会无限持续（TestResults/20261130-184832 里 isMoving=true 而日期不动）。
契约 7.808 事实：父 EYC 循环每圈开头先解决 `context.inquiryOpen`（`AgentHostNativeInquiryResolution` + trace `native-inquiry-resolution-preflight`）再分派子流程——原来只在子流程失败后才处理，导致 20261130-181605 里“供应→同伴被打断”每六秒循环一次；集市界面关闭改为 `AgentHostTownTradeLoop.CloseTradeInventoryAsync` 依序试 `tradeCancelChanges`/`tradeCancel`/`inventoryDone` 并返回真正 completed 的动作名（三种拒绝理由互斥：有 pending draft / 无 pending draft / 非 Loot 背包）。
契约 7.807 事实：补给买粮一次买满——确定性 provider 对 `Amount` 取列出候选的最大值（cap 由库存/金币/`maxPurchaseUnits` 限定，返回必须 `[int]`，否则 `20.0` 会撞 `town-trade-model-action-invalid`）；`tradeConfirm` 买满仓时 Native 回 `accepted`（跨帧结算），`AgentHostTownTradeLoop.WaitForAcceptedTradeSettlementAsync` 有界读 state 直到金币逆差精确等于报价 `nativeTransactionAmount` 且日/钟不变，再由 `VerifySettledBuyFromState` 只校验金币逆差与日/钟不动（不伪造 playerCount/marketCount）。
契约 7.807 补给储备条件化事实：7.803 的 `MinimumGoldReserveForProvisions` 原本无条件生效，令 `--provider-self-test` 自 7.803 起连红（招募夹具金币 25/100 < 120 → 目录为空 → `recruitCatalog[0]` 越界）。现改为只有 `party.food < ProvisionsReserveFoodDays(5)` 时才把 `provisionsReserveGold=120` 写进 objective，`BuildRecruitmentActionCatalog` 与 `BuildRecruitmentOffersObservation` 同用该值判定“可负担”；粮食充足时金币可全部用于募兵。自测 `establish-clan-recruitment-reserve-held-gold-is-not-spendable` 守住反向行为。
契约 7.806 事实：同伴腿新增交互上限 `MaxInteractAttemptsWithoutConversation = 3`（`agenthost/AgentHostEstablishClanCompanionLoop.cs` 的 `interactAttemptsWithoutConversation` 字典）：同一角色连续三次 `missionInteract` 都没打开会话，就把该 `heroId` 加入 `excludedHeroes` 并记 `companion-interact-without-conversation-excluded`；会话打开处清零计数。起因是 TestResults/20261130-161944 里 416 个原生动作有 404 个耗在同一次死循环（navigate 192 / interact 186），整轮以 `companion-decision-budget-exhausted` 结束。
契约 7.805 事实：EYC 的 PartySize 目标 25 高于开局 Native 容量 20，而容量要靠 clanTier 1 提升、tier 1 要 50 声望——声望未到 50 前这条腿不可能完成。确定性 provider 的 planner 现在读 `state.party.members/sizeLimit` 与 `state.economy.renown` / `state.identity.nextTierRequiredRenown`，当 `members >= sizeLimit && renown < nextTierRequiredRenown` 时把 `partySize` 移出候选（自测 `objective-planner-skips-party-size-capped-by-clan-tier`）。真机 TestResults/20261130-163029：开局集市买粮→companions 完成→partySize 被补给储备挡下→规划器改选 renown 并打赢一场（声望 20→22.326）。
契约 7.804 事实：EYC 主循环在 `party.food < 5`、`economy.gold >= 60` 且处于干净地图（MapState、无遭遇/询问/Esc/被俘）时，委派 `AgentHostTownTradeLoop`（`maxPurchaseUnits=20`）买当前报价的 OtherInventory Goods 并核对金币逆差，记 `partyProvisioning` 子流程与 `party-provisioning-attempt`/`-food-increased`/`-no-food-progress` trace；上限 `MaxProvisioningAttempts=6`；复用已验收的城镇交易切片而不另写买粮通路；阈值取 5 天口粮（夹具开局约 1 天）。真机 TestResults/20261130-161345：`partyProvisioning completed one-native-buy-otherinventory-goods-and-gold-inverse-verified`（6 动作/13 决策）。未解：金币仍靠卖战利品，声望 20/50。；供应结束后做有界屏幕收尾（inventoryScreen→inventoryDone、菜单→menuSelect leave，最多 3 步，trace `party-provisioning-screen-closed`），因为 TestResults/20261130-161345 里供应链停在集市界面导致下一子流程 `campaign-map-unavailable` 整轮失败。
契约 7.803 事实：招募腿新增补给储备 `MinimumGoldReserveForProvisions = 120`（招聘目录按“成本 ≤ 金 − 储备”过滤，`recruitAll` 用同一 `spendableGold`）；金跌破储备且 PartySize 未达成时以 `recruitment-gold-reserve-kept-for-provisions` 结束并记 `party-size-blocked-by-provisions-reserve`。`IsSafeObjectiveRouteUnavailable` 的 partySize/companions 集合补入 `recruitment-gold-reserve-kept-for-provisions` 与 `native-visible-hostile-bandit-interrupted-settlement-move`（后者是 TestResults/20261130-151949 整轮猝死的原因：追击与脱离已跑过，父循环仍把同一次打断当致命失败）。EYC 编排预算 160→400（TestResults/_tmp/run-deterministic-eyc.ps1）。真机 TestResults/20261130-153951：储备线生效后父循环改走 Gold 腿并完成一次原生卖出（`gold completed one-native-sale-and-journal-gold-increase-verified`），renown 22.295。未解：Gold 目标 2000、声望 22/50；下一步需要集市买粮补给，储备线只能防崩盘。
契约 7.802 事实：`Stop` 与 `FastForwardStop` 都表示“时钟已停”——`ShouldPauseForVisibleHostileDecision` 只认 `Stop`，导致一次成功暂停后每轮再 pause 并 `continue`，决策数不增长形成活锁（TestResults/20261130-145238 信箱只剩 pause/state 往返）；mod `ChronicleAgentTravelPace` 同样在 `FastForwardStop` 下不再推 `StoppableFastForward`。同轮 EYC 父循环在被抓后委派 `AgentHostCaptivityRecoveryLoop`（`planObjectiveAfterRecovery:false`），trace `incident-bandit-captivity-recovered`/`-incomplete`，客户端不支持时 `incident-bandit-captivity-client-unavailable` 明确失败。真机 TestResults/20261130-150533（160 决策/231 动作）hideout 路线首次打赢：两次 `incidentBanditPursuitSimulation completed battle-and-captivity-resolved-and-verified`，renown 20→22.032→23.259；整轮以 `recruitment-decision-budget-exhausted` 结束（renown 23 时又想扩员，容量仍被 `party-capacity-blocked-until-renown` 挡住，需 50 声望升 clanTier 1）。未解：声望 23/50，扩员与声望顺序未收敛。
契约 7.801 事实：renown 的死结被三条零模型探针拆开——`mapPartyTargets` 恒 0（`Party.IsVisible` 过滤，地图真没有可见队伍）、城镇竞技场当场回复"短期内不会有任何比赛"、`move` 到 hideout 被 `hostile settlement rejected by safe movement policy` 拒绝。新增 mod 动作 `attackHideout{settlementId}`（与 `HandleMove` 共用 `MoveToSettlementTarget`，只有 `IsHideout` 的敌对定居点放行）；零模型 `TestResults/_tmp/hideout-assault` 证明它能走 1.1 天抵达并触发 `encounter_meeting` + `looters_380` 会话。Host `AgentHostBattleSimulationLoop` 的 renown 狩猎在全图 `mapSettlementTargets` 里优先选 hideout（`ChooseHideoutAssaultTarget`/`IsHideoutTarget`），目录发 `attackHideout`；白名单三处（`AgentHostCampaignLoop.BattleSimulationActions`、`NativeMailboxClient.BattleSimulationActions`、`ValidateBattleSimulationAction`）同步，自测 `battle-loop-renown-hunt-prefers-a-visible-hideout-and-attacks-it`。同轮修 pause 校验：回执 `data.rawModeAfter=FastForwardStop` 而 `data.effectiveModeAfter=Stop` 且战役日未动，旧判据只看原始模式名把成功的暂停判成 `visible-hostile-native-pause-unverified`（TestResults/20261130-142307），现同时接受 effectiveModeAfter=Stop / 原始 Stop / FastForwardStop 且 day 未动。真机 TestResults/20261130-143340：hideout 路线首次真的开战，`playerOutcome=captured`（队伍 14 人、金 0，饿到掉人后打输被抓）。未解：赢一场要先恢复补给与兵力，抓后的 captivity 路线未接入 hideout 战斗。
契约 7.800 事实：旅行快进取代猜测式视野守卫，改为 **Host 显式租约**。`IAgentHostBattleSimulationNativeClient.SetTravelPaceLease(bool)`（默认实现，避免四个 Fake 客户端 CS0535）；`NativeMailboxClient` 往协议根原子写 `agent-pace.json` = `{allow, utc, untilUtc}`，`allow=false` 时 `untilUtc=now+60s`（自带过期）；`AgentHostBattleSimulationLoop.RunAsync` 入口写一次 false、**每轮决策重写**、`ShouldPauseForVisibleHostileDecision` 分支再写一次。mod `ChronicleAgentTravelPace` 删掉 `hostileInSight`/`latched` 猜测字段，`HostWantsStoppedWindow()` 读租约（`CHRONICLE_HARNESS_TEMP` 优先，否则 `ChronicleAgentControlChannel.ProtocolRoot()`），命中即退回 StoppablePlay 并写 `reason=host-lease`。真机 TestResults/20261130-125303：15 分钟推进 2.26 天（约 6 倍于 7.798 前基线 0.025 天/分钟），`hostileInSight=True` 诊断消失。零模型探针事实：夹具当时 `mapPartyTargets`=0（`Party.IsVisible` 过滤，地图上真没可见队伍，renown 腿 40 窗口 visibleHostileBanditCount=0 属实）；城镇 `town_arena` 菜单的 `join_tournament` 点击后菜单不变（`tournament.available=false|No active Native MissionState`），`town_enter_arena` 场内 ArenaMaster 首句仅 `arena_intro_2`，报名选项需先 Continue 开场白。未解：renown 无目标可打、partySize 卡 20/25、gold 0。
契约 7.799 事实：追击子流程以 native-encounter-left-no-battle / passive-wait-limit / host-stop-requested / native-action-result-ambiguous 结束时，EYC 父循环做一次有界脱离（mapSettlementTargets → 最近安全城镇/村庄且非被截断目标 → move{settlementId} → 新状态确认 partyIsMoving），上限 MaxBanditDisengageAttempts=2，trace native-bandit-disengage-move / native-bandit-disengage-unavailable；脱离尽力而为，异常只返回未移动（信箱 move 参数名必须是小写 settlementId）。真机 TestResults/20261130-103135 首次出现 incidentBanditPursuitSimulation completed a=8，随后 partySize 推进到 party-capacity-blocked-until-renown。未解：队伍 1 人时 provider 拒绝开战，renown 腿仍无法产出胜利。

契约 7.798 事实：新增 `mod/ChronicleAgentTravelPace.cs` —— Host 掌输入且队伍移动、非定居点、无遭遇/询问、时钟未锁、视野 35% 内无敌对队伍时把时间控制推到 StoppableFastForward，否则退回 StoppablePlay；观察到外部 Stop 时锁存到该移动目标结束（否则产生 visible-hostile-native-pause-unverified）；视野半径 max(6, SeeingRange*0.35)。真机日志证据 agent-travel-pace|fastForward=true 多次出现。追击链路：父循环把可见土匪 id 作为 visibleHostilePartyId 传给战斗子流程并种入 observedTargets；确定性 provider 只读动作与推进动作都优先于 observeAgain（自测 sole-native-read-beats-observe / sole-pursuit-outranks-observe / passive-observe-survives-without-a-read）；战斗子流程被动等待上限 8（battle-passive-wait-limit）。未解：土匪打断→遭遇被放弃→重规划→再打断的抖动环（队伍 1 人时 provider 按打不过不打拒绝开战）。

契约 7.797 事实：面板重做——Host `AgentHostLiveStatus` 新增 `progress.objectives`（EYC 四腿 current/target/met）、`progress.recent`（最近 6 步环形缓冲，含 placeName）、`placeName` 用 observation 地名解析 SettlementId；mod `AgentStatusPanel` 折叠态三行（任务/正在做/按键）、展开态分区（目标/正在做/这一步/为什么/最近/操作/环境/用量）、`需要你` 置顶、`【为什么】` 去重复前缀、动词与菜单选项中文化；新增 `P` 暂停（写 agent-control.json reason=player-pause，Host 在下一个原生动作前生效）并加入 Harness 输入锁白名单。真机抓帧 crop16/17/18。未做：可编辑计划、逐步批准、里程碑（结果）事件流。

契约 7.796 事实：确定性 provider 的只读查询优先于 passive observeAgain（$readActions 集合：mapPartyTargets/mapSettlementTargets/missionSceneAgents/recruitOptions/tradeOptions/prisonerRecruitmentOptions/partyUpgradeOptions/questDetails/tournamentOptions；自测 sole-native-read-beats-observe 与 passive-observe-survives-without-a-read）；BattleSimulationLoop 在 menuId 为 town/village 且未查询过时把 mapPartyTargets 放进目录（此前只能离开再旅行，renown 腿在两城间来回跳）；companion candidateHeroes 增加 nativeConversationActionAvailable/isInteractable；追击尝试写 visible-bandit-pursuit-attempt。真机 TestResults/20261130-062940（160 决策/103 动作）首次达成 companions（journalObjectiveSnapshot.companions.current=1, met=true），gold 1000→510，终态 incident-bandit-battle-failed。未解：追击/遭遇战斗子流程仍失败；强盗打断定居点移动后父循环进入 observeAgain{10} 等待循环烧预算。

契约 7.795 事实：城镇交易切片（#143）拿到第一条通过的真机收据 TestResults/20261130-052724-deterministic-towntrade-eval-ChronicleEycDev-opening-20261126（确定性 provider、Passed=true、11 决策/6 动作/1 次原生买入 grain×1 25 金、交易瞬间 campaignDay 不变、视觉覆盖 1.0）；验收脚本修两处：补 -TownTradeFromStoryMode 专属断言块（原落进 arrival 判定，要求 move+自然时间推进，与该切片互斥），把提供者来源断言从不可能的 harness-mcm-profile-fixture 改为"接受 harness-mcm-profile-fixture 或 mcm-start-request 且 ModelId 等于本次 harness 配置模型"（visual-capture 下 mod 发送的是 harness 播种的 MCM 起始配置，历史收据一律 mcm-start-request）。未决：gold sale / autonomy / captivity / planner / battle 五个分支仍用旧标签断言，属同类缺陷未修。

契约 7.794 事实：可见土匪追击子流程有 4 分钟墙钟上限（`MaxVisibleBanditPursuitWallClock`），超时写 `visible-bandit-pursuit-wall-clock-exceeded` 并重规划；`NativeMailboxClient.SendAsync` 对超过 20 秒的原生命令在协议根写 `native-slow-commands.jsonl`（action/status/elapsedSeconds/processId，超时记 status=timeout）。起因：`TestResults/20261129-223320` 的 iteration 58（14:35:58Z）与 59（18:06:16Z）之间 2h30m 无任何事件，`incidentBanditPursuitSimulation` 以 actionsExecuted=0 结束。

契约 7.793 事实：面板把 Host 英文阶段翻译成中文（`DescribePhase`）、"这一步"渲染成动作+参数（`DescribeDecision`）、正文改用 400 字符上限并自动换行、卡片 600→760；记忆新增 `verified` 判据（`termination.goalVerified` 或 reason 以 `-verified` 结尾），`Aggregate` 分开统计 completed 与 verified；`Test-AgentHostCampaignLoopEvaluation.ps1` 补 `-TownTradeFromStoryMode` 验收分支（原先落在 arrival 判定里，要求 move+自然时间推进，与该切片"交易瞬间不动时钟"的设计互斥，永远不可能 Passed）。

契约 7.792 事实：`agenthost/AgentHostExperience.cs` 落地经验记忆第一层——`agent-experience.jsonl` 只写"真的执行过原生动作"的子流程（`actionsExecuted > 0`），`situationKey = objective|gameState|menu` 且容忍三种状态形状；`Aggregate`/`BuildPlannerLines` 输出 600 字符预算内的聚合句；根目录优先级 `CHRONICLE_EXPERIENCE_ROOT` > `CHRONICLE_HARNESS_TEMP` > 持久 AgentRuns。记录点在 harness 门禁之前（交互轮也记忆），规划器请求新增 `observation.state.pastExperience`。真机证据 TestResults/20261130-033954 里生成 `townTrade|completed|actions=10|decisions=11` 的一行。

契约 7.791 事实：mod 构建此前只输出 DLL，`module/**` 从未同步到游戏模块目录，所以改 `GUI/Prefabs/ChronicleAgentStatus.xml` 对真机零效果；csproj 新增 `SyncChronicleModuleResources`（AfterTargets=Build，SkipUnchangedFiles）后 prefab 才真正生效。面板正文改单文本卡片（600 宽、行距 9、标签固定缩进），并删掉金币/队伍/战役日这类原生 UI 已显示的信息。

契约 7.790 真机证据（Harness 输入锁开启下）：`harnessOpenMapEscapeMenu` 后 `agent-control.json` 变 `{"hold":true,"reason":"escape-menu"}`、`escapeMenuOpen=True`；状态面板打出 `agent-status-panel-ready` 与 `agent-status-panel-auto-shown`。未验证：`Input.PressKey` 在本构建不让 `Input.IsKeyDown/IsKeyPressed` 变真，所以 K/F 的物理按键路径没有自动化证据。

契约 7.790 事实：玩家保命键在 Harness 运行中也生效——`PlayerInputWhitelist` 补 `K`、`F`；`PollFailsafeTakeoverKey()` 用 K 边沿切换 `_playerTakeover` 并写 `player-takeover` hold；`SyncControlHold` 不再对 Harness 早退，ESC 菜单期间写 `escape-menu` hold；状态面板 `OpenKeys` 加 `F`。hold 的消费方是 `agenthost/AgentHostControlHold.WaitWhileHeldAsync`，它在每个非 `state` 原生动作前轮询 `agent-control.json`，所以暂停发生在"下一个动作之前"，`state` 读取与面板刷新不受影响。

契约 7.789 补充事实：可见但没有遭遇的 bandit 现在会被父循环先追后打——`HasVisibleHostileBandit` 只认 `state.nearbyParties` 里 `hostile=true && type=bandit` 的行，子流程失败码等于 `native-visible-hostile-bandit-interrupted-settlement-move` 时父循环直接跑 `AgentHostBattleSimulationLoop`（`incidentBanditPursuitSimulation`，上限 `MaxBanditPursuitSimulations=6`，完成才重规划）；battle simulation 作用域补 `mapSettlementTargets`（零参数）。真机证据：TestResults/20261129-184528 里 198 个事件、8 条 partySize 腿各 4~36 个动作、零场战斗，全部耗在"重规划-再 move-再被打断"；TestResults/20261129-191128 的 renown 腿则因 `mapSettlementTargets` 不在作用域而 3 个动作即 `battle-simulation-loop-failed`。

契约 7.789 事实：Renown hunt 的目标选取加了两个状态化约束（`ChooseHuntSettlementId(state, searched, excludeSettlementId)`）——(1) 跳过 `distance < 3`（`MinimumHuntTravelDistance`）的定居点，因为队伍站在城里或城门口时该城距离≈0，目标选它只会立刻重新进入同一城菜单；(2) 跳过本次子流程上一个狩猎目标（`lastHuntSettlementId`）。真机证据（TestResults/20261129-175637）显示加约束前每次 renown 子流程都只走 4 个动作就 `no-safe-action`：`menuSelect{town_leave}` → `move{SettlementId: town_EW2}` → 又回到 town_EW2 菜单，`campaignDay` 恒 91078.375。新增自测 `battle-loop-self-test-renown-hunt-settlement-rotation` 覆盖距离门槛、排除刚离开的城、以及全搜过后重扫仍不会选回原城。

契约 7.788 补充事实：零模型探针实测一场胜利战斗的声望增量——`pursue chronicle_harness_looters` → 遭遇 → `str_order_attack` → `battleSkip`（`AttackerVictory`、`playerRetreated=false`、队伍 25→23）→ `battleFinish` 后 renown 76.146→78.31，即 **+2.164**（存档 ChronicleW7P-manual-20261101-eyc-complete）。600 决策长跑 TestResults/20261129-085227 里 companions 用 195 决策/380 动作完成、gold 完成一次卖出、renown 两腿各 50 动作却 20→20 未打战斗，逐决策序列显示 `menuSelect{town_leave}`→`move{town_EW2}` 循环 25 次、campaignDay 恒 91078.375、`town_leave` 步 `encounterActive=true/encounteredPartyId=town_EW2`——队伍被"与定居点的 encounter"卡在城门口。下一步：hunt 目标排除刚离开的城；并查清离开定居点菜单后 encounter 是否真正结束。

契约 7.788 事实：Renown hunt 现在允许"定居点全搜过后重扫"（`huntSearchedSettlementIds.Clear()`）并以 `MaxHuntTravelLegs=24` 封顶，`MaxHuntWatchWindows` 12→40；`BuildControlCatalog(huntTravelActive)` 在前往狩猎定居点途中继续给 `observeAgain`，修掉此前"目录与控制同时为空→no-safe-action"；两个窗口既不推进 campaignDay 又没开始移动即判 `stalledWithoutClock` 并记录 `activeStateDisabledByUser`。进度日志新增 `renownBefore/renownAfter/renownDelta/playerOutcome/battleState` 与决策摘要的 `activeStateDisabledByUser/activeStateDisableHolder`。真机 TestResults/20261129-082901：companions completed（24 动作）、partySize 103/0 动作后 capacity-blocked、renown host-stop-requested 且 20→20、playerOutcome=unknown——这一轮没有赢得战斗，也没有加声望。

契约 7.787 事实（推翻 7.777/7.778/7.786 的根因判断）：`TaleWorlds.Core.GameStateManager.OnTick` 在 `ActiveStateDisabledByUser`（= `_activeStateDisableRequests.Count > 0`）时只发 `OnIdleTick`，所以 `MapState.OnTick`→`Campaign.RealTick`→`Campaign.Tick` 整条链不跑，表现为 `CampaignEvents.TickEvent` 恒 2、`campaignDay` 不动、队伍不动。真机持有者是 `GauntletSceneNotification`（Tutorial 后的 `FindingFirstBannerPieceSceneNotificationItem`）：`continueSceneNotification` 前 disabled=true、tick 996→996，之后 disabled=false、tick 996→1273。后续还依次是家族名 `StoryModeClanNameTextInquiry`、`bannerEditorDone`、`GauntletQueryManager` 询问，全清完地图才可计时。新增 `mod/ChronicleGameStateIdleGate.cs` 与 context 字段 `activeStateDisabledByUser`/`activeStateDisableHolder`。同轮 EYC 真机 TestResults/20261129-074345 首次在同一轮内出现自然旅行（settlement arrival 跨 2.25 天）与原生战斗（incidentBattleSimulation completed）；末态 gold 0/2000、partySize 16/25、renown 20/50、companions 1/1。

契约 7.786 补充（反编译证实）：`Campaign.IsMainPartyWaiting` 只是 `TickMapTime` 每帧按 `MobileParty.MainParty.ComputeIsWaiting()` 写入的 `_isMainPartyWaiting`（位置到点或 `DefaultBehavior==Hold` 即 true），不是冻结真因；`MapState.OnMapModeTick` 在 `GameStateManager.ActiveState==this` 时必调 `Campaign.RealTick(dt)`，诊断里 `activeState=MapState`、`isActive=True`、`atMenu=False` 全部满足。真机探针（probe-party-waiting）显示 move 后 `waiting=False`、`behavior=GoToSettlement`、`moveTarget=(472.46,267.85)`、`aiDisabled=False`，但 `campaignDay` 与坐标都不动 → 剩余怀疑收敛为“RealTick 未被调用或 realDt=0”。

契约 7.786 事实（收窄 7.777/7.778 的猜测）：空闲时 `Campaign.Current` 私有 `CurrentTickCount` 393→1271（12 秒）说明 tick 循环在跑；发出 `move` 后 15 秒内 760→760，tick 停住，`campaignDay` 与队伍位置不动。此刻 `campaignTimeControlMode=StoppablePlay`、`simplifiedTimeControlMode=Stop`、`isMainPartyWaiting=True`、`mainPartyWaitMembers=False`、`mainPartyDefaultBehavior=GoToSettlement`、`mainPartyIsMoving=False`、`TimeControlModeLock=False`。`moveToPoint`（MapState.ProcessTravel，GoToPoint）与 `move`（SettlementVisual.OnMapClick）结果完全相同，证明点击路径不是根因；下一轮要查的是 tick 循环里谁提前 return。

契约 7.785 事实：确定性 provider 的对话选择改为雇佣优先（`main_option_faction_hire` → `player_companion_hire_response_1` → `wanderer_meet_player_response2` → `player_companion_hire_response_2`，排在 `player_is_leaving_*` 之前），真机 TestResults/20261129-045105 里 Journal companions 首次由 0/1 达到 1/1。Renown 侧新增“旅行找敌”：无可见敌对队伍时 `ChooseHuntSettlementId` 选未搜索过的定居点并 `move`，随后 `AgentHostNativeMapMovementMonitor.WaitAsync(monitorVisibleBandits: true)` 被动观察（`MaxHuntWatchWindows=12`），trace `native-renown-hunt-travel(/-window)`；`NativeMailboxClient` 的 BattleSimulation 白名单加 `move`。未解决：mod 诊断 `agent-map-move-time-control before=Stop after=StoppablePlay mainPartyDefaultBehavior=GoToSettlement mainPartyMoving=False` 表明点击改模式正确，但 MainParty 保持 Hold、campaignDay 12 个窗口不动（TestResults/20261129-052137 三次旅行，tc 恒 Stop），renown 仍 20/50。同轮事实：雇佣+招募把 1000 金花到 0、队伍 20（sizeLimit=20），partySize 被 `party-capacity-blocked-until-renown` 挡住，招募子流程 133 决策耗在无可负担志愿者。Harness：`-MaxProviderDecisions` 上限 160→800 并可由评估脚本透传。

契约 7.784 事实：观察层已做到“永不杀死 state”——`CurOptions` null 按空数组、异常发布 optionReadError、`BuildMissionObservationJson` 整体 try/catch 降级为 mission.observationError 并写 mission-observation-failed；异常时先写 rejected 回执再抓帧。真机 TestResults/20261129-043305：decisions=161、actions=211，trace 含 native-tavern-entry-transition-confirmed / native-tavern-mission-startup-settle / native-mission-activity-ended / mission-conversation-native-action，整轮以 establish-clan-autonomy-budget-exhausted 结束；objectiveSnapshot 全程未动（gold 1000/2000、partySize 1/25、renown 20/50、companions 0/1），companions 子流程 companion-decision-budget-exhausted，另有 14 次 native-map-move-passive-observation。

契约 7.783 事实：Tavern 场景 `state` 失败的根因是 `ConversationManager.get_CurrentSentenceText()` 在首句出现前抛 NRE，打掉整个 state 响应（pid 568 堆栈，AgentObserver.cs:1015 → BuildSnapshotJson → WriteResponse），且失败路径先抓帧后写回执导致 Host 只见 `native-command-timeout`（rejectionWritten=False）。现已：句子读取单独 try/catch 并发布 conversationReadError、异常时先写 rejected 回执再抓帧、日志加 `rejectionWritten`/`stack`（≤700 字符）。实机复核未完成（复核运行被进程清理打断，TestResults/20261129-040141 campaign-parent-exited）。

契约 7.782 补充事实：战斗相机缓动方案经 Test-AgentBattleMissionFormationProbe -ProbeMainAgentNativeAiHandoff 验证通过（passed=true，cameraFacingYawErrorMaxRadians=0.017、阈值 0.2、alignmentIssue=false、expectedElevation=-0.2）。关键机制：引擎每帧用控制器 LookDirection 重建相机，必须每帧把控制器朝向同步为缓动后的角度，只写 CameraBearing 无效（实测误差 0.72/0.84 弧度）。

契约 7.782 事实：战斗相机每帧缓动（bearing 0.05 弧度/帧、elevation 0.03 弧度/帧），不再写控制器 LookDirection；`NativeThirdPersonBattleCameraElevation=-0.2`、近垂直阈值 `-0.35`。确定性 provider 目标选择改为最小缺口优先。`state` 遇 `native-command-timeout` 重试 4 次/间隔 2 秒（trace `native-state-timeout-retried`）；TestResults/20261129-030056 显示 Tavern 场景加载期间原生协议线程长时间不响应，重试仍会卡住。相机改动未在画面复核。

契约 7.781 事实：`IsStartUpLocationMission` 只把非会话场景的 StartUp 使命视为地点使命（conversation_scene_* 交回 ResolveMissionConversationAsync）；`NextEncounterClearedReplans(current, journalProgressChanged)` 在目标快照有进展时把遭遇打断预算重置为 0。真机 TestResults/20261129-022639：160 决策/177 动作，会话解决，最终 gold-sale-budget-exhausted；objectiveSnapshot gold 1011/2000、partySize 1/25、renown 20/50、companions 0/1，unavailableObjectiveIds 为空。

契约 7.780 事实（推翻 7.777/7.779）：城镇买入切片独立跑通——TestResults/20261129-015259 确定性 provider、真机、Passed=True FixtureUnchanged=True ProcessStopped=True，resultKind=town-trade-buy、decisions=11、actions=10、buyActionsExecuted=1；回执 town_ES3/grain/amount=1/25 金、玩家金 1000→975、商人金 47128→47153、市场 59→58、玩家物品 1→2；campaignDay 从 91077.375 自然推进到 91077.604355。切片自带训练场离场与 StoryMode 家庭名/BannerEditor 设置。`Campaign.IsMainPartyWaiting=true` 是部队空闲(Hold)的正常表述，不冻结世界时间；`town-trade-campaign-waiting` 门禁已移除。

契约 7.779 事实：城镇买入切片起始即判 `town-trade-campaign-waiting`——`context.campaignMainPartyWaiting=true` 且 `location.currentSettlementId` 与 `context.menuId` 皆空时立刻失败（TestResults/20261129-013040：decisions=1、actions=0），在定居点内的等待态不触发。`context` 新增发布 `campaignMainPartyWaiting`。

契约 7.778 事实（纠正 7.777）：冻结的真因是 `Campaign.IsMainPartyWaiting=true`——离开训练场并答完 tutorial-skip 后 `mainPartyAtSettlement=null`、`mainPartyWaitMembers=false`、`menuId=null`，但等待标志仍为真；此时把模式设为 UnstoppableFastForward 可保持而 `campaignDay` 不动（91077.375），`Campaign.Tick` 仍在跑，`mobilePartyDefaultBehavior=Hold`。对照：同一存档走 EYC 父循环可以真实移动部队（TestResults/20261129-012301，11 决策/18 动作，最终被可见强盗打断）。因此城镇买入切片必须先走完 StoryMode 教程再落盘夹具。诊断动作 `harnessCampaignClockDiagnostics` 只读发布上述事实。

契约 7.777 事实：harness 窗口保持非激活时，引擎不推进战役时间与地图移动——`campaignDay` 恒 91077.375、`advance 0.1` 只前进 0.001 天并退回 Stop、直接把模式设为 StoppableFastForward 可保持但日期不动、Campaign.Tick 每帧仍在跑（20 秒 1000+ 次）、partyIsMoving=false。因此城镇买入切片不能靠“旅行到第二个城镇”取得收据，除非允许窗口激活。另：HarnessWindowGuard.StartRestoring 返回 Thread 对象污染 Agent-Cli load 的 stdout（invalid JSON），已改为 void + `$null =`。

# 当前主线：AI自主游玩 Bannerlord 单机 Campaign

## 当前产品方向（2026-10-19）

Chronicle的核心产品是AI作为单机战役玩家，直接控制原版`Hero.MainHero`与`MobileParty.MainParty`，通过原生菜单、对话、交易、队伍管理、任务、地图移动与战斗结果持续游玩。产品需要同一个Agent支持两种切换方式：自主模式下持续追踪并推进战役目标；指令模式下玩家可临时要求它完成一件原版事务，完成或受阻后回到目标循环。两者共用同一套观察、计划、Native动作和后验核验，不要求玩家替Agent逐步点选，也不把长期自治缩成聊天助手或离散动作演示。

MainHero是首个Agent的原生行动身体和基础设施，不等于首个产品门禁就是最终玩法。当前“建立你的家族”只是一项有边界的第一段长程验收；完成它只能证明该段连续自主闭环，之后仍须逐步扩展到更广泛的战役自治。陪伴者/同伴代理可能提供长期共处的玩家体验，但不是天然更简单的技术起点：同伴留在`MainParty`时没有独立的Campaign Party Think身体，赋予它独立目标与行动还需新增身份、行动权限、原版AI冲突仲裁及玩家影响规则。因此本阶段先打通MainHero自治底座；不把同伴路线删除，保留为后续玩法设计候选，并在主角闭环形成后按玩家体验和引擎成本重新评估。

产品纵向门禁从一个全新、自然创建且无预处理进度的StoryMode战役开始；
玩家可走原版角色创建和开局流程。
当前首测约定：若新战役自动进入Training Field教程，玩家可在AI接管前使用原版兄长对话的“跳过教程”选项及确认；
它不是角色创建菜单选项，必须在首个Campaign MapState前于原版训练场Mission完成。
用户确认该对话项本身就是直接离开教程的分支；
若确认后仍留在3D场景，长按Tab可用原版Leave Area离开，但必须先等兄长对话UI退出。
源码/运行又证实：2次对话继续后，原版可已不显示对话UI而`ConversationManager`仍报告在进度中；
Harness以Native `MissionScreen.IsConversationActive`识别该UI边界，UI已关闭且无选项才允许原版长按Tab兜底，随后首次Campaign MapState仍可能停在`tutorial_training_field`菜单，另有原版`training_field_leave`菜单动作；
该Town入口与3D场景TAB是不同操作。
跳过自然结束Tutorial并激活`Establish Your Clan`后，Map上可能紧接着出现原版“通知”Yes/No、首块龙旗碎片棕色SceneNotification、家族名TextInquiry、BannerEditor及“潜行教程”确认。
用户要求这些姓名/旗帜步骤也由AI完成，而不额外要求玩家逐步代点；
AI需走原版当前UI/VM链并在结束后回Map，再进入四目标规划。
本机源码与真正新建档的运行已确认最后这项“潜行教程/继续”Inquiry仅启动独立的`VillagersInNeed`任务，不直接进入3D Mission；
该任务不是EYC四目标之一，不能因其自动激活就让Agent偏离当前EYC Journal。
此链所有动作须按当前Native界面逐步观测/验证，不允许预制档、注入Quest/资源、直接改Clan/Banner或预先达成目标。
AI随后从MainHero第一个稳定Campaign MapState接管，并由真实模型自主完成“建立你的家族”(Establish Your Clan)四项目标：Gold 2000、达到当前藏身处战斗人数门槛、Renown 50、招募至少一名同伴。
若AI接管时Tutorial仍未结束，本首测不宣称AI能完成教程；
全教程自治是独立后续扩展。
每项都以Quest Journal/Native状态和最终原版Quest完成后验核验。
这是首个长程闭环，不声称覆盖骑砍所有玩法。

Research Gate: **READY**
Research gate scope: compose the four source-verified StoryMode objective routes after the user-approved Native Tutorial-skip setup and the newly verified post-skip native name/banner setup; W1/W2's 182 ACT / 73 OBS baseline alone does not prove the longitudinal loop.
Implementation Gate: **READY**
Implementation gate scope: AgentHost orchestration using already-contracted Native actions; any new player interaction surface or change to a vanilla mechanic remains individually blocked until its exact Native player contract is verified.

## 当前MainHero纵向门禁

Research work: **READY for Host composition; further research remains required for any newly discovered route**. W1/W2's 182 core ACT and 73 OBS remain the original human-player interface baseline, not proof of this long-term loop; W7 adds the deduplicated Clan setup observation OBS-H02-01 without adding an action ID. The first natural Campaign MapState is reached after the user performs the allowed Native Tutorial skip; the Quest and post-skip setup chain still must activate naturally.
Implementation Gate: **READY**
Implementation gate scope: Host composition only—the four goal values, existing Native actions, source time/failure behavior and major unsupported surfaces are mapped. New Bridge/Native actions remain individually gated by their player-visible entry, Native side effects and test contract.

该门禁不阻止对既有Host/Agent循环做真实模型评估或只读Harness诊断；门禁只阻止在目标动作范围未被事实/契约支撑前凭推测新增游戏能力。NPC/同伴独立行动的W8候选不进入本轮Research readiness判断。

### 2026-10-18 NPC Campaign Actor 研究快照（历史候选，不是当前产品路线）

当时的源码研究显示NPC Campaign AI的分层骨架：`AiPartyThinkBehavior`在`TickPartialHourlyAiEvent`收集Native AIBehavior目标评分，选择后经`SetPartyAiAction`落成Party行为；
`MobilePartyAi`再负责短期路径、接敌/规避、逃离与地形导航（详见`Research/F/MilitaryPartiesAndCaptivity.md` F02/F03/F04）。
v1.4.8公开`AIBehaviorData`目标结构与`PartyThinkParams.AddBehaviorScore/SetBehaviorScore`。
只读Harness捕获过真实非MainHero Lord Think样本：110个目标候选、含GoToSettlement、PatrolAroundPoint、BesiegeSettlement、RaidSettlement及目标ID/评分；
完整证据见`TestResults/20261019-022445`。
这证明该缓存可提供真实Native决策上下文，但不证明候选被最终选中、后续持续性、Agent可控制它或不同存档/状态均一致。
该Actor接入提议只属于未来候选研究：Host异步决定高层目标/偏好后，游戏主线程需在有效Think边界重新核验身份、当前候选、权限和期限，不能假定与Vanilla行为评分、Army/Encounter状态兼容；
它与MainHero玩家输入API是不同技术接口。

这段研究当时讨论的边界是单机 Campaign 中的人类玩家 + AI 世界角色，而非AI接管玩家；这是已被后续MainHero主线取代的历史候选。其关于Campaign暂停、Actor生命周期、多人共享战役和3D战斗的机制调查仍可复用，但不构成当前产品的首发承诺。

该候选方向曾尝试与《AI效应》/《重铸者》等AI角色模组比较；这不是当前产品定位依据。可复用的行业结论是：不能把“加记忆/对话/行动按钮”本身当作差异，必须验证Agent能否持续追踪目标、组合Native行动、根据后果调整，并产生可观察的战役结果。竞品公开功能不等于运行证据。

本轮外部研究发现两个重要边界：其一，BUTR的Bannerlord.GABS公开声明已提供MCP/GABP工具桥、90+游戏工具、地图威胁检测/逃离、贸易、对话及坐镇战斗等，故“第一个把AI接到骑砍工具”不成立；其仓库/README只证明项目自述和工具覆盖，不能证明多小时目标自主或StoryMode完整成功。[Bannerlord.GABS](https://github.com/BUTR/Bannerlord.GABS)。其二，《AI效应》与《重铸者/AnimusForge》的公开功能已远超纯聊天；具体能力需按它们实际运行/原版状态验证，不能从功能宣传推断或贬低。[AI效应](https://www.nexusmods.com/mountandblade2bannerlord/mods/9711) [重铸者](https://www.mountblade.com.cn/news/Bannerlord/2026-08-14/3294.html)。

“AI-native”可操作化为AI是否构成玩法核心：若移除AI后核心玩法几乎不变，它更像AI增强/聊天层。
2026综述分析53个公开游戏/原型，指出目前偏语言叙事，主要设计难点是把语义开放性放进稳定的目标、规则、状态、反馈、节奏和玩家能动性；
这是一种学术分类与现状分析，不是商业成功证明。
[AI Native Games: A Survey and Roadmap](https://arxiv.org/abs/2607.00527)。
OpenGameAgent目前自称alpha/早期接入；
另有商业合作方宣布将AI反射层与深思层分开、计划于2027年推出的合作模式。
这说明业态在演进，但尚非可据以宣称的爆品案例。
[OpenGameAgent](https://opengameagent.com/) [Dimensional Double Shift announcement](https://www.globenewswire.com/news-release/2026/09/14/3361481/0/en/artificial-agency-integrates-agentic-behavior-into-first-commercial-video-game-in-dimensional-double-shift-s-new-single-player-mode.html)。

历史决策（2026-10-18）：先证明一个自主Campaign Actor能产生真实、可重复且玩家可感知的因果链，再决定扩展到多个Actor。该决定已由2026-10-19 MainHero自主游玩主线取代；StoryMode `Establish Your Clan`现在是首个产品北极星门禁，而NPC/同伴Actor仅保留为后续候选。

### NPC/同伴 Agent 术语（后续候选研究，不属于当前主线）

- **人类玩家角色**：当前存档中的 MainHero/MainParty，由玩家控制。
- **Campaign Actor**：首个角色以被绑定的非MainHero `HeroId`为持久身份；当前MobileParty与Clan是需每次从Native关系重新验证的行动身体/政治上下文。Actor具有独立目标，行动通过验证过的原生Campaign AI接口发生。Partyless/Prisoner/Dead/Leader变更等生命周期状态会门控其可用动作。
- **产品运行时**：模型、计划/checkpoint、事件触发、Native Actor 绑定/执行与结果核验的组合。一个MCP工具服务器或大量可调用方法不等于自主Agent产品。
- 单机 Campaign Actor仍与玩家共享一个Campaign时钟；不称为第二个网络玩家或“离线联机”。多人独立客户端是未来独立问题。

**Agent/游戏线程分层约束（候选）：** `AiHourlyTick`内的`PartyThinkParams`是一次同步Think的瞬时对象，不能带到Host线程等待模型后原样写回。Native回调只应收集可序列化候选并继续执行原版Think；Host异步决定后，游戏线程在后续有效Think中重新解析HeroId/LeaderParty/target并复核候选、权限和期限，失效则丢弃而回退Native AI。绝不在该Campaign事件上同步等待LLM，也不暂停原版AI模拟；这一排队/新鲜度设计尚未有运行收据。

### 术语边界：单机多代理不等于离线联机

- **单机自主玩家**：AI 控制当前单机客户端中的玩家角色；没有第二玩家实体。
- **单机 NPC 代理**：AI 在同一个单机进程中控制独立 Hero、MobileParty、Clan 或其他游戏实体；它拥有自主目标，但仍由同一个战役进程统一模拟，不是网络客户端。
- **多人独立玩家**：AI 作为第二客户端加入共享战役；需要网络同步、独立客户端身份和多人战役服务器/Mod。

“离线联机”不作为工程术语。单机 NPC 代理可以实现玩家与 AI 共同生活在同一战役，但不能据此声称实现了联机。

### 单机多代理的底层限制

单机 NPC 代理在数据层面可行，但存在不能由普通 Agent 逻辑消除的引擎边界：

- 玩家进入单机战斗、聚落或其他 Mission 时，战役时间通常停止；小时/日事件、Party 移动、工资、食物、围城和其他时间系统不会像多人服务器那样继续推进；
- AI NPC 即使在玩家视野外，也不会获得一个独立的并行世界。它通常只是 Campaign 层的 Hero/MobileParty，接受全局抽象模拟；只有进入相应 Mission/Scene 时才有 3D 实体；
- 战略层 AI 可以在 Campaign Tick 上运行；要求真实 3D 场景、实时移动或独立交战的行为，必须等待场景实例化；
- 因此单机 NPC 代理适合验证 AI 作为世界实体的数据模型，不等价于玩家与 AI 同时推进的共同游玩。

真正的并发共玩需要多人服务器拥有全局时钟，并定义玩家进入战斗、暂停、遭遇、战斗结果和断线时的仲裁。现有 Bannerlord 联机项目正是通过服务器权威和时间控制补丁处理这些问题，而不是复用单机暂停语义。

Mineflayer/MineDojo 等 Agent 以独立玩家为动作和观察主体；这不排除 Bannerlord 单机 NPC 代理，它是利用原生 Hero/Party AI 的另一条研究路线，验收不可与多人客户端路线混称。

### 历史NPC Actor Research Gate（已暂停实施）

本段Research/Implementation Gate状态属于2026-10-18的NPC Actor研究快照，不控制当前MainHero StoryMode主线。MainHero可见玩家行为的W1-A–L基线已完成；StoryMode完整目标所需的前置/行动组合仍由当前W7产品Issue核对。任何新增Native动作仍须先在MAINLINE机制契约中记录玩家入口、原生副作用、时间行为、UI与直接API差异、证据/未知。
行为总分母：**182**（仅人类玩家核心ACT；OBS分母：**73**，23个N/A不计入）　游戏版本：**1.4.8.119303**

当前目录含183条ACT（其中1条特权入口）；标准行动族分母为182，当前OBS目录分母为74（W1/W2原始玩家观察面基线为73，W7新增`OBS-H02-01`StoryMode名称/旗帜编辑）。该分母记录人类玩家原版入口，不能单独证明Agent已覆盖全部动作或通过StoryMode长程门禁。

W1/W2原始182 ACT/73 OBS是本机1.4.8.119303 Native/SandBox/SandBoxCore/StoryMode中首轮玩家可见入口基线，不是Agent能力覆盖或全StoryMode通关证明。W7现因Tutorial-skip后Native家族名/旗帜编辑面新增去重OBS-H02-01，当前目录为183 ACT/74 OBS/23 N/A。`SYSTEM_INVENTORY.md`的126项仍是系统研究入口，不是动作数量。`ACT-A06-06`仅为打开Cheat菜单的特权入口，另有控制台/作弊命令；它们留在条件特权扩展，不计入标准Campaign行动分母或普通Agent白名单。W1/W2为当前MainHero接口研究、Native读写桥和测试提供基础。

Campaign Actor的下一道研究门禁须先定义身份绑定（Hero/Party/Clan与原版AI ownership）、受限观察/情报来源、可控制的原生决策面、与原版Party/Campaign AI的冲突仲裁、事件触发与节奏、单机Mission暂停语义、存档/checkpoint身份、玩家影响入口及可验证的持续目标。Actor的“分母”应是可组合的决策/行动族和必要观察，不按每个Campaign Tick或所有NPC机械扩容；需经源码和一个真实运行切片后才能冻结。新能力不得在该契约完成前加入产品白名单。

《AI效应》和《重铸者》等模组的公开功能范围已包括记忆、主动互动、动态事件、外交/关系变化、同伴任务、AI委托或Native资产变化；因此只增加记忆、对话选项或关系后果不是差异化依据。当前可核实的产品假设是“AI在无人逐步命令时持续追踪目标、通过Native action执行多步计划、失败/世界变化后重规划”。公开宣传未能证明或否定这些模组是否已有同等闭环，需在W7运行对照中诚实核验，不做无证据的竞品优劣结论。

旧StoryMode `Establish Your Clan`四项目标与MainHero代理测试保留为历史长程压力测试和Native能力样本；它们不再是新AI Actor产品的唯一或必要成功门禁。单独完成该Quest也不能证明Actor自主模拟。新的产品门禁由GitHub Project W7-P建立：一个单机Campaign Actor独立目标、至少两步相依Native行动、一次环境变化/失败后的重规划、玩家可感知的真实状态后果，以及Human MainHero未被Agent接管。AI Actor在玩家Mission内的并行推进不作承诺。全世界AI化、多人共享战役和实时3D战斗控制均是待评估范围，不作为当前Actor原型的隐含验收。

Implementation Gate **not ready**不表示W1人类玩家适配失效；它表示尚无Actor身份、可见性、行动所有权和后验契约，故不应把MainHero/ MainParty硬编码循环直接称为NPC Agent。既有能力仅按实测范围复用；新Actor能力须在唯一GitHub In Progress Issue下实现，并用真实Native事件、存档隔离及模型运行验证。没有证据的NPC意图、状态变化和异步时间行为都保持未知。

Minecraft Agent 的环境、规划、技能、记忆和评测研究已沉淀到本文后续架构段落；本文不再把项目目标定义为“测试工具”。

## 玩家交付原则与待定运行边界

玩家必须只感知一个产品：安装 Chronicle Agent、完成一次模型配置、在游戏中启动自主 AI。玩家不安装 Codex/Claude Code，不配置 MCP/CLI/IPC，也不手工启动 Python 或 Node。

内部实现目前不预设为“全部内嵌 Mod”或“必须外置 Agent Host”。两种方案都保留，最终边界由原型证据决定：

| 候选 | 优势 | 主要风险 |
| --- | --- | --- |
| Mod 内编排 | 单包安装、配置直接、状态访问简单 | 游戏线程污染、请求超时、崩溃耦合、重型记忆与多代理扩展困难 |
| Mod + 隐藏 Host | 故障隔离、模型/记忆独立升级、批量测试和多代理更自然 | 安装与生命周期复杂、IPC 和进程管理成本 |
| 混合式 | Mod 保留身体与轻量循环，Host 承担可选重型能力 | 边界设计和兼容测试要求更高 |

### MainHero AI Player 技术基线：已证实的运行边界

下表总结现有MainHero/MainParty Native Bridge、Host、Provider与运行验证，**它们是当前主线可复用的基础，不等于AI已经能自主完成整个StoryMode**。真实模型曾完成萨哥特市场购买与三日原版等待切片，也完成过若干任务/遭遇/恢复样本；这些证明主角原生操作链中的部分能力已能运行。仍须以完整StoryMode四目标自然达成作为当前验收；对非MainHero Hero/Party/Clan的控制则仍是未启用的未来候选。

| 边界 | 已核实的当前形态 | 证据与边界 |
| --- | --- | --- |
| 游戏内身体与动作执行 | `SubModule.OnGameStart` 注册 `ChronicleCampaignBehavior`；`OnApplicationTick` 找到当前 Campaign Behavior 并轮询协议。玩家动作（`Actions/ChronicleAgentProtocol.Actions.*.cs`，由 `Protocol/ChronicleAgentProtocol.Dispatch.cs` 分派）直接读取/操作 Native `Hero.MainHero`、`MobileParty.MainParty`；响应里的进程号取自游戏进程。 | 源码：`SubModule.cs`、`AgentProtocol.cs`（状态、`Poll` 与分派入口，其余 partial 在 `Protocol/`、`Actions/`、`Model/`、`Harness/`）、`AgentObserver.cs`。这是游戏内 Mod 适配层，不是外部脚本模拟一个第二玩家。 |
| 游戏与外部进程的连接 | Mod 从用户文档目录下的 Chronicle AgentRuns 文件夹领取 `command.json`，将响应写入 `responses` 并追加事件记录。命令轮询发生在游戏的 Application Tick；Mod 保留 Native 调用及上下文校验。每个新建的Campaign Behavior生成不入存档的`nativeSessionId`；产品Host对每条命令携带`expectedNativeSessionId`，引擎在动作handler前拒绝错会话，Host逐条核对回执中的游戏PID和会话ID。 | 源码：`AgentProtocol.cs`。这是本机文件邮箱协议；`TestResults/20261012-135946`实测过期会话请求被拒且Gold/当前位置不变；包回归验证匹配命令ID但不同PID/Session的回执仍被拒。它尚不是公开稳定的多人网络协议。 |
| 真实模型循环 | 现有两条已实测路径：早期W5路径由 `Agent-DecisionLoop.ps1` 执行模型循环；W7 Host路径由.NET 8 `ChronicleAgentHost` 在游戏进程外执行同一观察—模型决策—Native动作—后果验证循环。独立Host启动的Provider从MCM v5 `AttributeGlobalSettings` 的全局JSON配置读取loopback URL与模型名，配置目录/文件按 `Documents\Mount and Blade II Bannerlord\Configs\ModSettings\Global\ChronicleFramework\ChronicleAgentSettings.json` 约定；C# `NativeMailboxClient`读写同一Documents文件邮箱，不调用PowerShell决策循环。游戏内Start使用当前MCM地址/模型的stdin配置快照并由Host再校验，独立Host启动仍读取全局配置；仅Harness视觉测试模式允许从其临时证据目录覆盖。 | W7-D三次原始重复收据：`TestResults/20261011-134812/AgentHostSupplyEvaluation.log`。W7-E配置读取后的一次闭环：`TestResults/20261011-144028/AgentHostSupplyEvaluation.log`，commit `174e769`；Host明确回报 `harness-mcm-profile-fixture` 与 `qwen3.5:4b-q4_K_M`，9次模型决策/7个Native动作，184.41秒，完成同一3日补给契约，视频覆盖100%、测试档未变、进程清理通过。该收据证明Host能读取Harness生成的MCM格式临时JSON，不证明MCM实际页面已打开、保存/重启回读或默认真实全局文件路径已在游戏内验收。W7-H范围门新实测：`TestResults/20261013-004218`支持目标从分类、查询、移动到Native抵达，`TestResults/20261013-004434`一级家族目标零动作拒绝；仅证明这两个目标样本。较早PowerShell路径证据保留为不同阶段历史。 |
| 当前身份与效果 | Host循环操作当前 `Hero.MainHero`/`MobileParty.MainParty`：模型经萨哥特原版TradeVM买入并提交一单位橄榄，再选择Town Wait和Native `rest(Days=3)`。rest返回accepted后，Host每500毫秒只读Native状态；当dailyTick达到起点+3且当前 `wait_leave` 选项仍可用时，Host通过原版`menuSelect`提交一次该选项，将新Town/Stop状态交给模型。没有调用`advance/pause/resume/fastForward`。 | 正式三轮终态均为tick 2→5、CampaignDay自然增加约3.006–3.007日、Gold 861、Food 1.35；模型随后在Native完成契约成立时返回done。Food 1.35是本轮观察到的值，不外推为所有起档固定值；验收使用W5冻结的Food≥1.0、Gold≥861门槛。每轮收据含只读轮询的tick样本与Host `wait_leave`回执。 |
| 保存与恢复 | Campaign Behavior 的 `SyncData` 保存 Campaign 实例身份和受限 checkpoint；Harness 的 DecisionLoop 有显式写入/恢复路径，恢复时先取新 Native 状态。 | 源码存在不等于玩家体验已打通：当前证据证明的是可调用的 Harness 恢复能力，不证明游戏崩溃后会自动重启 Host、自动重连或无人工恢复。 |
| 游戏内场景与时间边界 | 同一个 Mod 协议含 Map 与 Mission 相关动作；玩家当前单机Campaign的原版时间/场景生命周期仍由Bannerlord控制。W7-D Host切片覆盖Campaign Map/Town Wait；Native rest期间由原版UnstoppableFastForward自然推进，Host仅只读观察并在目标tick选择当前原生wait_leave。 | W7-D不覆盖模型在战斗、Town/Village 3D Mission中持续运行Campaign，也不证明Mission内外同时推进Campaign。保持这些分支为待验证，不从动作代码存在推断闭环。 |
| 玩家安装与启动 | MCM全局设置提供本地模型地址/名称、配置检查、战役目标及Start/Stop/Status按钮。Mod按模块相对路径启动Host，经stdin传目标、当前MCM模型配置快照、固定动作白名单和游戏PID/启动时刻；Host校验父进程身份、核对Native返回PID并持续监护父进程退出。Mod/Host共用轻量Ready协议，核对版本、运行编号和Native PID后才显示Running；输出异步读取，游戏线程仅在任务完成后取结果。Stop发送显式协议请求，有界超时仅终止本Mod创建且身份匹配的Host；模型格式规则仍复用共享校验器。 | `TestResults/20261012-141629`完整阶段通过：Smoke注册七个设置属性、四个Button；自包含包41项无模型/无Native命令回归及不存在父进程的启动拒绝通过；生命周期在一次性Campaign中调用注册的MCM Action委托，游戏PID36556/Host12548握手版本与protocol 1，Starting→Running→Stopping→Stopped、Host退出码0，随后Native状态仍可查询，位置/源存档hash不变且会话/进程清理通过；过期Native会话请求明确被拒；独立临时设置的空目标、超长目标、外部地址、空模型和缺失Host五例均在建进程前被拒；再次调用已注册Start委托仍仅一个Host。后续独立证据：`20261012-182631`验证五种启动拒绝/重复Start/正常Stop，`185348`与`185544`验证缺失模型和服务不可达，`192012`验证父进程退出监护，`192640`验证Stop超时清理，`193445`验证非Map拒绝，`211525`验证同PID同进程Native Campaign退出/重载并拒绝旧Session写入。`20261013-004218`验证游戏内真实4B支持目标完成，`004434`验证一级家族目标被拒且零Native动作。真实游戏内MCM按钮视觉点击、用户设置保存重载及发行安装/升级仍留Epic #18验收。 |
| 本地首装发行包 | 标准 `ChronicleFramework/` 模块目录内含版本化`SubModule.xml`、游戏DLL、`AgentHost/`自包含win-x64 Host、manifest及私测许可说明；XML必需依赖明确列出Harmony、ButterLib、UIExtenderEx、MCM、Native、SandBoxCore、SandBox和本机已验证最低版本。 | `New-ChronicleReleasePackage.ps1`从独立stage构建；manifest记录每个文件长度/SHA256、模块/程序集版本、游戏基线和依赖最低版本；zip固定Entry排序/时间。`TestResults/20261013-013038`重复构建SHA相同，归档清单逐项验hash；安装到隔离D盘游戏根（官方目录以junction复用、Chronicle目录单独复制）后Main Menu Smoke、程序集生命周期和七个MCM属性/四个按钮注册通过，已安装Mod整目录hash、用户MCM配置、正式存档hash不变，测试包/隔离根/进程清理通过。此验证覆盖隔离模块副本，不代表第三方管理器真实鼠标安装；公发渠道与玩家最终安装体验留Epic验收。 |

FreeLLMAPI 模型服务边界（2026-10-21实现约束）：当前真实模型测试改走本机`http://127.0.0.1:31415/v1` OpenAI兼容接口，默认路由`auto`，请求经FreeLLMAPI当前启用的免费上游服务商；
MCM保留历史JSON字段`OllamaBaseUrl`以避免设置迁移，但新默认指向网关，实时Start在非Harness运行下拒绝其它端点、本地推理和缺少统一API key的情况。
key只从启动游戏前继承的`FREELLMAPI_API_KEY`或`CHRONICLE_LLM_API_KEY`进程环境读取，不写MCM配置、命令行或日志；
Host通过只读`/v1/models?available=true`校验路由，再记录每次回复的`X-Routed-Via`、响应模型和token数及格式模式；
HTTP失败仅保留路由响应头、严格提取的有限诊断字段与安全错误码，不保留响应正文。
FreeLLMAPI在HTTP 400/422或带`provider_bad_request`回退链的502时，Host仅对该次决策退回JSON对象模式一次；
若轨迹表明回退到OVH Mistral Small，则同时切换为其已验证的`max_tokens`并按OVH请求节奏等待。
仍在Native操作前验证结构与当前动作/参数目录，失败恢复不重放已执行的Native操作。
当前Mistral Small 3.2→OVH路由直接使用JSON对象模式、`max_tokens`，不发送已测会触发该上游拒绝的额外字段。
FreeLLMAPI服务商目录为OVH匿名Mistral注明每模型每分钟2请求，但本轮真实游戏闭环在31秒请求间隔下仍观察到网关`rpm/rpd-limit`拒绝；
因此Host对直连Mistral以及最近成功路由为`ovh/`的请求保守地按开始时间间隔45秒，后续若仍被限流再按响应头/路由证据细化。
其它FreeLLMAPI路由不延迟。
无游戏的真实Provider冒烟测试用唯一合成Native动作和参数检验模型是否服从当前动作目录，且断言没有发送游戏命令；
实时回归另记录真实路由。
Quest提示须使用协议目录中的精确动作ID（当前联系人动作是`talkToSettlementHero`），不能把界面术语当调用名。
FreeLLMAPI官方CLI用于客户端配置/Provider key管理，逐轮推理直接调用官方OpenAI兼容HTTP API，不通过CLI子进程。
过去Qwen/Ollama收据仍是历史原型证据，不代表当前W7-K模型路径；
实时游戏闭环必须经FreeLLMAPI实际外部路由验收。

2026-11-06 FreeLLMAPI上游调用成本审计：FreeLLMAPI官方REST说明`auto`按启用回退链选路并可在上游失败后继续尝试，`fusion`会并行调用多个模型；
响应可通过`X-Routed-Via`、`X-Fallback-Attempts`和`X-Fallback-Trail`识别实际服务商及先前尝试。
[FreeLLMAPI REST API](https://github.com/tashfeenahmed/freellmapi/blob/main/docs/en/api/01-rest-api.md) 本机`TestResults/20261105-164619`的`auto:noema-free`请求在一次Host模型请求下产生6条网关上游尝试，且回退轨迹涉及自定义NVIDIA端点；
FreeLLMAPI数据库累计记有4,842输入/128输出token，但无法据此确认实际货币费用。
此前Host成功响应只记录最终`X-Routed-Via`，未记录成功响应的上游回退次数；
现在Provider决策结果、Harness轨迹与产品运行日志都会安全记录响应中的回退次数/受限字符集轨迹，确定性回归通过`TestResults/20261106-012106`。
这项记录能揭示回退，不等于能阻止网关内部上游尝试或计算其费用。

`TestResults/20261106-014801`验证了可控续跑参数`PersistentEycMaxProviderDecisionsPerContinuation=1`能一路传到LiveModel AgentHost；
本轮唯一配置模型请求指定`gpt-oss-20b`、JSON对象模式和256最大输出token，没有使用`auto`/`fusion`。
FreeLLMAPI本机SQLite请求6340与上游尝试表证实该请求只试了一个OVH `gpt-oss-20b`端点（1,114输入token、0输出token、一次`format_ignored`、HTTP 502）；
因此这是结构化输出兼容失败，不是Host重复决策/自动路由扩散。
FreeLLMAPI当前目录把OVH `gpt-oss-20b`标为每IP每分钟2次免费额度，但本请求用量仍计入该服务商限额。
Host因此未生成任何模型决策或Native动作。
Harness在同一原版Campaign实例上通过Native另存了检查点`ChronicleEycDev-20261106015029-9cafd1df`，进程清理通过，源检查点未改。
另，本机服务目录/模型表将`Qwen3.8-27B` OVH行标为支持工具调用、免费2请求/分钟；
当前模型API未将这个精确行列入`available=true`，只显示聚合名`qwen3.8-27b`为ready，故还不能据目录推断其请求会走哪个上游或适合作为下一个真实Campaign路由。

`TestResults/20261106-022345`后续使用聚合名`qwen3.8-27b`与`required_tool_call`在同一个持久战役上做了两次有界续跑：30秒Provider deadline在单次OVH `Qwen3.8-27B`请求上触发`client_abort`，0模型token；
将deadline调为120秒后，FreeLLMAPI请求6342在OVH返回429/Retry-After 85秒，Host等待后重试的请求6343仍返回OVH 429/Retry-After 75秒。
两次请求各记录1,531输入/0输出token、各只走一个OVH尝试；
模型目录标注该路由为免费2请求/分钟IP额度。
Host全程0个有效决策/Native动作，检查点`ChronicleEycDev-20261106023327-2cb5ac95`已安全另存，游戏与Host进程清理通过。
该事实修正了“请求数上限=决策数上限”的误解：rate-limit重试会在一个Host决策内再发请求。
现Host支持`CHRONICLE_LLM_MAX_HTTP_REQUESTS_PER_DECISION`；
FreeLLMAPI Host默认每个决策最多1个外层HTTP请求，直连Provider默认最多8个，Harness实时模型测试也强制设为1。
`TestResults/20261106-030051`在该Harness上限下记录一次OVH Qwen请求6344（1,531输入/0输出token、一个上游尝试），Host拒绝了同一决策的额外HTTP请求，0个有效决策/Native动作；
检查点`ChronicleEycDev-20261106030317-2324ec41`已安全另存。
`TestResults/20261106-030819` Provider合同验证429与可重试502都在延迟/重试前被请求上限拦截，未发送第二个HTTP请求。
此上限避免Host自身在一个决策中重复提交，但不限制FreeLLMAPI内部的上游尝试，也不是全战役货币预算。

另外几条可核实的免费路由切片也未返回决策。
`TestResults/20261106-033930`请求`gemini-3.8-flash`时，FreeLLMAPI实际选中Google并向Host返回429/Retry-After 86,400秒；
本机对应请求ID `6f56aa` 的上游日志显示Google原始响应为403：“此项目不可使用Gemini API免费层，需升级账单”。
本机记录1,531输入/0输出token、0个Host决策/Native动作，随后保存检查点`ChronicleEycDev-20261106034157-b8850f99`。
`TestResults/20261106-034704`请求`dots3-note-preview`时实际选中Kilo，返回`socket hang up`，本机记录1,531输入/0输出token、单次Kilo上游、0个Host决策/Native动作，并保存检查点`ChronicleEycDev-20261106034926-0766c5a0`。
该Kilo请求前，本机代理`127.0.0.1:7890`监听、FreeLLMAPI全局代理已启用且指向该端口；
经同一代理对Kilo官方`/api/gateway/models`只读GET返回HTTP 200，Kilo聊天POST仍挂断。
这排除了“本机代理完全不可达”，但不能仅凭目录GET确定聊天POST的故障根因。
`gemma-4-31b-it`实际映射到Google；
AI Horde候选`gemma-4-31b-heretic`通过prompt-only JSON模式路由到AI Horde后得到503：“No worker is currently serving the model”，没有Host决策/Native动作。
当前本机模型数据中，支持工具调用且标注免费额度的Groq Qwen3.8路由没有Groq Key配置；
Google项目免费层受上游403限制，OVH Qwen受429限制，Kilo聊天返回socket hang up，AI Horde无worker。
当前持久Campaign保存为`ChronicleEycDev-20261106045241-30cb08a6`，同一Campaign实例、累计真实模型决策仍3243，最近续跑没有原版进度变化；
免费路由消耗了服务商输入/排队额度，但没有记录到货币费用，FreeLLMAPI `/v1/usage`仍无法认证读取。

AI Horde候选的接口边界已从官方适配器源码核实：它接收一般Chat Completion，但会剥掉`tools`、`tool_choice`及`response_format`；
Host此前因此在模型能力预检阶段拒绝`gemma-4-31b-heretic`，没有发推理请求。
`TestResults/20261106-041815`随后发现FreeLLMAPI拒绝原因是AI Horde候选`platform drops response_format`，无上游尝试、无Token usage、无游戏动作。
现在仅当配置明确选择JSON object模式时，Host会对不支持服务端结构化输出的模型采用“系统提示要求JSON、不给上游发送response_format、返回后本地严格校验”的路径；
`AgentHostPackage`自测`TestResults/20261106-043140`验证符合Native动作目录的JSON会被接受，非法字段仍由原有动作白名单拒绝；
更新后包测试`TestResults/20261106-044626`通过。
`TestResults/20261106-045016`首次真实prompt-only请求已路由到AI Horde，但上游返回503：“No worker is currently serving the model”；
请求6348估算1,114输入/0输出token、只有一次AI Horde上游，Host请求上限阻止第二次重试，0 Host决策/Native动作。
其后只读AI Horde状态接口对同名模型报告4个worker、队列512、ETA 8秒，表明聚合worker状态并不能保证该次聊天请求有可服务的worker。
另一个状态快照显示AI Horde模型`koboldcpp/Gemma-4-E4B-Uncensored-HauhauCS-Aggressive-Q4_K_M`有1个worker；
FreeLLMAPI目录中的对应别名`gemma-4-e4b-uncensored-hauhaucs-aggressive-q4-k-m`标为ready，Kudos预算免费、ETA约35秒。
它是下一个候选，但实际聊天路由还未验证。
FreeLLMAPI本机的Provider Keys列表仍无Groq Key；
虽然Groq Qwen3.8条目标注支持工具调用和免费额度，当前没有配置可用的Groq凭据。
[AI Horde适配器](https://github.com/tashfeenahmed/freellmapi/blob/main/server/src/providers/aihorde.ts) 本机可用目录显示`gemma-4-31b-heretic`映射到AI Horde模型，Kudos排队、无token额度上限且不支持tools；
已验证Host可以安全解析其JSON决策格式，但尚无真实模型输出。
当前持久Campaign检查点`ChronicleEycDev-20261106045241-30cb08a6`仍未产生战役进度，进程已清理。

成本门槛的边界：当前CNY预留/拒绝只针对直连DeepSeek端点；
FreeLLMAPI响应可记录模型token用量及网关实际路由，但Host没有可靠的FreeLLMAPI逐请求货币成本来源，故不能把配置中的DeepSeek上限解释成FreeLLMAPI硬费用上限。
本机只读`/v1/usage`查询返回401，当前运行记录无法独立确认FreeLLMAPI账单/余额。
EYC续跑可限制Host决策数；
FreeLLMAPI每个Host决策默认至多一个外层HTTP请求，直连Provider默认上限8，LiveModel Harness也强制为1。
这仍不限制FreeLLMAPI内部上游尝试，也不是全战役货币预算。
FreeLLMAPI目录的`ready`和模型名本身不保证请求不会被限流或产生免费额度消耗。
今后的真实模型运行须避免`auto`/`fusion`等多路由模式，除非已核实该路由的回退链仅含明确免费额度端点并有可读配额证据；
否则不进行推理调用。
本机2026-11-22只读数据库审计显示`noema-free`启用11条路由，其中6条custom没有单价或配额记录，并且包含有付费单价的Gemini；
两条明确标注免费额度的Kilo/OVH路由当前不在`available=true`目录中。
当前统一API key访问`/api/fallback`与`/api/settings`均401，无法核验链配置；
Dots/Kilo真实调用404，Qwen真实调用空429，Gemini 2.5 Flash-Lite的free-tier调用429且Retry-After为81039秒；
`auto:noema-free`实际使用NVIDIA/Cohere路由但没有价格回执。
Harness contract 7.654在真实推理前拒绝auto/fusion/free-router，ProviderHealth仅允许零调用只读检查。
继续评估全战役的通用调用/Token预算与FreeLLMAPI路由策略，但在不误称货币费用可控前不得用未定价路由启动长测。

2026-11-22 DSH XD Pool候选通道：本机`http://127.0.0.1:8326/v1/models`只读认证成功，列出45个模型；
XD Pool中有直接`open_router/...:free`与`kilo/...:free`模型，也有NVIDIA付费模型和两个组合路由，故不能把整池或组合路由视为免费。
Harness仅在显式`-AllowDshXdPoolFreeRoute`时接受端口8326的直接`xdpool-aggregate/*:free`模型，拒绝组合/回退路径；
此限制只用于无游戏Provider冒烟，不改变玩家可配置的通用OpenAI兼容接口。
OpenRouter官方目录把`inclusionai/ling-3.2-flash:free`标为零价格并声明支持tools、tool_choice及JSON Schema；
[模型页](https://openrouter.ai/inclusionai/ling-3.2-flash%3Afree/)。
Host对该模型和另一条直接Kilo `:free` 路由共进行了四次无游戏定向请求；
Ling required-tool两次HTTP 400、JSON Schema一次HTTP 502，Kilo required-tool一次HTTP 400。
四次都无有效决策、无Native动作；
服务仅返回通用`invalid_request_error / invalid_request`，未提供param、request ID、路由或用量回执，因此错误仍不能归因于Host schema、DSH gateway或上游提供者，实际额度使用也未判定。
不能据此判模型本身不支持工具调用；
通用OpenAI兼容入口的真正失败根因仍未知。
Host现将非标准`thinking`字段限制为已核实的DeepSeek和FreeLLMAPI端点。
此前一次性Host错误输出遗漏了已解析的服务端字段；
AgentHost现在把安全HTTP状态、error type/code/param、请求ID及路由元数据传至Harness和产品日志，不记录错误正文。
AgentHostPackage回归`TestResults/20261122-161803`通过基础字段；
本轮补上param传播后的包回归与Docs仍待完成。
后续仅在Harness提供独立无工具的8-token最小请求模式后，才允许一次免费路由诊断，以区分Chat Completions入口本身与结构化输出payload；
两个自然StoryMode Campaign与EYC完成门禁仍未通过。

2026-11-22 DSH Kilo direct-free model Host smoke: the local gateway's plain Chat Completions response matched `OK` at `87/3` prompt/completion tokens (`TestResults/20261122-170510`); the production AgentHost JSON Schema goal-classification smoke then selected `supported-map-arrival` at `465/60` tokens with `NativeCommands=0` and no game process (`TestResults/20261122-170856`).
These prove a real model response and structured Host decision, not EYC progress, and DSH supplied no currency receipt.
The other direct OpenRouter Ling route returned generic HTTP 400/502 errors; its minimal plain chat returned 502 `server_error/RATE_LIMIT`, while the direct Kilo route works for both plain text and the Host's JSON Schema decision.
`Run-Harness -Phase PersistentEycCampaign` now has a guarded DSH preflight: only explicit opt-in to a direct `xdpool-aggregate/*:free` ID is accepted, the local `/v1/models` catalog must contain that exact ID, and preflight sends no inference request.
The checkpoint hash was re-read before continuation and remains `6D0AD0F58DF85EA67D3D46A5F81417DE11C7DB3D21A76E57993945F0301FA8A3` for the same `freshB` campaign.
Next use the configured Kilo JSON Schema route with one HTTP request per decision and four decisions maximum on this same branch; this is the first real Campaign continuation through DSH and still does not satisfy either complete-campaign gate.

Harness FreeLLMAPI服务启动（2026-10-15）：真实模型预检先用本机`/api/ping`探测桌面网关；没有监听时若默认安装路径含FreeLLMAPI.exe，就用隐藏窗口启动一次并最多等待30秒，仍不就绪则在游戏启动/推理前明确失败。启动FreeLLMAPI子进程时，Harness仅把用户级代理变量临时投影到该子进程；若没有任何显式代理变量且本机`127.0.0.1:7890`通过TCP监听检查，则仅为该FreeLLMAPI子进程临时提供`HTTPS_PROXY=http://127.0.0.1:7890`，之后恢复Harness父进程的环境变量。已运行的FreeLLMAPI不会被悄悄重启或改写其运行时代理。该Harness动作不通过computer-use操作UI、不读UI中的密钥，也不把API key写入任何额外文件；服务保持运行供后续测试复用。此Harness动作针对2026-10-15真实模型请求中FreeLLMAPI上游TLS/socket失败、而显式7890代理探测可达所暴露的启动环境缺口；是否解决需由下一次真实路由回包验证，不宣称配置即代表已修复。

2026-11-22 DSH免费路由对照结果：在同一DSH网关上，`xdpool-aggregate/kilo/particle-ai/particle-1:free`的无tools普通聊天返回HTTP200并按要求输出`OK`（87输入/3输出token）；
随后生产AgentHost以JSON Schema完成当前`supported-map-arrival`目标分类（465输入/60输出token，0 Native命令、未启动Bannerlord）。
两者均未产生费用回执，目录免费标签不等于账单证据。
该路由现已通过协议级真实模型Smoke，但不是Campaign行动或EYC进度。
`Run-Harness`的Campaign预检现可显式允许端口8326的直接`:free`模型，并先用本地gateway key只读核验`/v1/models`中的精确ID；
该预检尚未实跑。
当前`freshB`安全Campaign fixture仍是`ChronicleEycDev-freshB-20261122040902-21e5dd65`，SHA256 `6D0AD0F58DF85EA67D3D46A5F81417DE11C7DB3D21A76E57993945F0301FA8A3`，同一Campaign实例`683a2e21c4a64cfd8a1bb4f3392afc3d`；
目标值此前读回为Gold 0/2000、MainParty 1/25、Renown 20/50、Companion 0/1。
下一步在Hash复核后以该Kilo JSON Schema直连免费模型做4决策续跑，检查是否产生真实Native目标进度与安全新checkpoint；
该续跑仍只计作第一Campaign样本，不满足两个Campaign完成门禁。

FreeLLMAPI模型请求恢复边界（2026-10-21更新）：若网关以HTTP 502及回退链`keyN=error`/`keyN=upstream_error`标识临时上游故障，Host仅在当前决定尚未转成Native动作前，对同一模型决定最多重试两次，分别延迟5秒、15秒；
第三次失败则安全终止本轮，不重放已执行游戏操作。
对HTTP 429，优先使用有效`Retry-After`（单次≤360秒，最多两次）；
若该头缺失，仅接受FreeLLMAPI明确的`All models exhausted`错误消息中的`Soonest reset ~N[s/m/h]`，最多一次、单次≤360秒。
提示等待必须放入当前Provider deadline并留出至少5秒推理余量，否则Host立即报错，不空等至超时、不发后续Provider请求。
正文只限16KiB，仅保留解析出的ETA/池耗尽标记，不记录原文。
当前Provider deadline上限360秒，NativeMailbox等待保持独立180/240秒，不因模型冷却延长。
确定性Host Package覆盖正文ETA一次成功重试、超deadline时快速失败、原文不泄露，以及既有315秒/361秒和显式`Retry-After`边界；
尚无实机无`Retry-After`正文提示的运行收据。
JSON Schema的`provider_bad_request`回退是不同的单次JSON对象兼容规则。

FreeLLMAPI `format_ignored`兼容回退（2026-10-14）：最近一次真实Campaign run `TestResults/20261014-171433`在20次决策/11条Native动作后已接取“卡利奥克需要工具”，`questDetails`能读到活动委托；
退出村庄并读取附近目标后，下一模型请求收到HTTP 502，轨迹为`custom/nvidia/llama-3.2-11b-vision key1=format_ignored`。
官方`fallback-loop.ts`将模型返回忽略`response_format`或截断JSON分类为`format_ignored`，并非普通传输失败。
Host现允许仅针对FreeLLMAPI HTTP 502且轨迹明确含`keyN=format_ignored`的当前决策，一次性改用`json_object`重试；
不放宽本地JSON解析、动作ID/参数目录、当前Native状态检查，也不重新执行之前的Native命令。
Provider自测覆盖精确轨迹只发第二次JSON对象请求，并将合法`tradeConfirm`动作和省略的审计理由交给原有严格归一化；
不执行Native动作。
真实模型复验待FreeLLMAPI用户密钥与模型配置恢复。
此次运行证明任务已被接受但未完成工具购买/交付，不能标作Quest通关。
用户确认头人3D对话中的金色“点击继续”由点击/按键推进对话直到出现可选回答；
该输入事实已进入`dialogueContinue`机制契约，时钟语义仍未知。

W7-K Quest交谈策略修正（2026-10-14）：真实模型回归显示，Quest接取后对话会在玩家离开前继续出现多个交谈节点；若任务仍欠工具，Host现在只允许当前Native对话中的离开选项，聚落菜单不再开放重复`talkToSettlementHero`，引导Agent转向Town市场；只有Journal显示数量满足且已采集交付前Inventory基线后，才重新开放Quest给予者对话。此为Chronicle动作目录策略，不改原版对话/任务机制；动作目录/拒绝非法选项由策略自测覆盖，真实模型运行仍待复验。

W7-K真实模型运行与接口故障（`TestResults/20261014-033349`）：模型实际接取“卡利奥克需要工具”，从玩家可见城镇市场购入1单位工具（扣款866第纳尔，持有金从912降至46），Journal随后确认任务要求1/1。任务尚未交付，Host在读取Native `heroEquipmentOptions` 响应后因`mainHeroId`重复字段触发`ArgumentException`并终止；5fps原生窗口录像完整覆盖1400秒，失败片段及末帧保留用于诊断。已从`AgentInventoryStateAdapter.BuildHeroEquipmentOptionsJson`删除重复写入；`AgentHostPackage`和`Docs`阶段通过（`20261014-040706`、`20261014-040742`）。这是已修复的接口根因，不是任务成功证据；尚需下一轮真实模型从持有工具继续返回村庄、完成交付，并核实奖励与最终库存变化。

W7-K后续模型路由实测（`TestResults/20261014-041201`、`042359`、`042545`）：直连Mistral完整运行在7次Host决策/6条Native动作前遇HTTP 429；`auto:noema-free`无游戏Provider冒烟通过，实际回退路由为`custom/nvidia/llama-3.2-11b-vision`，703输入/39输出tokens，精确返回单一可见`talkToSettlementHero`动作且NativeCommands=0。该自动路由完整运行仅完成7次Host决策/4条Native动作，随后FreeLLMAPI回退后仍HTTP 502并终止；源档未变、游戏进程清理成功。两轮都未证明任务完成。根据该网关对临时上游断连的真实响应，Host已将有明确`keyN=error/upstream_error`标记的502恢复从一次扩为最多两次（5秒、15秒），429仍不重试；自托管包/provider合同测试及Docs随后通过（`20261014-043559`、`043751`），完整真实模型闭环仍须在这套恢复逻辑下复验。

W7-K当前对话模型纠错实测（`TestResults/20261014-043939`）：`auto:noema-free`经Native `talkToSettlementHero`进入真实对话后，NVIDIA Llama 11B返回未列入目录的动作名`leave_settlement`；当时唯一允许动作是`dialogueSelect`。Host两次在Native前拒绝该无效响应后，模型又返回过期的`talkToSettlementHero`，回归上限触发；没有把无效响应发送给游戏，也未造成世界动作，源档未变且进程清理成功。已为“当前确处于Native对话”的拒绝增加精确`dialogueSelect`/可点击OptionId反馈，并把此类无副作用恢复上限从2次提高到3次；确定性Host测试让模型先连续3次返回无效动作，再返回正确的当前选项，验证仅执行`talkToSettlementHero → dialogueSelect → questDetails`，测试通过（`20261014-044619`，Docs `20261014-044711`）。该修复尚未经过真实模型复验。

W7-K FreeLLMAPI限流响应核验：真实自动路由在6次Host决策、2条Native动作后，经三次Native前拒绝终于生成合法`dialogueSelect`，下一模型调用遇HTTP 429（`TestResults/20261014-044829`）；真实Provider冒烟后续在OVH Qwen3Guard及Poolside候选连续上游错误后返回HTTP 502（`TestResults/20261014-050415`）。FreeLLMAPI目录用`execution_status=ready|needsKey|exhausted`描述模型当前执行可用性；`available=true`只表示已配置，不等于有可用上游。[FreeLLMAPI REST API](https://github.com/tashfeenahmed/freellmapi/blob/main/docs/en/api/01-rest-api.md)

Host对带`keyN=error/upstream_error`的502按5秒/15秒最多重试两次；HTTP 429仅在明确`Retry-After`为正且不超过360秒时等待，最多两次，等待总量受360秒Provider Deadline限制；缺失/超界Retry-After或总期限耗尽都fail-closed，不发送Native动作。315秒边界与两次等待由`TestResults/20261015-205325`的97个Provider合同场景覆盖；真实585秒上游提示在`TestResults/20261016-004408`中按界限拒绝，模型尚未返回决策，0 Native动作。`/v1/models?execution_status=ready`只反映该请求时刻模型级状态，不保证`auto:noema-free`内部每个候选上游都可用，因此实际响应路由仍是最终证据。

W7-K代理故障当时诊断（2026-10-14）：`AgentHostProvider`运行`TestResults/20261014-050655`的Build与Preflight通过，真实请求经FreeLLMAPI自动链候选`custom/cohere/north-mini-code`后收到HTTP 502 `key1=error`。随后以只读请求验证用户指定的`127.0.0.1:7890`：`curl --proxy http://127.0.0.1:7890`访问`blockrun.ai`和`api.github.com`均在TLS握手失败；普通HTTP `example.com`通过同端口返回502；该监听端口属于`XingchenCore`。当时这使远程推理与GitHub同步都失败；此为当时代理状态的证据，不代表后续连接状态。

W7-K代理恢复后的重新验证（2026-10-14）：用户表示已恢复7890后，GitHub API经代理返回HTTP 200，FreeLLMAPI真实模型探针通过，实际由`custom/nvidia/llama-3.2-11b-vision`返回唯一允许的`talkToSettlementHero`（`TestResults/20261014-115127`）；本地commit `23e3327`已由`git ls-remote`确认存在于远端。BlockRun探针虽返回HTTP 200，但curl仍报告TLS close-notify，FreeLLMAPI上游连接在不同请求间仍有间歇重置。

最新只读Provider探针（`TestResults/20261014-121616`、`122233`）对目录中明确存在的`nvidianemotron-3-nano-omni-30b-a3b-reasoning`先通过Preflight和Build，再在FreeLLMAPI调用层因`ECONNRESET blockrun.ai via proxy`返回HTTP 502并耗尽该直连候选。两次之间curl曾短暂返回BlockRun HTTP 200，但FreeLLMAPI健康检查和随后模型请求又记录Google、OVH与BlockRun多条代理传输重置，证明出口处于间歇状态而非稳定恢复。此后应先以无游戏Provider探针确认调用持续稳定，避免重新启动完整Campaign Fixture。

W7-K直接免费模型对话推进（`TestResults/20261014-134529`，源commit `3bfbf27`）：NVIDIA Llama 11B的模型门禁通过，完整Native界面切片也实际启动；
真实模型5轮决策，提交3个Native动作（`talkToSettlementHero`、`dialogueSelect`选择`lord_meet_player_response1`、`dialogueContinue`）。
它曾提出当前目录不允许的`leaveSettlement`，Host明确指出当前唯一动作和三个精确对话选项ID后，模型随后按新目录恢复并完成可用的交谈步骤；
截图直接显示下一层有“我听说你有个问题需要帮助”等选项，说明模型已到达委托入口前一层。
下一模型请求收到HTTP429后停止；
该运行约53秒结束，未记录85秒`Retry-After`等待，故不能声称本轮触发了新的429等待重试。
任务尚未接取，QuestId仍空；
没有把对话开始误报为Quest完成。
决策使用10281输入/667输出token，CampaignDay未前进，源fixture未变，游戏进程已停止；
视频覆盖277/277帧并保留。
此运行证明玩家对话入口和先前动作名纠错在真实模型下可用，但限流阻断了继续选择委托选项；
下一次应从相同自然可见任务起点继续完整验收，不把这次三动作当作完成。

W7-K 429诊断收据（`TestResults/20261014-140403`）：因134529最后一轮的`Retry-After=85`与约53秒总录制时长不一致，Host错误现在会附带实际`rateLimitRetryAttempts`和`rateLimitRetryWaitMilliseconds`，不记录响应正文或凭据。自托管包回归模拟“先429/等待1秒/重试后仍429”，确认收据记录一次重试与实际等待；包内89个Provider合同场景通过。该诊断改动尚未在真实模型429下复验，后续错误收据将区分未进入等待与等待后仍失败。

W7-K 85秒限流分支矛盾（`TestResults/20261014-140816`）：最新直连NVIDIA Llama的无游戏Provider门禁仍收到`HTTP 429 retryAfter=85`，新收据明确`rateLimitRetryAttempts=0; rateLimitRetryWaitMilliseconds=0`，因此在本次Provider路径里确实没有等待，完整游戏也未启动。当前源码已把允许上界设为120秒且模拟Retry-After回归通过，但真实请求与模拟行为不一致；随后增加`rateLimitRetryEligible`及解析秒数诊断（包回归`TestResults/20261014-141314`通过），下一次无游戏Provider调用要先确认该85秒提示是否被边界判为eligible，再决定是endpoint识别、真实响应头解析还是运行版本路径问题，不先再跑Campaign。

W7-K 429实际根因修复（`TestResults/20261014-142114`、`142916`）：新诊断显示最后429被判为eligible且提示85秒，但重试计数/等待仍为0；源码检查发现旧逻辑只在第一条响应检查429，502临时重试后的后续响应会直接返回而不重新分类。现在每次模型响应都会重分类，分别限制最多一次有界429重试与两次临时502重试；确定性Provider回归以“502临时失败→429/Retry-After 1秒→仍429”复现该路径，确认三次调用、等待一次并在最终错误中记录429资格/尝试。完整自包含包验证通过，92个Provider合同场景通过。修复尚未由真实上游复验；最新同一路由真实Provider门禁`TestResults/20261014-141816`成功但未触发429组合，`142114`在无游戏门禁失败且没有启动Campaign。下一次真实路由若再次遇到上游错误，可直接由新字段核对是否进入等待；不能把模拟合同测试替代真实Quest交付。

W7-K直接免费模型完整场景（`TestResults/20261014-120307`）：固定`nvidianemotron-3-nano-omni-30b-a3b-reasoning`的Provider探针通过，实际路由`custom/nvidia/nemotron-3-nano-omni-30b-a3b-reasoning`。完整测试在5次Host决策、1条Native动作后失败：模型进入头人对话后连续三次返回`leave_settlement`作为动作名，Host均在Native前拒绝；没有接受任务，源存档不变且进程清理成功。已进一步改正协议说明：显式标注对话选项ID只能放入`dialogueSelect.arguments.OptionId`，拒绝反馈直接列出当前可点击的确切ID；Host合同测试验证错误响应不产生Native动作并能在之后选对，`AgentHostPackage`及`Docs`通过（`20261014-121044`、`121225`）。这仍是确定性合同证据，下一次真实模型运行才可验证反馈是否纠正。

单机当前玩家客户端以及“游戏内Native Mod身体 + 游戏外本地Agent Host模型循环”已有3/3可重复的技术原型；设置注册、Native-PID/会话绑定及游戏内正常启停另有上述运行证据，不需要第二游戏账号。可重建的首装zip及隔离游戏根Smoke已有证据；第三方Mod管理器实际安装、升级/回滚/卸载由发行后续工作及Epic验收处理。现有证据没有覆盖完整Campaign或跨3D场景持续游玩。多人客户端/共享Campaign由W6另行研究，首发单机证据不能替代多人验收。

W7-K无游戏Provider门禁超时诊断（`TestResults/20261014-143328`、`144834`、`144127`、`145331`、`145735`、`145950`）：两次Provider smoke在外层超时后被杀，均没有启动Campaign。
已确认Harness自身原因：PowerShell `TryParse('', [ref]$default)`会把引用参数清成0，原代码因此把缺省180秒变成0并只等待额外15秒；
本机复现确认。
现在用独立解析变量，缺失/无效值回到180秒、有效值限制5–240秒，脚本内四个边界自检通过，Docs通过`145331`。
另一个独立问题是429/502退避等待原先不受Provider总Deadline约束；
现已将等待与响应读取共用Deadline，自托管回归以250毫秒总期限/5秒Retry-After确认超时后不再发请求，完整包93个Provider合同场景通过（`144127`）。
修复后真实无游戏门禁`145735`成功并返回NVIDIA Llama合成动作；
完整任务阶段`145950`的前置门禁触发`provider-timeout`，提示Host在有限总Deadline内等待FreeLLMAPI限流重试仍无响应，Campaign未启动。
当前Harness超时与重试越界已分别有证据和回归；
真实上游仍间歇限流/延迟，不应再把这类失败归因于游戏逻辑或模型决策质量。

Harness包下载代理探测（`TestResults/20261014-161824`）：每次AgentHostPackage之前的`Test-NetConnection`曾反复在7890端口停留约30秒并打印交互进度；现改为500ms上限`TcpClient`本机回环探测，并用临时listener验证开放端口通过、关闭端口拒绝。Package通过；未绕过7890代理，也不影响产品功能。

W7-K真实模型对话“点击继续”切片（`TestResults/20261014-150844`）：直连免费NVIDIA Llama 11B通过Provider门禁后，Agent在自然可见的卡利奥克任务标记开始；
5fps游戏窗口录像覆盖1179/1179帧、235.8秒。
模型完成`talkToSettlementHero`并选择`lord_meet_player_response1`，到达原版头人对话的无选项文本屏；
随后5次模型输出在只有`dialogueContinue`可用时仍多次尝试`leave_settlement`或`talkToSettlementHero`，均由Host在Native前拒绝。
决策总数8、Native动作2，Quest未接取、CampaignDay 91077.634未变、源档未变、游戏进程停止。
末帧显示金色“点击继续”；
用户确认点击/按键会推进文字直到可选回答出现。
已将这一视觉事实加入现有交互契约/系统提示，并增加“拒绝leave→dialogueContinue→出现任务选项”的自托管闭环回归；
包测试`TestResults/20261014-153444`通过，但这一新提示尚未由真实模型重验。
不能把此阶段误报成Quest完成。

W7-K真实限流链端到端验证（`TestResults/20261014-153952`）：FreeLLMAPI Provider门禁通过后启动Campaign与连续帧捕获；真实模型首次任务决定收到HTTP429/Retry-After 85，Host按新逻辑真实等待85001毫秒后只重试一次，第二个429提示43秒时因该决定已使用一次重试而fail closed。诊断收据明确`rateLimitRetryAttempts=1`、`rateLimitRetryWaitMilliseconds=85001`、`rateLimitRetryEligible=true`；没有模型决策/Native动作，CampaignDay未变，Quest未接取，源fixture未变、游戏进程清理，视频覆盖607/607帧。该结果验证了502/429重分类和一次429等待确实在Campaign Host路径工作；本轮没有测试前一段“点击继续”Prompt反馈，因为模型在首个决定前被限流。

W7-K System恢复指令真实模型复验与动作审计调整（`TestResults/20261014-165249`、`TestResults/20261014-170725`）：165249模型在Native对话中先返回一次非法`leave_settlement`，收到置于System role的当前恢复指令后成功选择当前`dialogueSelect`；
随后尝试继续对话时返回了缺少`rationale`的结构化动作，Host以`provider-reason-missing`拒绝。
5决策、2个Native动作，CampaignDay 91077.635不变、Quest未接取、源fixture未变、进程停止，录像覆盖602/602帧。
因`rationale`只用于审计且不参与Native安全判定，现将动作rationale改为可选（若提供仍受长度校验）；
action/arguments当前目录严格校验不变，done/等待等控制的reason仍必需。
确定性Provider合同验证无rationale动作可规范化为空审计字段，自包含包95个Provider合同场景通过（170725）。
该调整尚需真实模型复测，也不代表委托完成。

W7-K用户界面反馈后的真实重试（`TestResults/20261014-155314`）：FreeLLMAPI门禁通过，真实NVIDIA Llama又进入村庄对话。
模型仅执行`talkToSettlementHero`，随后在当前只开放三个确切`dialogueSelect`选项时返回`talkToSettlementHero`/`leave_settlement`并重复；
Host原生前拒绝3次并已返回当前OptionId列表。
5次决策/1条Native动作，6996输入/253输出token，CampaignDay 91077.635未变，Quest未接取，源fixture未变；
原生窗口录像542/542帧、108.4秒，进程清理。
该失败发生在“出现可选回答”阶段，而不是用户刚确认的“点击继续”阶段。
基于模型反复忽略用户消息中的requiredNextStep，已新增短System层恢复指令：仅把Host生成的下一步要求提升到System role，不回显模型原文，也不执行确定性动作；
自托管闭环回归`TestResults/20261014-160535`通过，包内94个Provider场景通过。
该System反馈强化尚未由真实模型复验。

### 多人独立客户端候选：共享战役 Mod 的实际边界

当前能对上产品目标的公开参照是 **Bannerlord Coop**，不是 Bannerlord Online，也不是原版多人战斗模式。它把单机 Campaign 改成共享持久战役：每位连接玩家有自己的角色、Party、Clan、部队和资源；服务器维持共享世界。项目当前说明支持 Bannerlord 1.4.8、推荐专用服务器、要求参与者使用相同 Mod 版本，并明确不保证与其它 Mod 兼容。项目路线图将 Quests 列为计划内容，因此不能假定它已经提供本项目所需的任务生态。它的代码是 source-available 而非开源，项目禁止未经许可复制、重分发或再许可代码；我们只能借鉴公开架构契约，不能复用其实现。

| 边界 | 已核实事实 | 对 Chronicle 的含义 / 未知 |
| --- | --- | --- |
| 原版能力基线 | TaleWorlds 官方 Dedicated Server 指南讲的是配置 GameType、启动游戏与 Mission；其示例为 TeamDeathmatch，官方指南没有提供持久 Campaign 中独立玩家角色/Party 的服务器接口。Steam 上的 Bannerlord Coop 被标为 Native 设置下的 Singleplayer/Partial Conversion；它是把 Campaign 改造成共享多人世界的 Mod，不是原版战役自带联机。 | “AI独立玩家”不能只开原版多人战斗服，也不能把同进程 NPC 当成第二玩家。需要选定并兼容共享 Campaign Mod，或自己承担同量级的Campaign网络同步工程。 |
| 服务器与玩家身份 | Bannerlord Coop 的服务器端是世界权威，不是玩家：其开发约定说明 Server 没有 MainHero/Party；实际玩家以客户端连接，各自控制角色、Party、Clan。公开服务器说明支持从游戏托管或专用服务器运行，并让其他玩家 Join；共享战役的存档还伴随记录玩家角色/进度的 `.json`。 | 若 AI 必须是真正独立玩家，它需要一个独立的玩家客户端身份和自己的 Native 玩家状态。把 Chronicle 当前单机 Mod 装到专服进程上，或让服务器代替 AI 玩家，都不符合该项目的身份模型。 |
| 权威与线程 | 该项目公开框架约定服务器权威；客户端收到同步，网络处理器触发世界变更时要切回 GameThread 修改游戏状态。 | Chronicle 目前的 C# 协议在游戏 `OnApplicationTick` 中处理本机文件邮箱并直接操作当前 Campaign Native 对象；源码未检出 Multiplayer 网络消息、玩家会话身份或服务器权威同步适配。当前桥不能直接视为多人客户端桥。 |
| 世界时间与断线 | Bannerlord Coop 对外说明共享移动、遭遇、战斗和Campaign进展，并称退出/断线由战役/战斗同步处理；服务端进程独立于连接客户端持续运行。 | 多人服务器给出“玩家进入Mission时，世界由服务器托管而非单机客户端暂停”的架构条件，但公开资料没有逐项说明各类 Mission/战斗期间 Campaign Clock 的精确推进与暂停规则，也没有证明 Chronicle Agent 断线后能自动重连/续跑；这些仍要在隔离测试环境确认。 |
| Steam账号与授权 | 项目要求每位参与者有合法 Bannerlord 游戏副本，使用 Steam 集成并能以 Steam64 身份管理服务器封禁。Steam 官方家庭库说明：同一游戏若要同时由家庭成员游玩，家庭内必须有多份该游戏副本；一个副本不能同时提供两个独立玩家会话。 | 技术上第二个真人/AI玩家必须表现为第二个客户端会话；如果当前玩家也同时在线，就不能让同一份副本同时支撑两份会话。工程成本应按“独立客户端身份 + 第二份可同时使用的游戏授权”估算；第二份授权是否由家庭共享提供，取决于Steam当前规则/游戏资格，不等于一定要为AI账号单独购买。协作Mod对自动化账户是否有限制、同机双客户端是否正式支持，公开资料未完全回答；本卡不购买或注册账号。 |
| Mod兼容与本机状态 | 公开兼容建议要求关闭其它 Mod、关闭 War Sails，并让所有玩家运行相同协作Mod版本；项目当前页面称其它Mod兼容未保证。对照本机 1.4.8 `Modules` 目录仅见原版 `Multiplayer`，未见 Bannerlord Coop 模块；Steam common目录也没有独立 Bannerlord Dedicated Server 安装。 | 现有本机安装和当前大量Campaign Mod列表不能作为已具备共享战役测试环境的证据。若选这条路，须单独安装固定版本及服务器到隔离环境，并验证 Chronicle 与其模块集兼容；不能在当前正式/主力模组环境里直接尝试。 |
| 玩家使用步骤 | 当前公开入门步骤至少要订阅并启用协作Mod；创建/选择 Campaign 保存；启动 Host 或专服；每个玩家另启客户端 Join；确认游戏/Mod版本一致，主机需要保持服务端运行。 | 这比单机需要更多安装、联机和服务端概念；玩家如何把 AI 模型 Runtime 绑定到自己的第二客户端、如何自动启动/看护客户端，尚无 Chronicle 产品路径，也不能要求玩家安装 Codex/MCP。 |

参照来源： [Bannerlord Coop 项目说明/版本/许可](https://github.com/Bannerlord-Coop-Team/BannerlordCoop)、[其多人身份/服务器约定](https://github.com/Bannerlord-Coop-Team/BannerlordCoop/blob/development/AGENTS.md)、[服务器部署与连接说明](https://github.com/Bannerlord-Coop-Team/BannerlordCoop/blob/development/deploy/Server%20Instructions.md)、[其权威同步/线程约定](https://github.com/Bannerlord-Coop-Team/BannerlordCoop/wiki/Framework-Definitions)、[Steam Workshop 项目类型/版本标记](https://steamcommunity.com/sharedfiles/filedetails/?id=3770450698)、[TaleWorlds Dedicated Server 指南](https://moddocs.bannerlord.com/multiplayer/hosting_server/)、[Steam Families 并发游戏规则](https://help.steampowered.com/en/faqs/view/054C-3167-DD7F-49D4)。
这些公开文件可证明项目自述和架构约定，不是 Chronicle 在本机安装后通过运行测试得到的兼容性证据。

阶段判断：多人路线确实能提供“AI作为独立Hero/Party进入同一个Campaign”的产品形态，但它不是轻量地给Chronicle加一个联机开关，而是依赖一个独立共享战役服务器、客户端身份与同步协议；AI仍须占用一个真实游戏客户端。它解决了单机 NPC 路线的身份和世界推进问题，却带来第二个客户端授权、服务端部署、版本兼容以及目前共享战役Mod不承诺兼容其它Mod等成本。现阶段只确认其概念/公开契约匹配，并未在本机运行该Mod，也未验证 Chronicle 可连接；W6 Epic 需要结合单机候选和这些成本再决定首发路线，不能由“技术上可想象”直接定案。

### 历史决策：W6 MainHero Player → 2026-10-18 NPC Actor pivot → 2026-10-19 回归MainHero

W6最初选择AI控制MainHero/MainParty并以StoryMode `Establish Your Clan`为长程门禁；2026-10-18短暂转向NPC Campaign Actor研究。2026-10-19结合已有Bridge/Host的MainHero实测基础和玩家提出的玩法定位，产品方向回归AI自主游玩MainHero，StoryMode四目标恢复为当前首发门禁。本表保留上一轮取舍理由和多人路线成本供追溯，不再是当前方向选择；当前主线以本文件顶部决定及GitHub W7 MainHero Issue为准。

| 历史W6选择因素 | 单机当前玩家客户端 | 多人共享Campaign独立客户端 |
| --- | --- | --- |
| 目标符合度 | 符合用户允许的“AI直接掌控玩家”形式；AI仍是唯一决策者，不要求人类逐步确认。 | 符合“AI为同战役第二玩家且人类同时游玩”的形式，但需要多人身份/服务端。 |
| 实证程度 | 本机原生 Mod/Agent Bridge 已用 Qwen3.5 4B 在 Bannerlord 1.4.8完成购买、三日等待和原生结果核验；3次同模板重复通过。 | 有第三方Bannerlord Coop公开项目支持1.4.8，但本机未安装，Chronicle兼容性/自动化客户端均未验证；它不保证与其他Mod兼容，Quests仍列为计划项。 |
| 不可绕开的成本 | 单游戏客户端与当前玩家身份；当前风险集中于产品级Runtime、前后台/场景边界、进程管理、发行和更广行为覆盖。 | 第二个真实客户端会话、第二份可同时用授权、共享服务器/同步/版本锁定和两端安装；不是只加一个AI NPC。 |
| 2026-10-19当前结论 | 单机 MainHero 自主玩家 Agent 为首发，复用既有 Native Bridge/Host 并以 EYC 四目标通关为门禁。 | 非MainHero NPC/同伴自主权不作当前首发要求，待MainHero纵向闭环后再评估。 |

**首发运行边界：** Bannerlord 内的 C# Mod 负责局部 Native 观察、动作前校验与游戏主线程上的原生动作；模型请求、目标循环与重规划放在游戏进程之外的本地 Agent Host，避免把模型等待放到游戏主线程。由产品入口透明管理 Host，玩家不手工运行 PowerShell/CLI/Codex/MCP。当前文件邮箱可作为测试原型证据，但最终 IPC、进程监护器、游戏内启动/停止UI、Host/模型随包策略和玩家安装更新流程尚未冻结，必须在W7按真实产品闭环验证；本选择不是声称这些交付件已经存在。

**改变选择的证据：** 若产品定义变为必须让人类和AI同时拥有独立Hero，单机路线即不满足该新条件；若单机在受支持的关键Campaign/Mission期间无法安全运行核心闭环，且可用的共享战役Mod实测证明它提供所需身份/时钟语义、允许Chronicle桥稳定接入、满足目标模组范围与授权成本，则重新评估多人首发。仅有Mod宣传页、源码中声明了动作，或“可以想象接入”不足以推翻本选择。

冻结运行实现与发布形态前必须用同一 Agent 循环验证实际进程边界，至少测量：游戏线程占用、模型超时行为、断网恢复、游戏/Host进程崩溃隔离、存档大小、长期记忆规模、多代理并发、版本升级和安装步骤。玩家体验要求始终是单入口；即使内部存在 Host，也必须由产品安装器/启动器透明管理。W6只决定单机首发目标与建议边界；W7仍须实测其运行和交付成本，若证据不支持则修正实现，不把结构决定当成已完成验证。

单机候选最小产品化原型还须从真实玩家启动路径运行同一 Native 行为切片，并记录 Map、Town菜单/等待、战斗和3D聚落Mission各自的观察/动作有效区间；分别中断模型Host与游戏客户端，验证是否能安全停止、回到当前存档后恢复到新Native观察、避免重放已提交动作。对源码已存在但无运行收据的场景标注未验，不能用Harness动作白名单代替玩家闭环。该原型要求用于W6/W7验收，不是宣布当前单机切片已支持所有这些场景。

## 现实参考：AI 效应 + Player2

现有《AI 效应》的安装说明要求玩家先安装 Mod，再单独下载安装 Player2；进入 Mod 设置后选择 `Player2` 作为 AI Backend，使用预设 URL。[AI 效应安装说明](https://www.mountblade.com.cn/news/Bannerlord/2026-01-17/3059.html)

这说明它采用的是：

```text
Bannerlord Mod（游戏内适配器）
        ↓ HTTP/本地或平台接口
Player2（外部 AI Host/平台）
        ↓
模型、账号、额度和 AI 服务
```

Player2 官方定位也是面向游戏和 Mod 的 AI 接口平台，并同时提供模型和玩家入口。[Player2](https://player2.game/)

它不是完整 Agent 架构的必要组成，而是为游戏 Mod 提供统一模型服务的外部后端。这个案例只能证明“可替换后端 + Mod 内提示词/世界逻辑”可行，不能直接证明 Chronicle 的长期自主 Agent 应全部内嵌或全部外置。

Steam 创意工坊或 CurseForge 可以分发 Mod 文件、依赖和配置，但不能可靠地替玩家执行任意外部程序安装。如果最终需要 Host，应由明确的统一安装器或启动器透明管理，不能由 Mod 隐式下载并执行未知程序。

### AI 效应案例带来的架构修正

AI 效应的现有资料显示，Player2 不是它的唯一 Agent Host，而是可选 AI Backend：公开配置同时列出 Player2、OpenRouter、DeepSeek、Ollama、KoboldCpp 等后端；Mod 自己负责生成结构化提示词、读取游戏上下文、保存世界/提示词数据，并通过后端 URL 请求模型。[AI Influence 后端说明](https://www.nexusmods.com/mountandblade2bannerlord/mods/9711) [AI Influence Prompt Control](https://github.com/PiTatva/AI_Influence_Prompt_Control)

当前只冻结两个技术结论：后端必须可替换，游戏动作与结果验证必须留在 Mod 的安全边界内。规划、提示词、长期记忆和技能库运行在 Mod 内还是 Host 内，须通过同一 Agent 循环的可重复对照原型决定，不能由现有代码库存或安装偏好反推。

## Minecraft Agent 全景结论

已核对论文、官方仓库和 Voyager/Mindcraft 关键代码，覆盖与本项目有关的主要架构家族：

| 层 | 代表项目 | 已解决问题 |
| --- | --- | --- |
| 实验环境 | Malmo、MineRL、MineDojo、MineStudio | reset/step、观察/动作、任务、终止、轨迹、批量评测和崩溃恢复 |
| 原生机器人身体 | Mineflayer | 游戏协议、实体、寻路、背包、合成、容器和战斗高层 API |
| 代码技能与课程 | Voyager、Odyssey | 自动课程、成功技能沉淀、检索、Critic、checkpoint |
| 交互式规划 | DEPS、GITM | 描述、解释、重规划、可达性选择和分层动作 |
| 多模态控制 | VPT、STEVE-1、JARVIS-1 | raw pixels 到键鼠、短时控制器和多模态经验记忆 |
| 工程化 LLM Bot | Mindcraft | 命令白名单、中断、超时、循环检测、记忆压缩、技能检索和代码沙箱 |
| 任务评测 | MCU、MineStudio Benchmark | 原子/组合任务、Simple/Hard 条件和批量证据 |

成熟 Agent 不是一个大模型直接“玩游戏”，而是以下闭环：

```mermaid
flowchart TD
    Task[任务定义] --> Planner[长期分解]
    Planner --> Selector[可达性/风险选择]
    Selector --> Skills[技能状态机]
    Skills --> Body[环境桥/机器人身体]
    Body --> Game[游戏运行时]
    Game --> Observation[结构化观察/事件]
    Observation --> Verifier[确定性验证/失败解释]
    Verifier --> Planner
    Verifier --> Memory[轨迹/经验/技能/检查点]
    Memory --> Planner
    Memory --> Skills
    Harness[启动/重置/恢复/评测] --> Body
    Harness --> Verifier
```

缺少环境契约、动作原语、执行后验证、中断、checkpoint 或 benchmark，都会把额外成本转嫁给 LLM 推理。

## 代码级认识

Voyager 实际由 Python 协调器、HTTP 环境桥和 Node/Mineflayer 组成。每轮向环境发送程序与已检索技能，环境执行后返回事件和最终观察；Critic 判断成功，失败状态与 critique 回流，只有成功程序进入向量检索技能库。课程进度、失败任务、技能代码和数据库可 checkpoint 恢复。

Mindcraft 将命令路由、ActionManager、SelfPrompter、History、SkillLibrary 和 Coder 分离。ActionManager 会中断旧动作、设置超时、检测快速/无限循环；History 同时保存短上下文、压缩记忆和完整轨迹；技能按相关性选择；生成代码先检查引用和 lint，再进入受限 compartment。

这些工程保护比“让模型多思考”更重要。

### 参考项目的模型角色与本地基准候选

这些项目没有共同固定的LLM，也不应把论文使用的旧模型名当成今天的性能基线：Voyager论文/代码以GPT-4为主要Action/Curriculum/Critic模型、GPT-3.5承担技能管理；DEPS Minecraft实验用`code-davinci-002`，并比较Codex、GPT-3、ChatGPT、GPT-4及LLaMA2变体；GITM论文使用`gpt-3.5-turbo`承担分解、规划、结构化动作生成和经验摘要；JARVIS-1组合GPT系规划、MineCLIP感知与STEVE-I控制，并用ChatGPT/GPT-4、LLaMA2-70B和Minecraft微调LLaMA2-13B作对照。Mindcraft是持续变化的多Provider项目：截至2026-10-07，develop默认profile为`gpt-5.4-mini`，支持分离chat/code/vision/embedding模型，也列出Ollama和专用Andy-4-Micro本地选项。以上仅是角色/接口证据，不意味着这些旧版本优劣可直接迁移到Bannerlord。

本项目以可替换OpenAI-Compatible Chat Completions Provider作为W3-A真实模型边界，不迁移到代码生成、Minecraft键鼠动作、VLM截图驾驶或固定云厂商。
参考项目的旧模型名仍只作历史角色证据，不直接外推为今天的模型优劣。
Mindcraft的Andy-4-Micro（Qwen2 1.78B Q8）只作Minecraft领域微调对照，不能直接代表Bannerlord能力。
[Voyager](https://github.com/MineDojo/Voyager) · [DEPS](https://arxiv.org/abs/2302.01560) · [GITM](https://github.com/OpenGVLab/GITM) · [JARVIS-1](https://github.com/CraftJarvis/JARVIS-1) · [Mindcraft](https://github.com/mindcraft-bots/mindcraft) · [Qwen3.5-4B](https://huggingface.co/Qwen/Qwen3.5-4B) · [Ollama Qwen3.5 quantizations](https://ollama.com/library/qwen3.5/tags)

本机W3-A本地基准已实际部署并通过一次LiveModel切片：Ollama 0.40.0安装于D盘，`OLLAMA_MODELS`指向D盘，模型为`qwen3.5:4b-q4_K_M`（官方manifest注册层总计3,324,173,934字节）。主机Windows 11 build 26200、15.6 GiB可见RAM、RTX 4060 Laptop 8 GiB、NVIDIA驱动617.14；Ollama启动日志识别CUDA显卡且默认上下文4096。下载由显式7890本地代理经可续传分段传输完成，安装器SHA-256与Authenticode签名验证通过；model、projector、config及元数据blob按官方manifest摘要核验后置于D盘模型库。上述路径和环境值是本机私有配置，不进入Git；Ollama的用户密钥未配置、测试不访问云端。

本机Chronicle Provider配置为loopback `/v1`、`max_tokens`、`reasoning_effort=none`、temperature 0。
Reasoning关闭是针对Qwen3.5该模型在本切片上结构化输出预算的本地设置，不代表所有模型的默认策略。
Provider输入会在模型视图中把大型`mapSettlementTargets`上一回执压缩为最近12个安全目标和最多4个风险目标，并明确总数/省略数；
原始Native回执、Harness追踪与执行白名单不变。
LiveModel运行`TestResults/20261008-034029`通过：模型先调用地图聚落查询（本次原生回执有393个结果），再选观察到的安全萨哥特`town_V1`发出一次Native移动，并在后验状态后主动停止；
查询/移动回执完成、模板存档hash不变、Bannerlord与Agent进程清理完成。
明确窗口视频以10fps完整覆盖，事件帧/联系表生成后成功剪除原始MP4。
一次成功仅证明此模型配置和该Campaign切片可运行，不证明长期规划、Quest闭环、一般决策稳定性或与游戏并发显存/FPS的统计稳定；
Qwen3.5-2B仍是可比较的低资源候选，模型选择和性能仍需重复测量。
[Ollama Windows配置](https://docs.ollama.com/windows) · [Ollama OpenAI兼容端点](https://docs.ollama.com/api/openai-compatibility)

W5-I本地候选`qwen3:8b-q4_K_M`文件安装与短推理通过，但固定补给闭环两轮失败，故不以增大本地模型规模处理该问题。
用户提供DeepSeek API后，Provider真实OpenAI-compatible smoke可返回结构化动作。
旧工作树上曾有3/3成功，但收据均标记tracked tree dirty，不能作为可复现验收。
提交`51c3a8e`后，thinking默认模式的一次干净源码组遇到一次无HTTP响应的连接失败；
Provider现仅对此类请求前连接/解析错误重试一次，不重试超时或已有响应。
默认thinking的`TestResults/20261010-142510`两轮中，一轮结果达标但耗时396.743秒超出300秒冻结限时，另一轮216.358秒通过。
DeepSeek官方兼容接口支持`thinking.type`；
本次实测显示默认thinking可能产生长延迟尾部，因此Provider新增可选`CHRONICLE_LLM_THINKING_MODE=disabled`，且在关闭thinking时不发送`reasoning_effort`，以同模型/同动作契约做延迟控制，不升级模型规模。
提交`df3ac33`后，`TestResults/20261010-145733`按同一DeepSeek Flash配置`thinking=disabled`、`reasoning_effort=none`、同一Native模板完成干净tracked tree的3/3正式重复验收：三轮分别162.877/163.469/164.000秒、均16次决策、一次购买1单位最低价橄榄（9 Denar）、一次`rest(days=3)`、Campaign tick 2→5、最终6人/Food 1.05/Gold 861、零拒绝、录像覆盖100%、源存档不变、成功后MP4删除、游戏进程/Agent session清理；
三份收据均绑定commit `df3ac33de5f30e11488bfc8d402aabdbbcd0e1ab`且`SourceTrackedTreeClean=true`。
相同设置下固定Native补给切片达到冻结验收；
这不证明不同seed或更广泛生涯决策的稳定性。

W5-J五个独立新Campaign矩阵已在`TestResults/20261010-155907`完成；
Native Seed未知，五个Campaign实例ID唯一。
4/5实例在萨哥特可经Native招募准备至6人并配对完成三日等待，1例在两名志愿兵已招募（Party 3/Gold 960）后，当前Town剩余3个Volunteer offer全部`available=false`。
这只证明该Town当前无更多可用志愿兵，不证明其他聚落均无机会。
四个可配对实例的无补给臂均为Food 0.95→0.05、库存0、Gold 900→870；
当轮最低价Native食物报价分别为橄榄11/9/13/9 Denar，购买1份后的供应臂均从Food 0.95增至1.95、结束Food 1.05且库存1，结束Gold分别为859/861/857/861。
两臂源存档SHA-256逐组相同、起始Party/Gold/Food/tick匹配；
CampaignInstanceId不作为Seed或唯一配对依据。
8个成功分支均为Native `rest(days=3)`自然推进、无Harness时钟调用，窗口录像10fps覆盖100%、MP4删除；
临时新档均移除，既有保存清单哈希不变，进程/session清理。
Harness矩阵以5/5全配对为状态门槛而失败，但按本卡验收，4个有效配对加1个有证据的Native招募前置不足已形成完整矩阵；
这不足以声称所有新档都可到达相同起点，也不足以直接开展同起点真实模型矩阵。

W5-K在`TestResults/20261010-181412`以两次独立New Campaign完成：第1次萨哥特原生名额足够；第2次在萨哥特4次招募后Party=5，剩余offer不可用，触发回退。仅凭该Campaign当时`mapSettlementTargets`列出的可见、安全、未围城地点，原版Move到卡利奥克村并通过Native RecruitmentVM以20 Denar招入1名`vlandian_recruit`，Party到6；随后原版返回地图、移动至萨哥特市场Town。这个单例证明已观察到回退可行，不证明所有新档、所有安全目标或长期路线都稳定。测试期间发现并修正Harness两项错误：村庄出现`trade`选项不能证明已到Town；从聚落菜单保存的状态不能假定重载后为Campaign Map。修正后的准备档在离开Town返回MapState后保存，供两臂加载。

从同一准备档SHA-256`931EC4B42070178CFC8F6F224A949F2CD5B91DFC3FFE2D0F553BF586143F5122`加载的两臂起始配置相同，起始CampaignDay差`0.001`日、Campaign实例ID本轮一致（只记录，不假定每轮都一致）。
无补给臂：Party 6、Gold 900、Food 0.95、库存0，Native三日等待结束Gold 870、Food 0.05、库存0；
购粮臂以Native TradeVM买1份橄榄花费11 Denar，起始Gold 889、Food 1.95、库存1，经过相同3个自然Daily tick后Gold 859、Food 1.05、库存1。
Food两个分支都自然下降0.9，购粮优势体现在起始与结束均多1单位Food并保留1份库存，不应误述为日耗下降。
两臂无Harness时钟动作，录像覆盖100%、成功后MP4删除；
源档hash前后不变、准备档/新档删除、Bannerlord及Agent session清理。
该结果完成可达性回退验证与其后固定六人三日Native供给压力对照，但仅为一次槽位耗尽样本；
真实模型评测和多种子回退成功率仍未验证。

架构核对参照了Minecraft项目的实际执行环，而不是只借用名称：Mindcraft任务文件把goal、目标物品/数量、timeout作为可机器评估的任务条件，其evaluation脚本读取任务结束分数；
Voyager每轮执行动作、记录Native环境事件，由独立`CriticAgent.check_task_success`判定是否完成，并把事件/critique重新提供给下一轮。
源码：[Mindcraft evaluation_script.py](https://github.com/mindcraft-bots/mindcraft/blob/develop/tasks/evaluation_script.py) · [Voyager voyager.py](https://github.com/MineDojo/Voyager/blob/main/voyager/voyager.py)。
Chronicle的schema v3有限动作历史解决了模型丢失较早动作上下文的问题，但模型`done`仍只是声明；
W5-I的后验门禁能拒绝不达标结果，却没有把缺失条件交回同一个循环恢复。
后续架构应评估通用目标完成契约/独立Verifier反馈，使不完整声明能基于当前Native状态被拒绝并返回精确缺项，而不是为补给任务编写硬编码路线。

上文末尾关于“后续架构应评估”的表述是本次实现前的差距记录，现已由第一版受限Native完成契约实现：Provider报`done`后，本地只读Verifier核对最多24项允许Native字段与`eq`/`gte`条件；未满足或未知会把逐项条件和当前值反馈给同一循环，不发Native动作，也不把Provider停止冒充成功。契约随Campaign Agent checkpoint保存，重载先重读Native状态；目标已满足则记录`verified-complete`，未满足则带缺项继续。`TestResults/20261010-194136`的AgentLoop阶段通过：确定性Provider两次故意过早报done均未被当成成功，循环收到缺项后继续；不完整契约经disposable Native存档保存/重载后仍被重新判定为未完成。该证据覆盖循环和checkpoint路径，不替代真实模型三次供给目标验收；有限比较器不是任意脚本或通用无限DSL。

### 本地Provider运行核验

W7-K免费路由比较（`TestResults/20261015-085245`、`090038`、`090226`、`090926`、`091708`）：FreeLLMAPI可用目录返回85条；
`auto:noema-free`无游戏Provider门禁通过并返回`custom/nvidia/llama-3.2-11b-vision`合成动作，但完整auto链Campaign只完成一次Native对话后返回无Retry-After的HTTP429，未接Quest。
此前直连NVIDIA Llama真实运行推进到接取Quest、读Journal和地图目标查询，最深入；
随后同一模型在后续运行遇BlockRun socket resets。
Gemini 3.8 Flash虽在目录中，Google实回403 `project has been denied access`；
Cohere North Mini Code的Schema及JSON对象模式回复均被FreeLLMAPI标为`format_ignored`/截断并结束HTTP502。
基于当时证据，下一次原计划仍以已有进展最多的NVIDIA Llama直连复验，而不是把模型尺寸当作根因；
后续7890代理继承和Mistral试验见下文。
所有候选均未完成Quest验收。

最新W7-K真实模型纵切片（`TestResults/20261015-015125`，源码`0a89f71`）：Preflight、Build、Steam修复后的Smoke、自包含AgentHostPackage及真实FreeLLMAPI Provider门禁全部通过；
Provider门禁实际路由为`custom/nvidia/llama-3.2-11b-vision`，703输入/32输出token、无Native命令。
Campaign内模型在20次决策/11条Native动作中通过可见对话接取“卡利奥克需要工具”、读到Journal，并离开村庄查询地图目标；
随后误把当前`village_V1_1`作为工具购买目标。
Agent Host依据当前动作目录在Native前拒绝这次move，因而没有移动或改存档。
FreeLLMAPI日志显示本轮也持续遭遇`blockrun.ai via proxy` socket reset/cooldown，最终Provider失败；
CampaignDay未变、正式源存档hash不变、游戏/Host/session清理通过，5fps视频覆盖3214/3214帧并因失败保留。
此运行没有买工具或交付，不算Quest通过。

针对这个已复现的模型参数错误，Native拒绝反馈现在从当前`move`动作目录提取安全Town ID，并明确允许模型仅用这些新鲜ID重试`move`。此前全局Village工具System提示无条件禁止重复被拒动作，会与此参数纠错冲突；现在基础提示要求遵循Host恢复指令，只有`sameActionRetryAllowed=true`才可对同一动作纠正参数重试，其它拒绝仍明确禁止重复。`TestResults/20261015-021534`自包含Host包测试通过，覆盖Village ID在Native前被拒、恢复指令只列当前安全Town ID、且Prompt区分授权/未授权重复。该恢复逻辑尚未真实模型复验；下一轮必须在当前同一Quest起点检查模型是否改选Town并继续购物，不将这次安全拒绝算作进展完成。

Steam/Smoke启动守卫的真实验证（`TestResults/20261014-223256`、`224145`、`225755`）：`220946`暴露Smoke绕过Agent-Cli的Steam前置检查，游戏在Steam未运行时弹`Unable to initialize Steam API`。现在Agent-Cli与Smoke共用`HarnessStartupEvidence.ps1`的隐藏Steam启动和5秒WebHelper稳定检查；第一次验证发现Windows PowerShell 5.1 JavaScriptSerializer无法处理用于收据的整数数组并报PSMethod循环引用，Smoke结果改为记录Steam状态计数/标量。最终`225755` Smoke通过，Bannerlord到达主菜单且收据成功序列化；完整`225912`阶段中的Smoke也通过。该修复只影响Harness启动前置和证据，不发送全局键鼠。

W7-K模型阶段的上游失败（`TestResults/20261014-225912`）：真实Campaign从卡利奥克可见任务标记开始，Host在首个模型决策没有执行Native动作；
CampaignDay不变、任务仍未接取、源存档不变、游戏/Host进程清理，窗口录像覆盖完整。
FreeLLMAPI响应为HTTP 429，明确记录`Retry-After=75`，Host合规等待85014ms后重试仍失败。
同期FreeLLMAPI本机日志显示NVIDIA自定义路由请求经`blockrun.ai via proxy`遇到`UND_ERR_SOCKET`/`ECONNRESET`及候选cooldown，因此网络/网关路由故障是更有力的解释；
“免费配额耗尽”未被证实。
之后`TestResults/20261015-014649` Provider合成门禁再次通过，真实路由`custom/nvidia/llama-3.2-11b-vision`返回动作、703输入/32输出token、NativeCommands=0；
当前7890代理直连BlockRun与GitHub只读探针均HTTP 200，但不能保证下一次推理稳定。
仍需在最新代码下重跑真实Quest。

2026-10-15 FreeLLMAPI密钥与出站代理核验：用户提供的统一API key已写入Windows User级`FREELLMAPI_API_KEY`，Harness既有`Get-FreeLLMAPIProfile.ps1`从User环境读取后只注入测试进程；
从未打印、写入MCM/日志/命令行或提交Git。
发现当前Codex进程启动时间早于User环境设置，故它自身不含该值；
Harness读取User级值解决本次启动，后续新进程也会继承。
多模型请求同时显示FreeLLMAPI上游TLS/socket断开，但`127.0.0.1:7890`只读HTTP代理探测当时可到达Google/OpenRouter。
为让重启后的FreeLLMAPI复用用户已指定的本地代理，Harness启动网关前现将用户已有代理变量临时传给该子进程；
仅当没有其它代理设置且7890正在监听时，设置子进程`HTTPS_PROXY`，随后立即还原Harness环境。
无游戏真实Provider试验`TestResults/20261015-095850`通过，实际路由`ovh/Mistral-Small-3.2-24B-Instruct-2506`、JSON对象兼容模式、687输入/32输出token、0 Native命令。
随后`TestResults/20261015-100014`的Preflight/Build/Smoke/Package/Provider均通过，但Campaign首轮模型决策在执行任何Native动作前收到HTTP429（`Retry-After=51`），等待49005ms后仍失败；
0个模型决策/Native动作，CampaignDay未变、Quest未接取、正式源档hash未变、游戏与Host已清理、视频帧覆盖100%并保留。
期间OVH路由日志也出现socket/TLS断开，因此本轮只能证明凭据可读、Provider冒烟可通及代理启动继承曾成功一次，不能证明稳定出站或任务能力通过。
后续真实任务复验应先继续使用已有Mistral Provider门禁；
若当前网关/上游拒绝，优先诊断代理与FreeLLMAPI路由健康，不把失败归因于Agent策略。

更新Provider收据后再次无游戏重测`TestResults/20261015-101143`：Build通过，但真实请求因FreeLLMAPI上游冷却/传输失败结束；没有启动游戏，也没有Native命令。它表明仅成功一次的Mistral冒烟不足以证明路由稳定，后续真实任务应先等本机Provider门禁再次成功，再进入Campaign测试。

随后`TestResults/20261015-104326`重试完整阶段：Preflight/Build/Smoke/AgentHostPackage通过；Mistral真实Provider门禁在OVH TLS/socket重置后失败，因此未启动Campaign、无Native命令。此处继续关闭而不是跳过门禁启动游戏；再次运行需先等FreeLLMAPI确认上游可用。

FreeLLMAPI代理恢复后的首次真实模型Quest进展（`TestResults/20261015-102131`）：Preflight/Build/Smoke/AgentHostPackage/无游戏Provider门禁通过，真实路由为`ovh/Mistral-Small-3.2-24B-Instruct-2506`。
Campaign中模型先对当前可见村庄联系人使用`talkToSettlementHero`，再按当时Native选项选择对话、执行一次`dialogueContinue`，接受`issue_offer_player_accept_quest`并调用`questDetails`；
Native活动Quest列表确认出现`issue_64_quest`“卡利奥克需要工具”。
公开Journal文本要求交1单位tools、奖励73单位flax；
进度为0/1。
运行累计9次模型决策（8次有返回，1次Provider超时）、8条Native动作、32172输入/284输出tokens；
CampaignDay维持91077.635，没有到市场购买或交付。
失败末帧仍显示委托人3D对话和金色“点击继续”，说明交付前还需恢复对话/回聚落菜单。
Host因FreeLLMAPI `provider-timeout`安全终止；
测试源档未变、进程已清理、原生窗口录像覆盖100%并因失败保留。
该收据首次证明外部模型能接受并查询这条可见委托，但不代表工具购入/交付完成；
下次须继续Native市场移动与原版交易，且先解决/等待路由超时。

自动免费路由实测（`TestResults/20261015-105130`、`105251`）：无游戏Provider门禁通过，首轮实际路由为`custom/nvidia/llama-3.2-11b-vision`，703输入/32输出token。
随后完整Campaign的Preflight/Build/Smoke/Package/Provider均通过；
真实路由在六次决策/四条Native动作内先后使用NVIDIA Llama 11B、Poolside Laguna XS、NVIDIA Nemotron 3.5 Lightning与Nemotron Ultra，打开当前可见头人对话、选择当前选项并推进文字，但在再次请求时FreeLLMAPI返回无Retry-After的HTTP429且八候选均冷却/不可用。
没有接取Quest；
CampaignDay不变、源存档hash不变、游戏/Host清理、窗口帧覆盖100%且失败视频保留。
自动路由能跨供应商切换，但不代表各候选在当前账号网络下稳定，也没有比直连Mistral更深地推进Quest。
此后`TestResults/20261015-105000`只重跑Mistral Provider门禁，FreeLLMAPI返回`Retry-After=315`且超出Host允许等待上限，未启动游戏。
FreeLLMAPI数据库只读核对显示`proxy_enabled=1`、`proxy_mode=forward`、全局`proxy_url`为空；
因此Harness通过子进程`HTTPS_PROXY`提供7890是其官方环境优先级链的有效输入，数据库未见覆盖该环境的全局URL。
它不能消除代理/上游的间歇TLS重置，也不能把模型目录状态当作可用性证明。

随后`TestResults/20261015-175357`Mistral Provider冒烟再次通过，实际`ovh/Mistral-Small-3.2-24B-Instruct-2506`、687输入/32输出token；但完整重跑`TestResults/20261015-175512`在真实Provider门禁失败，未启动Campaign。FreeLLMAPI返回bounded retry wait超时，日志为OVH TLS断连与候选cooldown。只读`provider_quota_state`中的Mistral quota记录仍为0但重置时间停在2026-09-29、confidence 0.55、strategy unknown；这是过期/低置信缓存，不能据此断言当前免费额度已用尽。后续只能依当前调用回包、路由日志和Fresh Provider smoke判断可用性。

2026-10-29 FreeLLMAPI真实路由核验：Harness原先在FreeLLMAPI请求前优先取通用`CHRONICLE_LLM_API_KEY`，而用户环境中的该变量是DeepSeek密钥、FreeLLMAPI专用密钥另存于`FREELLMAPI_API_KEY`，存在将错密钥发给本地网关的风险。
现由共享`AgentProviderConfigurationValidator.SelectApiKey`按端点挑密钥，覆盖MCM校验、Host启动、Host推理和Harness冒烟：FreeLLMAPI loopback优先专用密钥，其他HTTPS仅使用通用provider密钥；
返回所选环境变量名，不记录值。
实际认证目录GET已通过；
FreeLLMAPI报告199条可用目录记录、其中190条`ready`，但真实请求证明该标记仍不等于推理成功。
`gemini-3.8-flash`一次无游戏冒烟返回429，Google key状态`forbidden`、Retry-After 86400秒；
只读`/v1/providers`确认Google处于rate-limited至2026-10-30 13:44Z，Kilo/OVH/Custom/AI Horde显示healthy。
`gpt-oss-20b`一次冒烟返回429/Retry-After 85秒，回包的`lastSuccessfulRoute=ovh`不能确认本次失败的准确上游。
随后`qwen3.8-27b`真实冒烟通过：实际`ovh/Qwen3.8-27B`、required-tool-call、962输入/118输出token、0 Native命令；
该次Provider契约自测279项通过。
修复了Host provider selftest受用户MaxOutputTokens环境污染：用临时清理再恢复的独立参数运行；
随后另一轮Provider合同测试280项通过。
以当前Native Ransom观察尝试让Qwen从两个真实可见俘虏ID中选一名，Host返回FreeLLMAPI HTTP429/Retry-After 85秒，模型决策与Native动作均未发生；
具体失败上游未知，收据`RansomActionDecisionSmokeFailure.json`，不把`lastSuccessfulRoute=ovh`误当当前失败源。
Native模块隔离编译通过，尚未部署到运行中的Bannerlord。
证据：`TestResults/20261029-204402/FreeLLMAPIProfilePreflight.json`、`FreeLLMAPIAvailableRoutes.json`、`FreeLLMAPIProviderHealthSummary.json`、`FreeLLMAPIProviderHealthDetails.json`、两条失败冒烟收据、`FreeLLMAPIHostProviderSmoke-Qwen38/ProviderSmoke.json`、`RansomActionDecisionSmokeFailure.json`与`CredentialRouteNativeModuleCompile.json`。
以上只验证端点凭据选择、目录/健康只读接口与一个短结构化决策，不是Campaign行动或EYC闭环；
当前Bannerlord客户端仍运行旧DLL，完整EYC门禁未完成。

本地Provider需区分模型目录存在与推理可用。本机Ollama 0.40.1曾缺少`lib/ollama/llama-server.exe`及配套库，目录查询成功但推理进程无法创建。使用同版本官方Windows包修复，包SHA-256为`b394d14436d38032f23190e3f14eb2c6dad5ebbe4e192414f74c8fdca01703ab`，主程序与原安装文件哈希一致；旧库保留于`D:\Ollama\App\lib-incomplete-20261012`，未重下模型。原`qwen3.5:4b-q4_K_M`短推理返回OK（5.19秒、17 tokens），日志确认33/33层GPU加载；服务以`OLLAMA_NO_CLOUD=true`运行，日志在D盘BuildCache/OllamaRepair。此证据仅证明本机推理恢复。单次Provider时限现覆盖响应头与正文，无模型回归验证正文停滞返回`provider-timeout`；真实生命周期完成测试先做有界一token推理预检，避免运行库失效时启动游戏。目录探测本身仍只证明模型登记/服务可达。

游戏内Start启动真实模型Host的地图到达切片已由`TestResults/20261012-184435`核验：commit `da02a1e`，本地4B Provider读取`mcm-start-request`当前快照，4次模型决策、2个Native命令（查询/移动），实际到达`town_V1`，模型done与Native目标一致，控制器进入Completed且Host退出码0。生命周期场景48.85秒，CampaignDay 91077.378→91077.400自然推进；9017输入/90输出tokens，源档hash未变、游戏/Host/session清理通过。早先正常终态曾被Console.In同步等待阻塞；包回归保持stdin打开验证修复，旧调用对照`183747`超时，修复`183822`通过。控制目录补齐observeAgain的整数waitSeconds 1–10约束后上述真实场景通过。该证据只覆盖一次附近聚落到达，不证明任意自由文本目标、完整生涯能力或实际MCM鼠标点击。

游戏内Provider错误路径有独立运行证据：`TestResults/20261012-185348`的缺失模型与`185544`的无人监听loopback端口均只经过Starting→Failed，Host退出码1；对应脱敏failureCode为`provider-model-unavailable`与`provider-unavailable`。两者零生成tokens/零决策/零Host Native命令，无Ready事件，停止后游戏可查询、源档不变及进程/session清理通过。故障设置由严格生命周期Harness模式下的独立MCM设置对象传入，不修改或保存已注册的玩家设置；只写临时profile不能覆盖游戏内Start的当前快照，前一次`184954`夹具正因此未注入故障，已保留为失败证据。

实际游戏父进程异常退出由`TestResults/20261012-192012`核验：受限idle Provider下，在Native PID/Ready握手后仅终止本轮一次性Bannerlord进程，Host在外层清理前0.435秒内自行退出（退出码1）；源档未变，测试显示配置恢复、session清理、游戏/Host均结束。该场景不生成模型回复、无世界动作，不证明在途写动作的恢复，也无法在已关闭的游戏中显示Failed或接收Host终态JSON。早先同场景的UTF-8读取与失效session清理失败保留为工具失败证据，不能混算成功。

停止超时由`TestResults/20261012-192640`实测：只在已授权生命周期/no-model临时目录中让idle Host忽略Stop，游戏经过约5.045秒Stopping后终止自己持有且身份匹配的Host，显示Failed。结束后Native战役仍可查询，无Host世界动作、源档未变及进程/session清理通过；被强制结束的Host不产生正常终态收据。该夹具不覆盖在途写动作，也未同时创建第二个同名Host来验证并行隔离；普通模型Provider不受忽略Stop开关影响。

非Map启动保护由`TestResults/20261012-193445`核验：通过已有Native库存导航进入InventoryState，在库存未关闭时调用已注册MCM Start，控制器Starting→Failed，零Host进程/Ready事件；随后原版Inventory Cancel回Map，Gold/位置与源档不变，进程/session清理通过。这验证非Map的一个实际代表状态，不是全部Mission/Menu上下文矩阵，也不代表在库存画面实际点击MCM按钮的视觉验收。

2026-11-26 本机 Ollama loopback 路线已跑通真实模型决策，不触碰任何上游凭据：`CHRONICLE_LLM_BASE_URL=http://127.0.0.1:11434/v1`、`CHRONICLE_LLM_PROTOCOL=openai-compatible`、`CHRONICLE_LLM_OUTPUT_MODE=json_schema`、`CHRONICLE_LLM_MODEL=llama3.2:3b`，经`harness/Test-AgentLiveModelLoop.ps1 -AgentHostRuntime`由C# Host发起推理。三条门禁决定这条路：

- `harness/Agent-OpenAICompatibleProvider.ps1`只放行loopback:31415的FreeLLMAPI网关（拒绝语逐字为`Live PowerShell model calls are FreeLLMAPI-only; local inference and other endpoints are refused.`）；`harness/Test-AgentHostProvider.ps1`只放行31415/8326/8328。因此旧PowerShell决策循环与provider smoke都打不到本机模型。
- `harness/Test-AgentLiveModelLoop.ps1`只要求openai-compatible、http loopback、无UserInfo/Query/Fragment并`GET <base>/models`预检，是唯一放行口。
- `agenthost/OllamaNativeProvider.cs`对loopback非FreeLLMAPI端点不要求API key；`OutputMode=json_schema`在loopback上不会被降级，真的发`response_format`。

结构化输出是能否决策的分水岭：`json_object`下llama3.2:3b自造`classification`键（`provider-decision-ambiguous`，进度日志`providerDecisionFieldShape="classification:String_reason:String"`）；qwen3.5:4b、qwen3:8b、qwen3.5:9b三档思考模型把预算烧在reasoning上（空`content` + `finish_reason=length`）；`json_schema`下llama3.2:3b用890ms给出合法`{"control":"supportedEstablishYourClanGoal"}`，真机首轮把目标分类成`supported-establish-your-clan`。

Host只接受一组精确动作集，`AgentHostCampaignLoop.SupportedActionProfiles`是单一事实来源：approved 20、battle 12、captivity 2、gold-sale 11、all-supported 42；`--campaign-action-catalog`现在同时发布`actions`与`profiles`，`IsSupportedRequestedActionSet`与`campaign-loop-request-invalid`的诊断都读这张表。`harness/Test-AgentLiveModelLoop.ps1`在载入游戏前比对slice请求集与profile表，匹配不上即报`match none of [...]`。实测声明支持Host的九个切片里只有`-EstablishYourClanAutonomyLoop`（all-supported）与`-CaptivityRecoveryLoop`（captivity=resume,menuSelect）能过这道门；arrival（`mapSettlementTargets,move`）、recruitment（4项）、roadside（10项）、supply（`menuSelect,foodOptions,provision,tradeConfirm,rest`）、village-tools（19项，缺`incidentSelect`）、battle与battle-and-captivity（11项，缺`partyLootTransferOne`）、gold-sale（8项，缺`sellPrisonerOne`/`partyScreenDone`/`partyScreenCancel`）都不在表里，在Host侧必然被拒绝。

第一批真实模型收据`TestResults/20261126-live-host-autonomy5`（llama3.2:3b、json_schema、24决策/1800秒预算、夹具`ChronicleEycDev-freshB-20261123092350-d1a1805e`）：24次决策、28个Native动作、61,121输入token/658输出token、3.3个战役日。行为链为分类`establish-your-clan`→查settlement→向`castle_village_EW6_2`移动→匪徒打断后要求`stop`被拒、只能`observeAgain`→查party→`pursue`→对话选最后通牒→`encounter/attack`（1人队）→被俘→`menu_captivity_end_wilderness_escape/mno_continue`逃脱→选`gold`→移向`town_B1`→再被`mountain_bandits_2289`拦→`pursue`→对话后`leave`不接战→改选`partySize`→移向村庄→两次要求`stop`（一次`observeAgain`，一次`recruitment-model-stopped-with-safe-actions`）→再选`gold`→`gold-sale-budget-exhausted`。终局Gold 0、1人、站在村庄菜单，四个目标全未变。该收据同时证明模型确实在玩（有战斗、被俘、逃脱、拒战），以及3B模型24次决策内没有任何收益。

第二批真实模型收据`TestResults/20261126-live-host-opening1`（同配方、夹具`ChronicleEycDev-opening-20261126`、1000金/1人）：34决策、70个Native动作、61,213输入/770输出token、0.633战役日，`Passed=false`。开局两屏由模型自己提交（`submitStoryModeClanName`与`bannerEditorDone`），随后它真的卖出一件东西：`menuSelect`→`tradeOptions`→`trade`→`tradeConfirm`，Host以任务日志核对金币`1000→1022`，子流程回执`one-native-sale-and-journal-gold-increase-verified`（23动作）。此后训练任务金币路线三次`observeAgain`后以`native-stalled-move-returned-by-training-issue`交回父级，父级`gold`同码收尾（33动作）。

该轮最后失败的机制是收入面的真实缺口，现已修：子流程`nativeStateAfter`为`menuId="village"`、`currentSettlementId=castle_village_EW3_2`、`gold=1022`，`availableMenuOptions`中`trade`为`available=true, enabled=true`（原版村庄菜单确实给玩家交易入口）；而当时`AgentHostEstablishClanGoldSaleLoop`的市场路由只收`type == town`，`BuildActionCatalog`在村庄菜单下产出空catalog与空controls，循环在向模型发请求之前就抛`gold-sale-no-safe-native-action`。两次零模型真机收据证明村庄是真市场：`TestResults/20261126-village-market-1/VillageMarketProbeResult.json`（`menuSelect village/trade`打开`InventoryState`/`mode=Trade`，商人金1000、玩家金2199，买盘4行全为食物）与`TestResults/20261126-village-market-2/VillageMarketProbeResult.json`（卖1件`meat`，报价20，`nativeTransactionAmount=-20`，玩家金2199→2219、商人金1000→980、库存3→2，`campaignDay`与时钟不变）。据此`AgentHostEstablishClanGoldSaleLoop`把市场定义为任何打开Trade的聚落：`IsMarketMenu(menuId)`/`IsMarketTargetType(type)`收`town`与`village`，`FilterSafeTowns`改名`FilterSafeMarkets`，村庄菜单目录现在发`menuSelect village/trade`，空市场后退到该聚落自己的`leave`。仍是事实缺口：村庄商人金1000远低于城镇的53,636/69,253，村庄买盘只有给养，故村庄是出口而非第二个套利点；`mod/AgentTradeAdapter.cs`本就把`isTownMerchantTrade`与`menuId == "village"`分成两条路径，缺的从来只是主机路由。

停滞移动的判据与交接码：`AgentHostNativeMapMovementMonitor.IsStalledNativeSettlementMove`要求`timeControlMode==Stop`、`MapState`、无`menuId`/`escapeMenu`/`inquiry`/`encounter`/`captivity`/`sceneNotification`、`party.isMoving`为真、`targetSettlementId`非空、`targetPartyId`为空且尚未抵达目标（可传`expectedTargetSettlementId`限定）。命中后各子流程各自交接：训练任务回`native-stalled-move-returned-by-training-issue`，金币售卖回`gold-sale-paused-native-move-handoff`，两者都把该目标交回`AgentHostCampaignLoop`重发而不是自行改路。

`harness/Get-ScenarioVerdict.ps1 -RunPath <run>`把一次真实运行读成`Temp/ScenarioVerdict.json`：五项检查（`observations-carry-campaign-state`、`campaign-time-monotonic`、`party-survived`、`every-decision-ended-in-action-control-or-classification`、`run-reached-a-terminal-outcome`）与场景量（决策/动作/停手/被拒/等待/战役日/金币/队伍/粮食/最低士气）。两条口径由这批run校出并已写死：决策形状必须归一化（Campaign loop回`control`或`action`，目标子流程回`{stop:true}`、`{observeAgain:true}`或`{goalClassification}`，只认`control`会把四次停手读成0次）；`campaignDay`必须按序列分别判（决策观测序列非递减、每个子流程窗口`nativeStateBefore<=nativeStateAfter`），把子流程before与决策序列混排会假报倒退——autonomy5的`stops`由0纠正为3，opening1的相邻倒退由3纠正为0。

一次原生交易按请求数量结算整堆，单件上限只存在于旧的调用约定里。`TestResults/20261126-village-market-3/VillageMarketProbeResult.json`（零模型请求，`harness/Test-AgentVillageMarketProbe.ps1 -SellUnits 10`，夹具 `ChronicleW7P-manual-20261101-eyc-complete`）在村庄对单价 8、库存 4 的 `fish` 请求 10 件：`tradeConfirm` 回执 `amount=4`、金币 2199→2231（+32 = 4×8）、库存少 4、`campaignDay` 与时钟档位不变。成交数量 = 请求数量与该报价行库存的较小值，超过库存的请求在原版侧被截断，所以主机侧不能靠截断来保护自己。
金币子流程据此把可卖数量从硬编码 1 改成「1 与该报价行库存」：`AgentHostEstablishClanGoldSaleLoop.BuildActionCatalog` 的 `sellAmounts` 列出 1 与去重降序后的库存值（最多两个大于 1 的值），`TryResolveAction` 用 `amount < 1 || amount > offerStock` 拒单并保持不静默截断，回执后置校验把 `playerCountAfter != playerCountBefore - 1` 改成按 `amount` 比对。自测覆盖整堆接受（`gold-sale-self-test-whole-stack-sale-rejected`）与超量拒绝（`gold-sale-self-test-oversized-sale-accepted`）。
AgentHostRuntime 的切片动作集必须与 `AgentHostCampaignLoop.SupportedActionProfiles` 中某一个 profile 精确相等（`IsSupportedRequestedActionSet` 用 `SetEquals`，分支亦按精确集合路由），因此硬编码的动作列表只要与 Host 发布的集合差一个动词就整场跑不起来。实测 post-7c313e1 只有 captivity（2 个）与 autonomy（`all-supported` 42 个）能对上，arrival/recruitment/supply/villageTools/battle/goldSale 等硬编码切片全部落空；`harness/Test-AgentLiveModelLoop.ps1` 的金币切片已改为从 `--campaign-action-catalog` 读 `gold-sale` profile（11 个动词，含三个 Ransom 俘虏动词），其余切片保持现状。
金币切片的真实失败点不在动作集而在世界：`TestResults/20261126-031238` 复跑通过 profile 门禁后，模型（`providerModelId=deepseek-flash`、`providerConfigurationSource=mcm-start-request`）用 7 个决策/7 个动作走了 `native-visible-hostile-bandit-interrupted-settlement-move`，该 profile 没有 `pursue`/`mapPartyTargets`，父级无从接手，整场以 `goalVerified=false` 结束。这条收据说明金币切片作为验收工具缺少处理「路上被拦」的动作面。
进度日志里的动作目录原先只保留字符串型参数值，于是「主机到底发没发布可选数量」这件事在收据里看不出来：`AgentHostHarnessProgressTrace.SummarizeAllowedActionCatalog` 只认 `value.TryGetValue<string>`，金币切片的记录写成 `Amount: []`，读起来像可选数量未约束；实际结构化输出用整数 enum 约束该参数（自测 `decision-schema-constrains-current-native-string-and-integer-values` 断言 1 与 2 都在 enum 里）。现在整数参数值按数字保留，1 与整堆库存都出现在记录中。
同一个开局夹具上的真实供给比单位上限更硬：`TestResults/20261126-live-host-opening2`（`llama3.2:3b` + `json_schema`、零外部凭据、24 决策、52 动作）只卖得出 1 份 `grain`（`town_ES3`，金币 1000→1022，子流程 `one-native-sale-and-journal-gold-increase-verified`）；第二次选金币目标时同一城镇的 `tradeOptions` 已无任何可卖盘，目录只剩 `tradeCancel`，模型于是离开城镇转训练委托线，19 个动作后以 `training-issue-budget-exhausted` 结束，整场 `goalVerified=false`。金币路线的吞吐由背包里的货量决定，不由单次交易的单位上限决定。
主机侧曾把「卖多少」这件事自己卡死在一件：`agenthost/AgentHostEstablishClanGoldSaleLoop.cs` 已经把整堆库存发布成可选 `Amount`（`sellAmounts`），但同一个切片的邮箱校验 `NativeMailboxClient.ValidateGoldSaleAction` 仍要求 `amount == 1`，于是模型选了 2 件就会在发命令前被 `native-action-not-in-gold-sale-scope` 拒掉——「发布的选项」与「能发送的命令」不一致。现在校验只要求 `amount >= 1`，真正的上限由 mod 侧 `AgentTradeAdapter.DraftTradeItem`（`amount > item.ItemCount` 与金币不足都拒绝）把关；自测同时保留 1 件与 3 件两条合法用例、0 件与买入两条非法用例。
同一条链上买的方向始终没有暴露：`gold-sale` 切片的 `trade` 只接受 `direction == "sell"` 且 `inventorySide == "PlayerInventory"`，而原版侧 `DraftTradeItem` 本身支持 `buy`（`item.ExecuteBuy(amount)`、金币不足即回滚并丢弃草稿）。因此「买低卖高」的算术在原版成立、在决策面缺失，落点是产品事项 #143。
战后战利品进的是**玩家背包**：`mod/Actions/ChronicleAgentProtocol.Actions.Party.cs:164` 的 `inventoryTakeAll` 调 `inventoryHandler.ExecuteLootingScript()`，把 Loot 侧物品整体移到 `PlayerInventory`，这之后它们就是普通货物，可以在任何市场按报价卖出。真机收据 `TestResults/20261126-battle-loot-sale-4/BattleLootSaleProbeResult.json`（零模型，`BattleLootSale` 阶段）：9 件战利品全部入包（玩家可见物品 30→36），走到最近城镇 `town_ES3` 卖 3 件 `salt` 单价 30，金币 2277→2367，商人金 54361→54271，背包 76→73，战役日与时钟档位不动。

交易报价的单价字段是 `inventoryLogicUnitPrice`（`mod/AgentTradeAdapter.cs:545` `logic.GetItemPrice(element, isBuying)`），城镇卖盘上它等于实际结算单价（3×30 = −90 的原版回执）。主机 `AgentHostEstablishClanGoldSaleLoop.GetSellableGoods`（`agenthost/AgentHostEstablishClanGoldSaleLoop.cs:1562-1568`）用「单价 > 0」筛候选因此成立；曾因探针读 `unitPrice` 读到 0 而怀疑此处漏货，实为读数口径错。同一格 `sellOffers` 可以出现多行同货不同价（堆叠与修正分开），成交按被选中那一行的报价结算。

夹具存档 `ChronicleW7P-manual-20261101-eyc-complete` 周边没有敌意队伍（`mapPartyTargets` 只有 3 支商队，`nearbyParties` 无 hostile，gold 2277 / members 25 / day 91179.21），因此自然战斗要么靠地图上另找劫匪，要么用 harness fixture 模式生成 `chronicle_harness_looters`。`BattleLootSale` 用后者，并在收据 `lootOrigin` 里写明 `seeded-fixture-after-native-autoresolve(count=N,naturalDrop=False)`，不把播种来的战利品说成自然掉落。

战役循环与金币切片是两个 slice：一场仗的战利品要变成金币，模型必须先结束战斗子流程回到规划器、再选金币目标，才能把背包里的货卖掉。`opening2`/`opening4` 里这条串法一次都没发生——那两局一场仗都没打，只卖了开局背包里的那一份粮。
金币目标的收入腿与预算顺序（`agenthost/AgentHostCampaignLoop.cs` `ExecuteGoldObjectiveAsync`）：①Native Goods 卖出（`AgentHostEstablishClanGoldSaleLoop`）→ ②领主训练委托（`AgentHostEstablishClanTrainingIssueLoop`）→ ③战斗战利品兜底（`AgentHostBattleSimulationLoop`，`recoverPlayerCaptivity: true`）。②在无可见委托时靠逐聚落搜索发现，止损点是 `MaximumTrainingIssueDiscoveryDecisions = 32`（`agenthost/AgentHostEstablishClanTrainingIssueLoop.cs:13`）个本地决策；③通常数个决策即有结果。

`TestResults/20261126-live-host-opening4` 证明这套顺序会吃掉整场预算：26 决策的运行里，②用了 21 动作 / 26 决策在 `castle_EW3` 与 `castle_village_EW3_1` 之间找委托（城堡本身没有训练委托），金币恒为 1022，最终 `training-issue-budget-exhausted`，③一次未被调用。

现行规则：`TrainingIssueSkipReason(nativeStateReceipt, remainingDecisions)` 在「无可达训练委托」（`HasReachableTrainingIssue`：Journal 里已有训练委托 / 当前聚落 overlay 里有带训练标记的委托英雄 / 村民求助对话已打开）时返回 `no-reachable-training-issue`，在剩余预算 < 32 时返回 `training-issue-discovery-longer-than-remaining-budget`；命中任一即跳过②，把预算交给③，并在回执 `trainingIssueAttempt.skippedReason` 里留痕。
城镇买入腿的主机边界（`agenthost/AgentHostCampaignLoop.cs`、`agenthost/NativeMailboxClient.cs`）：`TownTradeActions` 是独立 profile `{mapSettlementTargets,move,menuSelect,tradeOptions,trade,tradeConfirm,tradeCancel,tradeCancelChanges,inventoryDone}`，不并入 `AllSupportedActions`；`IAgentHostTownTradeNativeClient.ExecuteTownTradeActionAsync` 走独立校验，只允许 `direction=buy` + `inventorySide=OtherInventory` + 小写当前报价 id + `amount>=1`，sell/PlayerInventory/时钟动词在发送前拒绝。

这条边界是 #143 的地基而非完整收入腿：有界决策 loop、额度上限（库存/负重/金币）与 A→B 城净收益收据仍需下一增量。现有 `TestResults/20261126-market-probe-3/4` 只证明 Native 侧买→旅行→卖可行（flax 9→15，单程毛利上限 426，扣 78 日工资净 348），不证明 Host 已把买入开放给模型。

契约 7.717 将买入腿推进到独立可运行 loop `AgentHostTownTradeLoop`：`DecideTownTradeAsync` 在 `supported-town-trade` classification 下、动作集合与 `TownTradeActions` 完全一致且 client 为 `IAgentHostTownTradeNativeClient` 时才接手。它绑定当前 `buyOffers` 与 `OtherInventory` 买入，单次原生买入后以 Gold/物品数量反向变化核实，成功终止结果为 `resultKind=town-trade-buy`、原因 `one native buy verified by Gold/item-count inverse changes`；失败/取消留在受控 profile 内。零模型 `RunContractSelfTests` 与 `05-observation-and-provider.ps1` 断言覆盖机制；本机验证 `TestResults/_selftest-towntrade-717-final.json` 为 `passed=true`、`scenarios=449`、`failed=0`、`modelCalls=0`、`nativeCommands=0`（town-trade 14 条），构建 0 警告/0 错误，`harness/Check-Docs.ps1` 通过且 Docs 数字不变。本条只证明受控零模型自测，不宣称真实模型或游戏运行通过。

契约 7.721 真机补齐两处 Host 机制：① Arena 锦标赛在 `MissionState`，通用 campaign-loop 的 `!MapState` 前置会提前 `campaign-map-unavailable`，因此精确 tournament profile 在 parent 校验后、通用循环前直接分派到 `AgentHostTournamentLoop`（独立 handler-scoped prompt，不读地图）；② 原生 `ExecuteJoinTournament` 后 `canPlayerJoin` 仍为 true、`isCurrentMatchActive=true`，`BuildActionCatalog` 必须只在 `!isCurrentMatchActive && canPlayerJoin` 时给 Join，比赛激活后只给 Skip/Watch/Leave，否则模型反复 Join 死循环。真机 `TestResults/20261127-tournament-live-catalogfix`：本地 llama3.2:3b 解析出 NPC 胜者 lord_1_48/约戎、playerWon=false、胜/奖不虚报、7 个原版 handler、0 外来动作、Campaign 日/Stop 时钟不变，TournamentVerified=true；这是 #141 本地模型观察回执，不证明玩家胜利或奖金。

契约 7.722 同起点双跑实证：`TestResults/20261127-divergence-towntrade-A/B` 在完全相同的可观测起点上两跑都完成一次原生买入，动作名路径一致但买入商品分为 grain 与 tools，构成目标选择层的真实分化。判据据此区分 `actionShapeDiverged`（动作名）与 `argumentDiverged`（动作+参数）：前者假、后者真、整体 `diverged=true`。这证明「同起点是否分化」要连决策参数一起看，只看动作名会把不同选择误判为收敛。

契约 7.723 招募决策面事实：招募 catalog 的 `ownerId`/`troopId`/`slot` 是平行数组，合法 offer 是三元组而非笛卡尔积；Host 现在在 catalog 上发布 `legalTuples` 绑定精确配对并让 prompt 指示模型使用它。这来自健康 opening 检查点真机 `recruitment-rejection-limit` 根因（模型组合出不存在的 ownerId/slot 配对），不是原生拒绝逻辑缺陷。

契约 7.724 schema 事实：本地 Ollama 的 json_schema 决策 schema 不能只给平行 argumentValues enum，否则 3B 模型仍会跨 offer 拼出 ownerId/slot 无效组合。`BuildDecisionSchema` 对带 `legalTuples` 的招募动作改出 arguments `anyOf`（每个分支固定一组 ownerId/troopId/slot/confirmPartySizeWarning 的具体值），让结构化输出本身只接受原生合法 offer；这是真机 legalTuples 两跑仍不稳定后的位置修复，不依赖模型阅读 catalog 能力。
真机 `TestResults/20261127-eyc-autonomy-opening-tuples3` 验证：6/6 招募决策均落在合法 tuple，`partySize` 1→7，终止原因不再是 `recruitment-rejection-limit`；schema 层 tuple 约束是招募决策面缺陷的正确修复位置。整体四目标仍受 #130 世界状态/小模型/预算边界限制。

契约 7.725 重规划事实：`gold-sale-no-safe-native-action`（GoldSaleLoop 在当前 catalog+controls 全空时抛出）与 renown 的 `no-safe-action` 语义对称，必须在 `IsSafeObjectiveRouteUnavailable` 的 gold 分支封锁该路线，让 planner 转去其它 EYC 目标；封锁按 Native route fingerprint 变化解除，不永久禁止 Gold。这修正真机里 planner 反复重选不可达 Gold 路线至预算耗尽的问题。
真机边界说明：`TestResults/20261127-eyc-autonomy-goldblock-725` 复核未走到该 termination（改走劫匪打断+partySize 中断+预算耗尽），因此不把它写成修复的真机验证；该修复由自测/门和 tuples3 历史真机支撑。#130 完整闭环仍受世界状态/小模型/预算约束。

契约 7.726 共享 ledger 事实：EYC 父循环跨嵌套子流程复用一个 `DecisionRunLedger`；`AgentHostCampaignLoop` 回执必须把 `ledger.Trace.DeepClone()` 后挂出，不能挂 live 节点，否则第一个回执被 `AdoptDelegated` 消费后第二次调用抛 `NodeAlreadyHasParent`。renown 夹具真机复现了此异常（与模型/世界无关），已修并加自测。

#130 EYC 闭环边界（2026-11-27）：`TestResults/20261127-eyc-autonomy60`（1人0金 freshB 夹具、llama3.2:3b、60 决策）以 `establish-clan-autonomy-budget-exhausted` 结束，gold 目标三种失败分别是无可见劫匪、原生拒绝动作、预算耗尽安全回地图；四目标未完成。这是贫瘠起点+小模型+预算的综合边界，不作为游戏代码缺陷或产品通过证据。

契约 7.722 登记 #142 同起点分化判据：只有夹具哈希、源提交、目标、模型与输出预算全部相同的 run 才可比较路径，且必须各自有完整 Host 收据；路径指纹来自完整 trace 的 Native 动作序列。可比 run 少于两个时不得声称分化。这是判定器而非模型能力，当前收据分属不同 commit/goal，按设计不产生分化结论。

契约 7.721 把 tournament 分类控制作为 profile-only opt-in：只有请求动作集精确等于 TournamentActions 时才暴露 supportedTournamentGoal，通用 MCM 与 safe-settlement classifier 不含该分类。-TournamentLoop 从 Host catalog 读取 tournament profile 并要求当前 MissionState 已可见 available=true 的 TournamentVM；模型只能使用五个原版 handler，成功必须由 resultKind=tournament-observation、Native isOver+result.resolved、playerVictoryVerified 与原生 playerWon 一致、rewardVerified/renownVerified=false、无外来动作与 Campaign 时间不变共同证明。handler 完成不等于玩家胜利或奖励；旧 NativeTournamentWinnerFollowup 仅证明 NPC 胜者观察（playerWon=false、Renown31→31）。真实玩家入口与夹具仍待真机核实。

契约 7.720 保持游戏侧 campaign terminal receipt 的精简合同不变：stdout 仍只有结构化 outcome/cost/failure 字段，不含 trace、free text 或完整 buy receipt。Harness 独占的完整结果通道写入授权 TestResults 临时目录下的 `AgentHostCampaignLoopResult.json`，要求 CHRONICLE_HARNESS_MODE、CHRONICLE_HARNESS_TEMP、CHRONICLE_REPOSITORY_ROOT 齐备、临时目录落在 repo 的 TestResults 子树内、request 与 loopResult 的 runId 相同；写文件失败不得影响游戏侧 receipt。`Test-AgentLiveModelLoop.ps1` 先清理旧文件，Host 退出后用 runId、status、termination.reason、termination.goalVerified 对齐 terminal receipt 后才把完整结果交给验收，避免 town-trade 的 buyReceipt 和 trace 被压缩收据隐藏。零模型自测覆盖授权写入、错 runId 与外部 temp 目录拒绝。
Harness 必须在 Host 子进程 `Start()` 前设置 `CHRONICLE_REPOSITORY_ROOT`，买入验收用 `buyOffers[0].inventorySide` 而非 commit receipt 的 `inventorySide`（原生 commit receipt 只有 amount/direction 与 Gold、物品、时间后置字段）。真机证据 `TestResults/20261126-towntrade-live-llama32-720c`：本地 llama3.2:3b 自主完成一次原生买入 tools ×1，Gold 2277→2137、玩家 0→1、市场 12→11、town_ES3、Campaign 日/Stop 时钟不变、postconditionPassed=true，TownTradeVerified=true；这是 #143 的本地模型真机回执，不覆盖外部模型或真人交易。

契约 7.719 的 town-trade 真机切片只打开 profile-matched 的目标分类与买入 receipt 验收，不扩成通用交易能力。Host 仅在请求动作集合精确等于 TownTradeActions 时暴露 supportedTownTradeGoal；harness 的 -TownTradeLoop 从 Host catalog 读取 town-trade profile，拒绝手抄动作或缺失 profile，成功必须由 resultKind=town-trade-buy、buyVerified=true、原生 buyReceipt 的 Gold/物品反向变化和时间不变共同证明。本地模型能否在买入夹具上完成这次动作属于 receiver/模型证据，不可由 Host slice 或零模型自测代替。
第一次真实本地模型有界运行（`TestResults/20261126-towntrade-live-llama32`）证明模型会选 `supported-town-trade` 并走完 `mapSettlementTargets`、`move town_ES3`、`menuSelect town/trade`、`tradeOptions`、buy-side `trade`、`tradeConfirm {}`；提交失败暴露 `tradeConfirm` 调用点的期望数量来源错误。合法 `tradeConfirm` 参数为空对象，Host 不能从 arguments 读取 amount；期望量、报价物品和库存侧必须来自前一条 completed Native `trade` receipt 的 `data`。原生 commit receipt 只有 amount、direction 与 Gold/物品/时间后置字段，不含 itemViewModelId/inventorySide，因此这两个字段由 draft 绑定补齐；amount 必须一致、direction 必须为 buy，再验 Gold/玩家/市场物品与 Campaign 时间不变。
修正后的第二次真机重跑仍在 tradeConfirm 失败，字段对读证明这是 Host 验证规则与原生回执形状不一致，而不是 Native 回执本身缺失后置字段；修正后零模型自测绿，尚未取得真机买入通过回执。
契约 7.718 新增独立 tournament observation slice（#141）。`TournamentActions` 五个原版 handler 动词只进 `SupportedActionProfiles`，不并入 `AllSupportedActions`；`AgentHostTournamentLoop` 仅在 supported-tournament 分类、动作集合精确匹配与 `IAgentHostTournamentNativeClient` 下运行，要求当前状态是 `MissionState` 且 `context.tournament.available=true`。catalog 在 `canPlayerJoin=true` 时只给 Join/Leave，否则给 SkipAll/SkipRound/Leave，`isOver=true` 不再给动作；原生 handler 回执只证明 TournamentVM 执行。`TryReadSettledResult` 要求 `isOver=true` 且 `result.resolved=true`，成功结果 `resultKind=tournament-observation`、`playerVictoryVerified` 仅在原生 `playerWon=true` 时真、`rewardVerified/renownVerified=false`。既有真机 `NativeTournamentWinnerFollowup.json` 仍只证明 Native winner observation（lord_1_3/曼忒俄斯、playerWon=false、Renown31→31），不证明玩家胜利或奖励；真人赛事胜利、三维格斗与奖金结算仍在覆盖之外。
### Campaign存档内的Agent目标Checkpoint

本机1.4.8的`CampaignBehaviorBase.SyncData(IDataStore)`会随Native Campaign存档序列化行为字段；
Chronicle用这一入口保存Campaign实例GUID和受限大小的Agent checkpoint JSON。
`agentCheckpointGet/Set`是Mod/Host内部协议，不暴露给LLM动作白名单，并且只允许Campaign Map上下文；
原版世界状态始终以读档后的新Observer结果为准，旧观察快照不是恢复真值。
当前checkpoint v1包含目标、`schemaVersion`、Campaign实例ID、provider停止状态、最后一个已确认Native动作回执的紧凑摘要及最近状态摘要；
`done`只记为`provider-stopped`，并不等同成功判定。
`Agent-DecisionLoop -PersistCheckpoint`在新的Agent运行时写入目标并于每个原生动作/后验观察后更新；
`-ResumeCheckpoint`先获取新Native state，再核对Campaign实例和checkpoint版本，将目标与receipt送回模型。
若最后receipt只是只读`mapSettlementTargets`，恢复时安全地重新查询而不重复世界副作用。

`TestResults/20261008-053911`证明checkpoint和move receipt随Native SaveAs/跨进程Load保存并恢复，Campaign GUID与目标匹配；源模板档不变，测试另存档已删除。真实模型阶段`TestResults/20261008-054805`保存了一个尚未招募的活动目标，关闭首个客户端，再不提供Goal文本重载并恢复；模型从已确认move receipt和当前Settlement menu继续，通过现有RecruitmentVM招募一次（队伍1→2、金币1000→980），没有重复move或招募。两段窗口视频均完整覆盖、生成关键帧后删除，源档hash与进程清理通过。恢复窗口只验证“已确认动作+正常保存/关闭/重新载入”；游戏/Agent在Native副作用提交中途崩溃、checkpoint损坏/迁移、存档模块更换、严格Exactly-once均未证明，失败应重观察/安全重规划而不能盲目重发。

`TestResults/20261008-060006`另外验证Agent Runtime自己退出/重启而Bannerlord Campaign进程保持同一PID：首段真实模型完成目标查询和move并将checkpoint写在当前Campaign内存中；第二段使用新Loop RunId，从同一Campaign实例的Native checkpoint恢复目标与move receipt，不执行Save/Load，未重复move，随后通过当前Town菜单招募一名志愿兵。两段窗口帧覆盖率均100%，关键帧和索引保留、源MP4删除、源存档模板不变及最终进程清理通过。这证明顺序完成动作后的Agent-only Runtime重启；硬杀Runtime、游戏进程崩溃或Native副作用提交中的断点仍未验证。

招募存在“Native成功、Agent回执尚未写回checkpoint”窄中断窗口。checkpoint v1对此动作先写pending command、精确owner/troop/slot、当前人数/Gold、预期人数+1与成本；Runtime重启后仅当新Native状态精确满足预期人数和Gold后置条件时合成已恢复receipt并清pending，否则安全停止且不重放非幂等招募。`TestResults/20261008-062205`使用真实模型+Native RecruitmentVM触发Harness-only Agent进程退出（Bannerlord同一PID保持），确认Party/Gold与Volunteer slot已变但checkpoint last confirmed receipt仍是recruitOptions；新Runtime根据fresh state恢复，不再提交招募，并正常停止。该可恢复规则目前只覆盖RecruitmentVM这个具备明确人数/成本后置条件的动作；其他事务、单独Native Engine崩溃及更宽的并发写入情形未知。

checkpoint输入失败安全边界已由`TestResults/20261008-063503`通过：对disposable Campaign分别放入损坏JSON、schemaVersion=99、外来Campaign实例ID三类Native存档字符串；重载后`ResumeCheckpoint`均在Provider调用前分类失败，决策轨迹零条、Party/位置/Gold/CampaignDay/TimeControlMode不变，模板档哈希一致且所有测试另存档已清理。Harness seed只在visual-capture测试运行，未开放给LLM或普通CLI用户动作。版本迁移和自动修复仍未知/不支持。

## 迁移与拒绝

采用：

- Malmo/MineRL 的环境动作契约；
- Mineflayer 的原生身体分层；
- Voyager 的动作后观察、Critic 反馈和成功技能沉淀；
- DEPS 的失败解释、重规划与可达性选择；
- JARVIS-1 的规划器/控制器分离；
- Mindcraft 的白名单、中断、超时、循环检测、上下文压缩和完整轨迹；
- MCU 的 Standard/Hard 任务评测；
- MineStudio 的批量运行和崩溃恢复。

暂不采用：

- VPT/STEVE-1 的逐帧视觉控制；战役层低频决策不值得承担其成本；
- 在游戏进程执行 LLM 任意生成代码；
- 第一阶段开放式自动课程；
- LLM Critic 作为成功真值；
- 为测试直接写入资源、位置或战斗结果；
- 把全世界状态和全部技能塞入上下文。

## Bannerlord MainHero AI Player 目标架构

```mermaid
flowchart TD
    Operator[玩家设定高层目标/启动/暂停/监督] --> ProductShell[产品启动与运行管理]
    ProductShell --> Runtime[Chronicle Agent Runtime]
    Runtime --> Provider[可替换模型 Provider]
    Runtime <--> Protocol[版本化游戏 Agent 协议]
    Protocol --> Bridge[AgentBridgeBehavior]
    Bridge --> Collector[引擎状态收集器]
    Bridge --> Dispatcher[白名单原生动作适配器]
    Bridge --> Journal[事件/命令日志]
    Collector <--> Engine[Campaign/GameState/UI ViewModel/Mission]
    Dispatcher --> Engine
    Engine --> Collector
    Collector --> Verifier[确定性后置条件核验]
    Verifier --> Planner[MainHero自主目标/计划/重规划]
    Planner --> Skills[可恢复技能状态机]
    Skills --> Runtime
    Verifier --> Memory[目标/事件/技能/checkpoint/完整轨迹]
    Memory <--> Runtime
    DevHarness[开发期 Test Harness] -.启动/遥测/回归证据.-> Protocol
    DevCodex[Codex 仅为开发工具] -.开发期操作.-> DevHarness
    RuntimePlacement[Runtime 放入 Mod 还是由产品透明管理的本地 Host：以玩家交付与故障隔离实证决定] -.运行部署边界.-> Runtime
```

- 游戏内 Mod 是深入 Bannerlord 引擎的原生身体：从当前 Campaign、MainHero/MainParty、GameState、菜单/ViewModel、Mission 与事件生命周期收集信息，并把MainHero Agent意图映射到有前置/后置条件的Native动作；不能用外部脚本伪造游戏结果。
- Agent Runtime 是交付给玩家的自主决策系统，包含模型 Provider、StoryMode长期目标、事件触发、MainHero action planning、Native结果验证、记忆和失败重规划。部署到游戏进程内还是由产品透明管理的本地Host仍需真实产品原型决定；无论边界如何，玩家都只安装/启动一个产品并配置模型一次。
- Codex、MCP、开发用 CLI、Computer Use 与 Test Harness 只属于开发工具，不是交付依赖、产品界面或 Agent Runtime。若 Agent Runtime 位于进程外，它必须随产品被透明部署/启动/更新/停止，玩家不能被要求自行准备 Python/Node 等开发运行环境。
- 游戏进程只执行协议允许的结构化读取与白名单动作；不得执行模型任意生成代码。模型调用不能阻塞 Campaign/UI 主线程。
- 当前`AgentObserver.cs`/`AgentProtocol.cs`已大量绑定`Hero.MainHero`与`MobileParty.MainParty`；这与首发AI Player身体一致，可按已验证范围复用，但不能据此宣称四个StoryMode目标已经自主完成。新增MainHero动作仍须核对原版入口、状态、失败和后验。
- 原版Campaign AI继续模拟其他NPC Party；AI Player通过MainHero原生交互和MainParty执行自己的行动，不注入NPC Party Think评分。单机Mission暂停、遭遇、战斗和场景边界维持原版规则；Agent不宣称世界在Mission期间并行推进。

## 状态、记忆与动作

状态分层：

1. 即时状态：界面、时间、玩家队伍、资源、位置、附近实体和当前遭遇；
2. 增量事件：资源变化、移动、战斗、任务、错误和存档；
3. 工作记忆：目标、子目标、当前技能步骤、预算和风险；
4. 情节记忆：状态—动作—结果—失败原因；
5. 语义记忆：已验证技能、版本、前置和失败模式；
6. 完整轨迹：不可压缩命令、状态、日志和 checkpoint。

每个动作必须声明协议版本、稳定实体 ID、参数、前置条件、成功条件、可恢复/不可恢复失败、超时、中断、清理、重试和幂等边界。自然语言摘要不能替代结构化状态与完整轨迹。

## 当前本机接口风险

历史探针确认过 `MBSubModuleBase.OnGameStart`、`CampaignGameStarter.AddBehavior`、`CampaignBehaviorBase.RegisterEvents/SyncData` 和多个 `CampaignEvents`，但这些证据来自先前本体状态。当前客户端为 `v1.4.8.119303`，进入实现前必须针对当前 DLL 重探针。

当前代码中已有只读 `ChronicleCampaignBehavior` 与 `DailyTickEvent` 计数实验；旧模块加载、行为注册和旧存档日志不能作为当前版本证据。

## Observation knowledge and open contract

原版实体分别暴露 `IsVisible` 与 `IsInspected` 两种地图状态；属性本身不足以证明它们如何对应地图图标、悬浮提示、ALT 部队详情或百科信息。任何 Agent 情报策略都应先核对玩家实际入口与运行时可见结果，不从字段命名推导遮蔽规则。静态面板按需读取，不应默认将玩家物品、队伍、家族、王国和日志全部塞入每次决策上下文。

## Action contracts and coverage definitions

#### 覆盖口径与验收证据 / Coverage and Evidence Contract

本表定义长期有效的分母和判定方式，不维护当前完成数。任务完成状态由GitHub Project Issue表示；单次通过/失败、运行号和原始文件由 `TestResults/<run-id>` 表示。

| 范围 | 分母或判定规则 | 证据规则 |
| --- | --- | --- |
| 玩家行为与观察面 | A-L全域审完并跨域去重后，按核心Campaign ACT族ID计行动分母、按OBS族ID计观察分母；明确排除的特权作弊接口另列，不并入核心分母 | 每条目录记录在来源列引用有效系统编号，且所有126个A-L编号至少被引用一次；Docs同时验证ID唯一、引用已定义和逐系统有目录映射。当前含183条ACT（含1条权限隔离入口）、182核心ACT、74 OBS；`ACT-A06-06`与其可选作弊命令属单独权限扩展；W7新增的OBS-H02-01只补开局Setup可见状态，不重复计名称/旗帜动作；详细事实见对应Research/源码/运行证据 |
| GameState接口 | 反编译枚举的状态类型只是接口分母，不等于玩家行为或 Agent 覆盖率 | 按当前安装DLL重新盘点；API Probe和运行时结果分别标记 |
| 自主 Agent 闭环 | 必须有非测试模型/规划器选择目标、调用白名单动作、验证结果，并在世界变化或失败后重规划 | 确定性Provider、单动作成功或累计动作数量均不能算自主闭环 |
| 历史 MainHero `Establish Your Clan` stress test（非当前产品门禁） | 以StoryMode原版`Establish Your Clan`（`RebuildPlayerClanQuest`）完整成功作为旧“AI接管MainHero”路线的长程压力测试；Tier 1/50 Renown只是其中一项，不代表当前AI Actor产品完成 | 使用一个经原版StoryMode Tutorial结束事件自然激活该Quest的disposable Campaign起点，模型只在Quest真实活动后接管并推进。四项目标为：MainHero当前金币达到2000、MainParty达到当前`BanditDensityModel.GetMinimumTroopCountForHideoutMission(MainParty,false)`人数门槛、Clan Renown达到50、至少招募1名同伴。以原版Quest成功结束及四项后验为旧主角路线证据；禁止注入Quest/资源/进度或固定脚本冒充模型自主。成功奖励25 Renown是完成后的原版后果，不计入前置达标。保留失败/重规划与状态证据并清理fixture |
| MainHero `Establish Your Clan` 当前产品门禁 | 以StoryMode原版`Establish Your Clan`（`RebuildPlayerClanQuest`）完整成功作为AI玩家首个长程Native闭环；Tier 1/50 Renown只是其中一项 | 必须从自然新战役/原版教程流程开始，直到教程结束时Quest自然激活，再由真实模型自主推进。四项目标为MainHero金币2000、MainParty达到动态藏身处战斗人数门槛、Clan Renown 50、至少招募一名同伴。以原版Quest成功结束和四项Native后验通过为最终证据；不得注入Quest/资源/进度或使用固定脚本冒充自主。成功奖励25 Renown不计入前置达标；保留失败/重规划证据并清理disposable fixture |
| 视觉证据 | 仅用于结构化遥测不能判明的真实界面迁移；采集窗口、帧覆盖、索引和源视频清理均需验证 | 关键帧与事件时间线可追溯至同一run；不将截图替代游戏状态真值 |

表中“历史MainHero stress test”行保留此前阶段的定义，仅供追溯；当前W7产品门禁以“MainHero `Establish Your Clan` 当前产品门禁”行作为唯一有效验收。新增动作族先更新完整行为分母和验收定义；命令数、Issue数量和测试运行次数都不代表 Agent 能力进度。

#### 原版机制契约 / Mechanic Contract

| 动作/观察 | 玩家入口与原生后果 | 时间行为 | Agent界面/API边界 | 证据与未知 |
| W7-P候选：城镇锦标赛原版报名、模拟轮次与离场（复用现有TournamentVM接口，不新增人类玩家ACT族） | 玩家到有赛事的城镇，从`town_arena`进入竞技场并通过当前文化的ArenaMaster对话报名；确认后进入当前锦标赛。锦标赛结束界面显示胜者。原版冠军可获声望；报名、跳过轮次或赛事结束本身都不等于胜利/声望 | 竞技场/Mission内Campaign时钟停止；`tournamentSkipRound`、`tournamentSkipAllRounds`和`missionLeave`仅调用各自原版处理，不附加Campaign时间档位。现有运行只核对到测试开始和结束均为Stop，离场后的其他档位恢复语义未由该样本证明 | Host候选仅可在当前原版TournamentVM有效时调用其`ExecuteSkipRound`、`ExecuteSkipAllRounds`、`ExecuteLeave`；不开放`ExecuteJoinTournament`实时赛斗入口。报名仍须经过当前可见的Town菜单/ArenaMaster对话与原版事件菜单。每次处理后重读Native状态；只有`IsOver`后的胜者字段为玩家且原版EYC Journal Renown刷新，才计声望。UI handler包含界面状态与实际比赛参与；TournamentVM handler只适用于已进入该VM的当前界面，不能代替ArenaMaster报名 | 源码及运行路径：`Research/J/TasksEventsAndNarrative.md` J10；`TestResults/20261030-arena-tournament-evaluation/NativeTournamentWinnerFollowup.json`与`TournamentWinnerResult.bmp`。本次Native模拟赛事胜者为曼忒俄斯、`playerWon=false`，Clan Renown 31→31，源档哈希未变。未知：模型是否能自主找到并进入当前可用赛事、真实玩家参赛胜率/奖励与完整EYC集成；用户不确定具体告别句的屏幕结束方式。不得把模拟轮次结束当成功 |
| AI/玩家输入控制权（W7-Q；控制平面，不新增游戏行为ACT） | 玩家通过MCM“启动自主Agent”把控制权交给AI；AI运行中使用Native自定义GameKey请求交还。Native `ScreenManager.EarlyUpdate`按顶层命中Screen/GlobalLayer分发鼠标输入，并把键盘交给焦点层；`MapScreen.OnFocusChangeOnGameWindow`在`BannerlordConfig.StopGameOnFocusLost`为真且Native允许时打开Escape菜单。屏蔽游戏输入与窗口失焦自动Pause是两条不同原版入口 | 输入闸门本身不改变Campaign时钟；AI持有时抑制仅由窗口失焦引起的原版Escape菜单，故不因该保护路径强制Pause/Resume。游戏仍按当时Native time mode自然推进；在AI/玩家交接时不调用时间API | 当前实现：ScreenManager GlobalLayer消费键盘/鼠标UI事件；AI持有期间Mission.InputManager由`EmptyInputContext`屏蔽物理Mission动作；Native GameKey在玩家态启动Agent、AI态请求Stop；停止请求期间保持屏蔽，只有Host进程退出才交还；Native QuickInformation提示当前归属及交还键；Native Agent命令仍直接走既有GameThread API，不经过用户输入。MCM Start/Stop是UI handler；模块`ModuleData/global_strings.xml`已提供类别/名称/描述；`TestResults/20261026-140236/Temp/SmokeResult.json`确认`InputControlKeyDisplayTextLoaded=True`；初版将`GameKeyContext`误设为`AuxiliarySerializedAndShownInOptions`，本机1.4.8 `GameKeyOptionCategoryVM`对此类型只取`RegisteredHotKeys`，不会列出该类的`RegisteredGameKeys`；现改为`Default`并放入`CampaignMapCategory`。Native设置VM按`(GameKeyDefinition)GameKey.Id`生成本地化键名，所以本项Id 0使用`ChronicleAgentControl_Up`字符串资源。`TestResults/20261026-164423/Temp/SmokeResult.json`运行时实例化原版`GameKeyOptionCategoryVM`并确认行可见（`optionsVisible=True`，当前键F10）。实际屏幕排版与玩家点选重绑仍未做视觉验收。Host未能安装图层/Focus guard或切换键冲突时不得启动Agent | 本机1.4.8源码：`ScreenManager.SortedLayers/EarlyUpdate/OnGameWindowFocusChange`、`ScreenLayer.InputRestrictions/InputUsageMask`、`HotKeyManager.RegisterContext`、`Mission.InputManager`、`MapScreen.OnFocusChangeOnGameWindow`已核。`TestResults/20261026-053427/AgentHostLifecycleEvaluationResult.json`通过：运行时Layer探针确认Chronicle层在ScreenManager最上层、`InputUsageMask=All`、焦点与HitTest有效；AI owner先于Host Ready建立，Host进程退出被观察后才恢复player；Bannerlord配置在内存中临时设为`StopGameOnFocusLost=true`，通过原版`ScreenManager.OnGameWindowFocusChange(false)`模拟失焦，Escape未打开，随后恢复配置及Native玩家态许可。该专用测试明确绕过了通用Harness焦点守卫，记录焦点许可基线为True且目标方法只有Chronicle的Harmony owner，因此证实产品守卫独立阻止Escape路径；MainHero位置、CampaignDay、disposable fixture SHA均不变，游戏/Host/CLI session清理。默认F10与`PollHotkeyCategory/AcceptPoll`冲突，Mod自动选空闲Native键并`HotKeyManager.MarkForSave`保存。该测试在游戏进程内临时让`Input.IsKeyDown(LeftMouseButton)`报告按下，并通过原生`ScreenManager.EarlyUpdate/ProcessEvents`验证鼠标事件由Chronicle层消费、不交给下层；Escape由进程内`Input.PressKey`输入，验证键盘事件同样被消费。鼠标探针是引擎输入路由的合成状态，不是桌面物理点击或Gauntlet控件最终回调；没有实测真实OS失焦。`TestResults/20261026-164936/AgentHostLifecycleEvaluationResult.json`通过AI→玩家→AI→玩家往返：Harness在游戏进程内用Native `Input.PressKey`送入当前注册的切换键NumpadMultiply，生产轮询处理后两次Host均完成握手并正常退出；战役位置/时间与存档夹具哈希不变、Native写动作0、游戏/Host/CLI会话清理通过。它是游戏引擎内合成按键状态，不是物理键盘事件或OS窗口操作。未决：物理桌面鼠标/键盘事件、已呈现键位页的视觉布局/物理重绑手势及玩家自定义键冲突的真实窗口行为；Mission/Inquiry/角色创建边界、真实OS焦点变化、Host崩溃/卸载恢复；这些不能从当前生命周期收据外推。 |
| NPC Campaign Party AI Think/`AiHourlyTick`（不是玩家ACT/Chronicle能力） | 无玩家按钮/键盘入口。Native `AiPartyThinkBehavior`按`TickPartialHourlyAiEvent`开始Think，`CampaignEvents.AiHourlyTick(party, thinkParams)`收集各原版AIBehavior候选与评分，再由Native选择并经`SetPartyAiAction`设置目标；`MobilePartyAi`处理短期地图移动/追避/地形 | 只在Campaign AI tick运行时生效；玩家进入Mission时Campaign时间通常暂停，Actor不会并行推进 | 这是NPC原版决策调度，不是人类玩家动作；当前Chronicle的Observer/Protocol仍以MainHero/MainParty为主，未读取ThinkParams/AIBehavior评分，也未绑定NPC Actor。Agent将来可以通过经验证的Actor特权决策入口影响Native AI候选，但不能把它标成鼠标模拟或等同于已实现 | 本机1.4.8源码事实见`Research/F/MilitaryPartiesAndCaptivity.md` F02/F03/F04。未知：能否给指定非MainParty注入候选或策略而不破坏原版事件循环、`DoNotMakeNewDecisions`/原版Think覆盖的边界、模型错误/逾时如何恢复、玩家场景暂停期间的处理；Chronicle没有该能力的运行证据 |
| `ACT-A05-04` Exit to Main Menu / 生命周期测试宏 | Map ESC→Exit to Main Menu→Yes调用`MapScreen.OnExitToMainMenu`，关闭询问/ESC后走`MapScreen.OnExit`→`MapCameraView.OnExit`→`MBGameManager.EndGame`清理Campaign状态；与先QuickSave再Exit不同，此入口不先写Campaign存档 | Campaign结束后不再模拟旧世界；该handler不手工调用Campaign时钟档位 | 生命周期Harness可从Map直接调用同一Native `OnExit`后果，再在旧Host结束、InitialState且Game/Campaign为空时经`SandBoxSaveHelper.TryLoadSave`重载固定一次性档，沿`MBSaveLoad.OnStartGame`与`SandBoxGameManager`调用链进入新Campaign；它跳过询问/UI保存列表，不是产品玩家退出/读档动作，也不进入LLM目录 | 本机1.4.8 `SandBox.View.Map.MapScreen`、`TaleWorlds.MountAndBlade.MBGameManager.EndGame`、`SandBox.ViewModelCollection.SaveLoad.SavedGameVM.StartGame`及`SandBoxSaveHelper.TryLoadSave`已核实。同进程退出/重载运行`TestResults/20261012-211525`通过：同一Bannerlord PID结束旧Campaign、Host退出、Native加载随机名临时副本进入新Campaign；旧Native Session的`move`在handler前被拒，旧/新Session不同、源档hash稳定、临时副本被删、进程/session清理通过。测试宏不是玩家退出/读档按钮或Agent动作；未据此声称应用进程正常退出、其他存档切换或UI点击已验收 |
| --- | --- | --- | --- | --- |
| W7-P `VillagersInNeed`到村自动对话/PartySize恢复（复用`dialogueContinue`、`dialogueSelect`与RecruitmentVM，不新增ACT族） | StoryMode开始后，MainParty通过原版MapScreen移动首次进入`village_ES3_2`，若`VillagersInNeed._talkedToVillagers`为false，`SettlementEntered`自动打开与`tutorial_npc_questgiver_villager`的原版ConversationMission。用户确认这不是常规村庄交谈/造访入口；NPC会多行说话、可出现玩家选项，对话未完时不能离开。项目首轮不需要进入SneakIntoTheVilla救人Mission；当前对话选项中要走原版推迟/暂缓Villa分支，用户确认该选项会关闭对话并回到沙盒村庄菜单。 | 进入地图移动仍使用Native StoppablePlay自然推进；本轮到达前CampaignDay 91077.375→91077.49。2026-10-29真实新档实测进入对话前StoppablePlay自然推进，MissionState内Native time mode为Stop且连续对话调用期间CampaignDay维持91077.49；dialogueContinue/Select本身不调用时钟 | Source `VillagersInNeed.OnSettlementEntered`→`OpenConversationWithVillager`→`CampaignMission.OpenConversationMission`。Observer当前对话对象由`OneToOneConversationCharacter`读取并随Conversation state schema 28输出`characterId`/`characterName`，每个当前选项还带原版`TextObject.GetID()`所得`textId`，不再仅暴露Hero型`heroId`；这对该非Hero StoryMode NPC是进入受限Host处理的必要身份事实。原版MissionConversationVM的`ExecuteContinue`调用`ConversationManager.ContinueConversation`，玩家回答走`ConversationManager.DoOption`；Chronicle现有`dialogueContinue`/`dialogueSelect`采用相同Native底层调用并要求当前对话无选项/有可点选项。AI需读取当前可见文本和答案，不写Quest变量、不接受“Lead on”启动Villa Mission；拒绝后Conversation关闭，Observer仍为MissionState但menuId=village，原版`recruit_volunteers`与RecruitmentVM已可用；首笔Native招募后回到MapState | 1.4.8 ILSpy `StoryMode.Quests.TutorialPhase.VillagersInNeed`：只对`MobileParty.MainParty`进入固定村庄且`!_talkedToVillagers`触发；`talk_to_villagers_not_skipped_on_consequence`记录Quest交谈状态；最后`Lead on.`令`_startVillaMission=true`，而“I have to take care of something else, first.”仅关闭当前对话。UI语义及对话锁定由用户确认。`TestResults/20261025-232055`真实AI Map move触发了该场景，截图`Temp/TimelineFrames/054-capture-MapState---after.jpg`显示帝国农民和“点击继续”，PartySize旧执行器因MissionState以`recruitment-map-unavailable`安全失败；该运行没有读到选项/拒绝后验。另一次`TestResults/20261026-003516`在加了StoryMode特例Host门控后仍因MissionState失败，说明原对话身份条件未匹配。复核发现Conversation observer仅记录`OneToOneConversationHero`，而StoryMode XML定义的是`CharacterObject` `tutorial_npc_questgiver_villager`；Hero ID不能替代当前Conversation Character ID。AgentObserver现将当前对话CharacterObject的ID和名字加入schema 27，Host改为按确切CharacterId识别。`TestResults/20261026-002606`AgentHostPackage通过（233 Provider、16 Campaign、9 BattleSimulation场景，模型/Native命令0），FakeNative/Provider闭环覆盖Continue→当前答案→postpone→Village Recruit→Journal验证；这只是Host合同，不是实机或真实模型验收。2026-10-29全新Tutorial-skip StoryMode实测完整Native序列：自动对话→Continue→原版两轮问题/装备回答→选择“我得先处理另一件事”关闭对话、未启动SneakIntoTheVilla；同屏招募入口成功消费当轮全部7名志愿兵，队伍1→8、金币1000→860、日工资14，随后原版Trade购买1谷物30第纳尔，Food 1.95→2.95、Gold830，CampaignDay未变。用户此前确认NPC逐段说话/选项可推进及推迟后回村庄菜单。证据`TestResults/20261029-live-storymode/StoryModeVillagePath.json`、`RecruitmentReceipts.jsonl`与关键帧。此为手动Native探索，0真实模型调用；当前唯一未覆盖项是LLM自主决策/Issue #130双新档验收 |
| W2-BH `OBS-J09-01` / `ACT-J09-01` 当前原版Persuasion观察与论证尝试（I10共用，不新增分母） | 玩家确认：说服成功/失败/大成功/大失败机率显示在每个当前对话选项内；进度显示为若干圆圈，某次任务有3个圈即需达到3次进度，但具体目标按任务变化。Native `MissionConversationVM.Persuasion`提供progress/goal和对应圆圈；`AnswerList`中每项`ConversationItemVM.PersuasionItem`有成功/失败/暴击率与推进/阻断标记。Task自身没有独立剩余attempt计数。玩家选择当前可用说服句后，Native `ConversationManager.DoOption`运行原选项handler；`Persuasion.CommitProgress`按模型和随机数结算，Quest/恋爱/外交后果由各自Dialog consequence决定 | 对话/论证本身不显式推进/暂停Campaign；目标语境的时间、关闭对话后的时钟恢复仍需运行确认 | `persuasionDetails`按需读取当前Native `GauntletMapConversationView`的PersuasionVM与AnswerList，不枚举Task隐藏候选。Persuasion `dialogueSelect`还要求论证确实在当前Native AnswerList中且可用；否则拒绝，不绕过UI进入Native候选列表。非Persuasion Conversation路径不因此改变 | 1.4.8静态反编译`MapConversationVM.DialogController`、`MissionConversationVM.AnswerList/Persuasion`、`ConversationItemVM.PersuasionItem/ExecuteAction`、`PersuasionVM`及Native `SPConversation.xml/ConversationItem.xml`确认VM和界面绑定。`TestResults/20261006-204936`验证当前Native AnswerList为空时不泄漏CurOptions并拒绝隐藏候选。正向证据`TestResults/20261007-033330`：等待真实Map Conversation VM把当前NPC回应行呈现在AnswerList后，视觉Harness只在那一行上注入临时Native PersuasionTask/Argument及Native `PersuasionOptionVM`，不重建CurOptions或切换对话人物；`persuasionDetails`与引擎帧匹配该可见行的60%成功、26%失败、0%大成功、13%大失败，并显示0/2圆圈。Agent通过既有`dialogueSelect`提交该当前可见行，Native答复文本显示“成功！”，原版Persuasion进度由0/2变为1/2且圆圈状态为[亮,灭]；对话进入NPC原生后续句，测试源档hash不变、进程退出。此处PersuasionTask与论证由Harness临时注入来验证真实Native VM、概率模型与Option consequence链，不代表任何Quest/Courtship/Defection自然触发或其宿主后果已覆盖；不同Task host及对话时钟仍未知 |
| W2-BG `ACT-G03-01` 实时战斗Mission请求退出与处理确认 | Native `MissionScreen.HandleInputs`收到`ToggleEscapeMenu`后分发到MissionViews；`Mission.OnEndMissionRequest()`按顺序询问当前MissionLogic，可拒绝、呈现Native Inquiry或结束。`BattleEndLogic.OnEndMissionRequest`：MainHero活着且靠近敌人时拒绝并发QuickInfo；否则显示原生撤退确认Inquiry，确认回调`Mission.OnEndMissionResult` | 实时Mission期间Campaign day保持稳定/Stop；退出请求和回应不藏`advance/pause` | `missionRetreat`现请求Native `Mission.OnEndMissionRequest()`；Observer在MapState/MissionState都暴露当前Native Yes/No Inquiry，Agent可用当前token通过`respondInquiry`显式取消或确认。不直接调用`Mission.RetreatMission()`。Native物理键/TAB画面映射仍未知，当前产品动作调用同一个Native Mission handler；近敌拒绝与Native Inquiry条件仍本体裁决 | 1.4.8反编译`MissionScreen.HandleInputs/OnEscape`、`Mission.OnEndMissionRequest`、`BattleEndLogic.OnEndMissionRequest/TryExit`。`TestResults/20261006-184320`真实AlleyFight中显示“放弃战斗？”与“好/取消”Inquiry并暂停Mission；取消后Mission/Alley/Roster/主角不变，再请求并affirmative后仅原生回调结束，进入`alley_fight_lost`，Alley归敌、Alley roster清空、MainHero1HP/wounded，资源/关系/Campaign day/Stop等待和源档hash稳定，进程清理。物理按键映射、其他战斗类型及TAB/暂停HUD界面未覆盖 |
| W2-BE/BF `ACT-D08-06` 玩家Alley遇袭后的和平交出与迎战分支 | Town→`manage_alley`当前UnderAttack时显示`confront_hostile_alley_leader`和响应期限；与`UnderAttackBy.Owner`进入Native地图对话，选`alley_talk_start_normal_4`和平交出，`abandon_alley_from_dialog_consequence`移除PlayerAlleyData并调用`AbandonTheAlley()`，Owner转给攻击方且普通驻军返还MainParty。选择`alley_talk_start_normal_3`则打开专用`AlleyFight` Mission，不是MapEvent/BattleSimulation。该ACT尚不等于具备自主赢下实时Mission的能力 | Native和平对话与Handler不显式推进/暂停；战斗Mission及Native退出确认前后Campaign day/raw Stop/`isWaiting`稳定。迎战不会有地图坐镇结果，真实MainHero在3D Mission由Player控制 | 产品只选择当前真实可点击行，不直接调用Abandon或写Owner/Roster。陌生攻击者首遇先走通用自我介绍；结束初见再回巷子菜单重新Confront，才显示迎战/交出。Harness仅预置UnderAttack；和平交出与迎战均必须从当前对话行提交。`missionRetreat`现调用Native `Mission.OnEndMissionRequest()`呈现当前Inquiry，再由Agent显式通过`respondInquiry`选择取消或确认；不直接调用`Mission.RetreatMission()`。退出确认不等于赢下战斗，也不把Alley Fight扩成通用Mission战斗自动化 | 源码链见`Research/D/SettlementsAndTerritory.md`/`Research/G/BattleAndTactics.md`。和平分支`TestResults/20261006-043226`通过：无袭击时Confront不可用；和平行提示失去巷子，返回Town Map、PlayerAlleyData移除、Owner交敌、普通驻军6人回主队，资源/关系/时钟/hash稳定。迎战入口`TestResults/20261006-174559`直接进入`MissionState`（`vlandia_town_e`、Battle、17活动Agent、MainHero Player-controlled），开场帧无自动结算入口。原生退出请求/Inquiry/确认三段`TestResults/20261006-184320`通过：弹出“放弃战斗？”与“好/取消”且Mission暂停；取消后仍在Mission、巷子/双方Roster/主角健康未变；重新请求并确认后回`alley_fight_lost`，巷子交攻击者、巷道Roster清空、主角1HP并标记wounded。Gold/Influence/关系/Campaign day/Stop等待和源档hash稳定，进程退出。物理键映射及TAB完整暂停HUD仍待用户观察核对；未实现/验证巷战胜利、死亡/伤亡去向和自然攻击触发频率，不宣称Alley Fight已完成 |
| W2-BD `OBS-G03-01` / `ACT-G03-02` 在友好Location Mission发现并接近已生成角色（复用现有分母，不新增ID） | 原版入口以Town `town_streets`→center Mission为验证场景；Mission只存在已实例化的当前场景Agent。用户确认玩家在酒馆场景走近人物后按F交谈；这只记录酒馆玩家输入，不外推交互提示、精确距离或所有场景NPC资格。Chronicle通过当前目标的原版`Agent.OnUse`交谈，不模拟键盘输入。MovementAxis改变MainAgent场景内位置；新导航路径用`SandBox.AgentNavigator`走原生NavMesh，不传送；接近后仍通过原生`missionInteract`触发角色Conversation | Mission内Campaign时钟Stop；场景查询只读；MovementAxis/有界导航租约不修改Campaign地图位置或显式时间档；AI Navigator租约到期恢复Player controller | 按需`missionSceneAgents`返回当前友好Location Mission中的活动人类Agent身份/位置，不是Campaign全局名单，也不宣称相机视野/无遮挡可见；远距导航必须来自同一Mission、60秒内的场景查询并重读目标。`missionInteract`仍限12单位局部观察及原生距离/许可，不直接启动ConversationManager | 本机1.4.8 `MissionMainAgentController.ControlTick`、`MissionMainAgentInteractionComponent.FocusTick`、`SandBox.AgentNavigator`、现有`missionInput`及当前`Mission.Agents`链已核。`TestResults/20261006-021538`实际返回当前Mission 144名活动人类Agent；未先查场景时远距导航被拒。对`CharacterObject_4347`从249.312单位执行4段NavMesh租约，距离依次到187.746→140.980→60.329→1.417，各段恢复Player controller；随后原生`Agent.OnUse`成功打开其Mission Conversation，身份匹配且志愿者提问行可点击。全程Campaign日/Stop/waiting、Alley/Party成员/Gold/Influence、源存档hash不变，进程退出、不选对话。`TestResults/20261006-021951`既有Tavern RansomBroker本地交谈回归通过。场景范围之外、敌对/战斗Mission与普通全局观察不覆盖 |
| W2-BC `ACT-D08-05` 与当前玩家Alley负责人对话领取每周志愿兵 | `AlleyCampaignBehavior`只会在与本Alley `AssignedClanMember`的Native Conversation中提供志愿兵分支；玩家先选`alley_talk_start_player_owned_alley_manager_answer_2`询问，有兵再选择`alley_talk_start_player_owned_alley_manager_volunteers_3`确认，No/暂时不需要为`alley_talk_start_player_owned_alley_manager_volunteers_5`。原生Yes handler将当期Roster加到MainParty、发QuickInformation、更新`LastRecruitTime=CampaignTime.Now`；源码无Gold扣费或容量Inquiry | 查询/选择handler不显式推进Campaign；两个disposable分支前后 CampaignDay/raw `Stop`/`isWaiting`稳定。每周门槛读取CampaignTime，Mission/对话期间不追加`advance/pause`；对话结束仍留在Location Mission | 完整玩家入口是Town `town_streets`→center Mission→按需查询当前Mission角色→原生有界NavMesh接近→进入12单位普通观察后由`missionInteract`触发Native Conversation。`manage_alley`只开地图管理页，不是谈话/3D入口。产品Agent只看到真实Native句子/选项；Harness可定seed用于独立分支夹具，但隐藏`RandomFloatWeekly`及模型Roster不进入Agent观察/决策 | 入口/通用场景动作W2-BD见`TestResults/20261006-021538`，Tavern RansomBroker回归`20261006-021951`。两独立招募分支`TestResults/20261006-032913`通过：暂无分支测试seed=2，Native显示“还没有呢……最好下周再来问”，无Yes/No招募项，Roster/LastRecruitTime/Gold/Influence不变；有兵分支对话显示`2暴徒+1山民+1土匪人`，先选“No need”无写入，再重询并确认Yes，MainParty增长`gangster_1 +2`、`mountain_bandits_bandit +1`、`mountain_bandits_raider +1`，Gold 1000、Influence 0不变，LastRecruitTime由0更新到CampaignDay 91077.400107。为测容量，测试基线19/20，原生提交后23/20且没有Inquiry；该结论仅适用于此对话handler。两分支都选择“算了”回到Mission后清理进程/未改源档；本项其他巷子/周随机种子及超出本测试Roster的行为不外推 |
| W2-BB `ACT-D08-01` Campaign Map `town→manage_alley`玩家Alley菜单入口 | 玩家在含有效玩家Alley的Town菜单选择显示为“进入巷子”的`manage_alley`；`AlleyCampaignBehavior.go_to_alley_on_consequence`以`GameMenu.SwitchToMenu("manage_alley")`转入Alley管理GameMenu，初始化另向当前`GameMenuManager.MenuLocations`加入Settlement的`alley` Location；返回走当前Alley菜单Native `back`/`leave_alley_menu_consequence` | 1.4.8运行在Stop基线中，进入/返回前CampaignDay/raw mode/`isWaiting`稳定；菜单选择不暗藏`advance/pause` | 只从当前Town `menu`观察中选择Native enabled `manage_alley` option；返回只选当前`manage_alley`实际`back`选项。产品调用通用`menuSelect`的当前option handler；直接`SwitchToMenu`仅作为Harness夹具预置。MenuLocations注册不能解释为3D场景/mission已启动 | 本机1.4.8源码`go_to_alley_on_condition/consequence/manage_alley_menu_on_init/leave_alley_menu_consequence`确认菜单与Location registration链；运行`20261004-052453`：Town原版option enabled，真实`menuSelect`进入后仍是`MapState`且`mission=null`，UI是在Campaign地图上显示Alley背景板的管理菜单，不是3D Mission；Native `back`返回`town`。Alley业务Roster/Owner/Leader/Gold/Influence不变，Day=91077.400065/raw Stop/`isWaiting=true`稳定，源hash相同、进程退出。证据`TestResults/20261004-052453/Temp/AlleyEntryMenuResult.json`和三张Native帧。该入口本身不启动可对话的3D角色场景；如何从玩家入口进入Assigned Alley Leader实际对话仍未知 |
| W2-BA `ACT-D08-04` Campaign Map Native abandon-Alley confirmation | 玩家在当前Town的玩家Alley `manage_alley`选择`abandon_alley`，原版切至`manage_alley_abandon_are_you_sure`；No调用`go_to_alley_on_consequence`回`manage_alley`；Yes由`AlleyCampaignBehavior.abandon_alley_consequence`移除`PlayerAlleyData`、调用`PlayerAlleyData.AbandonTheAlley()`并请求`town_outside`。非ClanScreen且不在袭击中时，普通Alley守军回MainParty、Alley roster清空、Owner置null；underAttack会把owner交给攻击方，本项排除该分支 | 普通GameMenu转换，不是等待菜单。两个disposable分支的CampaignDay都保持91077.400/raw `Stop`；`isWaiting=true`保持稳定。未调用`advance/pause` | 只选择当前`manage_alley`/`manage_alley_abandon_are_you_sure`真实显示且enabled的Native menu option；No是可恢复取消，Yes属于不可逆游戏动作并须Agent有明确放弃目标。不得直接调用`AbandonTheAlley`、移除PlayerAlleyData、写Owner或转移Roster。首版只限Town菜单No/Yes；攻击状态、对话/Clan面板入口排除 | 本机1.4.8源码：`abandon_alley_are_you_sure_consequence`只切确认Menu；`abandon_alley_yes_no_on_init`校验PlayerAlleyData；Yes先从Native行为list移除，再`AbandonTheAlley()`并调用`town_outside`。`PlayerAlleyData.AbandonTheAlley(false)`把普通兵加入MainParty并由`DestroyAlley`清空Roster/Owner。运行`20261004-050635`以两个隔离进程验证：Town确认页中文选项为“是/否”；No回`manage_alley`且Owner/负责人/双方Roster/Gold/Influence不变；Yes实际回到Town菜单（观察menuId=`town`，引擎帧显示“你已经失去了巷子帮派的所有权”），Owner为null、PlayerAlleyData消失、vlandian_recruit从MainParty 7→13、Gold/Influence无变化。源Campaign hash相同、两分支CampaignDay/raw档/waiting稳定、两个进程清理；证据`TestResults/20261004-050635/Temp/AlleyAbandonmentResult.json`及六张Native帧。源码目标Menu ID与运行后观察到的`town`不一致，按实际Native运行事实记录。此为内存内原生Alley夹具，不代表正式存档/真实鼠标输入 |
| W2-AZ `ACT-D08-03` Campaign Map `manage_alley_troops` Alley roster事务 | Town的玩家Alley `manage_alley`菜单选项触发`AlleyCampaignBehavior.manage_troops_of_alley`，经`AlleyHelper.OpenScreenForManagingAlley(false, playerAlleyData.TroopRoster, ...)`构造Left=Alley、Right=MainParty的`PartyState/PartyScreenLogic`；原版只允许普通兵转移，禁止Hero与Prisoner。Native Done按`AlleyModel`最小/最大Roster数校验，成功由`OnPartyScreenClosed`提交Left roster至`PlayerAlleyData.TroopRoster`，若已有Alley Mission则刷新Scene Agents | `GameStateManager.PushState(PartyState)`暂停Map操作；本原版夹具在raw `Stop`下观察到打开/Cancel/Done前后CampaignDay=91077.401、raw mode与`isWaiting`保持不变。不写`Campaign.TimeControlMode`或调用测试`advance/pause`；非Stop档位下的恢复规则未由本轮覆盖 | `state.partyScreen`暴露当前活动VM双方可见成员、transferability、Done状态，并在该原版上下文附上Alley min/max/current troops。`alleyRosterTransfer(troopId,sourceSide)`只针对当前VM中可转移普通兵调用Native `PartyCharacterVM.ExecuteTransferSingle`，每次一名；`partyScreenDone`在此上下文走Native `PartyVM.ExecuteDone`，`alleyRosterCancel`走Native `PartyVM.ExecuteCancelWithoutInquiry`。限定Campaign Map Town `manage_alley`菜单入口，不含Alley leader 3D对话同一入口；不允许Hero/Prisoner/隐藏或失效项，不直接写Party/Alley Roster | 本机1.4.8反编译`AlleyCampaignBehavior.manage_troops_of_alley/OnPartyScreenClosed`、`Helpers.AlleyHelper.OpenScreenForManagingAlley/IsTroopTransferable/DoneButtonCondition`、`Helpers.PartyScreenHelper.OpenScreenForManagingAlley`和`PartyVM/PartyCharacterVM`。运行`20261004-044859`经Sargot `manage_alley→manage_alley_troops`进入真实`PartyState/TroopsManage`，原生帧显示左巷道、右主队、不可转移的负责人、普通兵转移行与取消/完成；Cancel前暂存一人后完全无Owner/Leader/Roster/Gold/Influence/日期/时钟/waiting变化。Roster min=5/max=10：在5 Done可用、4不可用且调用被拒、11不可用且调用被拒、恢复10再Native Done提交；最终Alley普通兵6→10、MainParty该兵7→3，Owner/Leader与资源不变，源Campaign hash一致、Bannerlord进程族退出。证据：`TestResults/20261004-044859/Temp/AlleyRosterManagementResult.json`和四张Native帧(`alley-roster-town-menu.bmp`, `alley-roster-party-screen.bmp`, `alley-roster-after-cancel.bmp`, `alley-roster-after-done.bmp`)。测试仅通过内存内原版Alley/Clan Hero/普通兵夹具验证菜单入口和VM handler，不是正式存档或物理鼠标拖拽；Alley leader对话入口、非Stop时间档和已有Alley Mission时的Scene Agent刷新未运行覆盖 |
| W2-AX `context.inquiry` / `respondInquiry`（只支持当前Native Campaign Map Yes/No弹窗，不另计世界行动） | 玩家通过已支持原版动作触发当前显示的`InquiryData`确认框，例如`RecruitmentVM.ExecuteDone`容量超限确认；询问排队不代表对AI当前可见。按钮文案及当前enabled来自原生SingleQueryPopUpVM | `GauntletQueryManager.CreateQuery`可能显示为当前VM或排队；只有Native `_activeQueryData/_activeDataSource`及`InformationManager.IsAnyInquiryActive()`一致时才开放响应。VM `ExecuteAffirmativeAction/ExecuteNegativeAction`先走Inquiry自己的原回调再关框并切下一项。按钮业务副作用按原版回调各异 | `pauseGameActiveState`可注册ActiveState disable request并暂停引擎；不是调用Campaign `SetTimeSpeed`。观测与回答都不自动advance/pause；必须同时记录CampaignDay/raw mode/`isWaiting`和该pause标志，`TestResults/20261003-140443/Temp/MapInquiryResult.json`经Native RecruitmentVM样本验证：`pauseGameActiveState=false`且CampaignDay=91077.402/raw Stop，回调前后无时钟变化；其他Inquiry的pause=true与活动档行为仍未知 | `state.context.inquiryOpen`说明地图当前被Native modal阻挡；`inquiry`只给Yes/No可视文案/显示启用和运行期一次性token；`respondInquiry(token, affirmative|negative)`只调用当前Native `SingleQueryPopUpVM` handler，禁止过期token、排队项、隐藏按钮/禁用按钮、TextInquiry/MultiSelection或非MapState。普通地图写动作在有模态时先拒绝 | 本机1.4.8 `InformationManager/InquiryData/GauntletQueryManager/SingleQueryPopUpVM`已反编译核实：active对象是私有静态`_activeQueryData/_activeDataSource`，OnShow事件可入队，不能把最近事件误当屏幕当前项；Native两个按钮回调顺序是动作先、Hide/Close后。运行`TestResults/20261003-140443/Temp/MapInquiryResult.json`通过：先以`InformationManager.ShowInquiry`确认真实Native VM桥接与过期token保护，再在萨哥特`recruit_volunteers`菜单将主队填至20/20，由Native `RecruitmentVM.ExecuteDone`产生真实`Over Limit/超过上限` Inquiry。引擎帧显示原生双按钮文案。按否后Roster/Gold不变；新token再按是，Native回调招入1人并扣20第纳尔。地图追近只按玩家导航自然走且另行Stop；弹窗处理前后Day/raw mode/`isWaiting`相同，其他不相关状态不变，源档Hash一致/进程清理。此为Native ViewModel handler及业务回调验收，不是物理鼠标点击；不代表所有Inquiry业务类型已支持 |
| W2-AY `context.multiSelectionInquiry` / `respondMultiSelectionInquiry`，以玩家Owned Alley更换负责人`ACT-D08-02`为首个Native实例（复用UI协议，不新建行为分母） | Town Settlement菜单`manage_alley`中的`change_leader_of_alley`；只限此GameMenu入口。原生`AlleyHelper.CreateMultiSelectionInquiryForSelectingClanMemberToAlley`按`AlleyModel.GetClanMembersAndAvailabilityDetailsForLeadingAnAlley`给出Clan Hero候选、启用与不可用提示；Alley受攻击时原菜单禁用 | `MultiSelectionQueryPopUpVM`处理当前`InquiryElements`/Min/Max；选定项设为`InquiryElementVM.IsSelected`会回调原生计数/单选逻辑。确认收集当前VM选中的InquiryElements并执行Alley回调，Native consequence更换`PlayerAlleyData.AssignedClanMember`、替换驻守Roster Hero并延迟传送新负责人；原负责人若在当前定居点，原版还会把其`LocationCharacter`移到酒馆。Exit/X调用否定回调，不应提交 | Native Inquiry以`pauseGameActiveState=true`显示并disable active GameState；不操作Campaign `TimeControlMode`。专项夹具开弹窗前原始档位已为Stop；取消/确认后`CampaignDay`和raw档位仍稳定为91077.400/Stop，测试没有advance/pause动作。此证据验证本夹具在停止档位下不改时钟，不推导其他档位下暂停/恢复时序 | 首次限定当前活动`MultiSelectionInquiryData`和`MultiSelectionQueryPopUpVM`；仅暴露当前VM实际显示的元素、可选状态、提示、选择范围、Done文案/启用和右上角X退出可见性/token；只选一名本体enabled Clan Hero或取消。禁止任意选身份、直接写AssignedClanMember/Roster、选择队列/过期项目；名称/技能之外不补查不可见Clan候选 | 本机1.4.8.119303静态源码链及截图核验：`AlleyHelper.CreateMultiSelectionInquiryForSelectingClanMemberToAlley`生成`MultiSelectionInquiryData` (min=max=1, ShowExit, GameState pause=true)；`GauntletQueryManager`active VM、`MultiSelectionQueryPopUpVM`及Alley Behavior handler。运行`20261004-034423`在Sargot的Native `town→manage_alley→change_leader_of_alley`完成：引擎帧显示“选择同伴”、描述、禁用当前负责人及提示、一个可选Clan Hero、底部“完成”与右上角X；非法ID拒绝且弹窗保留，负向退出不改负责人/Roster/Owner/Gold/Influence，重新打开后Native正向handler更换AssignedClanMember与驻守Roster，并保留Owner/Gold/Influence/CampaignDay/raw档位；旧负责人的LocationCharacter由Native AddPlayerAlleyCharacters夹具生命周期建立后可被原版回调移动。时钟基线Stop；源Campaign hash相同、Bannerlord进程族清理完成。证据：`TestResults/20261004-034423/Temp/AlleyLeaderInquiryResult.json`与四张Native引擎帧(`alley-leader-town-menu.bmp`, `alley-leader-multiselection.bmp`, `alley-leader-after-cancel.bmp`, `alley-leader-after-accept.bmp`)。这是通过内存内原版Alley/Clan-Hero数据夹具并真实调用菜单与VM callback的集成验证，不是自然存档/实际鼠标操作；不同城镇、真实存档自然Alley及非Stop档位未覆盖 |
| W2-AW `context.escapeMenuOpen` / `closeEscapeMenu`（仅Campaign Map UI恢复，不另计世界动作） | 地图窗口失焦或玩家打开MapScreen原生Escape overlay；此时活动GameState仍可为`MapState`且GameMenu为空。原版“Return to the Game/继续游戏”会关闭该overlay；不含Options、Save/Load、Quit、Mission菜单或Campaign GameMenu | Overlay阻止地图输入，但不等于显式Campaign时间档位。关闭动作不可调用`SetTimeSpeed`、`advance`、`pause`或`resume`；只比较CampaignDay/raw mode/`isWaiting`自然读数 | 只读`MapScreen.IsEscapeMenuOpened`作为MapState上下文；关闭动作要求MapState且当前确有Escape菜单，然后调用Native `MapScreen.CloseEscapeMenu()`（与原生返回游戏回调同一`OnEscapeMenuToggled(false)`后果）。不发OS键鼠，不点击任意Escape菜单项，不强制切GameState；`pursue`等地图写动作仍须在AtMenu/overlay打开时先拒绝 | 安装版1.4.8来源：`MapScreen.OnGameWindowFocusChange`、`OnEscapeMenuToggled`、`CloseEscapeMenu`、`IsEscapeMenuOpened`、`MapViewsContainer.IsOpeningEscapeMenuOnFocusChangeAllowedForAll`及`EscapeMenuVM`回调。`TestResults/20261003-111556/Temp/harness-failure-frame.bmp`曾记录Harness失焦触发真实overlay；Harness专用guard于`37c0dfe`修复。运行`TestResults/20261003-124654/Temp/MapEscapeMenuResult.json`通过：暂停后在MapState打开真实Native overlay，Observer在普通`state`中报告true，overlay截图显示原生菜单；关闭后标记false且地图恢复。`pursue`在overlay打开时返回rejected，关闭前后CampaignDay=91077.378、raw mode=Stop、waiting=false、金币/影响力/目标/任务数不变；三张原生引擎帧、源存档SHA一致、进程退出均通过。测试首次发现的协议重复命令ID和`rejected`状态断言误写已修复并保留失败run。未验证失焦触发菜单的完整真实玩家窗口焦点时序；本测试以Native Open/Close API复现overlay与回调，不将其伪称鼠标或键盘操作 |

W2-AA实现修订（优先于下方较早的ACT-A02-01实现记录）：CLI `pause`/`resume`/`fastForward`统一调用原生 `Campaign.SetTimeSpeed(0/1/2)`，只允许Campaign Map且时间未锁定、活动菜单为空或可用Wait菜单；
回执同时给出raw/effective模式、waiting和调用瞬间CampaignDay。
`AgentLoop`仅验证只读 `state → mapPartyTargets` 闭环；
`TimeControlLoop`用确定性Provider在真实Agent循环中分别运行Play→FastForward→Pause和Hold→Play。
证据：`TestResults/20260930-020009/Temp/AgentTimeControlLoopResult.json`全部断言通过：Play档在下一次档位选择前CampaignDay由91077.378增至91077.413；
FastForward档设置后日期继续增长；
Pause后日期保持91077.444；
第二个隔离进程先Hold使`IsMainPartyWaiting=true`，再显式Play令有效模式为UnstoppablePlay，等待状态持续且日期从91077.378自然增至91077.387。
Harness `advance`越权被拒；
源fixture hash一致，两进程均正常停止。
通用只读循环`TestResults/20260930-013829/AgentLoop.json`通过。
仍未人工视觉核对热键绑定/全部菜单锁定状态，API动作不模拟按钮焦点与动画；
产品事项验收仍需确认UI与各原生限制边界。

| 动作 | 玩家入口 | 原版自然副作用 | Campaign 时间行为 | UI/API 差异及当前实现 | 证据 / 未知 |
| --- | --- | --- | --- | --- | --- |
| `mapPartyTargets` issue/quest markers（OBS-J01-01扩展；W2-AU） | Campaign Map中与Native地图Party Nameplate对应的可见独立Party markers；用户确认贵族领主名字旁蓝色感叹号表示存在委托 | Native `PartyNameplatesVM`只为`IsSpotted()`且不在Settlement的Party建立Nameplate；`PartyNameplateVM.RefreshDynamicProperties`由LeaderHero当前Issue、与Party相关Quest及Army leader可聚合的附属Party marker形成`IssueQuestFlags`，再呈现`QuestMarkerVM`。AvailableIssue/ActiveIssue/ActiveStoryQuest/TrackedIssue/TrackedStoryQuest互不等价；AvailableIssue才表示待接Issue | 观察无世界状态/时间副作用；marker随Campaign/Quest/native nameplate刷新更新 | `mapPartyTargets`候选按`Party.IsVisible`，不同于`IsSpotted()`/屏幕相机范围。输出`questMarkers:null`表示非Native Nameplate候选，`[]`表示候选当前无marker，非空数组给Native类别及`hasAvailableIssueMarker`；不返回标题/描述/期限/IssueManager全集/隐藏Party | 用户于2026-10-01确认地图贵族蓝色任务标记；本机1.4.8 `PartyNameplatesVM.UpdateMobilePartyVisibility/PartyNameplateVM.DetermineIsVisibleOnMap/RefreshDynamicProperties`、`CampaignUIHelper.GetIssueType/GetQuestsRelatedToParty`、`QuestMarkerVM`源码核。运行`TestResults/20261003-101114/Temp/MapPartyQuestMarkersResult.json`：Native IssueManager合法候选在lord_4_13上创建TheSpyPartyIssue，原生Hero flag和party观察均为AvailableIssue；lord_4_14无marker仍空，重复查询稳定，无Quest文本，截图显示名字牌蓝色“!”标记；源档hash不变、进程退出。未覆盖Army marker聚合、摄像机投影视锥与多类/Story marker动态更新
| Map Lord Party Issue Quest offer / Native `encounter_meeting`（W2-AV；沿用对话输入与既有Issue Quest行为族） | `mapPartyTargets`本轮列出的Lord Party含AvailableIssue后，玩家普通点击/追近该地图队伍，进入原版地图会面并与领主对话；不同于Settlement Character Overlay或Visit Mission | `PlayerEncounter.DoMeetingInternal`/`CampaignMapConversation`创建地图会面Conversation；`IssuesCampaignBehavior`仅对Hero当前Issue动态开放`hero_give_issue`与方案分支。Quest正向接受要求`IssueBase.CheckPreconditions`及当前Conversation实际出现可点击`issue_offer_player_accept_quest`；其回调经`IssueManager.StartIssueQuest`生成Issue Quest并转入解决中，不可直调启动API | 地图接近按原版点击时钟自然推进；会面/对话期间Stop。运行Day 91077.378→91077.397只发生于地图接近；对话选项和Quest接受不附加快进 | 只用当前party目标`pursue`与当前可点击Conversation选项`dialogueSelect`；拒绝/Alternative/Lord/barter分支不当成Quest接受。Native可提供多个Issue解决方式，测试经过Alternative说明桥接但只提交Quest option | `TestResults/20261003-110250/Temp/MapPartyQuestAcceptanceResult.json`通过：Native候选`TheSpyPartyIssue`先经原版地图接近进入`encounter_meeting`，动态选问候→`hero_give_issue`→Issue explanation→Alternative说明桥接→当前Enabled `issue_offer_player_accept_quest`；Quest `issue_153_quest`归属该Hero且从0→1、期限16日；接受后复读Map Party标记由AvailableIssue转为ActiveIssue、hasAvailableIssueMarker=false。Gold 1000不变、对话后Campaign Stop、源档hash相同、三张Native引擎帧和进程清理通过。Harness首轮(105312)回执字段断言位置错误、次轮(110002)监听错读对话层级；均保留失败证据，修复后本次Runtime通过 |
| ACT-F05-04 join a marching friendly Army / Native `army_join`（W2-AS） | 用户确认的入口边界：Army未交战且在地图行军时可加入；Army正在战斗时显示JoinBattle/Leave或中立Leave，不显示Join Army；围城加入另属攻城分支。W2-AS原版引擎帧显示“与军团领袖交谈 / 加入军团 / 离开” | 1.4.8 `army_join`要求MainParty与Army为同一MapFaction、MainParty未在该Army，且未被敌方SafePassage期限禁用。Native callback设置Army membership，`AddPartyToMergedParties`建立AttachedTo，结束PlayerEncounter；与ArmyManagementVM编辑名单不同 | 地图接近时Campaign自然推进。选Join的即时Native回执仍为Stop且未显式快进；后续原版`army_wait`等待菜单自动进入UnstoppableFastForward，Day自然前进。Harness没有把该等待推进附加到Join命令 | 仅提交当前可见且Enabled的`army_join_army`；不直接改`Party.Army`。测试用Native `ChangeKingdomAction`设定一次性同Faction前置、`Kingdom.CreateArmy`准备行军Army，玩家从当前可见marker经原版`pursue`接近；政治转换/Army构造不是玩家交互已验收 | 本机1.4.8 `DoMeetingInternal`、`army_join_on_condition/consequence`、`Army.AddPartyToMergedParties`、`PlayerEncounter.Finish`、`PlayerArmyWaitBehavior`。`TestResults/20261002-165845/Temp/MovingArmyJoinResult.json`通过：Army处于GoToPoint、移动中、非MapEvent/非Siege；页面option `army_join_army` enabled，Native提交后MainParty进入Army.Parties/AttachedTo Leader，army_wait菜单出现并FastForward；Gold/两侧Influence不变。前后两张原生Engine帧，源档hash与进程清理正常。未测玩家实际加入王国的政治UI、Army Management流程、围城加入及各SafePassage禁用条件 |
| ACT-G01-06 join a continuing besieger SiegeEvent / Native `join_siege_event`（W2-AT） | 用户确认围城加入是不同于未交战行军Army成员加入及战斗援助的入口；本项聚焦地图Settlement已存在SiegeEvent、双方未进入MapEvent battle时的“Join the continuing siege” | Native `DefaultEncounterGameMenuModel`将符合上下文路由到`join_siege_event`；`game_menu_join_siege_event_on_condition`要求`SiegeEvent.CanPartyJoinSide(MainParty,Attacker)`并检查SafePassage。无MapEvent时callback→PlayerEncounter.Finish→MainParty.BesiegerCamp设置→`PlayerSiege.StartPlayerSiege(Attacker,false,settlement)`→StartSiegePreparation；Settlement已有MapEvent则走另一个battle-join结果，本项不混用 | 普通地图接近目标时Campaign按当前档自然流动；Native菜单callback源码显式设置`UnstoppablePlay`进入围城准备。运行证据显示地图导航档Stop→StoppablePlay，Native选Join后StartSiegePreparation置UnstoppablePlay，Camp等待自然将CampaignDay 91077.400375→91077.431638 | 只从当前可见SiegeEvent/Settlement入口和当前Enabled选项提交；不直调StartPlayerSiege或手改BesiegerCamp，避免绕过join side、安全通行及原版菜单迁移 | 用户2026-10-02确认Army围城可以加入且与战斗援助、行军Army入军不同。本机1.4.8 `GetEncounterMenu`、`game_menu_join_siege_event_on_condition/consequence`、`SiegeEvent.CanPartyJoinSide`、`PlayerSiege.StartPlayerSiege/StartSiegePreparation`源码核；`TestResults/20261003-091025/Temp/JoinSiegeEventResult.json`及`join-siege-event-before.bmp`/`after.bmp`验证真实地图入口、Native选项、Attacker PlayerSiege/BesiegerCamp与时钟；源档hash相同、进程退出。Gold 1000不变，政治夹具后Influence -1不变。首轮被Chronicle hostility guard误拦的失败收据为`20261003-090333`，已修正为严格Side eligibility例外。第二轮`20261003-091720`在地图接近中进入Native `join_encounter`，截图显示“帮助作战军团/不参与”；未选择、且无MapEvent字段收据，完整成因未判定，作为动态遭遇分流而非围城菜单成功。围城营袭击、突围援守、Blockade/海战、active MapEvent战斗加入及之后围城战斗/Mission均未覆盖 |
| OBS MapScreen settlement markers / on-demand `mapSettlementTargets` | Campaign Map显示本体`Settlement.IsVisible`的聚落marker；玩家可平移/缩放地图浏览，再用当前MapScreen鼠标ray选中visual | 只读观察不改变Settlement/Party状态或时钟；选中并点击才执行ACT-K02-01的原版导航/点击时间处理。列表只包含原版地图可见标记，不含未发现全局Settlement | 观察无时间副作用；有效地图点击按当前Campaign点击时钟配置改变时间档，之后自然推进 | 普通`state`保留schema21和局部`nearbySettlements`摘要；Agent需要规划地图目标时显式调用只读`mapSettlementTargets`，回传独立schema 1紧凑名单，避免每轮状态重复携带约393项/52KB清单。集合仅取active + `IsVisible`并附`isInspected`；协议`move`拒绝IsVisible=false target并复核`GetInteractionDataForMainParty` | 本机1.4.8 `SettlementVisualManager.OnInitialize`枚举Settlement.All，`SettlementVisual`按MapEntity.IsVisible显隐，`PartyBase.UpdateVisibilityAndInspected`区分IsVisible/IsInspected，`MapScreen`用ray-hit测试；`village_V1_1`Calioc运行`20260927-080856`与主队相距20.5，出现在地图目标查询但不在周边8项摘要；同一运行确认IsVisible=false的藏身处未列出，协议move拒绝且位置/目标/时钟不变。未知：未发现`ISpottable`和各类mod覆盖的完整映射、地图镜头/鼠标焦点与屏幕投影的视觉精确对应 |
| OBS MainHero skill levels / `mainHeroSkills` | 玩家在C→Character Developer选择MainHero查看各Skill当前等级；不是XP/Focus/Perk页面草稿数据 | 被动读取MainHero的原版SkillObject等级，不改HeroDeveloper、不推进Campaign时间；角色成长仍只能由其他行为族产生 | schema21固定体量字段随一般state提供所有当前`Campaign.Current.AllSkills`，每项含skill id/name/level；Hero.GetSkillValue是本体同一数值。技能集合动态适配活动模块新增的SkillObject | 本机1.4.8 `CharacterDeveloperVM`给MainHero构造SkillVM并用`HeroDeveloper.Hero.GetSkillValue(Skill)`设Level；observer对当前AllSkills按id排序。`MainHeroSkills` harness以独立visual-capture QA读数逐项比对、确认重复state无变且时间/存档不变；未知主要是第三方Mod对技能value/对象注册和CharacterDeveloper适用Hero规则的覆盖 |
| ACT-A05-01/02 + ACT-A01-03 save/load Campaign session（W2-Y） | 玩家从地图ESC/F5打开原生存档UI执行QuickSave或Save As；从初始菜单Continue latest/Load slot恢复Campaign。F5/ESC属于保存UI别名；Save As新建/覆盖slot、Load是新GameState/进程生命周期，不应混成Agent世界动作 | Native SaveHandler异步排队序列化Campaign与所有CampaignBehavior `SyncData`；只有匹配存档名的`OnSaveOver(success)`表示保存最终成功。读取存档会重建Campaign/行为并调用`SyncData`，载入后SandBox原生流程恢复MapState并将Campaign时钟置Stop。存档本身不主动推进Campaign时间；保存失败不能报告成功 | 当前CLI `save`用Native `SaveHandler.SaveAs(name)`并以OnSaveOver回执完成；Harness `load`通过停止本进程再启动指定存档的新Bannerlord进程恢复，不是游戏内SaveLoadScreen视觉点击。SAVE/LOAD调用都不在现有Agent自主决策白名单，属于会话持久化接口 | 本机1.4.8 SaveLoadVM/SandBoxSaveHelper与CampaignBehaviorManager/SyncData源码见`Research/A/CampaignRuntimeWorldState.md`。Protocol `TestResults/20260929-122409/Protocol.log`：SaveAs后结束首进程，再由独立进程读档；Hero/Clan、Tier、金钱/影响力/声望、主队健康/伤病/俘虏/物品摘要、粮食、坐标/地点目标/点目标、Quest摘要与MapState指纹完全一致；目标点(206.646,395.888,陆地)恢复一致，Campaign日91077.400、Chronicle daily tick 2恢复一致，读档时钟Stop，源fixture hash不变、临时SaveAs槽清理、两进程均退出。该证据验证Native Campaign保存API/跨进程恢复，不是ESC/F5/SaveLoadScreen视觉点击。未知：视觉焦点/取消/失败恢复、StoryMode新档与Ironman覆盖、完整Troop/Item明细逐项往返和第三方Mod数据兼容 |
| OBS MainHero Character Developer details / `characterDevelopment` | Agent在Campaign Map按需请求C→Character Developer对应主角成长信息；不把界面所有数据常驻给模型 | 只读MainHero属性、角色等级经验、未分配属性/Focus点、Skill等级/经验进度/Focus/学习率与上限、当前技能等级已解锁Perk状态；不写HeroDeveloper、不推进Campaign | 独立schema1工具，仅Agent显式调用；默认state维持schema21体量。只返回当前可见成长选项，不列完整Perk百科、不读取其他Hero/Trait | `TestResults/20260927-095403/Temp/CharacterDevelopmentResult.json`对照本机1.4.8 `CharacterDeveloperHeroItemVM`：6 Attributes、18 Skills所有比较字段一致，重复查询稳定、Campaign状态/时间/存档hash不变、进程停止。当前夹具没有已解锁Perk，非空解锁分支、其它Hero和第三方Mod覆盖未知；不代表Perk可选动作或视觉页面已验 |
| Map party markers / on-demand `mapPartyTargets`（W2-L候选） | Campaign Map里可被原版`MobilePartyVisual`选中/悬浮的移动Party marker；用户确认地图显示人数，悬停+ALT可查看政治Party兵种组成。摄像机当前屏幕范围与Campaign全局`IsVisible`不是同一概念 | `MobilePartyVisualManager.OnInitialize`为非Garrison/Militia Party创建visual；`MobilePartyVisual.OnHover`只对MapEntity.IsMobile且IsVisible显示tooltip。附着Party的visual有`AttachedTo`并被MapScreen命中后映射到leader marker，所以目标清单不重复列附着子Party。官方`IsInfoHidden`字段虽有NameplateVM读取方，但原版无对应信息隐藏玩法（用户确认），且所查官方CampaignSystem/SandBox/StoryMode源码未见赋值；仅按兼容/Mod扩展字段处理，Agent观察不据此隐藏人数 | 只读`PartyBase.IsVisible`、isInspected、MainParty可见基础摘要；不包含ALT详细Roster，不作视觉相机视锥假设；Agent显式查询而不扩大nearby摘要 | 本机1.4.8 `SandBox.View.MobilePartyVisualManager`/`MobilePartyVisual`反编译核marker创建、Garrison/Militia排除、可见显示及附着点击合并。`TestResults/20260927-121425/Temp/MapPartyTargetsResult.json`返回6个目标，与当前存档原生可见marker候选集合一致；名称/类型/检查状态/健康人数/伤员/俘虏/距离逐项匹配原生Nameplate读取，重复稳定、战役/存档未变、进程退出。测试模块含Harmony等前置，不称纯净原版运行；诊断中六项IsInfoHidden均为false。用户已确认ALT逐兵种详情入口，但本接口不覆盖。未知：attached Army tooltip的精确Roster汇总、各类型Party在自然Campaign中的分布、屏幕摄像机可见范围与全局marker清单的视觉映射 |
| Map party behavior summary / on-demand `mapPartyBehavior(partyId)`（W2-O） | Campaign Map悬停当前可见Party marker显示Native Tooltip；不是ALT专属动作，也不对NPC发命令 | 普通Party `MobilePartyVisual.OnHover`→`RefreshMobilePartyTooltip`只在`IsInspected`时加入`CampaignUIHelper.GetMobilePartyBehaviorText(party)`；Army leader通过`RefreshArmyTooltip`对LeaderParty取同一摘要。helper原样返回`MobileParty.GetBehaviorText().ToString()`，由Army长程行为或Default/ShortTerm行为/目标条件产生；不是完整计划、候选分数或AI推理 | Tooltip/查询不写Party目标/Faction、不改变时钟；Campaign按当前时钟模式自然流动。接口直接调用Native helper，跳过Map hover/Tooltip绘制，不推导或改写摘要 | 仅允许当前`mapPartyTargets`可见、独立且`IsInspected`的Party ID；非候选/过期ID rejected，未inspection时不读底层DefaultBehavior/ShortTermTarget。Army摘要用LeaderParty | `TestResults/20260927-143749/Temp/MapArmyBehaviorResult.json`：普通Lord party输出“正在萨哥特周围巡逻。”与Native tooltip属性值逐字一致；原生`Kingdom.CreateArmy`单成员Army tooltip输出“正在塔利维尔堡附近集结。”亦逐字一致。重复查询稳定、无效ID rejected，主队/资源/位置/Quest/时间与存档不变、进程停止。模块有Harmony等前置，不是纯净原版；不同AI状态文字变化及人工视觉呈现未穷举；摘要不构成完整意图 |
| Map party composition / on-demand `mapPartyComposition(partyId)`（W2-M普通Party；W2-N Army Tooltip含附属Party） | 玩家悬停当前可见独立MobileParty marker并按ALT展开Tooltip（按键/所见由用户确认）；`mapPartyTargets`提供名牌摘要，Agent按需查询单个已inspected目标。Army leader对应原版Army Tooltip，按不同类型进入同一查询 | 普通Party：`MobilePartyVisual.OnHover`→`ShowTooltip(typeof(MobileParty))`→`RefreshMobilePartyTooltip`；Army leader：`ShowTooltip(typeof(Army))`→`RefreshArmyTooltip`。Native扩展VM在`IsExtended && IsInspected`列MemberRoster/PrisonRoster行；Army leader按原版逻辑合并leader及AttachedParties roster。`IsInfoHidden`不是原版信息隐藏玩法，仅当活动Mod置位且Tooltip不显示时作为兼容条件 | Agent查询只读，不改Party/roster或时钟；Campaign按当前档自然流动。它跳过鼠标hover/ALT与Tooltip渲染，但查询按对象类别复现对应Native Tooltip所用roster。Harness一次性Campaign经`Kingdom.CreateArmy`与Native Army合并入口建立单附属Party样本，不保存存档 | 只接受活动Map中当前`mapPartyTargets`可见的独立Party；`IsInspected=false`或兼容字段抑制详情时不返回Roster；无效ID回`rejected` | 普通Party：`TestResults/20260927-131611/Temp/MapPartyCompositionResult.json`的13类成员行与Native Tooltip VM匹配。Army leader：`TestResults/20260927-140439/Temp/MapArmyCompositionResult.json`调用Native `Kingdom.CreateArmy`并接入一支同Faction Party；两支Party合并后查询输出14类Roster行，与Native `RefreshArmyTooltip` VM一致，Army AttachedPartyCount=1。两类查询均拒绝无效ID、重复稳定、主队状态/时间/源档hash不变，进程退出；模块有前置框架，非纯净原版。无非空伤兵/俘虏样本；没有模拟ALT键或人工视觉录屏 |
| Active Quest Journal details / `questDetails(QuestId)`（W2-J；源码与运行验收通过） | 玩家从Quests/任务日志页选择一个当前进行中任务，查看当前阶段、记录文本/子目标进度、任务发起人及期限显示 | `QuestsVM`从`QuestManager.Quests`选进行中Quest；`QuestItemVM`按`QuestBase.JournalEntries`构建阶段，日志类型决定显示普通文本或TaskName/CurrentProgress/Range；过期与失败仍由QuestBase/QuestManager规则驱动 | 查询只回读本次`state.quests`已列出的进行中Quest，不读历史完成任务/隐藏内部TaskList，不改变Journal已读标记、Quest或Campaign时间。期限按`Quest.IsRemainingTimeHidden`尊重原版隐藏规则；schema21摘要只给原版可见的整日剩余时间，隐藏时为null | 本机1.4.8 `QuestsVM`/`QuestItemVM`/`QuestStageVM`/`JournalLog`链已核；`TestResults/20260927-111022/Temp/SettlementOverlayQuest-QuestDetails-Result.json`：原版接受VillageNeedsToolsIssue后QuestItemVM阶段、文本/Task进度、任务人、期限天数逐项对照；重复查询稳定，未观察ID被拒，Quest集合/Campaign/存档不变。此Sandbox样本期限可见；隐藏期限返回null的序列化分支经Harness回归验证，但没有加载真实StoryMode隐藏期限Quest作运行样本；替代方案/已完成历史仍不覆盖，不将其包装成通用Quest执行器 |
| MainParty member/prisoner roster / on-demand `partyRoster`（W2-K） | Campaign Map打开MainParty管理/Party Screen以查看本队成员、伤员与俘虏编制；不记录未确认的热键/特定面板输入 | 只读`MobileParty.MainParty.MemberRoster`与`PrisonRoster`的TroopRoster元素、人数/健康伤员与Hero标志；不写Roster、不读取其他Party、不推进Campaign | 普通state保持汇总；仅Agent显式调用无参数`partyRoster`且在MapState可用。Stable character ID排序；数据为语义Roster，不冒充PartyVM视觉排序/按钮可用性 | `TestResults/20260927-112940/Temp/PartyRosterResult.json`逐行比对本机1.4.8 MemberRoster/PrisonRoster及state摘要，重复查询稳定、Campaign Stop下无变化、存档hash与进程清理通过；样本有1类MainParty成员、没有俘虏，因此非空俘虏项与真实PartyScreen视觉仍待验证 |
| MainParty troop upgrade / `partyUpgradeOptions` + `upgradeTroop`（ACT-H04-01；W2-P） | 地图底栏Party入口：`MapNavigationVM.ExecuteOpenParty`→Native `OpenParty`→`PartyScreenHelper.OpenScreenAsNormal`进入MainParty Normal PartyState。玩家选右侧普通士兵的升级目标再Done；不记录未确认快捷键 | `PartyCharacterVM.Upgrade`→`PartyVM.ExecuteUpgrade`→`PartyScreenLogic.AddCommand(UpgradeTroop)`暂存Roster草稿；原生校验成员数量/XP/Gold/升级目标/需求物品。Done→`PartyScreenHelper.CloseScreen`→`PartyScreenLogic.DoneLogic`提交Roster、扣XP/Gold与需求物品并发升级历史/事件；Cancel/Reset撤销草稿。直接改TroopRoster会绕过这些条件。单人升级不使用堆叠modifier | 适配器仅在本次请求内创建Normal PartyState/PartyVM，查询后原生Cancel关闭，升级则走原生ExecuteUpgrade+Done；动作本身不调用Campaign时间API或显式推进/改档。源码显示`PartyState.IsMenuState=true`；Campaign `RealTick/Tick`由MapState在自身为ActiveState时驱动，所以PartyState压在地图上期间地图Campaign tick不执行。PartyScreenHelper关闭时PopState恢复父MapState；PartyState与MapState激活/关闭路径没有改写时间档。Harness在Stop和UnstoppablePlay下均测到档位保留，Stop下查询日值不变；本次即时开关没有长驻视觉屏幕测试 | 当前仅MainParty普通成员及当前选项中的一个UpgradeTarget；单次提交1人。Loot/Shared/Ransom/Prisoner模式、Hero、批量modifier和过期/不可用目标拒绝。`partyUpgradeOptions`按需从原生PartyVM生成条件；查询关闭时不留下PartyState | 本机1.4.8入口、`PartyVM.ExecuteUpgrade`、`PartyScreenLogic.ValidateCommand/UpgradeTroop/DoneLogic/ResetLogic`、`PartyState.IsMenuState`、`MapState.OnMapModeTick`、`PartyScreenHelper.ClosePartyPresentation`源码链核验；`TestResults/20260927-164831/Temp/PartyUpgradeResult.json`通过：临时阿塞莱农民→阿塞莱新兵，XP 100→0、Gold 1000→995、成员1→0/目标0→1；过期ID与XP不足目标均被拒且队伍/金币/日值不变；Stop下查询日值不变、UnstoppablePlay档位保留；测试存档SHA-256未变、游戏进程已停止；重复运行还确认Detached PartyVM调用原生`OnFinalize`安全清理。测试验证原生VM事务/清理及开关路径，不是人工PartyScreen视觉点击；无物品需求或金币不足有效目标负向样本 |
| `spendSkillFocus`（W2-I；仅主角技能Focus点） | 玩家按C打开Character Developer，选MainHero/技能并点击Focus加点，再按Done；Cancel会丢弃本次草稿 | `SkillVM.ExecuteAddFocus`先在VM草稿中减未花Focus点、加目标技能Focus并触发`FocusAddedByPlayerEvent`；Done→`ApplyAllChanges`→`CharacterDeveloperHeroItemVM.ApplyChanges`→`SkillVM.ApplyChanges`逐点调用`HeroDeveloper.AddFocus`。Cancel→`ResetChanges(isCancel:true)`后关闭、不提交。直接调用`HeroDeveloper.AddFocus`会跳过点数草稿/取消回滚；Agent在单个请求内用原生VM起草、完整校验并提交，拒绝时不写入、不跨回合保留未提交草稿 | 适配器只接受Campaign Map状态，提交动作不调用时间API、不改变时间档；Campaign仍按请求前的时钟模式自然推进。Harness用显式Stop隔离自然时间推进并核验命令未改时钟。打开面板的`CharacterDeveloperState.IsMenuState=true`；实际UI open/close时钟恢复分支未视觉验证 | `TestResults/20260927-102057/Temp/SpendSkillFocusResult.json`：真实fixture MainHero Crafting Focus 0→1、未花点3→2，学习率/余额/Focus与本机1.4.8 `CharacterDeveloperHeroItemVM`/HeroDeveloper回读一致；余额不足与超过Focus上限均整体拒绝、没有部分副作用，主队/资源/位置/Quest/时钟稳定、源存档hash不变、进程停止。未覆盖主角真实屏幕点击、自然未暂停时钟、其它Hero/第三方Model覆写；不代表属性/Perk分配、Cancel UI或完整Character Developer工作流 |
| moveToPoint（自由地点移动，陆地） | Campaign地图左键点击有效陆地NavMesh点（非Settlement/Party视觉实体）；MapScreen从鼠标射线得到带Face与`IsOnLand`语义的`CampaignVec2` | `MapScreen.HandleLeftMouseButtonClick`通过地图相机/Encounter及`MapScene.DoesPathExistBetweenFaces`门禁后调用`MapState.ProcessTravel`；后者先清`ForceAiNoPathMode`，再由`NavigationHelper.CanPlayerNavigateToPosition`验证并`SetMoveGoToPoint` | 有效地图输入进入`HandleClickTimeChange`；之后Campaign按当前档自然推进，不附加`advance/pause`。API调用`ProcessTravel`本身不切时钟 | W2-B实现`moveToPoint(X,Y,Surface=land)`白名单；先验证坐标Face/NavigationModel，再调用`MapState.ProcessTravel`并复现成功点击时间档；只接受陆上主队与陆地目标。schema 9向Agent观察主队自己的GoToPoint目标坐标。直接API不做UI屏幕射线/相机路径门禁 | 本机1.4.8.119303 SandBox.View.MapScreen/`MapState.ProcessTravel`/`DefaultPartyNavigationModel`源码已核；`CampaignVec2.Face`延迟由MapSceneWrapper计算。`MoveToPoint`运行`20260926-211402`在disposable fixture从(207.018,389.419)移动到(208.518,389.419)，有效目标1步到达，GoToPoint/targetPosition/自然移动一致；超界目标拒绝且位置/目标/时间未变，fixture和进程清理通过。NavSea/港口死区/转场不在W2-B支持范围，交由单独边界研究 |
| Settlement overlay QuickConversation/Conversation（W2-D；交涉族ACT-J02-01，双路径） | 用户确认：本地Settlement overlay人物旁的蓝色感叹号表示委托；地图贵族Party Leader名字旁也有蓝标。点击本地Hero可“交谈”或“造访” | SettlementMenuOverlayVM生成QuickConversation/Conversation两种选项。QuickConversation→权限事件→`CampaignMapConversation.OpenConversation`；Conversation→Visit权限事件→`OnPlayerStartTalkFromMenu`→`LocationEncounter.CreateAndOpenMissionController`进入Location Mission | `TestResults/20261001-101331` QuickTalk返回同一Village菜单/MapState，Day=91077.564、Stop不变；`20261001-095934` Visit停在Location Mission，Campaign时间Stop。返回地图由Native Leave Area另行负责；不把长按TAB暗塞入Conversation | `talkToSettlementHero`是交谈/QuickConversation并校验当前overlay QuickTalkPermission；`visitSettlementHero`是造访/Mission并校验Visit permission。overlay只含玩家当前Settlement列表Hero，不能用全场景/全局Notable表补漏。地图贵族marker由W2-AU扩展到`mapPartyTargets`，不等于地图Party接Quest动作 | 用户确认入口和返回差异；`TestResults/20261001-101331/Temp/SettlementOverlayQuickTalk-Result.json`验证QuickTalk回同一聚落菜单、Quest/Gold/Day不变；`TestResults/20261001-095934/Temp/SettlementOverlayVisit-Result.json`验证Visit进入目标Location Mission。两条路径均保留Native帧、源存档hash和进程清理回执 |
| missionViewAim（W2-D视线/Focusing研究） | Mission中鼠标移动相机；屏幕准星/原版Focus界面表明当前瞄准物 | `MissionScreen.UpdateCamera`改变相机bearing/elevation；`MissionMainAgentController.LookTick`根据相机姿态设置MainAgent视向；`MissionMainAgentInteractionComponent.FocusTick`用场景射线更新`CurrentFocusedObject`，Action时再检查可交互与范围 | Location Mission内CameraView调整不快进Campaign；当前Campaign `TimeControlMode=Stop`。 | API确认`MissionScreen.CameraBearing`有公开setter，`CameraElevation`只有getter；Observer读取相机姿态和原生Focus。有限Target Agent只能来自本地12单位观察并由agentIndex临时标识。 | `TestResults/20260927-005534/Temp/TownCenterMissionResult.json`：一回合确定性Provider按当前观察的Agent 32（Soldier，非Notable）请求原生相机yaw调整，bearing 2.221→2.748，但等待后`CurrentFocusedObject`仍为null；`TestResults/20260927-031458/Temp/TownCenterMissionResult.json`对一名普通Townswoman做局部导航后重观察，原生Focus仍为空。相机视向写入不等价于目标通过Focus、无遮挡和可交互检查。`TestResults/20260927-014511/Temp/TownCenterMissionResult.json`证明32步后附近只观察到Soldiers。未知：原生相机朝向计算、Focus更新时序或目标可交互性何者导致未命中；不能把cameraAim回执或视角变化作为瞄准成功，也不得直接指定Focus对象
| ACT-G05-06 Formation AIControl、Native Auto Deploy与Battle Mission委派 | 玩家在普通Campaign遭遇中选择“攻入敌阵”进入原版Battle Mission；先可能显示Deployment编队页，用户确认有“自动部署”和“准备”，并补充自动部署与手动分配士兵/编队队长两种都会使用、个人偏好不确定；Host自动部署只是当前默认自动化策略，不等于原版唯一玩家流程。用户确认F6只委派士兵，MainHero不自主行动；F6后主角仍可受伤或被俘，玩家风险取决于战术；用户确认独行主角也能正常进入战斗。 | Host在普通野战Deployment中先走Native `MissionGauntletSingleplayerOrderUIHandler.OnAutoDeploy`→F1 `MissionOrderDeploymentControllerVM.ExecuteAutoDeploy`及`ExecuteDeployPlayerSide`，让游戏自身重排队伍；然后调用Native `OrderOfBattleVM.ExecuteBeginMission`提交形成配置。若`_onBeginMission`回调未初始化，Host依次调用同一ViewModel回调目标`MissionGauntletOrderOfBattleUIHandler.OnBeginMission`，其走F1 VM→`DeploymentHandler.FinishDeployment`。若命令返回异常但独立Native状态已读到`MissionMode.Battle`、DeploymentFinished及Campaign Stop，则继续且不重发；否则停止。另有单人主队样本显示：在Host第一次部署状态查询前，原版可能已从Deployment自行推进到Battle；Host现会在第一条状态查询读到Battle、DeploymentFinished、Deployment UI已消失时再独立读回Native MissionState/Battle、未结束、无Inquiry和Stop/日值一致，确认该原版过渡后直接进入Battle托管，不能发AutoDeploy/Ready重放。Battle后若PlayerTeam有普通士兵Formation，Host以Native OrderController `SetOrder(AIControlOn)`做一次F6等效委派；若formationCount=0但Native MainAgent存在且仍由Player控制，F6没有可委派队伍，应跳过此步，仅走已验证RTSCamera Native AI组件初始化交接MainHero。两种路径都只被动观察健康/控制状态，战斗结束走原版BattleEnd离场逻辑。当前单人主角路线已实现：Native处于Deployment且`nonMainHeroAgentCount=0`时Host等待，不对空队伍发送Auto Deploy、Ready或F6；只有Native自行转入Battle并经状态与Campaign时钟核验后才接管MainHero。`TestResults/20261122-021134`用一名MainHero对11名劫匪的原版夹具确认Native会自行从Deployment推进到Battle，Host接管后由原生AI控制并返回原版战后状态，0模型调用，源档哈希不变且临时副本已删除。Host仍在Deployment时的等待分支由`AgentHostPackage TestResults/20261122-023134`合成回归覆盖；该次实机运行的Host首读已经是Battle，因此未实测Host先读到Deployment的时序。 | Battle Mission期间Campaign raw time mode保持Stop；AutoDeploy、Ready、F6和MainHero交接均不发送显式时钟动作。Host仅在命令回执与Native前后态均核验时继续；战后自然发生的胜负、伤亡、俘虏和战利品由原版结算。 | 一次真实零模型闭环已在`TestResults/20261111-191252/Temp/BattleMissionHostNativeAiAutopilotProbe.json`通过：AutoDeploy→Ready→F6→Native MainHero AI→Native战后PartyState，0模型调用，Campaign Stop，MainHero健康100→100，MainParty 20→18，Renown 20→22.292，源存档SHA未变、临时副本按Hash删除、游戏进程停止。Deployment时原版Ready `_onBeginMission`曾未绑定；Native回调末尾抛`NullReferenceException`但Mission已实际到Battle，Host以Battle/DeploymentFinished/Stop状态读回确认后继续，无重复Ready。早期F6小样本一场Loot、另一场`prisoner_wait`，不能推出生存率；MainHero Native AI handoff样本另见`TestResults/20261111-131322`。 2026-11-22 bounded real EYC continuation `TestResults/20261122-031246` resumed the hash-verified same-Campaign source `ChronicleEycDev-freshB-20261122030717-56a67422` (`9ACABB69B5D8A2832CB5C2AA48521A8149D73154F97DE81CB1BEF83A2831CA0A`). FreeLLMAPI `auto:noema-free` produced 21 accepted decisions / 24 requests (74,619 prompt / 14,427 completion tokens; 3 truncated responses). A Native encounter with 11 looters entered the original battle and returned to MapState captive, MainParty=0, Renown=20; visual keyframe shows the Native capture notice. EYC remained incomplete and the decision budget ended before captivity recovery. No new checkpoint hash was verified, so the manifest still selects the exact source above. FreeLLMAPI provided no usage-price receipt; cost remains unknown/incomplete. 2026-11-22 FreeLLMAPI-backed EYC continuation `TestResults/20261122-031246` resumed the verified `de2a207d` checkpoint, made 21 accepted decisions / 24 requests, selected the original Fight route against 11 looters and returned through Native aftermath to captivity (MainParty=0, Renown=20). EYC remained incomplete; the decision limit ended before recovery and no verified checkpoint was produced, so the manifest still selects `de2a207d`. The provider returned no price receipt; cost is unknown. The 32-decision continuation `TestResults/20261122-034537` produced no EYC Journal progress but saved same-Campaign checkpoint `ChronicleEycDev-freshB-20261122034851-61e079d3` (`6D9106AABE78A00D169884AAAF5835C5F35F009AFDBA8F04261D99E1C2E56858`). Zero-model readback `TestResults/20261122-035852` verifies the active original quest remains at Gold 0/2000, Party 1/25, Renown 20/50 and Companions 0/1 from Town Map; it can resume without replaying the prior encounter. Cost is unknown because FreeLLMAPI returned no price receipt. 2026-11-22 checkpoint resume `TestResults/20261122-040609` then `TestResults/20261122-041405` preserved the same EYC Campaign at Town Map (Gold0/2000, Party1/25, Renown20/50, Companion0/1) after the training-issue route stopped; the next objective remains Renown pending. The full StoryMode gate is still incomplete.| 安装版1.4.8 Native/MountAndBlade/ViewModelCollection源码及引擎帧核验：`OrderOfBattleVM.ExecuteAutoDeploy/ExecuteBeginMission`、`MissionGauntletSingleplayerOrderUIHandler.OnAutoDeploy/OnBeginMission`、`MissionOrderDeploymentControllerVM.ExecuteAutoDeploy/ExecuteDeployPlayerSide/ExecuteBeginMission`、`DeploymentHandler.AutoDeployTeamUsingDeploymentPlan/FinishDeployment`、`AssignPlayerRoleInTeamMissionController.OnPlayerTeamDeployed`。Deployment中的MainAgent可为null或`Controller=None`，不能作为Ready前提；Battle后才等待Native Player controller。普通20人Host战斗见`TestResults/20261111-191252`。单人真实Native分支`TestResults/20261111-224146/Temp/BattleMissionHostNativeAiAutopilotProbe.json`从一人MainParty经显式选中可见Bandit、原版遭遇/Attack进入Deployment；Host启动前的状态为Deployment、`CanStartMission=true`、ViewAvailable=true、Ready callback未绑定，随后Host首个Deployment状态查询收到`MissionMode.Battle`、`deploymentFinished=true`、ViewAvailable=false、Campaign Stop、MainHero Player。诊断为`mission-mode:Battle`；Native引擎帧`Temp/HostNativeBattlePreconditionFailure.bmp`显示主角已在战场。Host没有发AutoDeploy/Ready/F6/AI动作，存档副本hash验证并删除，源档不变，0模型调用、进程退出。原版自发完成Deployment与一人队伍是否因果相关仍未判定；首次对账实现`TestResults/20261111-230604`仍停止，但具体诊断已表明Native快照`campaignDay=91091.846`来自三位小数状态序列化，而status读数为`91091.84557468518`；两者差0.000425，处于四舍五入误差范围内。协议回执`AgentProtocol.WriteResponse`确实把state CampaignDay格式化为F3；status保持双精度。原先1e-6精度比较产生了错误拒绝；本地实现现以0.00051天容差对账F3快照/双精度status，`TestResults/20261111-231903` AgentHostPackage的自发Transition回归通过。下一轮真实Native测试`TestResults/20261111-232339`已成功对账并进入Battle，但再次证明Host仍失败：同一Native Battle status报告`supported=true`、`PlayerTeam.formationCount=0`，MainAgent在Formation8、`Player`控制且健康66，Campaign Stop；Host以`battle-mission-native-delegation-precondition-failed`在F6前停止。引擎帧`Temp/HostNativeBattlePreconditionFailure.bmp`及`Temp/BattleMissionHostNativeAiAutopilotProbe.json`、`BattleMissionFormationProbe-NativeReceipts.jsonl`均保留，源档hash不变、克隆删除、0模型调用。用户已确认无士兵时玩家只能亲自参战；故当前阻塞根因是Host错误要求至少一个PlayerTeam troop formation，而原版独行主角仍能建立Battle Mission并在独立Formation8中作为MainAgent战斗。Host现按Native formationCount分支：大于0时F6委派一次，等于0且MainAgent仍为Player/健康有效时跳过无对象的F6，仅交接MainHero AI。AgentHostPackage `TestResults/20261111-231903`的spontaneous-transition/零Formation回归通过。真实Native一人战`TestResults/20261112-000251/Temp/BattleMissionHostNativeAiAutopilotProbe.json`也通过：Attack→Deployment，Host走Native AutoDeploy后观察到原版已进入Battle/DeploymentFinished，不重发Ready；PlayerTeam=0时不发F6，MainHero Native AI handoff运行42个被动采样后，MainHero HP66→11并从Mission移除，原版返回`prisoner_wait`，主队0人，Renown20→20，Campaign Stop。0模型调用、源档SHA不变、克隆哈希核验删除、进程退出。这个真实Native夹具样本证明Host会诚实承受并记录原版战败/被俘结果；它没有验证真实模型选择战斗、外层EYC planner自动恢复被俘或完成四目标。unsupported/mode/time/main-agent guards保留；攻城、特殊Mission、用户Captain配置和跨战安全率仍未知。未覆盖攻城、特殊Mission、用户Captain配置、多战斗安全率。该样本表明当前缺口是Host未处理一条原版合法过渡，不代表AI完整战役目标或所有战斗场景通过。 |
| follow / escort | Campaign地图上按住`MapFollowModifier`点击一个可导航的移动Party | `MobilePartyVisual.OnMapClick(true)`→`MobileParty.MainParty.SetMoveEscortParty(target)`；记录目标与导航模式，`DefaultBehavior=EscortParty`，不同于敌对接近 | 有效点击调用与普通地图点击相同的`MapScreen.HandleClickTimeChange`；后续只按当前时间模式自然推进，不附加`advance/pause` | W2-A已在AgentProtocol/CLI实现`follow`白名单；直接setter仍跳过地图目标选择/焦点检查及点击时钟副作用 | 本机1.4.8.119303安装版`TaleWorlds.CampaignSystem.dll`：`MobilePartyAi.TickInternal`仅对主队`EngageParty && !TargetParty.IsVisible`调用`SetMoveModeHold`；`GetFollowBehavior`对Escort只在目标null/非active时Hold，目标在聚落时改走聚落、否则跟随位置。`MobileParty.IsVisible`属性读写的是`_isVisible`标记，属性本身不能证明它等同于玩家视野/画面内可见。`EscortVisibility`运行`20260926-203358`自然观察45秒（Campaign Day +0.055）：目标从距离7.037靠近至0.056，始终在附近观察内，`DefaultBehavior=EscortParty`且时钟保持`StoppablePlay`；没有触发目标不可见分支，不能外推其结果。用户此前提到目标视野变化后队伍停止，但没有确认是哪种地图输入；此项仍是语义/运行未知，不移植Engage规则  TestResults/20261030-caravan-escort-failure/ManualEycCaravanFailure.json 的Native长测：11人委托商队遭两次Raiders/looters攻击，原版坐镇均为DefenderVictory，主队19→17、声望24.941→27.815；玩家退出Argoron后原版Town leave将EscortParty清为Hold并清目标。QuestDetails曾显示1/2且行至Argoron；后来显示朝Amprela行进；再次follow因目标不在当前可见名单被正确拒绝，Quest在1/2以“你跟丢了商队”终止。未测试通过Journal下一目标重新捕获的恢复路径。|
| move | Campaign Map点击当前可见的Settlement视觉标记；原版须由鼠标射线命中，玩家可先平移/缩放 | `MapScreen.HandleLeftMouseButtonClick`验证`MapScene.DoesPathExistBetweenFaces(targetVisual.InteractionPositionForPlayer.Face, MainParty.CurrentNavigationFace, false)`、`MapCameraView.ProcessCameraInput`及无MapEvent，再调用`SettlementVisual.OnMapClick(false)`；后者重验`IsVisible`/`GetInteractionDataForMainParty`并调用`SetMoveGoToSettlement`。Chronicle现也通过当前`SettlementVisual`、Native面间路径检查并调用原版`OnMapClick(false)` | 有效Native click handler成功后，才按`HandleClickTimeChange`应用单击配置；之后Campaign自然推进，不附加快进/暂停。手动Campaign里API最初把Sestadem/Town目标写入队伍，但Party持续`isWaiting=true`、`isMoving=false`，CampaignDay 91154.615超过30秒不变；StoppablePlay和显式UnstoppablePlay都未推进。该次点击路径结果未被旧版适配器记录 | `move`用当前Native SettlementVisual ID作高层选择，不做鼠标ray/pixel命中，也不自动平移相机；现在在`IsVisible`、camera input可用、无MapEvent、GetInteractionData可达之外增加Native marker面间路径门禁，再执行原版OnMapClick。若门禁拒绝就返回原因；若接受仍须在后验state确认真的移动/到达，不能把setter成功当作移动完成。围城例外仍限可加入攻击方且无Blockade/MapEvent | 本机1.4.8 `MapScreen.HandleLeftMouseButtonClick`、`SettlementVisual.OnMapClick`、`SettlementVisualManager.GetVisualOfEntity`、`MapScene.DoesPathExistBetweenFaces`；此前`TestResults/20260930-022948/Movement.log`证明有效Sargot路线可自然抵达。当前新Native path guard Build/Docs通过，面间不可达与同一Lycaron路线实机分支待复测。当前移动停滞收据：`TestResults/20261101-173447/Temp/ManualMapMove-Stall-summary.json`及前后CLI原始状态 |
| pursue | 普通左键点击地图上可见/有效移动Party下达Engage/Pursue；用户确认通常快速双击触发通用三倍速，不按隐藏修饰项 | `MapScreen.HandleLeftMouseButtonClick`→`MobilePartyVisual.OnMapClick(false)`设置`SetMoveEngageParty`，并由地图点击规则设时钟档。`MobilePartyAi.TickInternal`在主队Engage目标`IsVisible=false`时转Hold并清目标。`Campaign.IsMainPartyWaiting`随后由`MainParty.ComputeIsWaiting()`重算；即使原始`TimeControlMode`仍是StoppablePlay/FastForward，`Campaign.Tick`也会因waiting不给Campaign时间dt，`GetSimplifiedTimeControlMode()`返回Stop，`MapTimeControlVM`显示暂停 | 用户观测的“双击时速度”与普通目标点击分开：Native配置决定原始点击档。目标丢失后的“停表”不一定把底层枚举写成Stop；Agent观察必须同时记录raw time mode与`context.isWaiting`/CampaignDay，不可只检查`timeControlMode == Stop` | CLI `pursue`先要求Campaign Map未处于`MapState.AtMenu`且Native MapScreen Escape menu关闭，否则在写入Engage目标前明确拒绝；有效调用再经NativeEngage并按普通单击档运行；`TestResults/20261030-021747/MapIncidentPursuitModalBypass.json`实机发现MapIncident卡片活动、时间锁定时，Protocol仍接受直接pursue并写targetPartyId而主队未移动。用户确认Incident要先选取舍再按Done，玩家不能在该弹窗上直接点地图；已在AgentProtocol中以原版MapIncidentView活动状态作为map click-like动作门禁；pursue/follow/hold/move/moveToPoint均在写入导航目标前拒绝，并由BattleSimulation子循环在活动Incident时中断给EYC父循环处理，不调用模型或Native行动。之前绕过模态的实机反例与锁/目标回滚见`TestResults/20261030-021747/MapIncidentPursuitModalBypass.json`。AgentHostPackage/静态文档检查已通过，已实现`EnsureNoActiveMapIncident`并在原版MapIncidentView活动时挡住`pursue/follow/hold/move/moveToPoint`。`TestResults/20261030-035908/Temp/MapIncidentInputGuardResult.json`使用disposable存档在游戏引擎内启动无效果Incident UI：五个动作均被Native桥接拒绝且未改目标/时钟/金币/兵数，随后用当前Native `incidentSelect`关闭卡片；time lock true→false、CampaignDay不变、开发存档hash不变。前后真实Engine帧`MapIncidentInputGuard-before.bmp`/`resolved.bmp`证明玩家可见模态存在和关闭。此项验证的是原版MapState/MapIncidentView与桥接输入门禁，不是假称自然事件被AI选择或EYC LLM决策成功；自然触发概率仍未测。SceneNotification门禁仍未改、未验。SceneNotification门禁仍未改、未验。`EngageVisibility`一次性fixture(主队普通招募兵+100、Native弱Bandit 5人、初始合法点距6)只设初始场景；暂停后确认Native `mapPartyTargets`确有目标才下达Pursue，之后不改Party位置/AI/IsVisible、不注入时间。运行`20260929-141523`真实触发TargetMarker消失→主队target清空、MoveMode/DefaultBehavior Hold；`context.isWaiting=true`，原始模式仍StoppablePlay；Hold稳定13.9秒内CampaignDay为91077.540→91077.540，UI引擎关键帧显示“暂停”。这验证了用户描述的有效时间停止语义；不是自然沙盒随机目标统计或真实鼠标双击录制 | 来源：用户确认普通地图点击追近/双击速度及事件卡片先选项再Done；安装版`MobilePartyAi.TickInternal`、`Campaign.GetSimplifiedTimeControlMode`与`Campaign.Tick`、`MapScreen.HandleClickTimeChange`、`MapTimeControlVM.Tick`。运行与关键帧：`TestResults/20260929-141523/Temp/AgentEngageVisibilityResult.json`、`engage-target-initial-map.bmp`、`engage-target-lost-map.bmp`、`engage-target-lost-stable-hold.bmp`；源存档hash未变、进程已退出。Harness先前把“底层TimeControlMode是否等于Stop”误当成时钟停止；现已区分IsMainPartyWaiting带来的有效停表与原始枚举。同一手动StoryMode Campaign `TestResults/20261101-073523/Temp/ManualCampaignProgress-20261101-later.json`补证：5人looter在距6.2时受Native `pursue`，随后目标被清除、MoveMode/DefaultBehavior Hold、isWaiting=true；raw StoppablePlay下5秒CampaignDay未变，旧目标重发被拒；此为真实Campaign Native输入，不是物理鼠标录像；仍未覆盖自然生成目标比例/阵营、双击像素命中/速度选择及其它目标丢失原因；`mapPartyTargets`只证明Native `IsVisible`标记，不是屏幕摄像机视锥测试 |
| hold | Campaign Map左键点击自己的MainParty地图visual（不是底部Pause按钮） | `SetMoveModeHold`清除目标并停止当前导航；之后Campaign是否有效推进仍由raw mode与`Campaign.IsMainPartyWaiting`共同决定 | 原版点击时间策略照常设置raw mode；在Stoppable模式且waiting时Campaign自然dt为0，`GetSimplifiedTimeControlMode`将状态显示为Stop；Unstoppable模式则可等待中继续运行 | CLI `hold`复现SetMoveModeHold与单击时间策略，不模拟鼠标ray/焦点；不附加`pause`或`advance`。应同时读raw mode、waiting、日期变化，不能把raw `StoppablePlay`误报为有效推进 | 本机1.4.8 `MapScreen`主队点击→`SetMoveModeHold`→`HandleClickTimeChange`。`TestResults/20260930-025002/Temp/AgentHoldResult.json`：先对可见Town下达move再hold，目标清除；raw仍为`StoppablePlay`但`IsMainPartyWaiting=true`，无Pause/advance命令的4秒自然窗口中Party稳定为`isMoving=false`，CampaignDay 91077.387→91077.387不变，源fixture hash不变且进程退出。`20260930-022948/Movement.log`同时证明普通move与hold都沿单击时钟策略 |
| rest | Town菜单的“稍作等待”是原版Wait入口；原版Wait面板提供“终止等待” | 原版Town town_wait consequence进入town_wait_menus并设UnstoppableFastForward。有界Agent rest(days)从Town菜单在同一主线程命令内先登记截止CampaignDay，再调用启用的原版town_wait consequence；完成或中断时协议先切回Stop，Wait面板保留供后续wait_leave | Native时间只在有界Wait持续时间内自然推进；rest到期或Wait被打断即Stop，move和普通菜单动作不包含时间宏 | Host直接调用bounded rest，不拆成无界menuSelect town_wait和稍后的rest；只接受正数，可从Town菜单或已开Wait菜单开始，完成/中断均Stop，退出仍须执行原版wait_leave | 四次0.6日Native手动运行：CampaignDay 91157.839527→91160.241680，最大单次overshoot 0.001105日；每次rest完成时Stop、Wait面板仍可见，原版wait_leave回Town且保持Stop。收据 TestResults/20261101-195924/Temp/BoundedRest-0.6day-run-01.json 至 run-04.json、BoundedRest-wait-leave.json；Host离线自检/Build/Docs通过，0模型调用。旧分步等待失控证据保留于 TestResults/20261101-181241/Temp/ManualRest-0.6day-runaway-summary.json |
| ACT-H04-02 ordinary prisoner recruitment（W2-Q） | Campaign Map底栏Party→Normal PartyScreen→MainParty右侧普通俘虏；当前VM的Recruit Prisoners对单个可招目标点Recruit，再Done；接口每次只招1人 | `PartyCharacterVM.ExecuteRecruitTroop`→`PartyVM.ExecuteRecruit(character)`构造单人`PartyCommand.RecruitTroop`；`ValidateCommand`复核右侧MainParty Prisoner和原生RightRecruitableData。提交从PrisonRoster扣1及Conformity XP、MemberRoster加1、记录history并写RecentEventsMorale，无金币费。`IsMainTroopsLimitWarningEnabled`与`IsMainPrisonersLimitWarningEnabled`是两种独立的Done确认；俘虏超额确认原文`str_party_over_limit_prisoners`提示临时羁押会减速且俘虏会快速逃走。原版`PartyVM.ExecuteDone`对“Yes”关闭/提交、对“No”不走同一提交。Host现在分别暴露`confirmPartySizeWarning`与`confirmPrisonerLimitWarning`；后者带当前原版提示文案，必须独立决策，不能复用、静默确认或用旧状态确认。旧版误判Inquiry为PartyScreen未关闭的问题已通过真实Native动作修复并验证 | Native正常PartyState操作不显式改时间；Conformity XP由地图活动期间Native Hourly tick累积。PartyScreen期间战役暂停；俘虏超额Inquiry在本次实机模式Stop下打开与回应，CampaignDay不变 | 安全边界必须走原版`PartyCharacterVM.ExecuteRecruitTroop`→`PartyVM.ExecuteRecruit`→`PartyVM.ExecuteDone`/当前Inquiry handler；直接写Roster绕过资格/XP/history/morale/原版确认。Reader读取当前XP、每人成本、可招数和两种独立超限警告/文案；动作要求各自独立确认且只提交当前可招的一人 | 本机1.4.8 `PartyVM.ExecuteRecruit/ExecuteDone`、`PartyCharacterVM.ExecuteRecruitTroop`、`PartyScreenLogic.IsPrisonerRecruitable/ValidateCommand/RecruitPrisoner/DoneLogic/FireCampaignRelatedEvents`、`PartyScreenData.CopyFromPartyAndRoster`、`DefaultPrisonerRecruitmentCalculationModel`、`RecruitPrisonersCampaignBehavior`。`TestResults/20260927-174107/Temp/PartyPrisonerRecruitmentResult.json`覆盖士兵超额确认、XP/士气和Conformity不足。新实机`TestResults/20261029-live-renown/manual-evidence.json`确认：玩家队伍11、俘虏15时选招1名，原版弹“超过上限”；旧适配器returned rejected、尝试未提交且Gold/成员/俘虏原Roster不变；Inquiry经手动Yes确认后仍保留15俘虏并在地图观察到速度1.63。真实Native通过：11→12人、15→14俘虏、Conformity XP496→362、Morale27.997→25.997、Gold1139不变、Day91112.344不变，原版超限Inquiry关闭且Journal队伍到12/25。随后在同一Campaign续跑，14俘虏/上限13时招1人正好回到上限，Reader报告无警告；未传确认参数仍由原版正常提交，12→13人、14→13俘虏、XP362→228、Morale25.997→23.997、Gold/Day不变，Journal为13/25。明确接受超限后速度1.63→1.89仅是前一状态实测。自包含假Provider回归通过、0真实模型调用；当前检查点和Hash记录于manual-evidence.json。
| ACT-H04-03 Issue alternative `QuestTroopManage` dispatch (`questTroopTransfer` / `questTroopScreenDone`) | Native Issue conversation选择`issue_offer_player_accept_alternative`并选择当前可用同伴后，由原版`PartyScreenHelper.OpenScreenAsQuest`打开队伍分配；用户观察确认左栏`1/3`表示同伴计1人、需再分配2名主队士兵 | `PartyVM/PartyCharacterVM`只暂存原生TroopRoster草稿。QuestTroopManage Done必须达到Issue自己的`PartyPresentationDoneButtonConditionDelegate`；Done调用原版`PartyScreenLogic.DoneLogic`及Issue callback，按`IssueBase.StartIssueWithAlternativeSolution`把同伴/派遣Roster送入Native替代解决方案并设置原版返回时间、busy状态/风险。禁止直接删写主队Roster或调用Issue成功/定时器API | PartyState叠在MapState时Campaign Map日历暂停且本动作不改时钟；Done后Native Alternative按原版duration在自然Campaign时间中推进。本次于Day91124.288见同伴返回，派遣时Day91121.197，约3.091 Campaign日；等待使用原版村庄Wait入口及明确的Native FastForward时间档，不把时间藏在move/transfer内 | Observer输出当前progress/required及Native `DoneReasonString`，不把Roster总人数误当派遣人数。Host只向当前可见的可转移普通队员生成单人`questTroopTransfer`；每次原版`PartyCharacterVM.ExecuteTransferSingle`后重新观察。Done只在Native `IsDoneActive()`为真时调用`PartyVM.ExecuteDone`，服从原版callback；cancel/失败恢复走当前PartyVM/PartyState原生路径 | 本机1.4.8 `PartyScreenHelper.OpenScreenAsQuest`、`PartyVM/PartyScreenLogic.IsDoneActive/DoneLogic`、`IssueBase.StartIssueWithAlternativeSolution/GetTotalAlternativeSolutionNeededMenCount`及`SandBox.Issues.RuralNotableInnAndOutIssueBehavior`源码链已核验。`Agent-Cli`实档运行复现`1/3→2/3→3/3`：每次Native单人转移一名帝国新兵，原版Done关闭PartyState；其后对话出现“谢谢你，我相信你的同伴会很有说服力”，再次交谈显示`hero_task_given_alternative`，说明替代任务已启动；MainParty 20→17、Zandina离队、金币/声望未即时变化。可执行Host已加入对应观察、动作白名单、逐步重新决策和自测。运行后续已见Zandina归队、+1000 Gold、+5 Renown；Day91125.46后续观察仍需补粮并补5名队员、取得12.213 Renown，长测继续 |
| OBS-E10-01 BarterVM / on-demand `barterOptions`（W2-W） | 当前由MainHero发起的任一官方玩家Barter会面；观察当前活动谈判，不搜索无关NPC | `BarterManager.StartBarterOffer`创建`BarterData`并触发`BarterBegin`；Map/Mission宿主创建实际`BarterVM`。读取双方、全部VM原生Barterable分类/上下文/Offer状态及双方进度条百分比 | 读取不显式写CampaignTime；Map普通Barter的Stop时钟已核；Safe Passage测试在Offer后显式使用Harness `advance`观察32小时期限，不是Barter观察/Offer本身推进时间；Mission和其他特殊Context单独待验 | Harmony只捕获实际构造的活动VM，关闭/finalize清空；AI-only `ExecuteAiBarter`无玩家VM、不纳入接口 | 官方玩家UI调用点按普通议价、Safe Passage/过路费、和平议和、领主归附、婚姻入口分类盘点见`Research/E/EconomyAndTrade.md`；普通Lord路径见`TestResults/20260928-120336`；Safe Passage观测见`TestResults/20260928-181704/Temp/SafePassageBarterContextResult.json`。Peace/Defection/Marriage、Mission宿主和人工视觉仍未核 |
| ACT-E10-01 edit/balance/submit/cancel current barter / `barterEdit`、`barterReset`、`barterAutoBalance`、`barterOffer`、`barterCancel`（W2-W） | 活跃原生BarterVM当前proposal；可编辑条款使用Native BarterItemVM handler/selector，自动平衡直接调用VM按钮方法 | 编辑草稿不转移World资源。Native `ExecuteAutoBalance`依据当前各项/阵营估值增删提案、更新双方进度条，不代表必然接受；Offer须先核`IsOfferDisabled=false`，按上下文Barterable Apply；Cancel不提交 | Stop下普通Map路线AutoBalance/Reset/Cancel/Offer前后档位和日值稳定；Safe Passage接受后通过显式Harness time action越过32小时期限，动作实现本身不暗藏推进/暂停；Mission及其余特殊context未知 | 通用接口保留ContextInitializer与fixed Barterable类型；不可转/上下文固定条款仅观察。候选仅最新观察代有效；Offer复核Native `IsOfferDisabled`，不直调Barterable.Apply | 本机v1.4.8 `BarterVM`/`BarterItemVM`原生handler。普通Lord：`TestResults/20260928-121703/Temp/BarterTransactionResult.json`验证普通商品、Auto Balance、Cancel及单Denar Offer结算。Safe Passage：`TestResults/20260928-161518/Temp/SafePassageBarterContextResult.json`验证144 Denar接受、遭遇结束和即时32小时字段；`TestResults/20260928-170916/Temp/SafePassageBarterCancelResult.json`验证Cancel返回Encounter；`TestResults/20260928-181704/Temp/SafePassageBarterContextResult.json`通过Harness显式快进32.4小时，原生冷却归零，劫匪转`PatrolAroundPoint`/`Party`。Fight入口可用见`TestResults/20260928-175833/Temp/SafePassageFightResult.json`。普通Offer的Native拒绝、Lord Safe Passage与Peace/Defection/Marriage结果仍未运行 |
| ACT-A02-01 + OBS-A02-01 显式地图时间控制 | Campaign Map底部Pause/Play/FastForward三个控件；Native `MapTimeControlVM.ExecuteTimeControlChange(0/1/2)`；`MapScreen`的相关热键走同一 `Campaign.SetTimeSpeed` | `Campaign.SetTimeSpeed(0)`选Stop；若从快进暂停则保留`FastForwardStop`。Play/FastForward在主队Hold、`IsMainPartyWaiting`或非军团领袖成员条件下选Unstoppable模式，否则选Stoppable模式。设置速度本身不推进日期；`Campaign.TickMapTime`随后根据mode与waiting计算自然`dt` | Stop/FastForwardStop为0；StoppablePlay/FastForward仅在非waiting时推进，Unstoppable对应模式即使主队等待仍推进。Raw `TimeControlMode=StoppablePlay`并不保证时钟有效推进：`GetSimplifiedTimeControlMode()`会在waiting时返回Stop，地图时间栏显示暂停 | Native UI使用`MapTimeControlVM.ExecuteTimeControlChange(0/1/2)`；Chronicle `AgentProtocol`的显式`pause/resume/fastForward`各调用同一`Campaign.SetTimeSpeed`入口前做MapState、`TimeControlModeLock`及活动菜单/Wait菜单校验，并回传raw/effective前后状态、waiting及调用时日值；它不模拟控件焦点/动画。`resume`在Wait菜单和主队等待条件下可能选择UnstoppablePlay，不能解释成日期必然前进。Harness `advance`为测试固定步长，Agent不能调用。Observer返回raw mode、`context.isWaiting`、`context.isWaitMenu`与`context.isWaitActive`，简化显示档位尚未单独返回 | 本机1.4.8 `MapBar.xml`、`MapTimeControlVM.ExecuteTimeControlChange/Tick`、`MapScreen.HandleClickTimeChange`、`Campaign.SetTimeSpeed/GetSimplifiedTimeControlMode/TickMapTime`及Chronicle `SetNativeTimeSpeed`。`TestResults/20260929-141523/Temp/AgentEngageVisibilityResult.json`证实Hold后raw mode仍StoppablePlay但`IsMainPartyWaiting=true`且CampaignDay稳定。新W7-O必须验证`prisoner_wait`的`IsWaitActive`与显式Play自然时间结果，不能假定普通Host轮询会推动Captivity。未知：当前安装玩家profile中三个控件确切图标/热键绑定、所有菜单锁定条件及Captivity模式下的UI呈现 |
| advance | Harness 专用，不是地图输入 | 按请求推进 Campaign | 固定步长；遭遇可提前结束 | CLI/Harness 显式工具；决策 provider 拒绝调用 | 独立时钟测试；不得塞进普通地图动作 |
| missionInteract(AgentIndex)（W2-R已通过；ACT-G03-07普通NPC对话分支，不新增ACT族） | 已验证的主范围是Tavern/Town/Village友善Location Mission：接近当前可对话人类NPC后，用原版Use入口触发对话。现扩展的Arena入口仅是Campaign Town菜单`town_arena`→`town_enter_arena`进入友善StartUp `arena_*` Mission后，与当前本地观察中可交互且occupation为`ArenaMaster`且角色ID以`tournament_master_`开头的当前ArenaMaster对话；不从468个Arena Agent中猜目标，也不把练习战斗当谈话。 | Native `Agent.OnUse(userAgent,-1)`→`Mission.OnAgentInteraction`向MissionBehaviors分派→`MissionConversationLogic.OnAgentInteraction` requires its ConversationManager to be initialized by OnRenderingStarted; 核Campaign模式、无活跃对话与`IsThereAgentAction`，再调原生`StartConversation`/ConversationManager并切MissionMode；ArenaMaster再由`ArenaMasterCampaignBehavior`提供当前分支，当前可点选项通过`dialogueSelect`原版DoOption处理。ArenaMaster的Tournament join callback会结束当前Mission并设置`menu_town_tournament_join`；后续只有在原版TournamentVM活动时才使用现有join/skip handlers。练习fight会启动实时战斗Mission，不因该对话入口而视为支持。执行API不直接调用ConversationManager启动，也不写NPC关系/任务/雇佣状态 | Location/Arena Mission对话期间Campaign Stop；`Agent.OnUse`、dialogueSelect不附加`advance`/改变时钟 | Tavern/Town/Village沿`nearbySceneAgents`/当前Conversation目标复核；Arena白名单按当前本地观察的AgentIndex二次查找，限定当前观察到的`occupation=ArenaMaster`且`characterId`以`tournament_master_`开头；Sturgia/Tyal runtime test passed: conversation readiness was false at the first Mission observation and true before Native Agent.OnUse; the observed culture-specific ArenaMaster conversation started with time/day unchanged; Native `IsThereAgentAction`/`CanInteractWithAgent`；不接受未观察的HeroId/AgentIndex或其他Arena Agent。此适配仍只是Native协议原语，EYC Host目前未把Arena/锦标赛纳入自主目标路线 | 本机1.4.8 `Agent.OnUse`→`Mission.OnAgentInteraction`→`MissionConversationLogic`；`ArenaMasterCampaignBehavior.OnSettlementEntered`把`tournament_master_empire`加进Arena，`SetDialogs`按`Town.HasTournament/_knowTournaments`选择“有赛事/当前无赛事”分支，后续可询问附近赛事、报名或练习；`conversation_arena_join_tournament_on_consequence`走`Mission.EndMission`→`menu_town_tournament_join`。`TestResults/20261029-arena-master-native/ArenaMasterConversation.json`从安全存档实测：友善`arena_empire_a`/StartUp中当前观察AgentIndex 355、角色ID `tournament_master_empire`、距离1.992且`isInteractable=true`；Native `missionInteract`启动了正确管理员对话，时钟Stop、CampaignDay91078.371、Gold200、Renown20、Party15不变。此局无赛事：NPC说短期没有竞技大赛；玩家通过当前Native选项继续了解规则并退出；没有触发练习战斗/报名/比赛或金钱/声望变化。`missionLeave`随后以Native长按Leave Area在约3秒后返回`MapState/town_arena`，Day与上述资源不变。此为手动原生路径，0模型调用；不证明Host会主动选择/完整使用Arena或锦标赛。既有Tavern回归`TestResults/20260927-184946/Temp/MissionInteractionResult.json`成功；该测试跳过物理鼠标射线但按当前Native Agent可用性复核，UsableMissionObject/UsableMachine仍未覆盖  `TestResults/20261029-arena-master-native/ArenaMasterObservationFollowup.json` explicitly traces the standard source: ordinary `state.mission.nearbySceneAgents` and `nativeFocus` both exposed current AgentIndex355 (`tournament_master_empire`, 1.992, interactable), then Native `missionInteract` started the conversation. A separate optional `missionSceneAgents` probe rejects arena_* under its Town/Tavern/Village-only guard; that error does not block the normal state→interaction path and is not a capability gap. `TestResults/20261030-arena-culture-whitelist/ManualSturgiaArenaMasterRejection.json` confirmed the cross-culture guard failure: in current `arena_sturgia_a`, ordinary `state.mission.nearbySceneAgents` showed AgentIndex201, `characterId=tournament_master_sturgia`, `occupation=ArenaMaster`, distance1.759 and `isInteractable=true`, but `missionInteract` rejected the current Native target because the handler only accepts `tournament_master_empire`. CampaignDay/Gold/Renown and conversation state were unchanged. That rejection belonged to the old Empire-only build; the role-and-culture-prefix guard is now verified by the current Native pass receipt. Latest runtime evidence: TestResults/20261030-204842/Temp/ArenaMasterInteractionResult.json; readiness transition, original conversation/leave path, fixture preservation and cleanup passed.|
| Location Mission长按离开/返回Campaign Map（W2-AJ；ACT-G03-24；依附OBS-G03-01，不新增行为族） | 玩家在Town/Village等友善Location Mission内长按原版“Leave Area”游戏键；用户已确认本机键鼠是长按Tab约2秒后直接回Campaign Map。适配使用本版Native Mission game-key id，不将物理Tab键码作为产品协议 | 1.4.8 `Mission.Tick`在`CurrentState=Continuing && IsFriendlyMission && !IsInPhotoMode`时逐帧检查`Mission.InputManager.IsGameKeyDown(4)`；按下逐帧调`Mission.OnEndMissionRequest()`，松开重置`_leaveMissionTimer`。handler依序调用MissionLogic的`OnEndMissionRequest`，可拒绝或打开Native Inquiry；通过时累积`BasicMissionTimer`，超过`GetMissionEndTimeInSeconds()`返回的0.6秒后由游戏调用`Mission.EndMission`。`MissionLeaveVM`显示原生hold进度。本协议只为当前Mission.InputContext短时报告game-key 4处于down，`Mission.Tick`仍执行完整原生路径；不是直接EndMission/PopState，也不调用OS全局输入 | Location Mission内Campaign时钟Stop；Leave timer在Mission时间下工作；动作不执行advance/pause。运行前后都比较CampaignDay/TimeControlMode；回Map后依本体先前模式自然运行 | `missionLeave`只在Campaign Map支持的友善Town/Tavern/Village Location Mission，或父菜单为原版`town_arena`的友善竞技场Mission，且MainAgent有效、时钟Stop、Mission未结束、非Teleport、无已有LeaveArea lease时可用；不要求`Native CurrentMenuContext`存在，因为在3D StartUp Location Mission中它可能只是不可见的父菜单。Observer与`menuSelect`改用当前可见菜单：MapState允许；MissionState仅在Conversation UI关闭并呈现原版菜单时允许。Town Arena的友善StartUp `arena_*`同样支持LeaveArea；不扩到Battle/Hostile Mission；将原`Mission.InputManager`包在限时2.5秒Mission局部input wrapper内，只对game-key id 4回报down，其余input透明转发。Native MissionLogic veto/Inquiry仍保留；Mission结束/改变、timeout或异常都恢复原input context。Mission状态按需观察leave lease状态/Native timer；不添加新的OBS族 | 本机1.4.8源码`Mission.Tick/OnEndMissionRequest/GetMissionEndTimeInSeconds/EndMission`、`MissionLeaveVM/MissionGauntletLeaveView`、SandBox `str_game_tip.campaign0`；用户确认物理Tab→Leave Area映射。本轮`TestResults/20260930-105254/Temp/MissionLeaveResult.json`通过：Sargot `vlandia_town_e`经此原生输入路线回`MapState`, Settlement `town_V1`, menu `town`; CampaignDay前后均91077.401、TimeControlMode均Stop、fixture SHA一致、进程正常退出。前后游戏引擎帧在同目录`mission-leave-before.bmp`/`mission-leave-after.bmp`。2026-10-29 Tavern测试中，在3D `StartUp` Mission内误用底层`CurrentMenuContext`执行`town_backstreet_back/town_leave`，关闭了父菜单但没有离开场景；随后LeaveArea路线约5秒出现`0xC0000005`，证据`TestResults/20261029-live-storymode/CrashIncident.json`。时间关系不足以证明AccessViolation的原生根因；但源码/屏幕核对证实StartUp场景里的父GameMenu不可见，因此工具此前暴露它并允许menuSelect是错误接口边界。Observer现在在此状态隐藏GameMenu，menuSelect要求当前可见菜单；missionLeave仍对有效友善Location Mission走原版LeaveArea，不依赖父菜单存在。接下来用安全存档验证Tavern直接离场、StartUp场景菜单目录隐藏和Conversation结束后村菜单恢复。采样第一次观察已处于MapState，`MissionSamplesDuringHold=0`，故未看见中间进度bar；虽然转换结果验证通过，Native veto/Inquiry分支与Village/Tavern其他场景仍未运行覆盖。2026-10-29实档从town菜单点`town_arena`再`town_enter_arena`，观察到友善`MissionState`/`arena_empire_a`、原生`ArenaMaster` Agent；`missionInteract`按原保护拒绝该竞技场（只支持Town/Tavern Location Mission），`missionLeave`按Location场景白名单拒绝，`missionRetreat`也因无BattleEndLogic拒绝。Campaign未推进，Mission仍安全运行；用户已确认普通竞技场可长按Tab回Campaign Map。扩展覆盖Native父菜单`town_arena`或实际友善StartUp的`arena_*`Mission，仍调用Leave Area game-key 4和原生Mission.Tick，不调直接EndMission；本机`town_enter_arena`实测进入`arena_empire_a`时`menuId=null`、原版`TournamentVM`未激活，竞技场管理员为Native focus且可见；当前通用`missionInteract`仍拒绝此Arena，与Tournament UI没有混称。父菜单Arena离开回归在`TestResults/20261029-111607`通过，菜单为空的arena_*离开尚待新Build实机验证 |
| ACT-H04-04 direct Gang Leader recruit hand-in (questTroopTransfer / Native Done / Cancel) | Settlement map Town菜单本地蓝色ActiveIssue要人 → QuickTalk“关于任务” → “是的，我给你带来了一些人”；原版打开PartyState/TroopsManage，帮派Roster左侧、MainParty右侧 | 安装版1.4.8 GangLeaderNeedsRecruitsIssueQuest.OpenRecruitDeliveryScreen调用PartyScreenHelper.OpenScreenWithCondition(..., PartyScreenMode.TroopsManage)；MainParty普通Occupation.Bandit成员可从右侧转交，俘虏不可。Done拒绝超过剩余请求，允许部分交付；目标达到后原版ConversationManager自动继续成功台词并完成/奖励 | QuickTalk/PartyState、单人转移和Done使用Stop，CampaignDay不变。为俘虏招募所需的Bounded rest显式推进指定时长并自动暂停；交付和完成不推进时间 | Chronicle按确切活动GangLeaderNeedsRecruitsIssueQuest和当前对话Hero绑定TroopsManage；Observer区分issueTroopAssignment与companion QuestTroopManage，并区分暂存数/已提交Journal进度。逐人PartyCharacterVM.ExecuteTransferSingle，Done/Cancel调用当前Native PartyVM；无Roster/Quest直写。满员时临时招募必须单独确认原版超限警告，随即交付 | 安装版1.4.8源码与手动Native运行：7名Tier1 looter经Native Prisoner VM招入并分批交付，QuestDetails 7/7 terminal Success，Gold286→2864(+2700)，MainParty最终21，余1名俘虏。最终Done后原版NPC成功台词自动结算，无额外玩家选项。证据 TestResults/20261101-195924/Temp/GangRecruitment-final-Native-Done.json、GangRecruitment-terminal-success.json、ManualCampaign-CurrentCheckpoint.json。0模型调用；超额交付拒绝分支、其他Tier奖励值未核验 |
| ACT-H05-01 Wanderer companion hiring / Tavern conversation | campaign进入Settlement后选`town_backstreet`→`town_tavern`，在Tavern Mission内观察本地Wanderer Hero，走近后原版Use开始目标Conversation；按当前原生句链继续到加入MainParty报价并接受，不固定ConversationOptionId/报价 | 原版`LordConversationsCampaignBehavior`对未雇用、无Party的Wanderer注册“I can use someone like you in my company”；接受需Clan未达`CompanionLimit`且MainHero Gold严格大于动态`CompanionHiringPriceCalculationModel`报价，处理依次扣款/加入Clan/加入MainParty。拒绝/离开不扣款、不改变Clan/Party | Tavern Location Mission和对话期间Campaign地图时钟停；本身无额外时间推进。退出Mission后地图时间依原生模式自然恢复，不在hire动作加`advance/pause` | 对话与Hire只通过Agent可见Option `dialogueSelect`，结果需复读Party roster/Gold/Campaign身份；不调用`AddCompanionAction/AddHeroToPartyAction/GiveGoldAction`直接写状态。目标必须来自当前局部Mission观察；当前AI移动必须自然接近，不传送 | 本机1.4.8 `Research/H/PlayerPartyAndProgression.md`源码链已核；`TestResults/20260927-201154/Temp/CompanionHiringResult.json`：Tavern当前观察到Wanderer `CharacterObject_1604`，原生20s AgentNavigator从5.81米到1.438米，不传送；使用Agent.OnUse和当前对话option链，报价660与Native模型一致。Gold 661接受后精确扣660，Clan companions 0→1、Hero进入PlayerClan和MainParty、主队+1；Gold恰好660时Native对话没有Accept option，选择拒绝后Gold/Clan/Party均不变。Campaign stop/time与正式存档hash保持、两轮游戏进程分别停止；本任务只覆盖当前这一个Wanderer/Tavern，未做全世界Wanderer检索/等待刷新或其他模板/设备兼容 |
| OBS-H06-01 MainParty role holders / on-demand `partyRoles`（W2-T） | 玩家打开Clan管理→Parties，展开MainParty卡片的成员/职责区；四个职责显示当前任职者、技能和角色效果 | 只读当前MainParty动态模型职责的指定Hero、原生有效Hero、Relevant Skill与角色VM效果；不改Hero/Party/角色/时钟。职责列表来自当前`ClanMemberPartyRoleModel.GetAssignablePartyRoles()`，默认模型返回Quartermaster/Scout/Surgeon/Engineer | 查询不设置时钟；接口仅在Campaign Map可读。`PartyRoles`测试在Stop时读数不变；Active的`UnstoppablePlay`查询过程中Campaign自然经过约0.073日，TimeControlMode不变。原版ClanState可视页面打开时的时间表现仍未实测 | 原生`ClanPartyItemVM`把符合条件的主队Hero建成成员VM，并为每个模型职责构造`ClanRoleItemVM`；有效持有人和效果取该VM。Chronicle提供按需`partyRoles`，不把角色列表常驻state | `TestResults/20260927-213318/Temp/PartyRolesResult.json`：四职位/动态候选ID与`MobileParty.GetRoleHolder/Effective*`独立诊断一致，技能及效果文本从Native Role VM返回，重复查询只读；源档hash一致、进程停止。代码源：`ClanPartyItemVM.RefreshMembers/Refresh`、`ClanRoleItemVM.Refresh/GetMemberAssignedToRole`、`MobileParty`角色持有者。未做ClanState页面实机视觉/时钟核验；接口刻意在MapState下读，不伪称可视页面自动化 |
| ACT-H06-01 assign/remove MainParty role（W2-T） | 玩家在Clan管理→Parties展开MainParty职责行，选择该Party当前合资格家族Hero，或选“Remove assignee” | 原生候选由当前角色Model资格、技能与`CanBeGovernorOrHavePartyRole`过滤；`CampaignUIHelper.GetMapScreenActionIsEnabledWithReason`决定玩家是否可执行。默认模型仅四职位、单Hero最多承担两个PartyRole。`ClanRoleMemberItemVM.ExecuteAssignHeroToRole`调用对应MobileParty setter并触发原生任命事件，`ClanPartyItemVM.OnRoleAssigned`刷新角色VM；Remove仅清空目标职责。赋第三职会先`RemoveOnePartyRoleOfHero`按原生次序清掉该Hero一个旧职位，再设置新职位；执行回执前后返回全部职位/效果，明确暴露替换项 | Action不写CampaignTime/TimeControl；Campaign Map下Stop时事务日值/时间档不变；active测试中TimeControlMode保持不变且日值自然推进，不能把自然推进塞入动作。ClanState可视页面时钟行为未测试；本工具不打开该GameState | 工具基于当前MainParty roster构造原生`ClanRoleItemVM`/`ClanRoleMemberItemVM`，候选、MapScreen行动禁用条件均复核后调用Native `ExecuteAssignHeroToRole`并按`OnRoleAssigned`语义刷新；不直接调用MobileParty setter，不绘制/模拟Clan页面点击。当前CLI分为`setPartyRole(RoleId, HeroId)`与`unassignPartyRole(RoleId)`；超出当前动态候选、FirstMate/Navigator、禁用Campaign行动状态均拒绝 | `TestResults/20260927-213318/Temp/PartyRolesResult.json`：真实Campaign中的当前Wanderer同伴被角色VM列入四个候选；连续任命Quartermaster+Scout后任第三职Surgeon，原生结果自动移除Quartermaster、保留Scout/Surgeon；再移除Surgeon只清目标位；数据与独立MobileParty读数一致。非法FirstMate、未观察Hero及空位Remove均拒绝无变化；Stop下Gold/roster无成本、time/存档hash不变、进程停。Harness为当前边界提供相同的原生Role Member提交handler回归，未验证完整ClanManagement页面点击/键盘焦点、ClanState时钟或第三方Model覆写 |
| OBS-H08-01 MainHero equipment / on-demand `heroEquipmentOptions`（W2-U） | Campaign Map导航栏Inventory图标；同一元素提示其当前原生GameKey绑定。`InventoryNavigationElement.GetPermission/OpenView`经`MapNavigationHelper`检查导航、俘虏、Raft/Mission限制后调用`InventoryScreenHelper.OpenScreenAsInventory` | `InventoryScreenHelper`建立`InventoryState`/`InventoryLogic`，以MainParty物品、成员Roster及`CharacterObject.PlayerCharacter`初始化；`GauntletInventoryScreen.OnReady`从该State的逻辑构造`SPInventoryVM`。设备模式、装备槽索引和每件装备modifier均来自该VM当前EquipmentElement；槽位索引经本机`SPInventoryVM.GetItemFromIndex(EquipmentIndex)`反查，不能从当前槽内物品推导，因为空槽没有物品索引 | Observer查询只读装备/背包状态；打开InventoryState本身不写时间API。`InventoryNavigation`确认Stop档不改变、活动`UnstoppablePlay`不改档且Campaign自然经过；`EquipmentTransactions`中的Stop装备/卸装/Done/Cancel档位未变。活动Inventory准确时间增量不概括成显式时间动作 | 只返回当前MainHero与当前VM模式装备槽、原生索引、modifier、对应ItemElement和可装备库存候选；空槽仍保留索引；不读取未知Hero或全世界库存。不扩展常驻state，按需独立查询 | 本机1.4.8原生导航/`SPInventoryVM`源码链已核；`TestResults/20260927-232822`验证InventoryState/时钟；最终`TestResults/20260928-071313/Temp/EquipmentTransactionResult.json`完整读取12个原生槽及非空modifier，并验证普通剑与同基础Item的masterwork候选在当前VM中具有不同viewModelItemId；modifier EquipmentElement穿戴/卸下往返可读，空槽索引稳定。活动模式计时语义仍由`InventoryNavigation`独立覆盖；源fixture哈希不变、进程清理。 |
| ACT-H08-01 equip/unequip one MainHero item / `equipHeroItem` 与 `unequipHeroItem`（W2-U） | InventoryState当前MainHero装备页：将有效Inventory `SPItemVM`拖到指定`Equipment_{slot}`，或将当前装备槽Item拖回PlayerInventory；按Done确认整个原生事务或按Cancel撤回 | `SPInventoryVM.ExecuteTransferWithParameters`设目标槽并调用装备/卸装handler；`EquipEquipment`校验`CanCharacterUseItem`、物品/EquipmentIndex匹配、mode/civilian使用资格、Horse/Harness搭配，使用原生`TransferCommand`→`InventoryLogic.AddTransferCommand(s)`建草稿。Native `GetItemFromIndex(EquipmentIndex)`映射空/占用槽位。`GauntletInventoryScreen.ExecuteConfirm`调`ExecuteCompleteTransactions`才提交；Cancel调`ExecuteResetAndCompleteTransactions(true)`撤销草稿。直接写Equipment/ItemRoster绕过双方Roster、stack、mode、槽位检查和Done/Cancel | equip/unequip与Commit/Cancel不附加`advance/pause`；`InventoryNavigation`确认Stop打开/Cancel返回及活动档自然时间不隐式改档；`EquipmentTransactions`的Stop档装备/卸装/Done/取消过程均保持Stop。其他模式或活动档事务时钟仍待核验，不把自然推进混入动作 | CLI实现`inventoryOpen`原生Map导航、`heroEquipmentOptions`读取Gauntlet SPInventoryVM、`equipHeroItem/unequipHeroItem`用VM建立单件transfer草稿、`inventoryConfirm`调用Native Done并校验Equipment/Party ItemRoster，`inventoryCancel`取消无草稿页面、`inventoryCancelChanges`须Agent明确选择丢弃后才接受Native Inquiry。仅当前MainHero/Default InventoryMode/一件一槽；观察包含EquipmentElement modifier | `TestResults/20260928-071313/Temp/EquipmentTransactionResult.json`全部验收断言通过：盾牌Native unequip→Done→equip→Done；另一把原版剑与占用武器槽交换、确认旧装备Native归还库存、恢复两个原槽；有效旧候选、随机无效ID和剑→躯干不兼容目标全部拒绝且装备/库存不变；Cancel Changes经原版Inquiry撤回；Harness-only非空`masterwork_sword` modifier随SPItemVM/EquipmentElement穿戴、Done、卸下、Done往返并被精确清除。同基础普通剑与masterwork剑同时在库存时，Native VM的viewModelItemId不同，测试确认用各自当前候选操作；12个槽、主队itemCount/载重/兵力、Gold/Influence/Renown、位置、Campaign日及Stop时钟、源fixture hash前后不变，游戏进程停止。未覆盖Civilian/Stealth、活动档完整事务、第三方SPInventoryVM替换。shader-cache自动确认回执：`TestResults/20260928-061907/Temp/startup-dialog-58948.json`。 |
| OBS-E02-01 Town Trade Inventory / on-demand `tradeOptions`（W2-V） | 玩家从Campaign Map的当前`town`菜单选择`trade`，`InventoryScreenHelper.OpenScreenAsTrade`建立原生Trade `InventoryState` | `SPInventoryVM`返回当前市场OtherInventory与玩家PlayerInventory两侧候选、ItemViewModelId/InventorySide/EquipmentElement modifier/数量及当前VM item cost；只读不提交交易或Gold/库存。相同ItemObject在两侧可能同时存在，因此候选引用同时包含side | 查询不写时间；Stop下InventoryState/报价读数保持。以`UnstoppablePlay`进入Trade时Native Trade Inventory及买卖动作维持该档，Campaign日可自然非递减；打开/关闭不由查询API写CampaignTime | `tradeOptions`只能在当前Native Trade InventoryState读取活动VM。`foodOptions`为当前OtherInventory食品筛选。若交易草稿挂起，输出Native VM草稿状态，不作为已提交 | `TestResults/20260928-095145/Temp/TradeTransactionResult.json`：Campaign Map起始`UnstoppablePlay`；Town原生Trade Inventory候选报价与InventoryLogic同state一致，Native Trade State/报价查询实际时钟档可读取。 |
| OBS-J06-01 native trade rumor hints / `tradeRumors(ItemViewModelId, InventorySide)`（W2-AE） | 玩家在Trade Inventory Goods悬停详情中查看异地低买/高卖传闻；Agent按需查询当前Native Trade VM最近观察到的一个候选，不扫描所有物品或城镇 | 本机1.4.8 `ItemMenuVM.SetItem`只对`InventoryItemType.Goods`进入`SetMerchandiseComponentTooltip`；使用`ITradeRumorCampaignBehavior.TradeRumors`过滤过期记录，按具体`ItemObject`匹配，排除当前Settlement，再比较记录价与当前`InventoryLogic.MarketData`价，仅显示原版0.9/1.1阈值通过的本地化提示。两个阈值同过时沿Native优先显示低买文本。Horse虽有传闻生成来源，但Horse/Weapon均不走Goods提示入口。传闻不是现价或利润保证 | 查询不交易、不刷新/采集传闻、不改资源或时钟。Trade Rumor的剩余有效日数决定原生tooltip淡化；本查询只返回原生匹配项 | `tradeRumors`以最新`ItemViewModelId + InventorySide`为键并拒绝过期/歧义项；只返回当前商品原版tooltip已有文本、地点、方向/报价与原生新旧度，不暴露全局rumor库。产品查询不调用`ItemMenuVM.SetItem`，避免把读取误当玩家悬停/触发检查事件；本地化提示以独立`TextObject`局部变量生成，Harness-only Native `ItemMenuVM`实例用于对照 | 本机1.4.8 `ItemMenuVM`/`TradeRumorsCampaignBehavior`源码链已核。`TestResults/20260930-054645/Temp/TradeTransactionResult.json`：同一商品在市场侧与买入后的PlayerInventory侧，方向、地点、本地化文本及顺序都与Native `ItemMenuVM.TargetItemProperties`一致；正常买/卖提示出现，Expired rumor被原生集合滤掉，当前Town rumor不显示；Horse类型无提示、无效ItemVM候选被拒。Gold、物品、时钟及日值不变、源档hash相同、进程退出。未视觉模拟鼠标悬停/焦点和第三方修改tooltip的情况 |
| OBS-J07-01 Campaign Map Notice tray / on-demand `mapNotifications`（W2-AF） | Campaign地图通知栏显示通知卡；Agent可查看原版通知ViewModel实际呈现的类型、标题、描述和检查提示。它不同于短暂QuickInformation、Mission/Scene弹窗、Quest JournalLog和N百科事件日志 | `CampaignInformationManager`持久保存`InformationData`，移除通知会从其列表删除；读取只对`InformationData.IsValid=true`项调用Native `MapNotificationVM.AddMapNotification`，由版本内注册表生成原版具体ItemVM。产品只读，不调用焦点/导航、Remove或Proceed回调 | 查询仅MapState且不调Campaign time；Notice创建/失效由原版Campaign事件驱动、地图时间按当前档自然推进。关闭/移除是单独UI副作用，本接口不执行 | `mapNotifications`通过反射读取本版本无公共枚举器的Manager私有`_mapNotices`，只返回原版ItemVM基础字段（类型、标题、描述、NotificationIdentifier、ForceInspection）；不暴露未显示数据/底层对象。Detached Native VM不能证明活动UI焦点，因此不返回`IsFocused`，也不拆解各类型隐藏目标ID；不模拟相机跳转、dismiss或点击 | 本机v1.4.8 `CampaignInformationManager._mapNotices/OnGameLoaded/NewMapNoticeAdded/MapNoticeRemoved`、`MapNotificationVM`注册表/factory与`MapNotificationItemBaseVM`核验。`TestResults/20260930-061737/Temp/MapNotificationsResult.json`：注册的Native `TraitChangedMapNotification`返回原版`TraitChangedNotificationItemVM`标题/描述/标识；Invalid notice和未注册的Harness InformationData均不泄漏，重复读取保序、Campaign数据/时钟不变。仅disposable内存夹具、源存档哈希相同、进程退出。未实测真实自然Notice频率、活动UI焦点/目标点击、其他具体Notice数据分支和第三方扩展 |
| OBS-J07-02 active QuickInformation / on-demand `quickInformation`（W2-AG） | Campaign Map上原版GameNotification浮层当前显示的短提示。不同于Notice栏、`InformationManager.DisplayMessage`与Dialogue Speech；Agent只看当前展示项，不读取延迟队列/历史 | Native `MBInformationManager.AddQuickInformation`→`FiringQuickInformation`→`GauntletGameNotification.RegisterEvents`→`GameNotificationVM.AddGameNotification`；VM队列含一个`CurrentNotification`及私有待显示`_items`，当前项由重复抑制/队列序决定。叠层会被SceneNotification/Loading暂停，VM有`IsPaused`；UI把Dialog语音也放同一VM，以`IsDialog`区分 | QuickInfo由原版UI帧时间倒数；`ExtraTimeInMs`与字数影响显示周期，非CampaignDay。查询不发消息、不clear queue、不附加时间控制；Suspended或Current为Dialog时不输出QuickInfo文本 | 用反射读取当前Native `GauntletGameNotification.Current`和其`_dataSource`，限定`GotNotification && !IsPaused && !CurrentNotification.IsDialog`；只返回当前VM的文字/说话者/Native ExtraTime和原始duration，绝不枚举私有`_items`或保存消息历史 | 本机v1.4.8 `MBInformationManager.AddQuickInformation/FiringQuickInformation`、`GauntletGameNotification.Current/_dataSource/OnTick/GetShouldBeSuspended`、`GameNotificationVM.AddGameNotification/CurrentNotification`、`GameNotificationItemVM`源码已核。`TestResults/20260930-064259/Temp/QuickInformationResult.json`：Native UI层当前提示按原文返回，30s额外时间与Native显示时长回执一致；尚未显示的queued提示未泄漏，反复即时查询维持同一current；状态/时钟不变、测试进程退出。未视觉自动化鼠标/屏幕和Dialog/Suspended边缘运行验证 |
| OBS-J07-03 active SceneNotification modal / on-demand `sceneNotification`（W2-AH） | 玩家当前看见的SceneNotification场景式对话/决策确认；当前活动项不等于已确认结果。用户在自然地图录像确认“点通知里的好”后可出现独立棕色卡片，底部“点击继续”；卡片显示期间地图时间和队伍移动停止，继续后才进入后续原版流程 | `MBInformationManager.ShowSceneNotification`→`GauntletSceneNotification.OnShowSceneNotification`排队2帧；通过`RelevantContext`才会dequeue/Create，随后设置`SceneNotificationVM.ActiveData/IsShown`并独立加载渲染场景。标题、正/负文本、按钮可见状态/键提示由Native VM提供；Close回调各类型可有后果。自然Tutorial-skip的`FirstPhaseCampaignBehavior.OnSettlementLeft`将`OnPieceFoundAction`附到`FindingFirstBannerPieceSceneNotificationItem`; UI Prefab `SceneWidget.Command.Close=ExecuteClose`沿原版VM执行回调并开启家族名TextInquiry | 基类`SceneNotificationData.PauseActiveState`默认true。用户确认卡片显示时Campaign时间/队伍移动都不继续。`TestResults/20261024-010234`在`UnstoppablePlay`下两秒读取卡片前后CampaignDay不变；Close调用后打开的家族名TextInquiry报告`pauseGameActiveState=false`，CampaignDay继续自然增长到91080.236。**卡片暂停已经由玩家观察与运行证据交叉确认；TextInquiry期间移动是否继续未单独实测**。BannerEditor通过`RegisterActiveStateDisableRequest`暂停ActiveState的源码边界已见；本次未在编辑器停留期间量CampaignDay | 观察器读取当前Native VM的标题、说明、可见按钮、Ready、Continue文字与PauseActiveState，不读排队项/回调委托。限域`continueSceneNotification`只在MapState、精确FirstBanner类型、Ready、无正负按钮、继续提示有效、且回调为null或当前Campaign FirstPhase的`OnPieceFoundAction`时开放；自然回调会继续首启设置链，不是无副作用关闭。其它类型拒绝 | 本机v1.4.8来源与运行已核。`TestResults/20261024-010234/Temp/SceneNotificationResult.json`从StoryMode源档加载后构造同类型通知并绑定**当前Campaign真实`OnPieceFoundAction`**，引擎帧显示卡片；Native `SceneNotificationVM.ExecuteClose`后出现真实`StoryModeClanNameTextInquiry`（默认名“cy”，Native `FactionHelper.IsClanNameApplicable`启用Done），通过`TextQueryPopUpVM.ExecuteAffirmativeAction`后到BannerEditorState，捕获实际编辑器帧/当前banner code，`BannerEditorVM.ExecuteDone`后回Map并显示原版“潜行教程/继续”Inquiry。Gold/Roster/Quest未改，`save002.sav`hash不变、进程清理。另一个新战役`TestResults/20261024-020036`确认自然 skip 后`YesNoInquiry`的callback确为`FirstPhaseCampaignBehavior.<OnSettlementLeft>b__11_0`，其Startup kind识别修正通过。端到端模型动作尚未由真实FreeLLMAPI验证；Host分层自检走完整链 |
| ACT-E02-01 buy market item / `trade(direction=buy)`（W2-V） | Town原生`trade`菜单→当前Trade InventoryState；玩家选择市场OtherInventory中的当前SPItemVM并买到PlayerInventory，再按Native Done提交 | `SPItemVM.ExecuteBuy(amount)`→当前VM绑定的`SPInventoryVM.ProcessBuyItem`→Native BuyItem/TransferCommand草稿；Gauntlet Done/`ExecuteConfirm`走原生`ExecuteCompleteTranstactions/HandleDone`与Trade listener，提交双方ItemRoster和Player/Merchant Gold。候选identity由当前`ItemViewModelId+InventorySide`锚定 | Buy/Done不额外写`advance/pause`；Stop/`UnstoppablePlay`两档下Native调用前后时钟档不变。`UnstoppablePlay`期间Campaign日可在动作间自然前进，不能把自然推进算作动作副作用 | `tradeOptions`只返回当前VM候选VM ID、side、modifier、stock及VM item cost；命令必须包含最新`ItemViewModelId+InventorySide+direction`。`tradeConfirm`仅在Native VM允许时调用Done；`tradeCancelChanges`明确接受原版丢弃Inquiry。食品选项是同一OtherInventory候选的过滤，`provision`只执行观察中的Native food candidate。原版VM存在高于玩家金币的候选，适配器以Native交易草稿总额校验并在不足时通过原版Cancel丢弃草稿后拒绝。**负重是软行为而非普遍硬门槛：Native仍允许容量30时买入重量40的羊；Chronicle不额外禁止原版允许的交易** | `TestResults/20260928-095145/Temp/TradeTransactionResult.json`：Map的`UnstoppablePlay`下实际Trade VM和买卖Draft/Native Done均维持`UnstoppablePlay`；买入`clay`一件成交9、卖回成交7，Gold和双方roster后置检查通过，动作自身的CampaignDay前后值一致，而Map自然可在两事务之间由91077.424→91077.465→91077.525增长。另在Stop下通过碎裂箭买60/卖21；超库存、方向/InventorySide不匹配、超预算`balanced_bow` 1258>Gold 1000均无持久变更，超重羊草稿被Native允许后按原生Cancel清理。源存档hash相同、进程退出。 |
| ACT-E02-02 sell player item / `trade(direction=sell)`（W2-V） | 同一Town Trade InventoryState；玩家选择当前PlayerInventory VM候选卖至OtherInventory并按Native Done提交，区分队伍卖货与商人卖货 | `SPItemVM.ExecuteSell(amount)`→VM绑定`SPInventoryVM.ProcessSellItem`→Native SellItem/TransferCommand；卖价按Sell方向重新计算并受Town库存/商人Gold约束，Done更新双方ItemRoster/Gold与Native交易事件；若Done发现本次仍超载，Native在提交前显示Yes/No Inquiry，affirmative按原版VM callback提交/离开Trade，negative分支的回页/草稿恢复尚未运行验证。不能重用买价或伪造roster | Sell/Done不显式推进Campaign时间；Stop档当前交易和负重Inquiry打开/响应前后CampaignDay=91146.32956、TimeControlMode=Stop。正常报价动作不能将自然旅行时钟增长混入交易副作用 | 动作接受来自最新tradeOptions的`ItemViewModelId+PlayerInventory+sell+amount`；Market/Player若同时有同一VM名字，side与方向复核防止跨边选择。Native ItemModifier/EquipmentElement准确匹配，商人Gold不足、过期VM、库存不足等重新拒绝。若`tradeConfirm`收到Native accepted，则只因当前原版Inquiry正在等待，需用同一当前token的`respondInquiry`处理；不得重放已提交交易 | `TestResults/20260928-095145/Temp/TradeTransactionResult.json`证明普通Stop/Unstoppable卖回；`TestResults/20261101-063917/Temp/NativeInquiryTradeEvidence.json`记录StoryMode现场：MainHero只有1人、Gold175、货重71.9/容量30，卖出3 Fur的Native draft为857 Denar，Done弹“超过上限”Yes/No。`respondInquiry affirmative`后返回Map，Gold175→1032、Fur 3→0、日值/档位不变。Native tradeConfirm先回accepted；Agent-Cli现以ReturnWhenAccepted及时返回该状态。Host GoldSale只在前一条receipt为accepted tradeConfirm、当前为Trade Inventory且有Inquiry时走共享Native Yes/No解析；affirmative分支复核双方物品/金币与时钟后才记作成交，negative分支先证明无提交，再调用原版tradeCancelChanges并验证草稿丢弃，不重放交易。现场Native Yes/No/cancel由既有TestResults/20261101-063917证据覆盖；新Host/adapter接线目前只有隔离编译与0模型/0Native Host契约自测，尚未在重载的新客户端或真实LLM中验证 |
| ACT-G01-02 send troops / native BattleSimulation（W2-X） | 玩家地图接近敌对Bandit时，Native可能直接进入`encounter`菜单，也可能先进入`encounter_meeting`；直接菜单只在原版开放`str_order_attack`时坐镇。Meeting既可能为玩家主动接触并显示`bandit_start_defender_1`Fight，也可能为BanditFaction主动拦截而显示威胁分支；具体回复及是否转Encounter由当前原版Conversation决定。普通遭遇菜单可直接从当前可用`str_order_attack`进入，不是实时Mission Attack | `dialogueSelect`只提交本轮Native目录列出的、当前可见且clickable的Bandit选项（主动接触`bandit_start_defender_1`；劫匪威胁`common_encounter_ultimatum`；原版进入投降处理后仅可拒绝的`common_bandit_surrender_declined`），`dialogueContinue`只推进当前没有任何clickable选项的回应行；Native `menuSelect`重验当前Encounter menu、option存在/启用及原生条件，再调用`RunMenuOptionConsequence`→`EncounterOrderAttack`/`BeHostileAction.ApplyEncounterHostileAction`，建立MapEvent/BattleSimulation；`battleSkip`只调用当前Native Simulation.Skip，`battleFinish`调用原生OnFinished并进入战后流程。直接设置模拟胜负会绕过遭遇宣战/参战过滤/贡献与奖励 | 地图追近只按原版移动时钟行为自然推进；Native `leave`回调不直接调用显式Campaign clock API，但它可能推进一轮MapEvent，其CampaignDay/TimeControlMode后果待实机验证；Fight/模拟/PostBattle的真实模式与CampaignDay必须逐段记录，不把Host观察等待或Simulation Skip称为游戏时钟控制/推进 | 只对当前Native Party观察中`hostile=true,type=bandit`的实体开放交互；meeting按当前Native Conversation分支处理：玩家为主动接触方且当前可点`bandit_start_defender_1`时只选该Fight；BanditFaction劫匪方主动拦截/索要钱财时，当前`common_encounter_ultimatum`表示玩家威胁对方“投降或死”，当前`common_encounter_fight`是“算了，你走吧”放行，不是开战。若Native根据当前`EncounterModel.GetSurrenderChance`进入`common_bandit_surrender_answer`，为继续战斗只选择当轮可点的`common_bandit_surrender_declined`，不接受俘虏或招募；若Native直接进入无选项的war回应，则只按当前`dialogueContinue`推进。 若Native当前对白为`bandit_start_defender_3`/`LLEffOga`弱队求饶，`recoverPlayerCaptivity=true`且该项是Host唯一允许的当前原版选项，则依用户已确认的保命兜底策略，由Host提交一次原版`dialogueSelect`而不再调用模型；之后只按实际Captivity/UI状态继续恢复，绝不记作胜利或声望进度。此规则不适用于其他谈判选项、可Fight状态或普通Renown目标。遭遇菜单优先当前Enabled `str_order_attack`；若它Disabled且Native `leave` Enabled，则只离开不打仗。对于`recoverPlayerCaptivity=true`的途中遭遇/生存恢复分支，若Encounter菜单的Send Troops与Leave均不可用且当前Native `surrender`可用，用户已确认可选择原版投降作为最后保命兜底；这会导致MainHero被俘、MainParty停用并进入Captivity恢复，不是战斗胜利或Renown进度。新增一个可见UI状态：Party仅1人时BanditFaction威胁meeting可只显示`bandit_start_defender_3`（CN TextObject `LLEffOga`，“我们已无力再战，全凭你的处置。”）和`bandit_start_defender_2`（`aQYMefHU`，“也许我们可以找个两全其美的办法。”），地图Encounter时间档为Stop；本机自然Campaign `TestResults/20261028-135226`已观察到此精确状态。`bandit_start_defender_3`仅在recoverPlayerCaptivity=true、无可点Fight时开放作原版投降恢复分支，后续必须以Native Captivity状态核验；EYC Renown子目标也启用此恢复模式，但只有主队无健康队员、没有可点Fight且该精确Native求饶是唯一Host支持动作时才由Host执行；该结果不算Renown进度，后续仍需核验Captivity恢复。`bandit_start_defender_2`/Barter不等同于求饶，当前仍不在此战斗恢复路由中，该原版回调在该UI分支的自然运行后果仍待本轮实测。非恢复模式不会提供此求饶选项；EYC的Renown子目标也进入recoverPlayerCaptivity模式，但仅在主队无健康队员且Host唯一支持选项为该原版求饶时采用；仅`recoverPlayerCaptivity=true`且当前威胁对白无可点Fight时，若Native当前显示可点`bandit_start_defender_3`/CN TextObject `LLEffOga`（“我们已无力再战，全凭你的处置。”），恢复模式可按原版对白投降后进入Captivity恢复；若Fight可点、该TextObject不匹配或恢复模式关闭，则不开放。若该精确回复是当前Host唯一允许的Native动作且处于recoverPlayerCaptivity模式，Host按用户已确认的原版保命/恢复策略直接提交一次`dialogueSelect`，不再发起没有决策分歧的LLM请求；随后的Captivity菜单与自由Map仍由Native观察核验。`bandit_start_defender_2`/`aQYMefHU`是另一条谈判/Barter分支，不进入BattleSimulation恢复路径。实机`TestResults/20261028-142740`已验证选定`bandit_start_defender_3`后进入Native `encounter`并选择原版`surrender`，进入`menu_captivity_end_wilderness_escape`，经`mno_continue`回自由Map；MainParty从13/1分别变为0并恢复为1，Gold 0、Renown 20不变，故这是生存恢复而非战斗胜利/声望。自然回调的时间/模型因果仅按本轮原生Stop状态记录，不宣称普遍结果。任何模式都不把`attack`实时Mission误作坐镇。`leave_soldiers_behind`/Try-to-get-away是另一套有伤兵/商品损失警告的分支，本首轮不自动替代普通Leave。进入Simulation后仅有当前`battleSkip`或finished后的`battleFinish`；按当前PartyState/InventoryState观察逐项收尾Loot，不允许未知party、派系、胜负、奖励或时钟写入 | 本机1.4.8 `EncounterGameMenuBehavior/Helpers.MenuHelper.EncounterOrderAttack/BeHostileAction`源码链；`Research/G/BattleAndTactics.md`与`TestResults/20261002-064814/Temp/EncounterSurrenderResult.json`验证Bandit专属meeting的可见Fight→Encounter，Native原版postbattle链见`TestResults/20260924-154639/PostBattle.log`。这两项旧测试由Harness创建/准备过Bandit或战利品，不能算真实模型在自然战役完成战斗；Campaign Host真实模型实测另见`TestResults/20261027-113348/AgentHostCampaignRun-01/Temp/LiveModelLoopResult.json`与连续帧：Bandit威胁→坐镇→俘虏/物品收尾全链完成，Renown 20→22.562，0个显式时钟动作；但首次外层Evaluation因未提交工作树而失败；提交`d6bdf42`后的干净重跑`TestResults/20261027-114524`完整通过：14次真实模型决策、12个Native动作，来源hash不变、临时clone清理、36关键帧且视频覆盖率100%后删除、游戏/Host/CLI/session关闭。此为Harness控制的Bandit fixture，不是自然StoryMode EYC进度；`TestResults/20261027-143132/Temp/TimelineFrames/199-Failed-MapState---before.jpg`与Native快照显示MainParty 1人时`attack`/`leave` Enabled、`str_order_attack` Disabled，BattleSimulation安全停在`no-safe-action`；这只证明当前菜单状态，不证明Leave副作用。`TestResults/20261027-150754`的AgentHostPackage新增原生遭遇Leave边界回归：`str_order_attack`不可用时仅列当前Enabled `leave`，拒绝`attack`及Disabled坐镇项；验证Fresh Map terminal与captured `prisoner_wait`结果分类，不声称胜利、Renown增加或自由返回。包测试11个BattleSimulation loop场景通过，0模型调用/0 Native命令。Leave callback的实际CampaignDay、伤亡/被俘概率仍须在独立Campaign runtime验证。 |

| ACT-G01-02 / `dialogueContinue` active Bandit encounter无选项威胁文本（复用现有动作，不新增ID） | 敌对Bandit地图遭遇可能先显示`encounter_meeting`的Fight/Threat入口；选择当前Native Fight后，若Conversation继续显示无答案文本和金色“点击继续”，原版玩家先推进对话文字，不等于又选一次Fight | 本次可见切片接敌前Campaign在StoppablePlay自然前进；遭遇成立后CampaignDay=91089.861、TimeControlMode=Stop；Continue只提交当前对话，不额外设置时钟 | Host现仅在MapState、当前Native Conversation句子非空且不存在clickable option时自动调用原版`ConversationManager.ContinueConversation`，包括ActiveEncounter；然后重读。新答案出现后先核对当前Bandit目标，再交给模型按当前Native可点ID决定，绝不自动选择Fight/Barter/投降 | `TestResults/20261110-210622`：真实Encounter `looters_404`经玩家模型选`bandit_start_defender_1`后，Native仍处于`encounter_meeting`、`conversationCharacterId=looter`、options=[]、TimeControlMode=Stop、Day91089.861；`LiveModelEngine-failure.bmp`实际显示劫匪3D对白及金色“点击继续”。`TestResults/20261110-220446`同一Campaign真实运行18次决策（55,377 prompt/1,060 completion），估算¥0.098825568、预留¥0.1972152；模型选择Fight后，Host在没有独立模型调用的情况下推进了无选项行，下一次模型观察已是Native `encounter`菜单。模型随后只选择原版`leave_soldiers_behind`打开逃脱风险警告；下一次报价请求因¥0.20保留上限未发送，未接受/拒绝警告，也未造成逃脱伤亡。战役停在active encounter的`try_to_get_away`警告、没有安全新检查点；原manifest仍选用前一个save。`TestResults/20261110-214850`及最终测试`TestResults/20261110-222018`的AgentHostPackage Fake Native/Provider实测通过ActiveEncounter无选项→Native Continue→新可点答案→查询当前Bandit→模型Fight→BattleSimulation/PostBattle，0真实LLM/0 Native游戏命令；没自动选战斗分支且没有时钟动作。自然Bandit对白Continue后出现的具体选项仍待有界实机验证。调用链使用原版ConversationManager继续接口，不直接发起战斗或改变队伍/时钟 |

| 战后PartyState剩余Roster的Done / Inquiry（ACT-G01-02子流程） | 原版`str_order_attack`模拟胜利后进入PartyState Loot；左侧仍有可转移士兵或俘虏时，玩家按Done | 本机1.4.8 `PartyVM.ExecuteDone`在Loot且左侧有可转移troops/prisoners且右侧容量足够时打开`str_leaving_troops_behind` Yes/No Inquiry；Yes走`CloseScreenInternal`并把剩余队伍留在原侧，No回PartyState继续管理。这个询问不同于battleFinish胜负结算 | 战斗模拟结束后模式Stop；PartyVM Yes/No调用不应推进/暂停Campaign时间，实际前后锁/时钟在同战役验收 | Observer/`respondInquiry`支持PartyState当前SingleQueryPopUpVM；BattleSimulation loop遇到当前Inquiry时交给共享Native Inquiry resolver，显示当前按钮、左右Roster及EYC目标/Journal进度，再从新鲜PartyState继续。Done被调用不等于界面已关闭；不直接调用PartyScreenHelper.CloseScreen | 本机1.4.8反编译`PartyVM.ExecuteDone`、`GauntletPartyScreen.ExecuteDoneScript`确认：Loot左侧仍有可转移Roster时会显示询问。上一轮未持久化收据的现场CLI观察记录第二次坐镇胜利后左侧5名帝国农民、右侧4名劫匪俘虏；旧Observer调用Done后仍留在PartyState，但未观察弹窗内容。用户确认处理应按当前目标判断，不固定收编/留下。Host现在将当前EYC目标快照传入战后Inquiry决策；“其它目标遭遇劫匪”中断分支会在战斗前重读原版Quest Journal，覆盖请求里可能过期的目标数。`TestResults/20261029-024510`回归验证11/25、552/2000、21.136/50的最新Journal值会覆盖过期的父请求值；AgentHostPackage通过（276 Provider合同、22 Campaign、14 BattleSimulation场景，0模型调用、0 Native运行命令）。Fake PartyScreen场景另覆盖5名帝国农民、4名劫匪俘虏：在11/25人数目标下模型选择不把他们留在原地，回到Native队伍界面收编后继续战利品。实机BattleSimulation `TestResults/20261029-live-renown/manual-evidence.json`获胜后实际左侧普通队员为0，所以没有弹出Inquiry；这个实机通过正常PartyState→InventoryState，但没有验证五名农民分支或真实模型决定。同一手动Campaign的后续运行`TestResults/20261101-073523/Temp/ManualCampaignProgress-20261101-later.json`还观察到Loot PartyState左侧有`villager_empire`农民、MainParty处于21/21接收上限：转入一个农民后，左侧仍余一人，原版Done直接关闭PartyState并进入Inventory，没有Yes/No Inquiry。这个运行覆盖的是接收上限已满的分支；右侧仍有容量时Native `accepted` Inquiry路径由Fake BattleSimulation loop和accepted-mailbox transport测试覆盖，收据为`TestResults/20261101-154532/Temp/AgentHostProviderSelfTest-latest.json`（302场景、0模型调用、0Native游戏命令），尚未在重载游戏/真实模型中验证。
| ACT-G01-02 postbattle Loot partial transfer（已实现，原版PostBattle运行验证通过；W2-X收尾） | 原版坐镇胜利后的Loot PartyScreen允许玩家按当前目标逐个挑选左侧敌方普通队员/俘虏转入MainParty，也可以留下不想收编的单位；本次MainParty 16/18俘虏，左侧11名伤兵，EYC PartySize目标尚未达标 | 安全适配应对当前可见左侧`PartyCharacterVM.ExecuteTransferSingle`调用原版单人草稿，并刷新Roster；Done必须按当前Native `IsDoneActive`走`PartyVM.ExecuteDone`和相应Inquiry。不能直接改TroopRoster/人数，也不能把超限确认当成自动接受 | 这次Left11加现有16超出原版俘虏上限18，Done弹Native“超过上限”确认，明确告知移速降低且俘虏会迅速逃走；选“否”走`ExecuteNegativeAction`、PartyState仍开且Campaign时间不变。用户确认俘虏会拖慢部队、超限会逃跑，因此不能为填满名额而默认全收。逐人转2名到18/18后Done的确认分支尚待运行验证 | 只开放当前Loot PartyState、当前可见左侧可转移row、每次一个单位；members从原版OtherPartyTroops、prisoners从OtherPartyPrisoners绑定到Native左侧行；传入当前TroopId与TroopType，Native复核SourceRoster/IsTroopTransferable/接收上限，Host每次重读状态。由当前目标和接收容量决定是否继续转入；旧`partyTakeAll`仍代表原生全取按钮，不能冒充部分转移 | 本机1.4.8原生PartyVM/PartyCharacterVM路径及Observer已确认Roster/行数据；现场`TestResults/20261029-live-renown/manual-evidence.json`：同伴护送商队终端遭遇后左侧4名商队成员+11名骑马劫掠者/骑马洗劫者、右侧16劫匪俘虏，取4名商队成员使MainParty16→20；Done出现“超过上限”且选否后同一PartyState保留。用户确认玩家可自行挑选俘虏；俘虏降低行军速度，超过上限会逃跑。已实现partyLootTransferOne，使用OtherPartyPrisoners映射俘虏行。PostBattle实测日志TestResults/20261029-094456/PostBattle.log：左侧looter俘虏8、右侧0、原版接收上限17；单人Native PartyCharacterVM.ExecuteTransferSingle后左8→7、右0→1；全取余下7，Done在左侧为空后弹Native放弃询问，经原版肯定选项收尾，Inventory 9项→0并回Map。精确选收部分俘虏至18/18、接收上限的临界值及其后的速度/逃跑量化仍未实测 |
| ACT-G01-04 captivity escape/release `mno_continue`（Native Campaign menu） | MainHero在被俘等待后逃出/被释放时，原版地图菜单显示“继续……”；玩家点击该选项后恢复自由并回到劫匪附近的战役地图 | 1.4.8 `PlayerCaptivityCampaignBehavior`注册`menu_captivity_end_wilderness_escape`及其它释放菜单；当前选项`mno_continue`调用原版`EndCaptivityAction.ApplyByEscape(Hero.MainHero)`。Agent只能用通用`menuSelect`提交当前Native菜单中enabled的`mno_continue`，不直接调用释放API | 自然等待属于选项出现前的俘虏阶段；Continue回调本身无已知Campaign时钟设置，回调前后mode/day/Party恢复细节尚缺Native实测 | 俘虏恢复与BattleSimulation现共用相同的Native释放菜单识别器；仅在`recoverPlayerCaptivity=true`时，向模型提供当前启用的`mno_continue`，并在提交前重验菜单ID/启用状态。`TestResults/20261118-042138` AgentHostPackage回归覆盖逃脱页成功选项、错误选项、disabled选项和普通战斗模式不得选择；真实菜单在`20261118-030451`出现，但点击后的自由地图/队伍/时钟后验尚未现场复测 | 依据：本机1.4.8 `PlayerCaptivityCampaignBehavior`反编译；`TestResults/20261118-030451/Temp/LiveModelLoopResult.json`记录该确切Native菜单及战役不可安全checkpoint；用户确认视觉文字、点击后自由回到地图。未知：点击后MainParty实际成员数、CampaignDay/TimeControlMode差异及恢复后的移动目标。 |
| ACT-G01-04 surrender / `encounter.surrender`→MainHero captive（W2-AN） | 当前Native Campaign `encounter`菜单的`surrender`仅在原版条件满足后可用；本次真实Bandit路径先从当前可见会面选项选择Fight进入Encounter，再在活动Encounter内因MainHero受伤且Morale为0出现“投降”选项 | `menuSelect`执行当前option→`game_menu_encounter_surrender_on_consequence`→`PlayerEncounter.PlayerSurrender=true/Update`→`PlayerSurrenderInternal`/`MapEvent.DoSurrender`→`DoPlayerDefeat`/Captor结果；实测MainHero进入Captor PrisonRoster、MainParty失活。源码请求先激活`taken_prisoner`，但首个观察已在`prisoner_wait`，中间Menu是否渲染未知 | 选项与结算时`TimeControlMode=Stop`；进入`prisoner_wait`后自然恢复`UnstoppableFastForward`，测试首个后验CampaignDay 91077.379→91077.406；该时间发生在Captivity等待阶段，不是投降菜单选择暗含`advance` | Agent必须从当前Native `availableMenuOptions`选择当前`surrender`，通用`menuSelect`调用原版callback；不可直调PlayerSurrender flag、DoSurrender或Captivity API。测试性伤病/士气只在已活动的disposable Encounter内由visual-capture Harness准备，不加入产品Action/观察，不送入决策循环 | 本机v1.4.8 `EncounterGameMenuBehavior.game_menu_encounter_surrender_on_condition/consequence`、`PlayerEncounter.PlayerSurrenderInternal/DoPlayerDefeat`、`MapEvent.DoSurrender`。`TestResults/20261002-064814/Temp/EncounterSurrenderResult.json`：地图Bandit Fight对话→原生Encounter菜单显示Fight/逃跑/投降；设伤病/低士气条件并重读菜单后，投降真实启用。通过菜单投降产生Captor captive，MainHero俘虏数1/MainParty inactive/Gold不变，当前`prisoner_wait`不显示Continue，等待时钟自然快进；前后原生引擎帧、存档hash不变、进程退出。未覆盖围城防守投降条件、其他Encounter类型或玩家策略。Host补充了无战斗投降后的Captivity恢复路径：赎金使主角回到自由Map后重新核验，并将captured-then-recovered交回EYC父循环，不声称战斗或Renown；Fake Native长链回归TestResults/20261103-053911通过，真实模型复测待做。AgentHost恢复分支已补齐“没有可坐镇部队→模型选择原版投降→等待/接受Native赎金→回到自由Map”的无战斗路径；恢复只报告`captured-then-recovered`，不伪报战斗胜利/声望。新的Fake Native长链回归在`TestResults/20261103-052652`后续Package锁定；修复后的自然模型复测待做。零模型收据`TestResults/20261126-opening-surrender/Temp/OpeningScenarioResult.json`记下同一遭遇菜单的完整选项面：12项中仅`surrender`同时available且enabled，`attack`与`leave_soldiers_behind`为available=true但enabled=false，其余9项available=false；`menuSelect encounter/surrender`被原版接受后，菜单自行走到`prisoner_wait`再到`menu_captivity_end_wilderness_escape`（唯一可点`mno_continue`），heroHitPoints 6→11→16。EYC/Autonomy的BattleSimulation调用点（`agenthost/AgentHostCampaignLoop.cs:689`、`:777`、`:814`，`agenthost/AgentHostEstablishYourClanAutonomyLoop.cs:1287`、`:1441`，`agenthost/AgentHostEstablishClanTrainingIssueLoop.cs:860`）都带`recoverPlayerCaptivity: true`，投降在这些路线里在册；普通Renown战斗slice（`agenthost/AgentHostCampaignLoop.cs:678`）不带recovery，同样局面下目录为空并以`no-safe-action`停下，`ExplainNoAction`现在点明「原版只提供投降」这一原因 |
| ACT-G01-03 try to get away / `leave_soldiers_behind`（W2-AO） | Native Campaign `encounter`菜单且MainParty作为Defender Leader、MapEvent无胜者、非raft时可出现“Try to get away”；选择后进入原生风险说明页，再选“Go ahead with that.”或“Think of something else.” | 原生TroopSacrificeModel检查健康非Hero队伍数与可牺牲数；Accept移除模型计算的士兵、按商品roster数量取floor(15%)并触发PlayerDesertedBattle事件，然后进`try_to_get_away_debrief`；Native Continue把MapEvent标记DiplomaticallyFinished并`PlayerEncounter.Finish()`。Reject返回遭遇不改资源；两分支测试CampaignDay/TimeControlMode均不变。Sea分支另丢舰船/损伤，当前不覆盖 | 该原版回调不调用Campaign时钟；其他初始档位/事件host未知；动作不得暗藏advance/pause | Host现把Native启用的`str_order_attack`、`leave_soldiers_behind`和`leave`并列交给模型；普通Observer只在当前`try_to_get_away` warning中附带原版菜单文本、TroopSacrificeModel损失预测及当前Roster/Gold/Grain。Accept须基于该新鲜风险数据；无风险数据时只允许Reject。Accept/Continue后结果标为`escaped-with-sacrifice`、不算战斗胜利或Renown。Fake Native循环已覆盖Encounter→warning→Accept→debrief→Map，0模型/游戏命令；Observer实机与模型决策合规待自然/专用Campaign验证 | 本机1.4.8 `EncounterGameMenuBehavior`/`DefaultTroopSacrificeModel`源码确认入口、人数门槛、模型损失、15% Merchandise、Debrief和Finish。`TestResults/20261002-071124/Temp/EncounterEscapeResult.json`两独立进程：12健康非Hero预测损失7；Reject回Encounter且成员/Grain/Gold/Time不变；Accept实际失去7兵与20粮中的3份，debrief Continue后退出，源档hash一致、进程清理。自然实测起伏见本节2026-11-01手动EYC记录。 |
| ACT-G01-05 join/help/leave/abandon army（W2-AP、W2-AQ、W2-AR） | 玩家追近正在交战的Army/地图事件进入`join_encounter`；用户确认按与双方关系可见“帮助/不参与”，双方中立时只显示“离开”；没有选择加入任一方的页面。Army非Leader成员页面可显示“抛弃军团”并过滤普通Leave | `CanPartyJoinBattle`只允许所帮侧不与玩家交战、对侧与玩家交战。Help加入当前MapEvent并回普通`encounter`菜单、不自动开战。普通非Army参与者的`join_encounter_leave`调用原版`PlayerEncounter.Finish()`并把MainParty设为Hold；如主队是围城营事件成员则先清BesiegerCamp。弃军仅限Army非Leader；callback执行MapEvent.BeginWait、主队Hold、移除Army成员并清AttachedTo、结束PlayerEncounter | #72弃军前后CampaignDay=91077.402299/TimeControlMode=Stop；Gold、玩家及Army Leader Influence、Faction战争关系不变。同一Event仍未决；PlayerEncounter结束回MapState waiting，主队Hold。Leave callback源码没有直接更改Campaign time mode；离开后的时钟是否自然恢复目前未知。遭遇前世界时间由原版地图追近自然推进 | Agent只提交当轮实际可用菜单选项。Bandit Encounter仍按已观察目标暴露当前enabled Help/Leave/Abandon；非Bandit `join_encounter`只暴露当前enabled Native `join_encounter_leave`，不提供帮助参战的绕行选项。遇见该菜单的EYC子目标交给battle resolver提交原版离开，核验无Encounter的自由Map后重新规划；不报战斗胜利或Renown。2026-11-19 partySize长测`TestResults/20261119-183036`在Village `village_EW1_1`实见`join_encounter_leave`单项为enabled，旧Host因目标不是Bandit拒绝处理；对应分流已实现，AgentHostPackage `TestResults/20261119-190328`通过。后续真实Continuation `TestResults/20261121-051657`确实选择当前Native `join_encounter_leave`，BattleSimulation确认`native-encounter-left-no-battle`并返回无Encounter的MapState；没有战斗或Renown收益。主线随后保存检查点`ChronicleEycDev-freshB-20261121051944-2171e7ba`（SHA-256 `3EBB98255435C93A2BCF671B1741FA7D49038133EE1A46DACBE817D655DE9588`），但EYC Journal仍未进展。离开后时钟状态仍未在该收据摘要中核验。#72先自然进入原生JoinEncounter，再以disposable Native Harness `Kingdom.CreateArmy`准备MainParty非Leader成员并刷新同一注册菜单；这验证Native菜单和callback，不是Army Management视觉入军流程，也不证明已入Army时的自然追近路线 | 本机1.4.8 `EncounterGameMenuBehavior`、`CanPartyJoinBattle`、`JoinBattleInternal`、`game_menu_join_encounter_leave_no_army_on_condition`及其`PlayerEncounter.Finish/SetMoveModeHold` callback、`game_menu_encounter_abandon_on_consequence`、`Army.OnRemovePartyInternal`；Help分支证据见#70/#71。`TestResults/20261002-090646/Temp/JoinEncounterAbandonArmyResult.json`及两张Native引擎帧：Army成员页仅显示Help Defender/Abandon Army、无普通Leave；选择后MainParty退出Army.Parties、AttachedTo为空、PlayerEncounter关闭、Event0继续等待且无胜者、主队Hold；时钟/资源/战争关系不变。`TestResults/20261119-183036/Temp/PersistentEycCampaignResult.json`显示Village `village_EW1_1`、MainParty 1人/0健康队员，在`join_encounter`中仅Leave为enabled；任务因`recruitment-encounter`中断，尚未执行原版Leave。离开路线的自然实测待做。未覆盖Army UI入军、Army成员自然追近到JoinEncounter、Raid/ArmyEncounter/Siege/海战/战斗撤退 |
| dialogueSelect / dialogueContinue | 除地图追近Lord的`encounter_meeting`和Bandit遭遇外，若Campaign MapState在移动期间出现原生人物对话，也从当前活跃Conversation读取可见Sentence/选项；有可点击选项时按当前Option决策，无可点击选项时才Continue | `ConversationManager.DoOption(id)`执行当前Sentence的Native consequence并生成下一阶段Option；`ContinueConversation()`只推进当前无选项Sentence。Lord问候可显示`hero_give_issue`后续Option；Bandit威胁选“动手”转Encounter菜单（Attack/Send Troops），选“谈谈”进入Safe Passage BarterVM，两条均复用当前可见Option而不是固定复做后果。行军中断对话可能触发任务/场景等后果，尚未确定覆盖范围；不得按固定剧情自动选项 | 地图追近按原配置转为StoppablePlay；NPC会面/遭遇启动后本次运行TimeControlMode为Stop。Fight选项及Continue没有额外推进Campaign日/改变时钟档；Barter的Offer/Cancel结果另记E10。20261027-174638期间CampaignDay从91081.398未变，但未分离对话、自动暂停及本次手动停止时钟的因果，故该入口单独时钟语义仍未知 | Protocol `dialogueSelect`重验Conversation活跃/option在CurOptions中/IsClickable；Continue只在CurOptions为空时调用。直接API使用ConversationManager原生条件/后果，跳过ConversationVM按钮动画/焦点；不得在已进入BarterVM后复用失效的威胁选项。任何行军等待控制在MapState对话活跃时必须撤销，优先交给模型处理当前可见对话，不得以`observeAgain`覆盖有效原生交互 | `TestResults/20260926-214832/Temp/AgentConversationResult.json`验证Lord选项与Continue；`TestResults/20260928-175833/Temp/SafePassageFightResult.json`验证Bandit威胁“动手”进入仍活动Encounter菜单，Attack与Send Troops均可用，Gold/时间/源存档不变。`TestResults/20261027-174638/Temp/FreshStoryModeSetup-contact.jpg`及`FreshStoryModeSetup-timeline-index.json`显示地图行军中“大胡子”克拉斯的3D对话和唯一可点“继续，我听着呢。”；Agent Host进度显示6次选择后89次只读等待，CampaignDay固定。此次由Harness终止Host避免继续消耗模型额度，未完成任务也不是游戏崩溃。未知：更多ConversationFlow、Quest/Barter/Persuasion后果、该特定MapState事件收尾与不同host时钟 |
| MainHero PlayerCaptivity / `OBS-H12-01` + ransom choices `ACT-H12-01/02` | 战斗失败后Native Captivity菜单可出现阶段提示、野外/Prison赎金要约及Accept/Reject；另有捕获后的单按钮`mno_continue`阶段，不等于最终赎金选择。当前实机帧确认两类offer界面文案/背景不同，两个选项均由当前菜单决定 | `PlayerCaptivity.IsCaptive/CurrentRansomAmount`描述主角囚禁与当前报价。Accept按报价扣MainHero Gold并调`EndCaptivityAction.ApplyByRansom`；该Action重新激活MainHero/放回MainParty、处理Captor prisoner roster、清理Captivity并把主队设Hold。Reject callback只`GameMenu.ExitToLast()`，不付钱也不直接解囚；返回Native Captivity wait菜单后继续等待。与其他Hero ransom Inquiry分开 | 两种报价菜单中原版都不允许显式快进输入；Accept后后验仍为Stop且CampaignDay未变。野外Reject回`prisoner_wait`、模式Stop→UnstoppableFastForward并自然+0.102737日；Settlement Prison Reject回`settlement_wait`、模式Stop→UnstoppableFastForward并自然+0.106295日。时间变化发生在回到等待阶段后，不是`menuSelect`夹带快进。Captor再检查与其他模式仍按原版条件；本测试未过长等待周期 | Observer的`context.captivity`仅当`PlayerCaptivity.IsCaptive`时非null，含`isCaptive/currentMenuId/ransomOfferVisible`，两种当前offer都暴露可见金额而不泄漏Captor roster。Option来自当前`availableMenuOptions`，通用`menuSelect`调用Native菜单callback，不直接代调赎金/解囚API，也不模拟Gauntlet焦点/按钮动画。测试不制定付赎策略 | 本机1.4.8 `PlayerCaptivity/PlayerCaptivityCampaignBehavior/RansomOfferCampaignBehavior/EndCaptivityAction`源码链。Observation `TestResults/20261002-051747`覆盖Wilderness报价/选项。野外结果`TestResults/20261002-062355/Temp/CaptivityOutcomeResult.json`回归通过：Accept报价331、Gold 1000→669解囚；Reject报价305、无费用并自然返回`prisoner_wait`。Settlement结果`TestResults/20261002-061905/Temp/PrisonCaptivityOutcomeResult.json`：Town Prison报价2689，Gold 10000→7311释放/解囚；Reject独立报价2236、Gold不变并回`settlement_wait`。无效选项均无状态变化；两个阶段各保存4张前后Native帧、源存档hash不变、进程清理。首次Prison Reject夹具因Captor与玩家和平触发原版no-more-enemies释放；加入仅限disposable Campaign的Native宣战准备后通过。该夹具不复现战败/押送/自然定时触发，临时宣战与10K金币不属于产品。后续定时检查/逃脱及AI付赎决策未覆盖 |
| W7-O：已俘虏StoryMode战役恢复（真实模型验收通过） | 玩家从MapState的`prisoner_wait`开始；活动Wait无选项时用原版地图Play继续等待。等待可自然转入当前Native显示的赎金、逃脱、获释或地牢剧情页；只点本轮Native当前available+enabled的选项，直到回到可继续Campaign Map | `PlayerCaptivity.Update(dt)`仅在`dt > 0`或MapState不在菜单时检查Captor及Captivity变化；Wait菜单`StartWait()`切为`UnstoppableFastForward`。Native菜单表和回调在Research/F逐项记录；等待恢复走单独`resume`，Captivity Continue/赎金走原版menuSelect回调。`menu_captivity_transfer_to_town`的原版Continue可能恢复`LastTimeControlMode`，这是本体菜单副作用，不能算Agent暗藏时钟动作。脱俘后Party恢复/Journal刷新也可能不在同一事件里完成 | 起点须是活动Establish Your Clan Quest且MainHero当前被俘；只在Stop+`prisoner_wait`+`IsWaitMenu && IsWaitActive`+无启用选项时给显式`resume`。时间自然流动时Host被动轮询；其它菜单只允许新鲜Native确认的白名单menuId/OptionId且当前enabled。先确认自由Map，再读取Journal并由模型选一个尚未完成目标，最后再次读取Native确认Quest仍活动/主角仍自由。Quest任务进度取玩家可见的官方JournalLog current/target；实时Party等值若有差异作为诊断记录，不替换Journal任务进度。无直接Captivity API/战斗/资源写入，恢复自由不冒称任务完成 | `TestResults/20261018-135026`全阶段通过：FreeLLMAPI `auto:reliable`真实模型完成目标分类、显式resume、对`menu_captivity_end_wilderness_escape`当前enabled的`mno_continue`做原版选择、确认自由Map后重读活动Quest并选择Gold（Journal 32/2000）。Campaign Day 91080.216→91081.771自然前进；显式时钟动作只有单独的`resume`，其余动作没有推进/暂停时间；MainParty 0→1，Journal Party仍0/25而实时Roster为1，差异已保留且Planner遵从Journal，目标仍未完成。源`save002` SHA前后同为`5A1CBACF6A67202F68CF71CDDD56A2485A5E04E41A2BFB9DF7003EA8B337875F`；逐字节`ChronicleW7O-*`副本已删除，Bannerlord/Host/CLI已退出；连续画面覆盖100%、MP4按索引/联系表生成后删除。证据同时证明俘虏恢复及“任务再规划”切片，不证明达成Gold/Party/Renown/Companion任一目标，更不证明Epic #18长程门禁通过 |
| incidentSelect（现有ACT-J05-01；原版流程与Host接入已运行验证一例） | 玩家在Campaign地图触发原版Incident卡片；用户确认先读图文、选择一个有代价/收益的选项，再按“完成/Done”提交 | `MapScreen.OnIncidentStarted`添加当前`MapIncidentView`；`MapIncidentOptionVM.ExecuteSelect`更新当前选择；`MapIncidentVM.ExecuteConfirm`按所选索引执行`Incident.InvokeOption(index)`、显示QuickInformation并调用`MapScreen.RemoveMapView`。每个Incident选项可含多个Effects与option Consequence | `CreateLayout`保存原时钟/lock、设Stop+lock并暂停游戏引擎；`OnFinalize`解除引擎暂停并恢复原时钟/lock。2026-10-29实机Incident打开前后GameDay不变，lock true→false；之后原版move恢复StoppablePlay并自然移动。Incident处理不是时钟动作 | 观察器只读当前MapScreen活动VM显示的IncidentType/标题/说明/Done状态/选项索引/文本/提示/选择态；模型按当前索引选择；`incidentSelect`调用当前选项`ExecuteSelect`+`ExecuteConfirm`，不直接改Incident/资源/任务。Host在EYC父循环前置处理和子流程失败后中断恢复；确认结果不明时不重放 | 用户视觉确认UI及取舍；本机1.4.8源码`MapScreen.OnIncidentStarted`、`GauntletMapIncidentView.CreateLayout/OnFinalize`、`MapIncidentVM.ExecuteConfirm`、`MapIncidentOptionVM.ExecuteSelect`。同Campaign `TestResults/20261029-incident-runtime/manual-evidence.json`实际观察PartyCampLife“老兵要特权”：4个可见选项，锁真；Native选项2提交后弹窗关闭/锁解除，队伍Morale 12.559→16.559、金币/兵数/Day不变；随即move恢复StoppablePlay并抵达目标。`AgentHostPackage 20261029-004205`通过274 Provider/22 Campaign/13 BattleSimulation假场景（真实模型和Native命令0），故Host集成的真实模型决策仍待验；其他Incident类型/触发/结果仍未知 |

| talkToIssueOwner (research) | 蓝标→聚落场景→交互 notable | Issue→give→precheck→brief或拒绝 | probe Stop→Stop；运行未知 | 现有本地探针跳过3D接近，仅研究性 | 不同Issue种子/前置会产生不同对话；不可泛化成通用接委托能力 |
| dialogueContinue | 头人3D对话屏显示金色“点击继续”；用户确认点击/按键推进当前对话文字直到可选回答出现，不代表离开聚落 | Gauntlet `ExecuteContinue`→`ConversationManager.ContinueConversation` | 对话/遭遇时间待核实 | 仅`CurOptions`为空时使用；模型收到“点击继续”可见提示时，Host只开放该Native动作 | 用户视觉确认（2026-10-14）+本轮原生窗口连续帧；仍需用当前玩家可见动作测试重验Host输入映射，不推断时钟语义 |
| sceneNotificationContinue | Campaign Map显示第一块龙旗提示的棕色SceneNotification，底部原生“点击继续” | Native `SceneWidget.Command.Close`→`SceneNotificationVM.ExecuteClose`→执行当前受校验的`OnPieceFoundAction`，打开Clan name TextInquiry；callback target/current Campaign实例与method精确核验，拒绝任意同类型delegate | 卡片显示时Map暂停；Close自身不写时钟。随后的Name Inquiry `pauseGameActiveState=false`，UnstoppablePlay下CampaignDay继续自然增长；BannerEditor通过Native `RegisterActiveStateDisableRequest`冻结活动State | AgentHost只在当前Map/Active/Shown/Ready/无选择按钮/有效Continue文字且当前delegate为已知StoryMode家族命名回调时列出；模型收到后续将打开名称输入的上下文并通过原版Close handler推进，不能将单动作当作整个设置已完 | `TestResults/20261024-010234`真实FirstPhase回调/SceneNotificationVM/家族名提示链UI测试；AgentHost假链自检覆盖notify→Name→BannerEditor→stealth Inquiry。save002 hash unchanged；未调用真实LLM |
| submitStoryModeClanName | SceneNotification Close后当前`Select your family name` TextQueryPopUpVM；当前默认输入只是UI内容，不等于已提交 | Native `TextQueryPopUpVM.InputText`设置会调用当前`TextInquiryData.TextCondition`；Done时`ExecuteAffirmativeAction`调用`OnChangeClanNameDone`→`Clan.ChangeClanName`并推送BannerEditorState。拒绝直接改Clan名、绕过唯一/名称条件、旧token或其他TextInquiry | StoryMode TextInquiry默认`pauseGameActiveState=false`，因此活动模式的Campaign tick可能自然推进；它与上一张SceneNotification冻结时间不同 | 仅当前Inquiry type=`StoryModeClanNameTextInquiry`、Main Map、当前反重放token、callback为FirstPhase `OnChangeClanNameDone`且condition为`FactionHelper.IsClanNameApplicable`才开放。模型生成名称，先依Native条件检查，再调用当前`TextQueryPopUpVM.ExecuteAffirmativeAction`；拒绝名称不提交 | `TestResults/20261024-010234`当前默认名“cy”Native Text VM/有效校验/Clan.ChangeClanName后验证转入BannerEditor。Host/FakeProvider回归验证标准决策信封/隐藏token；真实模型选名及失败名重试待实测 |
| bannerEditorDone | 家族名提交后出现的当前MainHero/PlayerClan `BannerEditorState`；本轮不随机改图案，保留当前Banner即可完成必需的原版确认 | Native active `GauntletBannerEditorScreen`的`BannerEditorView.DataSource.ExecuteDone()`→`OnExit(false)`→`GauntletBannerEditorScreen.OnDone`更新Clan颜色/Native Banner状态并`PopState`；随后运行`FirstPhaseCampaignBehavior`的Stealth Tutorial inquiry callback | BannerEditorScreen `RegisterActiveStateDisableRequest`暂停Campaign active state；Close后原版后续Inquiry展示，时间行为应按当时active mode和pause flag处理，不合并为Banner动作时钟副作用 | 只暴露当前`ScreenManager.TopScreen`精确BannerEditor screen、当前playerClan/character绑定及Native banner code/Done label；AI可选择接受当前banner并调用原版VM Done。不直接写`Clan.Banner`、色彩、旗帜图案；Cancel不开放 | `TestResults/20261024-010234`实际Native编辑器帧/默认banner代码/Done回Map及Stealth Tutorial Inquiry；自托管Host loop测试名字、Banner Done及后续Inquiry完整动作序列。自定义旗帜风格/编辑器等待期间CampaignDay未实测 |
| retreat (research) | Mission TAB→Quit；模拟结果→Quit确认 | `TryExit`→RetreatMission；Simulation→XP/encounter | Mission暂停；Simulation未知 | Adapter绕过HUD确认 | 分开验证UI确认副作用与API结果结算，不相互替代 |
| ACT-G10-01 battle loot items / take all and commit（新目录项；W2-X） | Campaign BattleSimulation/MapEvent正常结算后，进入`InventoryMode.Loot`，Native UI从Loot侧选择/Take All物品，再Done提交到MainParty ItemRoster。PartyAftermath中普通俘虏转移是独立`ACT-F12-11` | `InventoryScreenHelper.OpenScreenAsLoot`以战斗分配的ItemRoster建Loot `InventoryState`；Gauntlet Take All→`SPInventoryVM.ExecuteBuyAllItems/TransferAll(true)`草稿；Native Done→`ExecuteCompleteTranstactions`，剩余物品时弹`str_leaving_loot_behind`确认，最后`InventoryLogic.DoneLogic`提交。Chronicle `inventoryDone`仍以`CloseScreen(false)`退出，但现在在OtherInventory有Loot条目时先拒绝，不再跳过原生确认 | BattleSimulation开始/Finish与Battle Loot/Done过程中，W2-X运行验证CampaignDay均为91077.379、TimeControlMode维持Stop；测试不加`advance/pause`。其他Party/host/活动档时钟仍未知 | 当前适配只提供原生Take All、不支持Loot部分选择/主动放弃。Done仅当OtherInventory Loot条目清空才调用Native `CloseScreen(false)`/`InventoryLogic.DoneLogic`; 尚有Loot时拒绝且保持InventoryState、两侧Roster不变，避免静默丢失；玩家原生Warning的按钮交互不模拟 | 本机v1.4.8 native Loot/Done链见H07；`TestResults/20260928-194555/PostBattle.log`通过：Send Troops→Simulation Skip/Finish→Native战后Party/Inventory；未取Loot时Done被拒，Loot和Player sides及页面保持；Take All转移6个Roster条目，Done回Map。Battle/Finish/Map Return前后CampaignDay/TimeControlMode数值不变，存档hash与游戏进程清理通过。视觉战利品使用`seedVisualLoot`注入测试wool，`naturalDrop=false`；自然掉落统计、Inventory剩余Loot警告的真实鼠标确认、部分选择未覆盖 |
| ACT-H04-03 settlement volunteer recruitment / `recruitOptions` + `recruit` | 当前Settlement GameMenu (`town`/`town_backstreet`/`village`)存在且启用`recruit_volunteers`时，玩家可从本地Notable volunteer slots逐个选择并Done；原版VM还提供`Recruit All (n)`与`TakeAll`键位入口 | `PlayerTownVisit.game_menu_recruit_volunteers_on_consequence`→`MenuContext.OpenRecruitVolunteers`→Gauntlet RecruitmentVM；逐个选择调用`RecruitVolunteerTroopVM.ExecuteRecruit`→`RecruitmentVM.OnRecruit`，把队员放入TroopsInCart并触发`OnPlayerStartRecruitment`；Native Done清Notable volunteer slot、向MainParty加入每个已选队员、逐个派发`OnUnitRecruited`并扣总troop cost。VM `ExecuteRecruitAll`遍历所有VolunteerList/Troops并调用原生`ExecuteRecruit`，只加入当前`CanBeRecruited`项；Done超容量触发Native Inquiry，Yes回调允许临时超额；Done时若总价高于Gold则不提交 | 以上VM handler自身不显式写Campaign时钟；Settlement菜单的Campaign tick/实际Gauntlet overlay时钟仍未独立确认。Agent适配不附加`advance/pause`，运行收据需记录CampaignDay/raw mode/waiting | 原版按钮是玩家可见的整体招募入口；Host只能在当前EYC PartySize目标剩余人数、原生队伍容量与全部当前可招募项总价都允许时暴露批量动作，调用原版RecruitmentVM `ExecuteRecruitAll`/`ExecuteDone`并核对每人、总Gold与Party后验；否则仍只保留当前单人offer；对EYC路线，若Journal Renown未达目标，不暴露会令MainParty超过原版容量的志愿兵或俘虏招募。若PartySize仍未达目标且队伍已满，子流程返回父循环，由父规划器尝试Renown/收入路线。该限制只约束Agent，不改原版警告、Roster或招募规则。调用Native VM handler但不打开Gauntlet overlay，不等同于键鼠点击或完整UI流程；每次处理后Native OnFinalize清理事件订阅 | 本机1.4.8.119303 `TaleWorlds.CampaignSystem.ViewModelCollection.dll`反编译`RecruitmentVM`/`RecruitVolunteerTroopVM`：`RecruitAllText`/`CanRecruitAll`/`SetRecruitAllInputKey`、`ExecuteRecruitAll`循环、`ExecuteDone`/`OnDone`已核。单人路线真实模型日志`TestResults/20261105-011815`计7人/8次offer查询；无模型Native run `TestResults/20261105-022759`以原版Take All提交8人，Roster1→9、Gold1000→840、Stop/Day91077.402不变，hash/fixture/进程均通过。Fake Host route `TestResults/20261105-023448`以两次替身决策完成PartySize4→6。自然新战役`TestResults/20261105-024327`则用`recruitAll`两次招3人/6人，随后模型另选4次MainParty超容量招募；超限/工资/食物消耗随后相继出现，Food转负、Morale归零、Roster24→1，Renown仍20。该运行费用估算¥1.38315052、¥2.495976预留时因provider预算停止，无崩溃/保存/Native autosave，进程清理通过；该序列不能单独分离超限与供养成本的因果份额。Host现阻止Journal Renown未达目标前越过当前MainParty Native容量；当队伍满且PartySize Journal未达时，子流程返回父规划器，不提交超限招募。`TestResults/20261105-032903`Fake Host回归通过，340 Provider合同场景、真实模型调用0、真实Native命令0。自然运行已证明真实模型会选择批量招募，但容量保护的新策略仍待下一次集成运行；#130通关门禁未通过。 |

**MainHero Captivity contract update (2026-10-18):** 用户确认赎金提议界面会显示金额及接受/拒绝选项；本机Native测试分别验证了接受扣除实际报价后解囚、拒绝不扣钱并回到 `prisoner_wait`。W7-L真实FreeLLMAPI运行 `TestResults/20261018-040755` 又证明：Native `AttackerVictory`枚举后，MainHero仍可能处于 `prisoner_wait`、`isCaptive=true`、主队人数5→0且没有启用选项；Renown 20和Gold 324均未变，没有Loot界面。因此战斗枚举不能代替最终Captivity/Map/Party后验。W7-M只允许Host在该等待菜单被动重观察，出现当前Native赎金选项后走 `menuSelect` 原版handler；不直调解囚API、不写金币、不隐含快进。自然赎金Offer/脱囚所需时间及其它 Captivity 菜单分支仍未知。

```mermaid
flowchart LR
    A[BattleSimulation result: Done] --> B{Party roster loot?}
    B -->|yes| C[PartyState Aftermath] --> E[Party Done]
    B -->|no| D{Item roster loot?}
    E --> D
    D -->|yes| F[InventoryState Loot] --> G[Inventory Done] --> H[End / MapState]
    D -->|no| H
```

| W2-AI：自主交付一件自然出现的VillageNeedsToolsIssue委托（复用ACT-J02-01、ACT-E02-01/02及既有地图/对话/Quest观察） | 用户确认：进村后看右上本地要人及蓝色任务标记，选择“交谈”进入QuickConversation，结束后回同一聚落菜单。AI只从当前可见人物/对话选项接取并交付；Visit/造访是分开的Location Mission路径。 | 本机1.4.8 `VillageNeedsToolsIssue`按本体条件开放Quest/Alternative；接受后`PlayerInventoryExchangeEvent`更新Journal进度；物品数量达标才出现可交付选项，选择后`FinishQuestSuccess1`按原版消费工具、发放Gold/交换物并结束Quest。适配不调完成helper、不改私有Quest字段或直接写Roster/Gold。交付后以`inventoryOpen`→原生MainHero Inventory VM `heroEquipmentOptions`读`rightItems`验证工具和奖励ID/数量；TradeVM提供购入前现货报价。 | 真实运行`TestResults/20261002-035659`：CampaignDay 91077.378→91078.875，地图移动按原版目标移动，移动后另发显式`fastForward`，不会藏在`move`里；Trade/Conversation不固定advance，结束回MapState聚落菜单且时钟Stop。30日任务期限自然流逝。 | 仅本轮`mapSettlementTargets`与当前Settlement overlay可见Notable/Issue marker、Quest对话/Journal、当前市场及玩家Native Inventory；不搜索未发现聚落或隐藏Quest字段。一次性测试Provider在委托村原生招募入口雇用2名志愿兵，余下金币用于路线物品；成功运行未触发战斗。其他运行曾自然触发劫匪俘虏赎金/逃脱面板，玩家策略仍待确认，不把该分支宣称已完成。 | 本机1.4.8源码链：`VillageNeedsToolsIssueBehavior/Quest.SetDialogs/OnInventoryExchange/FinishQuestSuccess1`。`TestResults/20261002-035659`通过：自然蓝标`village_V1_1`/`issue_64_quest`；公开文本要求1×`tools`、奖励73×`flax`；Native Trade在`town_V6`买入1件，花283第纳尔；交付前工具1，Native MainHero Inventory交付后工具0、Flax 73；总物品1→73的净增72与“73奖励−1交付”一致；Quest退出活动列表；继续QuickConversation后返回`village_V1_1`的`village`菜单。62轮、61动作、Campaign仅过1.497日、源存档SHA一致、进程已停。验收Provider为当前观察驱动的确定性Harness，不是模型能力/通用Quest Agent已完成；只完成此Quest成功切片，Alternative、任务刷新发现率、Captivity策略和全局战术仍不覆盖。 |

| OBS-J02-01 `questDetails` 活动Journal与已结束Quest终态（复用既有Journal观察族；不新增ACT/OBS ID） | 玩家仍通过具体原版Quest目标/选项/事件触发成功、失败、取消、超时或背叛；`QuestBase`处理原版后果，再以`CampaignEvents.OnQuestCompletedEvent(QuestBase, QuestCompleteDetails)`通知Campaign，`QuestManager.OnQuestFinalized`随后从活动列表移除Quest。没有通用的玩家“完成任务”按钮 | 终态事件沿各Quest的Campaign/对话/战斗后果产生，不额外调用Campaign时钟；期限或战斗的自然时间仍由原版宿主状态控制 | `state.quests`仍只列活动Quest。Chronicle现在监听Native完成事件，并将QuestId、原版terminal enum、完成日与最终Journal行写入SaveData；同一只读`questDetails`对活动Quest读原生Journal VM，对已记录的结束Quest返回`isTerminal=true`和精确`terminalStatus`。Host对此前观察过、之后从活动表消失的QuestId读取终态；没有终态记录时保持Unknown，不按列表缺席/金币差值推断。不枚举全局完成历史、不读隐藏TaskList、不改World/日志读状态 | 本机1.4.8 `QuestBase.CompleteQuestWithSuccess/Fail/Timeout/Cancel/Betrayal`→`OnQuestCompleted`，`QuestManager.OnQuestFinalized`移除，事件类型`IMbEvent<QuestBase, QuestBase.QuestCompleteDetails>`。`TestResults/20261029-live-storymode/EscortQuestTerminalObserverVerification.json`真实Success 2/2并跨Save/Load仍可读；`EscortQuestFailureTerminalVerification.json`真实Fail/“商队被强盗摧毁”并跨Save/Load仍可读。未知：Timeout/Cancel/Betrayal运行分支、最小化窗口下玩家完成提示UI、完成Quest全局检索/筛选不在此观察范围 |

| `ACT-F12-08` `town_backstreet` 俘虏部分出售（复用既有F12销售行为族） | Town `town_backstreet`提供全卖`Sell All Prisoners`和“选择你要卖掉的俘虏”两种入口；选择项进入`PartyState/Ransom`，右侧为MainParty俘虏、左侧为暂存出售Roster。逐人点击原生`PartyCharacterVM.ExecuteTransferSingle`只改草稿；Done由`SellPrisonersDoneHandler`提交`SellPrisonersAction`、支付Ransom model定价、移除所选普通俘虏并结算卖俘XP。取消按钮的Native VM调用为`PartyVM.ExecuteCancelWithoutInquiry()`→`ExecuteCancel(false)`→`ExecuteReset()`→`PartyScreenHelper.CloseScreen(false,true)`。ILSpy另确认Ransom转移的Right→Left方向将`PrisonerRansomValue`正向累加到`PartyGoldChangeAmount`，Done用该差额调用`GiveGoldAction`支付主角；这是1.4.8源码符号证明，不是本存档的价格运行结果。Ransom非Loot分支不弹“放弃更改”询问、直接丢弃未提交草稿并关闭页面。用户确认可逐人主观挑选；俘虏会减速，超过容量会逃跑，出售集合应按当前目标/报价/队伍需要决定 | Ransom PartyState下Campaign Stop；逐人转移只编辑草稿，Native Done提交，Native Cancel回滚草稿；三个动作都不调用`advance/pause`或直接改Campaign时间。时钟仍完全依赖原版当前档位 | 已实现Native `sellPrisonerOne`、Ransom `partyScreenDone`与`partyScreenCancel`：Observer暴露Ransom `cancelAvailable`，Host每次按新鲜右侧Roster提供逐人添加、Done提交或Native取消。Cancel只在MainParty Ransom界面和Native `IsCancelActive`为真时调用`PartyVM.ExecuteCancelWithoutInquiry`，并核验Gold/俘虏/时间不变、页面关闭。Host仅在Native累计GoldChangeAmount为正且Done可用时允许提交，提示模型比较EYC金币缺口和队伍需求，可增选或回滚；不默认全卖。模块/Host离线编译和合同测试通过，游戏内Cancel/报价结算仍待本轮加载后运行 | `TestResults/20261029-live-storymode/RansomPartialSaleMenuObservation.json`实测town_ES3 `town_backstreet→sell_some_prisoners`：右侧7名俘虏、接收上限18、全卖菜单374金币；用户确认可逐人挑选。`TestResults/20261030-012146/RansomCancelRuntime.json`用schema32新DLL实机验证：Native Ransom逐人暂存1名骑马掠夺者，报价草稿+50，按原版Cancel后回到MapState/town_backstreet，金币1823、俘虏7、CampaignDay及Stop时钟均不变；随后另一路只提交1名，原版Done使金币1823→1873、俘虏7→6，CampaignDay及时钟不变。用户另确认其所称“赎俘界面”有取消按钮并回酒馆区，但未说明打开入口；不把该观察单独算作本town_backstreet路径的界面验证。ILSpy调用链为`PartyVM.ExecuteCancelWithoutInquiry→ExecuteCancel(false)→ExecuteCancelInternal→ExecuteReset→PartyScreenHelper.CloseScreen(false,true)`；现已通过游戏内Native动作及结果核验。临时存档SHA-256前后均为`08D4436AADADA4325763BE0A881354CAE05CAA35EFE04CFD6794B80DE0853B3C`，游戏正常退出且未保存。`TestResults/20261125-202821/PrisonerRansomSaleResult.json`（新阶段`PrisonerRansomSale`，零模型请求）在同一`town_backstreet→sell_some_prisoners`路径上把逐人暂存扩到两人：夹具战役日91179.34、金币2277、俘虏2名`looter`、右侧上限22，两次`sellPrisonerOne`使草稿5→10，一次Native Done使金币2277→2287、俘虏2→0、战役日与Stop档位不变、页面关闭回地图；单价由兵种等级决定（`looter`5、骑马掠夺者50、混合7人菜单报价374）。该测试仅验证赎俘原生交易/取消，不是LLM决策或新战役验收。记录用户选择规则，不推测移速幅度、英雄出售关系或XP数量 |

### 当前原版界面核对记录

| 界面 | 已核实入口/行为 | 本地验证层级 | 尚未声称 |
| --- | --- | --- | --- |
| 城镇中心 `town` | 抵达后打开；菜单包含招募、交易、主楼、竞技场、酒馆区、等待、离开等动态选项；离开后回到地图 | 原版代码 + 战役状态/命令回执 | 未做人工逐项截图核对所有选项状态 |
| 招募 | 原版入口是 `town` 菜单的 `recruit_volunteers`；该 VM 按 notable 列出可招募兵种、费用、工资与队伍容量 | 招募 VM 实际执行、roster/金币结果验证 | 当前 Harness 直接调用本体 `RecruitmentVM`，未导航并展示可视招募弹窗；不能称为 UI 路径已验证 |
| 城镇交易 | 原版入口是 `town` 菜单的 `trade`；本体用 `InventoryLogic` 处理市场交易 | 食品报价、交易结算、玩家库存/市场/金币状态验证 | 当前测试不打开可视交易屏幕；不能称为视觉交互已验证 |
| Join Encounter / 弃置军团 | 用户确认普通玩家看到一个按关系决定的Help和“不参与”，不提供攻击方/防守方二选一；双方中立时不能加入。Native运行的Army非Leader成员页面显示Help Defender与“抛弃军团”，普通“不参与”被过滤；选择弃军后回到Campaign地图并出现离开Army提示 | `TestResults/20261002-074242`、`20261002-081603`、`20261002-085526`：Help防守/进攻、中立仅Leave及Army成员弃军菜单与后果都有Native Engine帧和结构化前后态 | 弃军用Harness在真实JoinEncounter页面中以Native `Kingdom.CreateArmy`准备Army成员，并刷新同一Native菜单；未视觉点选Army Management入军，也没有证明已入Army的玩家从地图追近能自然到达JoinEncounter；不可声称完整Army游戏流程已验证 |

证据等级统一标为：源码/资源核实、运行时状态核实、自动动作/结果核实、人工视觉核实。高等级不自动替代低等级；尤其“VM 调用成功”不等于“已验证玩家从界面入口走通”。

## 当前 MainHero Agent 首个完整战役门禁：StoryMode “Establish Your Clan”

这是当前首发产品的长程垂直门禁：AI接管MainHero后，必须从自然激活的原版StoryMode Quest推进并完成四个目标；单次动作通过、只读规划成功或一个目标达标都不算通过。门禁聚焦该任务段，不能据此声称覆盖全骑砍玩法；仍禁止注入目标/资源或用预设动作脚本冒充真实模型自主。NPC/同伴独立自主权是后续扩展，不替代此门禁。

本机 Bannerlord `1.4.8.119303` 安装版 `StoryMode.dll` 反编译 `RebuildPlayerClanQuest` 已核到：Quest 标题为 `Establish Your Clan`；
`FirstPhaseCampaignBehavior.OnStoryModeTutorialEnded()`会在StoryMode教程结束时通过原版`StartQuest()`自然启动它。
必要门禁从一个真实流程自然激活该Quest的disposable StoryMode存档开始，不得预注入Quest/进度/资源；
这只验证该长程目标闭环，不声称AI已经能从新档开始完成前置教程。
成功条件由`UpdateProgresses()`读取四个官方JournalLog的缓存进度并比较当前目标；
Party的log进度按事件/小时从MainParty roster刷新，但俘虏释放本身未注册为此Quest的刷新事件，因此短时间内真实Roster人数可能先于Journal current值更新。
规划以玩家可见Journal的current/target为官方任务进度，直接实时资源与队伍值仅作差异诊断，不能替换任务log进度或据此报完成。
成功条件由原版`UpdateProgresses()`同时检查以下四项：

1. MainHero 当前金币达到 2000。日志文本说“增加 1000 第纳尔”，但代码将初始当前金币作为进度、目标常量设为 2000；验收以运行时 Native Journal/Quest 状态为准，不把措辞误读成净赚1000。
2. MainParty人数达到当前模型动态门槛 `_partySizeGoal = BanditDensityModel.GetMinimumTroopCountForHideoutMission(MainParty, false)`；不得把它硬编码成一个跨档案恒定值。
3. Clan Renown达到50；这是Tier 1相关条件，但不是整个任务。
4. 至少招募1名同伴；Quest将Clan Companions列表计数截顶为目标1，玩家Hero不会因身为Clan Leader而自动满足该项。

四项全部满足后原版才调用 `CompleteQuestWithSuccess()`；`OnCompleteWithSuccess()`再给予25点Renown。因此要分别记录任务未完成期间四项进度和原版完成/奖励后果，不能把奖励倒灌成前置目标。

### 当前代码缺口（W7-P 2026-10-19源码/Host包核对，非端到端验收）

`AgentObserver`已读出原版Quest/Journal四个目标进度；
`AgentHostEstablishYourClanGoalLoop`仍负责只读地选择Journal未完成目标，`AgentHostEstablishYourClanAutonomyLoop`则按Journal允许的目标调用Native Host子流程、重新读取Journal，并且只在Native历史Quest状态为`completed`时才报完成。
现在四个目标族都已接入调度器：Gold出售、Renown战斗模拟、PartySize原版RecruitmentVM招募、Companion酒馆Wanderer雇佣。
`TestResults/20261019-044720` AgentHostPackage通过：Fake Native/假Provider沿已知菜单/对话协议走过“town→town_backstreet→town_tavern→当前Mission Wanderer观察→Native导航→重新观察→Agent.OnUse交谈→限定当前雇佣对话选项→模拟原版接受→Journal目标刷新”，并覆盖不相关对话选项排除、非Wanderer/敌对/Notable候选过滤、当前安全Town筛选和Native动作边界。
这只能证明已编写的Host决策/调度合同在夹具中运行，不是Native游戏行为回归、真实模型决策或实际Campaign体验；
没有启动游戏，没有任何真实Hire/Gold/Clan副作用。

2026-10-22窄Native补证：`TestResults/20261022-040327` 的`CompanionHiring`阶段在`AgentBridgeLifecycle`可丢弃fixture中真实进入当前城镇酒馆Mission、导航/交谈并雇佣当轮可见Wanderer；Native报价660，金币661→1、MainParty +1、Clan/Companion后验成立。严格金币相等的第二场景没有显示接受选项、没有部分雇佣；源fixture hash前后相同、两个游戏进程均停。它修正“尚无真实Hire副作用”的陈述，证明底层Native招募交互可用；该路线仍由Harness按脚本驱动，不是真实模型自主决策，也不代表EYC子目标已被真实Agent完成。

`TestResults/20261022-042203` 的Native `Recruitment`阶段通过：正常报价脚本在`AgentBridgeLifecycle`内招入1名瓦兰迪亚新兵（1000→980，第纳尔、队伍1→2）；满员 fixture 20/20时，Legacy PowerShell loop会按策略隐藏超限报价，先前以其模拟超限Agent决策导致Harness provider输入缺offer而失败。测试改为直接调用Native Bridge并显式提供`ConfirmPartySizeWarning=true`，原版Over Limit Inquiry确认后队伍20→21、Gold980→960；不带确认的调用先被拒且无状态变化，源fixture hash不变、进程停止。这只验证玩家可执行的Native RecruitmentVM超限分支；真实EYC的 .NET Host对超限 offer 的模型/目录合同另由AgentHostPackage验证，仍未由真实模型实测。

因此当前主要缺口不再是四目标有没有代码执行器，而是每条目标路由和父级选择/恢复逻辑能否在自然Campaign状态中被真实模型持续使用并最终串成Quest成功。当前代码已由Fake流程覆盖每条执行器的局部合同，但与真实原版Campaign的用户入口、观察面、成本取舍、自然移动/时间、遭遇/俘虏、Journal刷新和跨目标重规划仍没有整体运行收据。当前**Host代码覆盖4/4不等于首个门禁可用**。教程源码路线和本首测边界已明确记录在`Research/J/TasksEventsAndNarrative.md` J12：玩家在角色创建后Training Field兄长对话中选择原版Skip并确认；这是Native开局设置，不是Agent已经支持的动作，也不计作预制进度。这样AI可从首个MapState接管且Quest自然激活。未跳过的教程含指定遭遇与藏身处Mission；它们不在本首测门禁内，也不声称已适配。

真实模型debug（非门禁）`TestResults/20261019-054022`从`save002`逐字节派生副本加载。
OVH Llama 70B成功回复：分类为EYC、目标规划选择Gold；
在被俘状态执行原版`resume`，再选当前`menu_captivity_end_wilderness_escape/mno_continue`；
随后查询到395个Native聚落目标。
之后Host在下一次模型调用中失败（当时摘要仅保存通用`provider-http-error`，具体响应原因未留存）；
本轮无交易/Gold增长或目标完成。
源SHA前后不变、派生档删除、游戏进程清理，视频覆盖100%、MP4已按时间索引生成联系表后删除。
CLI响应目录另核到上述Native `resume`、释放选项及`mapSettlementTargets`均成功；
旧父循环failure receipt却报告0动作，说明子流程异常曾丢失局部收据。
`AgentHostEstablishClanGoldSaleLoop`现改为在失败时返回有界子流程Trace、已执行动作数、路由与安全失败码；
`TestResults/20261019-112922` AgentHostPackage中的Fake-provider故障回归验证了“一个Native查询成功→下个Provider请求失败”仍保留一次已执行动作和子流程证据，不重放动作。
该预备档/模型partial run不计作自然新战役门禁。

另做的Provider诊断显示可用目录的`ready`并不能保证当前请求成功：Google Gemini请求返回429且FallbackTrail标记该key为`forbidden`，OVH某些路由曾429 exhausted或Qwen timeout，Kilo auto 429；当前Llama/OVH曾有成功决策但后续请求中断。这些受限/失败请求均未产生游戏动作。FreeLLMAPI统一key只允许本机`/v1`模型访问；管理接口`/api/fallback`以统一key返回401，且当前环境没有Dashboard token/CLI管理凭据，故Agent不能据此检查或改写上游provider key/fallback配置。下一次真实Campaign必须先取得可用远端路由的实际`X-Routed-Via`/响应证据，再评估模型；绝不回退到本地推理。

受限长程Host循环现已具备Journal重读、目标选择、四个已接通目标族子流程调用、失败/中断后重观察，以及只按Native历史成功状态确认原版Quest完成的结构。下一项先以已有活动EYC的save002逐字节临时副本运行一次真实模型Host整合诊断，只用来找第一处实机失配，明确标为“非门禁”，源档不变且临时副本清理；之后才进入两个独立自然新建StoryMode战役的正式门禁（玩家按原版教程Skip边界后AI接管）。正式门禁中保留连续视觉/Native轨迹、模型路由/token与动作后验；按第一次实际失配的根因修Harness或能力代码，再重跑受影响的窄验证。不得把Fake Host测试或save002调试副本当通关证据；新暴露的玩家交互入口仍按Research Gate和MAINLINE契约逐条核实。

该门禁现在取代“只测50 Renown/Tier 1”的旧口径。成长路径研究要同时覆盖资金、队伍规模、同伴、Renown四个耦合目标以及它们共享的玩家入口/副作用；当前的地图移动、招募、任务、交易、战斗、同伴等能力只能按实际覆盖证明，不得因单项数值达标就宣称通过。每次运行以新鲜Native观察→模型选择当前可用的原版动作→原版结果收据→Native后验复核为循环，失败分支不得固定重放动作；每项动作仍遵守各自机制契约和Campaign自然时间规则。

1.4.8新档与成长证据

2026-10-22 原版StoryMode开局与连续视觉回归 `TestResults/20261022-142200`：Harness经BLSE standalone及稳定Steam就绪门禁启动，调用原版初始菜单`StoryModeNewGame`委托与CharacterCreation流程；
在`tutorial_training_field`用原版兄长ConversationManager选项`player_answer_skip_tutorial`及`end_tutorial_yes`推进，不直接调用Tutorial完成函数、不注入Quest/资源、未请求或写入存档。
原版`Establish Your Clan`自然激活，首个MapState Native观察记录Clan Renown 20、Campaign Clock Stop。
四张已稳定渲染的引擎帧（兄长对话、Skip选项、确认选项、EYC地图）各有不同SHA-256；
目标窗口视频覆盖703/703帧并按事件索引18个关键帧，MP4已删除。
帧图显示初次MapState仍有训练场地点面板并显示“你找到了第一块族群部件”提示；
该界面仍需由AI后续按当前Native菜单处理，不能默认已在无面板自由地图。
测试未保存、正式存档目录元数据未变、游戏进程清理。
它证明新StoryMode与Tutorial-skip起点可由测试Harness重复进入、视觉证据真实覆盖并识别首个MapState画面；
尚非真实模型自治、鼠标/UI玩家点击验证、两个独立战役或EYC完成门禁。
下一增量应在同一新Campaign进程中从该观察启动真实AgentHost并记录首个决策及动作后验；
不可为接入便利先保存/回载预备档。

- 角色创建反编译显示：成年背景选择在新档起始给予 Clan Renown +20；Tier 1 门槛为50，因此示例背景下缺30。StoryMode 的+25奖励要在Tier 1 后才可能取得，不能作为前置成长路径。
- 在确定性、非模型Provider下，测试招募入口通过VM产生过以下原生副作用：招入一名瓦兰迪亚新兵花费20第纳尔、工资2/日、队伍人数+1；此类单动作结果不代表Agent具备自主成长能力。
- 新档的本地Issue种子和条件有变化：有的没有Issue，有的仅有金币报酬，也有到不了Brief的情况；单个fixture不能推成通用可用的任务路线。

声望来源静态研究记录

对 1.4.8 CampaignSystem、SandBox、StoryMode 的反编译源码检索 `GainRenownAction.Apply` 和 `Clan.AddRenown`，可定位大量声望赋值调用点。它们不等于玩家行为全集：同一Issue可有多种奖励分支，一个行为也可能共用奖励helper。必须逐项还原入口、条件、成本、失败与奖励，才能判断玩家是否真的有该路径。

- 战斗：`MapEventSide` 先根据敌我强度与双方强度比计算战斗声望值；`MapEvent` 再按胜方各队贡献份额和敌方战力被消灭的比例分配，`DefaultBattleRewardModel` 还可能叠加 perk/文化修正。它不是每胜一场给定常数。
- 受控战斗夹具证明原版结算会依据双方强度、胜方贡献和敌方消灭比例计算声望；单个受控样本不代表野外自然遭遇的典型收益，不能线性外推成达标战斗场数。
- 锦标赛：`DefaultTournamentModel` 默认胜者给3点，但赛事生成受城镇状态、时间及当地参赛者等条件影响；玩家须进入赛事 Mission。`mod/AgentTournamentAdapter.cs` 通过 Harmony 捕获原版 `TournamentVM`，提供 `tournamentJoin`/`tournamentWatchRound`/`tournamentSkipRound`/`tournamentSkipAllRounds`/`tournamentLeave` 五个原版 handler，并观测 `canPlayerJoin`/`wageredDenars`/`expectedBetDenars`/`prizeItemId`/`result.playerWon`；`agenthost` 无 `tournamentJoin` 引用，任何 slice 白名单都不含该动词，三维格斗输入未覆盖。因此奖励数值仍不等于可用路线，且当前连报名都不可达。
- Issue：源码中存在多个+1至+10左右的奖励分支，但每种 Issue 的触发对象、前置资源、交付方式和成败结果不同；聚合调用点不足以判断哪一种适合作为通用的 Tier 1 前置循环。

当前判断：地图战斗与已有 battle bridge 的复用度最高，只能列为一个可检验候选；不能把P5偷换为“反复打劫匪直到50”。在确定验证场景前，还需从玩家实际可用路径、出现率、损失/收益及尚未适配的入口完成比较，并继续保持 Tier 1 是Agent成熟度夹具而非产品目标。

真实315秒重试上限扩展后的本地代码审计发现，第一轮Full phase Provider smoke通过`--decision-once`进入`OllamaNativeProvider.FromEnvironment`，而Campaign loop使用`FromProfile`。
先前只把Profile超时从180扩到360，Smoke路径仍保留本地协议60/240秒默认/上限，因此FreeLLMAPI在回退等待中仍可提前超时；
这是Harness/Host入口差异，不是模型决策。
现已按协议分别设置：FreeLLMAPI/OpenAI-compatible `FromEnvironment` 默认/最大360秒，Native Ollama仍默认60/最大240秒；
Profile默认/最大360秒；
VillageTools Harness切片也已把360秒传给Host，不再用旧180秒值覆盖。
`TestResults/20261015-182025` AgentHostPackage有97个Provider合同场景通过；
`TestResults/20261015-182144`的无游戏真实Mistral smoke通过（OVH路由、687/32 tokens、0 Native命令），但这尚未真实等待315秒。
`TestResults/20261015-182256`随后启动过真实Campaign，却没有写出最终LiveModelLoop/summary收据；
Capture JSONL只有起始事件，25分钟MP4尾部缺少`moov`、ffprobe无法解码，故运行过程/动作不作猜测或能力结论。
Native夹具收据确认源存档hash不变，测试游戏已退出，唯一派生`ChronicleW7K-*`存档已清理。
针对该证据缺口，FFmpeg输出已改为fragmented MP4并每2秒关键帧；
自动故障注入探针`TestResults/FragmentedCaptureProbe/Recovery.json`强制杀FFmpeg后仍由ffprobe解码31985帧且能生成联系表，stderr记下不完整尾片NAL警告，合成临时视频/联系表已清理。
这个测试最初被PowerShell `ErrorActionPreference=Stop`把ffprobe stderr误当终止错误；
现把媒体探测/抽帧命令的返回码与stderr字节数分开记录，保留有效前缀证据。
真实LiveModel现在在开Campaign前执行该短探针；
Docs/Host包已通过，315秒真实等待和随后完整Quest仍待验，不能用合成录像测试替代游戏录像结果。

Host计时职责分离：`CHRONICLE_LLM_TIMEOUT_SECONDS`只用于FreeLLMAPI模型回复及429退避等待；Campaign/Supply的NativeMailboxClient分别读取`CHRONICLE_NATIVE_MAILBOX_TIMEOUT_SECONDS`，缺省180秒、最大240秒，不会因为模型有315秒Retry-After而无限延长Native命令等待。此次修正的Provider合同覆盖Retry-After315边界；实机315秒等待仍需验证。

315秒重试的新边界合同收据`TestResults/20261015-205325`：AgentHostPackage中的97个Provider合同场景全部通过，`Retry-After=315`仍处于360秒总期限内、361秒/缺失header被拒、429最多重试两次、总Deadline到期后不再发第三次请求且NativeCommands=0。该测试使用短Stub延迟，只验证边界/计数，不等同真实315秒网络等待；真实等待与任务继续仍由下一次OVH Campaign实测证明。

实时Mistral纵切片重验（`TestResults/20261015-223657`）：Provider smoke及片段恢复探针均通过；
游戏进入一次性`MapState`村庄菜单后，真实路由`ovh/Mistral-Small-3.2-24B-Instruct-2506`成功完成4个Native动作：`talkToSettlementHero`、选择`lord_meet_player_response1`、`dialogueContinue`、选择`hero_give_issue`。
下一决策遇OVH `socket hang up`，Host经过有限的502恢复后最终仍收到上游错误并停止；
没有接取Quest。
Native前后CampaignDay均为91077.635，正式源档不变、Host/游戏/CLI清理成功，视频完整覆盖3505/3505帧（701秒）并保留；
失败帧显示头人正在说明工具委托、等待下一对话选择。
此运行证明新超时/录像探针已进入实际Campaign流程，且真实玩家入口与对话可走到Issue解释，但不证明315秒Retry-After、委托接受或购买/交付通过；
下一步继续从自然蓝标入口推进并记录路由重试结果。

FreeLLMAPI路由复核与预检修正（2026-10-16）：上一轮`TestResults/20261015-231052`的真实Mistral Host从Native当前蓝色委托入口自主接受`issue_64_quest`，读到“需1工具、奖励73亚麻、期限30天”，在调用下一次模型时FreeLLMAPI上游以502/OVH fallback key error结束；实际10决策/9个Native动作，输入/输出36,676/296 token，CampaignDay未变，委托未购买/交付，正式源档hash不变，游戏和Host已清理。保留录像覆盖完整6522/6522帧；这证明真实模型能走到委托接受，但不证明后续采购/交付。

后续模型对照区分了可用目录与实际可执行性：用户当前配置的NVIDIA自定义路由在`TestResults/20261016-003709`真实Provider单决策中返回502/timeout，未启动游戏；
`qwen3.8-27b`在`20261016-004046`冒烟由FreeLLMAPI路由到`ovh/Qwen3.8-27B`，正确选择唯一列出的Native交谈动作（712/165 token），但完整Campaign`20261016-004408`首次模型调用即收到`Retry-After=585`，超过360秒安全上限，经过两次有界等待后停止，0 Native动作、CampaignDay不变、源档不变、测试进程已清理；
其中自动截图画面仍在村庄菜单，蓝色工具委托标记可见。
`auto`在`20261016-010434`冒烟成功选择动作，但实际仍路由到`ovh/Mistral-Small-3.2`（687/32 token）；
`gpt-oss-120b`与`kilo-auto`冒烟分别在`20261016-010721`、`20261016-011251`返回429，前者给出585秒Retry-After，后者未给Retry-After。
FreeLLMAPI当时的只读状态快照为AI Horde/Custom/Kilo healthy、Google/OVH rate_limited；
这是瞬时状态，不代表永久健康。
无任何一次失败冒烟向游戏发出Native命令。

从真实失败中确认`available=true`会把“密钥/模型已配置”误当成“当前能推理”，造成模型全耗尽时仍启动客户端或白等约175秒。FreeLLMAPI目录还提供每模型的`execution_status=ready|needsKey|exhausted`；现已在共享Harness预检加入显式模型状态门禁，`ready`和命名路由入口可继续，`exhausted`、缺Key、未知/缺失状态在模型调用/游戏启动前快速拒绝。`Test-AgentHostProvider`加入对应纯本地回归；该状态只是快照，不能消除检查后瞬时限流。状态合同与PowerShell AST解析通过；直接profile预检对耗尽的`gpt-oss-120b`在0.53秒内拒绝，实际`Test-AgentLiveModelLoop` Campaign前门禁在0.37秒内拒绝且没有推理请求、存档加载或游戏启动；Agent Host Provider合同自测通过（`modelCalls=0`、`nativeCommands=0`）；Docs通过。Quest端到端仍未通过，仍需找可用免费服务路线并继续实测。

在`TestResults/20261016-013456`中，gpt-oss-20b的真实无游戏冒烟由FreeLLMAPI路由到`ovh/gpt-oss-20b`，通过JSON对象格式回退并返回唯一允许的交谈动作（722输入/156输出token）。完整运行`TestResults/20261016-013744`中，模型实际执行`talkToSettlementHero`和当前可见的`lord_meet_player_response1`两步；第三次决策遇到OVH HTTP429（Retry-After 14秒，两次等待累计23.007秒）后fail-closed。完成3次决策/2个Native动作，7075/490 token；CampaignDay保持91077.635，委托未接取，测试派生存档/source fixture不变，进程清理成功。失败帧实际显示头人3D对话的“点击继续”，录像完整3103/3103帧、620.6秒并保留。该运行显示模型能进入真实对话，但免费上游限制仍阻断委托闭环，不是Quest适配通过。

`auto:noema-free`在`TestResults/20261016-020530`的无游戏冒烟也成功（实际路由`custom/nvidia/llama-3.2-11b-vision`，703/39 token），但随后的完整阶段`TestResults/20261016-020646`在Provider前置检查即收到无Retry-After的HTTP429，因此没有创建Campaign客户端或Fixture。这说明即使上一条冒烟成功，免费链的下一条请求仍可能立刻限流。已补充错误路由诊断合同：若429响应没有`X-Routed-Via`，收据只标记`lastSuccessfulRoute`，不冒充当前失败路由；`TestResults/20261016-021252`AgentHostPackage中的99项Provider合同通过，模型调用/Native命令为0。

补充复测：`TestResults/20261016-021546`中的`free-router`独立Provider冒烟也在无`Retry-After`提示下返回HTTP429，模型目录当时仍列为ready；未启动游戏、未发送Native命令。此前`auto:noema-free`与`free-router`两条路由因此都不能作为当前稳定的长程Campaign来源，模型目录/Provider健康状态只是快照而非后续请求承诺。

W7-K真实模型分类/入口复验：

- `TestResults/20261016-030055`的FreeLLMAPI Provider冒烟现在镜像生产Campaign第一步：真实Mistral Nemo被路由到`ovh/Mistral-Nemo-Instruct-2407`，经`DecideCampaignAsync`将用户目标分类为`supported-village-tools-quest`（420/20 token，0 Native命令）。这验证的是目标分类，不代表任务成功。
- 后续Campaign运行`TestResults/20261016-030347`从自然蓝色工具标记进入原版聚落对话，逐步读取任务说明与1工具/73亚麻/30日条件；Native可见对话曾进入Alternative Solution分支，显示需贸易同伴和护卫，并回到Issue对话但Quest未出现在活动列表中。该运行没有最终`LiveModelLoopResult.json`，只能把保存的Native响应/游戏视频当作部分证据，不宣布模型实际接受/拒绝选项或完成任务。源`AgentBridgeLifecycle`存档hash在夹具准备前后相同；当次派生`ChronicleW7K-7f61d37cd0894cf7a4e383ae54d53b23.sav`已在确认无游戏进程、stale session恢复配置后按精确路径清理；片段视频保留为不完整诊断证据。
- 本机`TaleWorlds.CampaignSystem.dll`反编译显示该Issue子类的`VillageNeedsToolsIssue.CanPlayerTakeQuestConditions`只产生“IssueGiver关系≥-10且不与玩家交战”的Issue专属条件；共享`IssueBase.CheckPreconditions`还会执行同类型Issue正在被Quest/Alternative解决的通用前置。对话路由经源码确认：`issue_alternative_solution_player_response`只进入`IssueAlternativeSolutionExplanationByIssueGiver`说明，随后原版`issue_offer_player_response`列表仍含标准`issue_offer_player_accept_quest`；最终派遣动作是不同ID `issue_offer_player_accept_alternative`，领主方案则为`issue_offer_player_accept_lord`。W7-K允许前者“说明入口”用于走到最终选择，但过滤后两种不在本任务范围内的结果。

`TestResults/20261016-113813`真实`auto`模型运行完成6次决策/5条Native动作，停在头人给出“1工具、30天内、73亚麻报酬”后唯一的`issue_alternative_solution_player_response`入口；
Native任务列表为空，故任务并没有接取。
源码证明这只是通往替代方案解释，不是接受操作。
无模型Harness `TestResults/20261016-124045`按原版顺序点入该解释，并在最终选择前停止：Native对话显示标准`issue_offer_player_accept_quest`可点击，派遣选项因没有同伴而灰显；
Quest仍0、CampaignDay不变、源档不变、进程已停止。
该状态关系=1、无战争、8条同类Issue均为`OngoingWithoutQuest`，没有正由同类Issue处理。
此前Agent把说明入口误当成最终替代结果，是本次停滞根因；
现已允许说明导航，同时只过滤最终Alternative/Lord接受。
`TestResults/20261016-123502`AgentHostPackage自包含回归通过；
仍需更新后的真实模型回到最终选项并完成任务，再用物品净变化/Quest状态验收。

更新后真实Campaign复验`TestResults/20261016-124328`使用FreeLLMAPI显式`nvidiallama-3.2-11b-vision`：目标分类成功，模型原生执行`talkToSettlementHero`，第三次请求由`custom/nvidia/llama-3.2-11b-vision`返回HTTP 502，fallback尝试1次后失败关闭；因此没机会验证真实模型如何走说明页及选择标准Quest。2决策、1 Native动作、3,611输入/54输出token；任务0、CampaignDay未变、源fixture不变，窗口录像完整、派生存档与进程清理通过。此为FreeLLMAPI路由/上游错误证据，不是模型决策失败，不能当作适配行为的验收；下轮仅在测试进程覆写model route为`auto`（不改持久配置），继续已被观察到可跨多供应商返回的真实Quest循环。

`TestResults/20261016-125754`重试FreeLLMAPI `auto`后，真实模型分类目标、与卡利奥克头人交谈并接受`issue_64_quest`；
截断JSON前缀显示模型查询可见聚落并发出向`town_V1`的Native Move，最后可见位置仍在村庄，不能确认抵达。
C盘耗尽导致收据写入及ffmpeg muxer失败、contact/timeline未完成，所以raw partial暂留为恢复证据；
外层记录确认游戏/Host/CLI与派生档清理。
该运行共享events.jsonl曾累积至214MB，现已限为16MiB并滚动记录。
2026-10-17对TestResults盘点时发现3,767个运行目录、约10.16GiB，其中219个原始MP4约5.85GiB；
对有完整contact/index/关键帧的历史视频按现行规则清理，对没有后处理证据的视频保留。
新增`Prune-TestResults.ps1`并接入Harness收尾：保留文档引用运行、最近30次运行、未完成录像和本轮收据，其他旧的标准时间戳运行目录自动清除；
非标准目录不处理。
一次预演后清理共移除3,496个旧目录、约8.08GiB，当前`TestResults`约2.08GiB；
31段未索引片段(约1.11GiB)仍保留，另有一个超出Windows PowerShell安全路径长度的旧目录跳过。
清理回执为`TestResults/20261017-011927/TestResultsRetention.json`；
该轮Docs通过，回执明确记录1个跳过目录，不把局部保留误报为全清理成功。

同日复盘发现固定每秒四分之一帧生成联系表会在长录像超出JPEG尺寸上限时失败；`TestResults/20261017-051001`正是因此保留了1.26GiB原片，虽然已有原生失败截图和事件轨迹。用现有事件时序从该录像后处理出接触表和6张事件关键帧后，确认全片可解码且覆盖率100%，随后删除原片，释放约1.26GiB；这个失败运行的有效画面和事件记录仍在。现已将均匀抽样上限设为64帧，并扩展保留回归：已成功抽取接触表/索引、但没有事件关键帧的录像也可清除原片；未成功后处理的原片依然保留。新的Harness收尾逻辑仍需Docs和真实长录像证据验证。

随后继续实测修正的证据清理路径：`TestResults/20261016-125754`的尾部H.264损坏导致3张末尾关键帧无法抽取，但全片仍有99.8%帧覆盖；
新逻辑保留接触表、已有原生前/失败截图和事件索引，记录缺失帧后删除原片(约242MiB)。
`TestResults/20261016-030347`也完成相同长录像后处理并删除原片(约272MiB)；
`20260924-142619` 8.3秒片段保留4张成功关键帧后删原片。
`Prune-TestResults.ps1`现在在精确验证`ffprobe`确认文件为空/无可解码流后写入逐文件哈希与错误收据，再删除不可恢复MP4；
对有失败收据指向的原始片段继续保留，不删除用于恢复的未完成录像。
完成后清理再删除27个过期且无文档引用的时间戳运行目录(约503MB)，以及一段确认不可解码的录像(约187MiB)。
当时`TestResults`从清理前约3.63GB/280目录降至约0.965GB/254目录，原始MP4为0；
`TestResults/20261017-155941/TestResultsRetention.json`为`Passed=true, Complete=true, SkippedRuns=0`。
在此前一次运行中，超过PowerShell安全遍历长度的`20260926-103345`曾被跳过；
该路径随后已作为历史证据被MAINLINE精确引用而保护，不需为了清理而绕过路径限制。
Retention自检覆盖已索引、无事件关键帧、无法解码、失败收据、文档引用和非时间戳目录的保留/删除分支。

之后发现“文档提到某次run ID就整目录无限期保留”仍会累积大量已无直接用途的视觉附件。
新保留规则为：最近30次运行常规产物完整保留；
对时间线索引明确记录“原片已删除”、所有选中帧齐全的运行，联系表仅限最近5张；
较早但被文档引用的运行保留结构化收据、日志、时间线索引、索引选中帧及文档明确引用的图片；
仅清理旧于最近30次、且未被索引或文档引用的BMP截图。
未完成录像、明确引用图片、非标准目录和正式存档不受此规则影响。
`TestResults/20261017-223707`时260个run目录约970MiB，第一轮识别332张旧图片/联系表、约473MiB；
Harness在`20261017-225306`删除332个附件，保留241个run目录/约497MiB。
第二轮`20261017-225655`又按5张联系表额度清理7个可确认冗余附件/约9.23MiB，当前242个run目录/约488MiB。
另有25张旧联系表的索引仍标记源片段`retained=true`且`removedAfterEvidence=false`；
即使目前找不到MP4，也保留这些不确定旧证据，不误删。
原始MP4当前为0；
运行收据保留文件级清单。
目录`20260926-103345`因路径超长仍安全跳过，未绕过路径限制。

同日Harness磁盘审计发现另一项重复产物：D盘`BuildCache/Packages`下有307个`ChronicleAgentHost-win-x64-<guid>`自包含测试包目录，合计41.25GiB；每个包只用于单轮独立可执行验证，逐文件SHA-256已写入该轮`AgentHostPackageManifest.json`，包本体不承担长期证据价值。已修订`Test-AgentHostPackage.ps1`：成功或异常退出都仅清理该脚本自己创建、且经精确父目录/GUID校验的本轮目录；`TestResults/20261016-185024`的Preflight/Build/AgentHostPackage三阶段通过，新目录被清理，包清单(187文件、74,565,753字节)保留。历史307份清理仍受同一文件操作策略阻止；不得以改名、移动或其他调用方式绕过。

`TestResults/20261016-140206`真实FreeLLMAPI `auto`模型在19次决策/14个Native动作后接受`issue_64_quest`、读Journal、自然到达萨哥特并打开Native Trade。`tradeOptions`显示目标工具报价为0、Gold 920、无交易提交；模型随后在Native目录仅含`tradeCancel`时错误重复`tradeOptions`，Host在发出Native命令前拒绝，下一次模型请求才收到无Retry-After的HTTP429。16次成功回复累计55,408输入/887输出token；Quest仍活动、CampaignDay 91077.635→91077.879、源fixture/游戏清理通过，contact/timeline完整且MP4删除。该现场同时揭示模型未遵守目录、Host恢复提示过泛，以及随后Provider限流三个不同环节；不能归为Native交易动作失败。

`TestResults/20261016-191531`的自包含Host Provider合同检查通过：当真实模型返回当前目录外的`tradeOptions`、上一份Native Trade收据明确无合格工具、且当前唯一动作是`tradeCancel`时，Host拒绝命令并把精确的原生取消恢复步骤写入下一次模型提示，不替模型执行。

`TestResults/20261016-163619`无游戏FreeLLMAPI Provider冒烟固定`qwen2.5-vl-72b`，实际路由`ovh/Qwen2.5-VL-72B-Instruct`，JSON Schema输出完成目标分类（416输入/28输出token，0 Native命令）。这是选定下一真实模型路由的单次健康证据，不构成长程能力验收。

`TestResults/20261016-192233`在提交`38a3bb8`后重跑真实W7-K纵切片：Preflight/Build/Smoke/AgentHostPackage均通过；模型以FreeLLMAPI配置的`nvidiallama-3.2-11b-vision`成功分类并执行`talkToSettlementHero`。原生对话当前仍是首次见面提问，3个自我介绍选项可点，Quest尚未接受；随后实际FreeLLMAPI路由`custom/nvidia/llama-3.2-11b-vision`返回HTTP502，2次成功回复/1 Native动作、3,615输入/54输出token、CampaignDay未推进。录像完整后已留contact/timeline并删除MP4，源fixture、派生存档、游戏进程和CLI session清理均通过。该Provider失败发生在进入Quest选项之前，没有验证空市场恢复提示；不得把它记为模型选择错误或Native动作失败。

`TestResults/20261016-194222`的单次FreeLLMAPI `auto`重跑中，Mistral Small完成目标分类、NVIDIA Llama完成Native头人对话，但第三次请求返回HTTP429；2次模型回复/1 Native动作，Quest尚未接受，完整Fixture/进程/session清理通过。此为动态路由Provider中断。

固定FreeLLMAPI `mistral-small-3.2-24b`的`TestResults/20261016-195123`在30分钟Harness时限内完成25次模型回复/26个决策/20个Native动作，共91,787输入/679输出token。所有Provider请求均成功，约1,744秒耗在模型往返；没有因路由/HTTP错误停止。实际完成Quest接受、Journal读取、萨哥特Trade无货后由模型调用`tradeCancel`、离开后通过Native地图目标和Move自然抵达另一Town；CampaignDay 91077.635→91078.588。第二个市场town_V6也无工具，模型在当前仅允许`tradeCancel`时尝试`observeAgain`；Host以通用控制拒绝后，模型没有足够剩余时间完成恢复/采购，30分钟上限以`TaskCanceledException`终止。任务未采购/交付；源档、派生档、游戏与CLI session清理通过，视频索引后删除。

W7-K任务时限由1800延至3600秒后，真实FreeLLMAPI `auto:reliable`收据`TestResults/20261017-035504`在3602秒时达到loop Deadline：81次模型决策/Provider路由、63个Native动作、282,346输入/8,327输出token，实际路过/探查多个安全Town并仍在前往Town的Native move中；
无HTTP/Provider故障、源档未变、Host/Game/session清理通过，Quest未采购/交付。
原因是本任务的自然市场搜索样本耗时超过一小时，不是代码崩溃或“目标永远在同一Town”的旧循环。
已把`Test-AgentLiveModelLoop`、MCM父循环请求、AgentHost父/子循环统一提高到最多160次决策、7200秒总墙钟上限；
单次Provider请求仍限制360秒，Stop/取消仍有效，普通Move/等待没有加入显式时钟动作。
`TestResults/20261017-034957`AgentHostPackage此前已通过Safe Passage accepted→`dialogueContinue`合同回归，但2小时预算对真实Quest是否足够仍未判定。

`TestResults/20261016-220612`在Bannerlord启动和模型调用前由FreeLLMAPI配置预检阻止，因本机`/v1/models?available=true`不列`auto:reliable`。对照FreeLLMAPI官方路由文档发现，这是其内置策略别名，不是模型目录项；真正失效的是Harness先按目录做空检查。修正`Get-FreeLLMAPIModelExecutionStatus`并补纯回归，显式接受官方文档中的auto策略别名、继续要求用户profile名出现在目录；`auto:reliable`单测通过，拼写错误profile仍`not-listed`。该结果0模型调用、0Native动作，不能当作Provider或游戏故障，也未验证该策略的实际上游稳定性。

`TestResults/20261016-221920`显示同一配置还有第二处Harness误拒绝：在修正首个路由状态helper后，`Test-AgentLiveModelLoop.ps1`仍用字符串精确匹配`/v1/models?available=true`模型行，因而启动前再次拒绝`auto:reliable`，0模型调用/0Native动作。现改用router-aware状态函数完成预检，并保持未知profile拒绝；需要重新运行Docs和真实场景验证全路径。

之后`TestResults/20261016-223939`通过PowerShell门禁但在MCM Host自身model-list健康检查被同一问题拦截（modelId `auto:reliable`不作为普通模型行返回）。C# Provider现仅对FreeLLMAPI endpoint认可官方内置auto策略，并保留对未知profile的catalog fail-fast；新增stub HTTP合同测试覆盖策略行不存在时允许、拼错profile时拒绝，真实模型请求为0。`TestResults/20261017-012359`的Preflight、Build和AgentHostPackage三阶段通过，C# Provider合同回归完成验证；未调用外部模型或发出Native命令。

该真实控制错误促使空市场恢复条件覆盖`provider-action-unavailable`与`provider-control-unavailable`两种拒绝；仅当上一份成功Native`tradeOptions`后Journal仍显示有未交付工具，且唯一当前动作严格等于`tradeCancel`时，提示模型取消而非重复查询/等待；若剩余需求为0则不误导取消去找货。`TestResults/20261016-205258`的AgentHostPackage Provider自检通过，覆盖两类拒绝、任务剩余数量门控与Native零副作用；该最新控制提示还没有真实模型复测。

Harness启动边界核验（`TestResults/20261016-061057`与`061235`）：前次Detached完整阶段在Smoke冷启动Steam时被“Unable to initialize Steam API”弹窗挡住，Module/Lifecycle未加载，不是任务代码崩溃；
保留已有Steam进程后第二次Smoke正常加载Chronicle assembly和Campaign lifecycle，Harness还自动确认“mod change detected / deleting shader cache”提示，但普通`Smoke`的45秒启动门限在GameStart前超时（`CrashDetected=false`、`ProcessExitedUnexpectedly=false`、没有正式存档修改）。
W7-K完整阶段配置240秒Smoke预算，不等于上述45秒单独Phase；
下一次完整阶段应在当前Steam会话下验证这条启动链，而不是用单独Smoke超时判定失败。
2026-11-03 `TestResults/20261103-051917`复现了同类失败：Harness只等WebHelper稳定5秒，Steam日志直到05:19:47才记为`Logged On`，Bannerlord已在05:19:48报“Unable to initialize Steam API”，Chronicle未加载、无Campaign/存档改动。
Harness源码已增加对Steam `connection_log.txt`最新登录状态的检查；
冷启动要求登录事件晚于本次Steam进程启动，Smoke收据记登录时间。
固定回归覆盖未登录、登录后、退出登录和旧登录时间；
Steam前置检查通过，修复后实机Smoke仍待验证。

同一真实运行的时序审计发现：FreeLLMAPI已命中OVH后的45秒请求间隔等待原先使用Campaign循环令牌，而非单次模型请求deadline；因此在429/502重试路径上，速率等待可能延长360秒模型请求上限。现已让该等待遵守Provider请求deadline，并新增`freellmapi-rate-window-wait-respects-per-request-deadline`回归，验证deadline到期后不再等满45秒且不发出第二次请求。本轮`TestResults/20261016-015916`的AgentHostPackage通过，Provider合同场景98项全过，模型调用和Native命令均为0；Quest端到端仍未通过。

W7-K真实收据完整性修正：`AgentHostCampaignLoop`完成目标分类后会把执行权交给`AgentHostVillageToolsQuestLoop`；此前子loop终态只返回自己的trace/providerRouteHistory，丢失了父loop第一轮分类调用及其token/路由。现将父级trace、实际路由与token数传入并继续累计，决策编号按全局序号，避免真实模型每轮耗时/token/route证据不完整。`TestResults/20261016-063752`自包含AgentHostPackage通过（Provider 101、Campaign 12、共享决策循环2项，模型调用/Native命令为0），新增回归覆盖分类路由与统计跨loop保留。当前真实Model smoke分类已实测成功，但Quest接受/购买/交付仍未完成。

W7-K真实闭环返回路线断点与修复（2026-10-17）：`TestResults/20261016-232129`真实`auto:reliable`运行确实接受Quest、在`town_V6`通过Native Trade购入工具并读到Journal；
随后55次模型决策/47个Native动作后仍停在`town_V6`，Quest仍活动、29日剩余。
逐轮trace显示模型不断在同一Town执行`mapSettlementTargets → move town_V6 → menuSelect离开 → mapSettlementTargets`。
这不是原版地图移动失效：Host在“工具数量满足”后仍只允许Town目标，已把采购目标类型当成永恒动作白名单；
同时`tradeConfirm`清空Journal缓存后又未强制读取新的任务日志。
Host现根据Native `questDetails`进度区分路线：欠工具时仅选择安全Town，Native Trade提交后先强制重新读取Journal；
确认欠数归零后，`mapSettlementTargets`回执/动作目录/`move`解析器统一仅允许接取任务时从当前Native村庄状态记录的原始Quest-giver Village。
来源村庄未观测到时安全失败，不从所有村庄中猜选；
没有改原版移动、任务或时钟行为，也未注入世界状态。
`TestResults/20261017-014316`的Preflight、Build、AgentHostPackage通过；
新增自检覆盖“采购期仅Town”“进度满足后只回原村”“未知来源不猜测”及“交易提交后先读新Journal”。
该收据不调用外部模型或Native命令；
真实FreeLLMAPI闭环重跑待进行，Quest完成尚未证实。

`TestResults/20261017-014847`真实`auto:reliable`复验确认前述返回路由修复确实在实机生效：模型从蓝色委托自然接取、在Town通过Native Trade买入1件工具、Trade提交后重读Journal，读取交付前Inventory基线，随后仅移动回原`village_V1_1`并经QuickConversation交付；
Native活动Quest由1变0。
75次决策、58个Native动作、74条真实路由记录，输入/输出265,846/5,299 tokens；
CampaignDay 91077.634→91084.115，使用真实FreeLLMAPI路由且未观察到Provider失败。
最终验收仍失败关闭：交付后模型推进了“谢谢你”对话，但Host的动作目录因Quest蓝标消失而为空，没能重新打开Native MainHero Inventory；
因此工具精确消耗和`73 flax`奖励净差未核实，`inventoryVerifiedAfterTurnIn=false`，不能算任务通过。
当前修复是在已记录交付前基线的前提下，即使活动Quest和蓝标已消失，也允许原版`inventoryOpen`→Inventory VM读取；
随后仍须核对精确物品差值才开放`done`。
该失败为Host后验入口门禁遗漏，不是NPC交付/FreeLLMAPI失败；
`TestResults/20261017-025554`Preflight、Build、AgentHostPackage通过。
更新后的真实模型复验待进行。

W7-K第二次真实验收在路上触发BanditFaction遭遇（`TestResults/20261017-025918`）：45次决策/36个Native动作、153,346/4,800 tokens后，FreeLLMAPI模型走完原版Safe Passage的Auto Balance与Offer；
Native Offer回执明确`accepted=true`、付款后金币904→767且无战斗。
失败画面显示提示条“对方接受到提案！
”和金色“点击继续”，遭遇仍是`encounter_meeting`，最后一句也仍在对话框。
Host此前在任意`barterOffer`/`barterCancel`后直接给空动作目录，因此这不是上游模型/网络失败，也不是任务移动失效，而是漏掉成交后原版对话关闭步骤。
现在只在当前遭遇身份不变、Native Offer回执接受、没有可点击选项且尚未用过一次Continue时开放`dialogueContinue`；
再次观察后若遭遇仍活跃即停止，不重复收费或切入战斗。
`TestResults/20261017-034957`Preflight/Build/AgentHostPackage通过，自检覆盖接受结果后的Continue；
仍未用更新后真实模型验证遭遇关闭和继续Quest。

首次 Safe Passage Continue 自检只覆盖Host动作排序。真实截图`TestResults/20261017-025918/AgentHostCampaignRun-01/LiveModelEngine-failure.bmp`证实 Offer accepted 后界面仍显示`encounter_meeting`、成功提示和“点击继续”，Native回执也显示accepted/Gold差，但不能证明继续后遭遇退出。正式自检现让Native Fake在Offer后保持Encounter与空选项/结果对白，仅在接到一次`dialogueContinue`后清除；`TestResults/20261017-034957`AgentHostPackage通过且动作顺序锁定，FreeLLMAPI真实复验还待进行。

`TestResults/20261017-161513`是一次未进入模型/Native循环的前置清理失败，不是Quest运行结果：Preflight、Build、Smoke、AgentHostPackage均通过；真实阶段发现旧CLI `session.json`记录PID 38824，但该PID与所有Bannerlord进程已退出，另有同一轮`ChronicleW7K-1d8fca53a4c749ba95eb064d2887df17.sav`临时派生档残留。通过Agent-Cli原生`stop`恢复/清除CLI会话和测试EngineConfig备份；新增评测脚本cleanup-only恢复入口，只认`ChronicleW7K-`前缀、验证Game Saves完整路径，且要求无Bannerlord和CLI session后才删派生档。精确该档已删除；Build/Docs相关检查通过（`TestResults/20261017-162743`）。没有改正式存档、没有外部模型调用或Native游戏动作。下一次重跑可直接检查真实Quest路径，不会被这份旧session抢先挡住。

`TestResults/20261017-163357`启动FreeLLMAPI `auto:reliable`真实Campaign循环：Preflight/Build/Smoke/AgentHostPackage通过，Native入口确实观察到卡利奥克头人的可见蓝色工具Issue标记，并完成32个原生协议读/写事件；CampaignDay停在91077.634，活动Quest一直为0。可见对话进入任务说明，Native Offer屏幕曾显示“我觉得能亲自处理这件事”可点；随后又回到该Notable的`hero_give_issue`对话，Quest仍未启动。由于当时Harness只在完整子循环结束时写`LiveModelLoopResult.json`，中途终止后没有保留模型实际选择的OptionId，故目前能证明无Quest接受，不能归因是模型拒绝、Native选项后果异常或其它中断原因。Windows Application日志没有该时间窗的Bannerlord崩溃记录，但缺少Harness终态和原生失败帧，终止原因保持未知，不伪报为游戏崩溃或模型成功。

该轮原始窗口录像(约126MiB)已缩为64帧均匀联系表并删除原片；
捕获开始画面及32条Native协议事件仍保留。
初次手工恢复的事件相对时间误把本地时区当作UTC，生成的动作关键帧位置不可信；
随后把索引改为明确的“capture-start画面对齐、Native事件时间另存、动作画面不宣称对齐”，并通过响应文件UTC修改时间重建实际0–642.8秒原生事件顺序。
该收据只能证明持续处于村庄对话/地图过程中与Native当前回执，不含模型决策参数。
为了使下一轮即使被外部中断仍能说明选择原因，Host现在在FreeLLMAPI每次成功回复后增量追加受限的`AgentHostProgress.jsonl`：记录具体动作/OptionId、实际服务商路由、token及当时玩家可见状态摘要，不写prompt、原始回答或rationale，仅在Harness `visual-capture`目录启用并限16MiB。
`AgentHostPackage`自检覆盖该trace记录/非Harness关闭分支并于`TestResults/20261017-184917`通过；
Docs于`20261017-184530`通过。
评测脚本亦会只在确认Bannerlord/PID退出、会话记录属于`ChronicleW7K-`且精确路径位于Game Saves时，自动按原CLI恢复并清理遗留派生档；
正式存档名、活跃会话一律安全拒绝。
下一步以已推送版本重新进行FreeLLMAPI真实Quest纵切片，先核对增量trace中的实际选项及原生结果，再判断是否需要修Prompt或Native适配。

`TestResults/20261017-191010`的新版本真实FreeLLMAPI循环完整走到了实际交付和库存核验：52个模型决策/46个Native动作，181,252输入/5,480输出token，52次Provider路由；
任务由蓝色Issue入口原版接受(`issue_64_quest` 0→1)，模型在萨哥特无货后取消交易并到奥斯蒂港购买1件`tools`(原版交易提交，Gold 777→189)，遇BanditFaction时走原版Safe Passage，Offer真实被接受、Gold 920→785、`timeControlMode=Stop`且未战斗；
通过用户确认的原生“点击继续”后回到Map继续Quest。
原版Journal在买货后进度0→1/1；
模型回到卡利奥克并沿原版头人对话提交工具，Quest由1变0。
交付前MainHero Inventory为`tools=1, flax=0`，交付后为`tools=0, flax=73`，与Journal的1件工具/73亚麻报酬完全吻合，Gold交付前后均189。
CampaignDay 91077.634→91079.023均由自然旅行推进，未调用显式时钟动作；
正式源fixture hash不变，Host/游戏/session已停止，录像覆盖100%且原片按索引删除。

本次整体Evaluation仍返回失败，但不再是模型、Provider、移动、Native Offer、Quest提交或物品后验失败：`AgentHostVillageToolsQuestLoop`的最终观察明确`questWasObservedActive=true`、`inventoryVerifiedAfterTurnIn=true`、Quest已关闭、MapState并返回任务人所在`village`菜单；
Host `BuildControlCatalog`却把任何非空Settlement menu都当作不允许`done`的上下文，于是动作/控制目录为空并误报`quest-not-observable-or-verification-incomplete`。
代码修正为无对话且Native后置条件已证实时，即使停在任务聚落菜单也开放终止控制；
MapState仍不满足任务/库存条件或仍有对话时照常拒绝。
`AgentHostVillageToolsQuestPolicy`自检新增这一菜单场景，要求AgentHostPackage/Docs再过后，以原FreeLLMAPI真实路径复验整条闭环；
旧运行的源码提交为`e4ecda8`，不能当作修复后通过。

最终真实复验`TestResults/20261017-202926`在推送提交`e390cac`通过：43次模型决策与FreeLLMAPI路由(实际请求依次命中Mistral Small、Qwen2.5-VL、Qwen3.8、Qwen3.5、gpt-oss-120b、Mistral-Nemo等已配置OVH免费端点)，37个完成的Native动作，156,691/2,812输入/输出Token。
蓝色工具标记自然可见，Quest接受、Journal读取、市场搜索、`town_V6`Native Trade购入并提交1件`tools`、返回原Quest-giver、Native对话交付均由真实模型决策完成；
Quest 1→0，MainHero Inventory精确`tools 1→0`与`flax 0→73`。
日志给出的工具交易Native净价588金币，故事段从Gold 912降至324；
交付前后金币324未变。
四项验收层包括自然路径、实际FreeLLMAPI路由、准确Native后置、显式clock action数0、seed hash不变、Host/游戏/session清理及100%画面覆盖，全数通过。
`AgentHostProgress.jsonl`保存了43条逐决策的玩家可见摘要/OptionId/路由/token，不含原始prompt/回答；
源MP4已删除且关键帧索引保留。
`AgentHostCampaignLoopEvaluation`由Harness直接启动Campaign Host以稳定隔离模型循环；
游戏内注册MCM Start/Stop另由依赖#119通过生命周期验证。
本卡只完成一条VillageNeedsTools纵切片，并不构成Epic #18的StoryMode四项“Establish Your Clan”目标或全Campaign自主通过。

修复后复验`TestResults/20261017-202926`基于推送提交`e390cac`通过W7-K验收。
真实FreeLLMAPI `auto:reliable`完成43次模型决策/Provider路由、37个Native动作，156,691输入/2,812输出Token；
实际服务商为FreeLLMAPI可用的OVH Mistral Small、Qwen2.5-VL、Qwen3.8、Qwen3.5、gpt-oss-120b、Mistral-Nemo。
初始Village人物overlay自然暴露`CharacterObject_1691`蓝色“卡利奥克需要工具”标记，模型沿Native问候/说明/解决方案解释到最终可点击的`issue_offer_player_accept_quest`并成功接取。
它先在town_V1当前市场无货时通过Native tradeCancel退出，再按已观察的town_V6候选买入1件`tools`并提交Trade；
Journal从0/1变为1/1。
模型返回原Quest-giver Village，经Native quick conversation交付；
任务1→0。
主角Inventory交付前后精确为`tools 1→0`、`flax 0→73`，与原生Journal要求完全一致；
Gold由购入后324保持至交付后324。
最终模型在任务完成、库存精确核对后调用`done`，此时仍在`MapState`的Village菜单，证明上述终止门槛修复有效。

该次CampaignDay为91077.635→91079.022，只有地图旅行自然推进；显式advance/pause/resume/fastForward动作数0。Seed fixture哈希未变、临时`ChronicleW7K-`存档已删、Bannerlord/Host/CLI session均清理、录像覆盖率100%并移除原片，Host跟踪树为clean。运行记录与任务卡只证明这一个自然可见的VillageNeedsTools闭环；W7-K Campaign Host循环由Harness发起，注册MCM Start/Stop生命周期另由其已通过的依赖#119验证，Epic #18的完整玩家界面验收仍未完成。该证据足以关闭#123，下一工作项仍须按GitHub Project现有依赖与顺序推进，不能把一次Quest成功外推为完整战役自主能力。

W7-N `Establish Your Clan`目标规划切片已完成真实模型只读门禁（`TestResults/20261018-070853`，提交`b136e57`）：从原版StoryMode模块组的`save002`逐字节复制为`ChronicleW7N-*`，加载时仅在启动参数临时附加ChronicleFramework；
源SHA-256前后同为`5A1CBACF6A67202F68CF71CDDD56A2485A5E04E41A2BFB9DF7003EA8B337875F`。
FreeLLMAPI `auto:reliable`完成2次真实决策/Provider路由（OVH Mistral Small；
689/40与1080/30输入/输出tokens），先从Native当前Quest list选中精确的活动StoryMode目标，再经独立`questDetails`只读适配读取四个玩家可见Journal阶段；
当时Journal current/target为Gold 32/2000、Party 0/25、Renown 5/50、Companion 1/1，模型只选择未完成的Renown目标；
游戏动作0、Journal只读调用1，CampaignDay 91080.216保持、time mode Stop，Gold/Party/Renown/活动Quest集合不变且未声称Quest完成。
玩家确认：主线任务界面会为这四项目标分别显示当前进度和目标数值，包括藏身处人数；
这是玩家界面观察，不替代Native Journal/Quest判定证据。
该样本的直接Party/Gold/Renown/Companion live值刚好与Journal一致，不能推出所有状态都一致。
此后真实W7-O运行发现释放后Party roster=1而原Quest Journal仍显示Party current=0；
这是原版事件驱动缓存与实时 roster 的差异，源码确认Quest成功判定使用JournalLog缓存，Host必须以Journal current/target作为任务进度，只额外记录live差异而不能因此误判为错误或停住。
录像覆盖100%、源片已按索引删除、临时存档/游戏/Host/CLI均清理。
`AgentObserver.state.storyModeEstablishClanStatus`现按当前Campaign类型、Tutorial/MainStoryLine阶段、活动QuestManager与原版Old Quests `JournalLogEntry`区分非StoryMode、尚未激活、活动、历史完成、历史失败；
特殊StoryMode Quest历史保留期10000年，状态分类的6种输入组合有确定性回归。
若StoryMode教程已结束但当前Quest与历史Journal均缺失，明确返回unknown，不猜测已完成或失败。
W7-N完成的是“从原版Quest状态选一个下一项目标”的规划切片，不代表四目标执行、Quest完成或Epic #18长程门禁通过。

## 维护规则

### 2026-10-19 FreeLLMAPI/Host错误现场诊断与修复

用户确认允许在原版TrainingField跳过Tutorial后，将AI接管点设为首个稳定Campaign MapState；此边界只确定首轮验收，不表示AI已具备训练场Mission能力。

FreeLLMAPI路由错误已分成两类，不能统称“模型不可用”：

- **上游/传输失败**：`TestResults/20261019-122626`的真实请求返回HTTP 502，FallbackTrail为`custom/nvidia/llama-3.2-11b-vision key1=error`；同一请求的`freeapi.log`记为约3秒`socket hang up`，其后的Fallback显示唯一候选处于cooldown、没有上游尝试。期间Provider请求失败，无Host动作、无Native命令。日志中的Google、Kilo、OVH、AI Horde健康检查多次报告`ECONNRESET`或TLS断开，但仍写“status preserved as healthy”；因此`/v1/models`中的`ready`不是实时连通性证明。
- **可工作的同应用对照**：同一FreeLLMAPI `/v1`端点和统一key下，`TestResults/20261019-123127`的Mistral Small 3.2远端请求返回合法结构化分类（874输入/20输出tokens，实际路由`ovh/Mistral-Small-3.2-24B-Instruct-2506`）。通过本机7890代理对照测试，OVH `/v1/models`返回HTTP 200，Kilo TLS握手失败，Google连接超时。故现有证据不支持“AgentHost全部请求构造错误”或“统一key整体失效”；更符合分平台/时段的代理—上游连接不稳定。不能仅凭此区分代理链路与上游服务端，需以同一时刻实际响应继续判定。早期403/429与当前传输重置也应分别记录：它们可能是provider授权/限额与TCP/TLS连通性问题，并非同一根因。

同一save002临时副本诊断`TestResults/20261019-123338`以真实Mistral请求完成9个有效决策、4个Native动作，走出原版俘虏状态并返回自由Map，源存档未变、夹具和进程均清理；但在Gold子流程中，FreeLLMAPI日志显示上游请求成功（OVH、27,516输入/17输出），AgentHost因动作参数无法按JSON解析而拒绝，最终未开始售卖。它与稍后的`TestResults/20261019-131148`是不同故障：后者在第一个EYC分类成功后，下一次请求经OVH返回HTTP 502，0个Native动作，临时副本清理且画面证据完整。两个失败都不是EYC通关证据。

为让模型犯一次格式错误不至于直接终止子目标，`AgentHostProviderDecisionRecovery`现对“响应已到达但未通过当前Native动作/控制目录校验”的错误最多给两次受限修正反馈；只传错误码与当前目录，不回显原模型全文；每次此前提必须是`nativeActionSent=false`，因此不重放已执行的交易或移动。俘虏子流程用Fake Provider复现“错误的未列出observeAgain→明确目录反馈→原版resume成功”；Gold售卖子流程用Fake Provider复现“参数JSON无效→反馈→地图查询成功→之后HTTP故障仍保留查询回执”。`TestResults/20261019-130951`AgentHostPackage通过；`TestResults/20261019-131148`因FreeLLMAPI 502在Gold参数纠正分支之前失败，尚未真实模型验证该重试。

`TestResults/20261019-174846`验证了新的前置烟测：真实Mistral Small烟测通过（OVH，874/26 tokens）后才启动游戏；
真实模型完成EYC分类、选择Gold，并以Native `resume`、`menu_captivity_end_wilderness_escape/mno_continue`及Native自由地图后验完成4个动作/8个决策，源档未变且临时游戏/存档/session清理。
之后Provider经OVH发生socket/TLS重置，因Native路由cooldown在约22分钟后以`provider-http-error`终止，Gold未出售、Quest未完成。
对应FreeLLMAPI日志多个upstream reset与cooldown，不是模型API key或EYC分类错误。
进一步发现一次真实运行从环境显式传入90秒timeout，但`Test-AgentLiveModelLoop.ps1`的EYC分支又无条件设回360秒；
这确实是Harness操作问题，会让网络重试拖长。
代码现让显式`CHRONICLE_LLM_TIMEOUT_SECONDS`覆盖各场景默认、无显式值时才用场景默认，并将EYC实机阶段默认设为90秒；
helper在启动前验证5–360范围，Check-Docs防止硬编码回归。
`TestResults/20261019-183116`验证超时修复：同一Mistral无游戏烟测通过后启动客户端；
后续上游冷却/重试等待在Host总deadline 94秒时以`provider-timeout`结束，0个游戏动作，源档未变、游戏与session已清理、录像覆盖100%后移除原片。
这证实等待上限被传入实机Host，但不证明Gold参数修正或整项目标成功。
Provider烟测可以阻止启动前已知不可用的路由，但不能保证后续调用不掉线。
契约版本递增至7.241；
以上诊断运行不是自然新战役门禁。
`TestResults/20261019-184022`的`auto:reliable`无游戏烟测记录Google/Gemini 403“project has been denied access”，随后FreeLLMAPI回退到OVH Mistral并成功返回合法决策（874/33 tokens）；
这证明此具体拒绝来自上游平台权限，且FreeLLMAPI能在该次请求中回退，不证明后续路由持续健康。

`TestResults/20261019-184452`的Auto路由实机整合样本中，模型确实选择了当前Native安全城镇`town_ES3`；
Native `move`回执成功，后验显示`party.isMoving=true`且目标仍为`town_ES3`。
Host因读取规范化参数时把`settlementId`误写成`SettlementId`而丢失目标，错误终止Gold子流程。
代码已修为读取规范化键并补回归；
`TestResults/20261019-185739`AgentHostPackage通过。
随后`20261019-185937`Auto路由在大型地图目标查询后遇FreeLLMAPI 45秒Fallback预算耗尽、没有进入move；
`20261019-191115`Mistral无游戏预检命中cooldown，在Bannerlord启动前以provider-timeout失败、零Native动作。
先前`TestResults/20261019-184022`Auto无游戏烟测通过且实际回退到OVH，说明可发现替代路由，但不保证后续game loop稳定。
修复后的实机Move重测仍未通过provider前置/路由稳定门槛，故只可称Fake/Package链路通过，不可称Move问题已实机闭环。

`TestResults/20261019-221352`的`auto:noema-free`无游戏烟测实际路由到`custom/cohere/north-mini-code`并返回合法分类；FreeLLMAPI同时警告该上游报告服务模型ID为`nvidia/llama-3.2-11b-vision`，与路由ID不一致，响应格式虽正常，模型身份需谨慎标记。其后`TestResults/20261019-221715`完整EYC Harness在Smoke阶段因Steam WebHelper数量/稳定条件不满足而停止，Bannerlord没有启动；检查确认该次阶段顺序把Smoke放在Provider烟测前，因而未执行本可更早发现问题的无游戏模型检查。Harness阶段现调整为`Preflight→Build→AgentHostPackage→AgentHostProvider→Smoke→Campaign`，Docs静态门禁锁定此先后关系。这是测试效率/归因修复，不是游戏能力或Campaign动作证据。

阶段顺序修复后的`TestResults/20261019-223430`完整执行了`AgentHostProvider`烟测和Steam/Game Smoke后才进入实机Host。烟测实际路由到`custom/nvidia/nemotron-3-nano-omni-30b-a3b-reasoning`并成功返回，但随后第一条Campaign模型请求从`auto:noema-free`收到HTTP 429，错误摘要明确`retryAfter`无效/无界，FreeLLMAPI fallback log显示候选均因cooldown或不兼容response_format被跳过。因安全策略不进行无界等待，Host在Native决策前失败，0 Native动作；源副本未变、游戏/session清理、画面覆盖100%。这证实“smoke后端点仍可在游戏请求时限流”，并非仅烟测阶段顺序问题；模型请求/response的局部细节仍需后续free-provider路由稳定后再取证。

`TestResults/20261019-192515`在`mistral-small-3.2-24b`直连下再次验证 timeout 传播：Provider smoke通过、第一条真实EYC分类请求成功；随后的第二次请求在FreeLLMAPI等待OVH route cooldown/retry时触发`provider-timeout`（Host.Elapsed 96秒），没有发出Native动作，源存档不变且客户端/session/临时副本清理、录像覆盖100%。这证明新timeout确实快速止住长等待，不构成EYC目标执行或Move修复的实机验证；失败仍是FreeLLMAPI/上游暂时不可用。下一次能完成有效模型决策时，继续用现有收据确认move目标是否稳定保留及Gold子目标后续路由。

2026-10-20针对用户提出“错误可能是Harness操作造成”进行只读与单次受控验证：FreeLLMAPI loopback `ping=ok`、本地统一key授权目录读取成功（86条路由）、7890监听存在。
`20261019-223430`的`auto:noema-free`游戏请求收到429时，原始FreeLLMAPI日志对应FallbackLoop记录`no upstream tried`，候选因冷却或平台丢弃`response_format`而被跳过；
前序实际调用有跨NVIDIA/Cohere/Poolside/OVH的TLS断开和`socket hang up`。
同一日志把Google 403具体记为project access denied。
之后仅发出一次当前配置NVIDIA Llama路由的极小`json_object`请求，网关记为HTTP 200、60输入/6输出tokens；
请求已成功，但我临时输出器读取不存在的可选fallback响应头时抛出PowerShell异常，错误地把输出标成`transport-error`。
该异常属于Agent的诊断脚本，不是FreeLLMAPI响应；
以原始网关日志为准，没有重试模型请求。
随后`TestResults/20261020-022851`无游戏AgentHostProvider一次性真实烟测成功：Harness启动FreeLLMAPI并确认应用记录`socks5h://127.0.0.1:7890`，当前配置NVIDIA Llama路由实际收到严格`json_schema`请求并返回`custom/nvidia/llama-3.2-11b-vision`分类（873输入/50输出tokens、Native命令0）。
这证实同一条Host生产请求在当前连接条件下格式兼容且能执行，也说明重启后该路由可用；
但不反证之前发生的供应商/冷却失败，也不保证随后长程请求仍在线。
综合判断：那次EYC 429是FreeLLMAPI没有可执行候选时返回的路由耗尽状态，而不是已证实的Host请求构造错误；
更早的连接重置可能受代理/VPN到各上游的时段性连接影响，尚无法定位代理商还是上游服务。
先前反复测试及多余Smoke调用可能消耗免费候选/使其进入cooldown，完整EYC现已去掉重复Smoke；
继续避免重复烟测并按需单次诊断。

Gold售卖循环的Native地图目标原始回执可以含395个聚落，而安全动作目录只开放最多12个当前安全Town。Host现仅向模型请求传该12个候选组成的紧凑`previousActionReceipt`，完整原始Native回执仍保留于trace；动作权限与Campaign状态不变。Fake Provider回归用18个原始候选（15个安全Town、1个敌对Town、1个被围Town、1个村庄）验证模型请求和动作目录只含12个安全Town、trace保留18个目标，后续模拟HTTP失败也不重放Native查询。`TestResults/20261020-022517`Preflight、Build及AgentHostPackage通过：Provider合同167项、Campaign loop 13项，模型调用0、Native命令0、临时包清理。该Host上下文减量改动尚未经真实Campaign模型验证。

2026-10-20 EYC端到端诊断发现两处真实Host组合缺口并用同一未改动`save002`派生副本复现。
`TestResults/20261020-023155`真实模型经FreeLLMAPI严格JSON Schema成功分类`Establish Your Clan`并选声望，但Native观察已是`prisoner_wait`且`captivity.isCaptive=true`；
EYC父循环没有先调已有俘虏恢复器，直接把声望战斗子流程送入无可用战斗行动状态后以`no-safe-action`失败。
现父循环每周期都先核验真实Native俘虏状态；
若被俘则只调用既有俘虏恢复流程，要求它返回后重新读取并确认仍在原任务、MainHero已脱俘且处于可用MapState，然后再做新的Journal读取和目标选择。
恢复子流程新增“不代父循环再规划一次”返回方式，避免重复模型决策。
`AgentHostPackage`的Fake Native/Provider回归覆盖“俘虏→恢复→再选Gold→Native完成”顺序及无模型重复规划；
`TestResults/20261020-024156`通过，Provider合同167项、Campaign loop 13项，模型调用/Native命令0。

真实`auto:reliable`运行`TestResults/20261020-024826`进一步验证了新增恢复闭环：模型在自由地图状态下先发原版`resume`，自然被释后选择当前Native `mno_continue`；
Host后验确认已回自由Map，父级重新选Gold并读取安全城镇，模型发Native `move`到`town_ES3`。
此运行为7次真实模型决策、4条Native动作，实际路由包括OVH Qwen与Mistral；
没有完成Gold出售。
运行最后停于`gold-sale-encounter-out-of-scope`。
失败前后Native和Harness视频帧明确显示已到`town_ES3`，`menuId=town`、`encounteredPartyId=town_ES3`、`encounterActive=true`，画面是正常波罗斯城镇菜单而非敌方部队/战斗。
旧Gold guard把“与当前定居点同ID的Town菜单遭遇”当成敌对遭遇，故禁止了它自己必须进入的Trade入口。
现`IsActiveEncounter`把`battleSimulation`/普通encounter与`menuId=town && currentSettlementId==encounteredPartyId`区分；
仅后者可以通过当前启用Trade菜单进入市场，敌方Party encounter仍fail-closed。
新增Fake回归覆盖城镇允许、敌对部队仍拒绝；
`TestResults/20261020-025835`AgentHostPackage通过（Provider 171项、Campaign 13项；
模型调用0、Native命令0）。

修复后的实机复验尚未闭环：`TestResults/20261020-030004`的`auto:reliable`路由选到Qwen 2.5 VL并在第一条真实请求将目标分类为`unsupported`，决策数1、Native动作0；这发生在业务代码动作目录之前。`TestResults/20261020-030335`直连Mistral有效分类并再次完成原版俘虏恢复，但后续Gold决策前FreeLLMAPI报告OVH socket hang up，Host因唯一配置路由进入cooldown而在90秒请求deadline安全失败（累计决策3、Native恢复动作2、Campaign未变）。因此当前证据确认真实俘虏恢复工作，Town/hostile encounter区别只通过Fake包测试，下一次真实运行仍须重新验证Town菜单Trade；不能称Gold子目标或完整EYC通过。FreeLLMAPI路由状态不是实时可用性证明，失败的上游日志与有效Native动作/模型分类必须分别归因。

后续`TestResults/20261020-031213`在新的 Mistral 路由诊断中只留下三个有效模型决定：EYC目标分类、Native `resume`、Native `menu_captivity_end_wilderness_escape/mno_continue`；
可观察到 CampaignDay 91080.216→91082.894，表明该时间段Native世界自然推进。
随后运行没有 `summary.json` 或Host终态收据，视频文件未完成，不能判断俘虏后续结果、Gold执行或代码通过。
复核确认无Bannerlord/Host进程仍在；
通过既有Agent CLI停止/恢复流程清掉过期session，并仅清理Harness前缀`ChronicleW7P-89aa286cb6654072`副本。
源`save002.sav`清理前后SHA-256均为`5A1CBACF6A67202F68CF71CDDD56A2485A5E04E41A2BFB9DF7003EA8B337875F`，session和engine_config备份均已移除，正式源档未改。
这是一次未完成的实机运行，不视为通过或失败的业务结果。

最新`TestResults/20261021-134037`使用已提交代码`5de3535`、显式90秒单次Provider deadline和直连Mistral重复同一诊断：真实模型通过`json_object_compatibility`分类EYC，执行`resume`和当前Native `mno_continue`，现有俘虏恢复器完成并回到父循环；
之后新的Gold目标规划调用再次遇OVH `socket hang up`，FreeLLMAPI把单路由置入cooldown，Host在下一次有效决策前以`provider-timeout`失败。
Native动作2仅为俘虏恢复，Gold未开始；
Host记录4个模型决定计数（其中一次传输失败无可接受决策），总时长224.425秒。
RunHarness Preflight/Build/AgentHostPackage/Smoke通过，EYC未通过。
Clone `ChronicleW7P-e18d952fc8f74d14`及session均由Harness清理，Bannerlord进程为0，`save002.sav`前后SHA-256仍为上述相同值。
本次没有实测到修正后的Town菜单交易；
Town encounter 区分仍只有包内回归通过。

2026-10-21针对`TestResults/20261020-030004`中Qwen 2.5 VL将显式EYC长程目标误判unsupported的源证据（reason称多步自动目标“超出单一scope”，但Native exact EYC control已经列表化），Host分类器新增一次有界澄清：仅当请求文字明确为Establish Your Clan、Native当前列出该精确原版Quest、且尚未重判时，才在任何Native动作前提示“多步objective仍是单一受支持EYC高层目标”并重问一次；
别的unsupported任务仍立即终止，第二次仍unsupported也会fail-closed。
`TestResults/20261021-142509`的AgentHostPackage通过，Provider合同self-test包含目标文本/当前控件/重试次数门控及第二次分类无Native副作用。
`TestResults/20261021-143021`最新代码下`auto:reliable`真实运行分类通过、恢复俘虏（resume→当前mno_continue）；
随后向多供应商池请求新的目标规划时，多个上游TLS/socket断开或超时，FreeLLMAPI 45秒Fallback预算耗尽，Host按90秒请求deadline以provider-timeout安全结束，决策数3、恢复动作2、Gold未开始。
该运行未触发新的unsupported重判分支，故这里只能说Fake合同验证通过、真实重判仍未验证；
不能把路由失败归给分类逻辑。

`TestResults/20261021-142707`对Qwen 2.5 VL直连配置在FreeLLMAPI执行状态预检就得到`exhausted`，未发送推理请求、未打开Campaign副本，不能用来判断新的重判提示。`TestResults/20261021-140403`真实`auto:reliable`在多次上游TLS/socket失败后仍成功以Mistral分类EYC、再以Qwen执行Native `resume`，最后由Mistral选择Native `mno_continue`；其后的子目标规划同样在请求内遇多上游断连，90秒deadline前未产生有效决策。重判实现已编译并由`TestResults/20261021-142509`合同覆盖，但截至本记录，真实模型尚未产出一次`unsupported`后再成功EYC分类的样本。该Host提示修正保存在提交`999d363`中。FreeLLMAPI当前错误以“执行目录ready但路由无可用上游”区分，不能把没有有效模型输出的超时归为Mod成功或模型拒绝。

`TestResults/20261021-144939`在重判实现构建后，`auto:reliable`首个真实请求由NVIDIA Llama成功返回并分类为EYC；第二个真实请求时FreeLLMAPI顺序尝试了多家上游，日志记录跨平台TLS/socket断连、冷却或格式不兼容，最终`FallbackLoop routing exhausted (no upstream tried, candidates=81)`并向Host返回无Retry-After的HTTP429。Host有效决策1、Native动作0，故本次没有触发“unsupported重判”或Captivity行动；不证明该重判实现失效，也不证明EYC任何进展。Harness清理`ChronicleW7P-12b98703f3fa48ec`与session、Bannerlord进程0，`save002.sav`哈希保持不变。FreeLLMAPI其余候选目录`ready`不能抵消这份同一时刻的路由耗尽证据；该失败仍归因于请求时可用上游池耗尽，而不是把HTTP429假定成模型回答。

方法复盘：完整EYC流水线曾尝试额外Provider smoke（前文`20261019-223430`），但该调用成功后实际EYC请求仍立即遇HTTP 429；它未能预测下一次服务可用性，却消耗了一个免费模型调用。该实验已被撤回，当前完整EYC流水线不再并列执行Provider模型烟测；独立`AgentHostProvider`仍是手工/诊断阶段。当前EYC顺序为`Preflight→Build→AgentHostPackage→Smoke→AgentHostEstablishClanAutonomyEvaluation`，模型的首个真实调用直接分类实际StoryMode目标。该改动由`Check-Docs.ps1`锁定，以免把无游戏烟测当成产品能力证据或造成重复费用/配额消耗。

撤回重复Provider smoke后，`TestResults/20261019-232015`直接使用真实`qwen2.5-vl-72b`做EYC集成诊断：Preflight/Build/AgentHostPackage/Native Smoke通过并加载临时save002副本，但模型第一条真实EYC请求在FreeLLMAPI OVH cooldown/retry期间达到90秒Host deadline，返回`provider-timeout`。有效决策0、Native动作0、正式源档未变，临时副本/进程/session清理且引擎录像100%覆盖。此样本验证无重复调用的新顺序能准确暴露即时真实请求故障，却仍未触及Gold/Move动作链；provider `ready`与列表可见不能证明当前调用能通过。

- 本文维护技术目标、机制契约、领域架构、长期验收定义和未解事实；不保存项目工作项状态、域完成计数或测试通过快照。
- GitHub Project 是唯一工作项/依赖/状态入口；本地 `TestResults/latest.json` 只代表最近一次本机Harness运行，不代表任务完成或当前项目状态。
- 主线改变时更新本文并运行 `Set-ContextFocus.ps1 -Review` 刷新hash/复核期；ContextState只作为本文件和按需研究的路由器。
- 缺少前置时按GitHub原生依赖表示阻塞；领域事实和验收约束留在本文/Research，不复制进任务状态字段。

`TestResults/20261021-144939`加载了包含最新EYC分类重判代码的隔离`save002`副本。FreeLLMAPI第一次Mistral请求成功且分类为EYC，但下一次实际目标循环请求收到HTTP429；Host日志说明没有有界Retry-After，FreeLLMAPI原始Fallback日志显示多候选处于cooldown/不兼容，因而在第二次有效模型决策前安全终止（有效决策1、Native动作0）。源`save002.sav`前后SHA-256一致，临时`ChronicleW7P-12b98703f3fa48ec`副本/session清理，Bannerlord进程0。此运行验证新提交可构建、游戏可启动及失败清理，不验证Gold、交易、分类重判或EYC进展；无实时有效上游时不重复轰击路由。


`TestResults/20261021-151955`以直连`gpt-oss-20b`替代auto路由作对照；
FreeLLMAPI对`ovh/gpt-oss-20b`的第一次上游TLS握手在0.44秒失败，fallback总结仅有2个候选（该OVH路由冷却、另10个模型所属平台无启用/健康key），随后Host在bounded retry deadline退出，决策/Native动作均为0。
路由目录预检和本地`/api/ping`当时均成功，源save002哈希前后相同、临时副本/session被清理。
加上之前的Mistral、NVIDIA和auto路由故障，证据表明本次重点不是单一模型不理解prompt，而是本机FreeLLMAPI已配置的多条远端provider网络连接不稳定并造成候选冷却。
当前安装版本为0.16.4；
官方0.16.5/0.16.6更新说明是Windows premium激活网络栈与key“last worked”可见性，没有声称修复provider fallback连通性，故未把盲目升级当根因修复。
[FreeLLMAPI官方release notes](https://github.com/tashfeenahmed/freellmapi/releases)

2026-10-21的无密钥网络探针使用FreeLLMAPI已配置的SOCKS5H代理`127.0.0.1:7890`，只访问公开HTTP端点：GitHub返回HTTP 200、Google根API返回HTTP 404（均完成TLS/HTTP），NVIDIA模型API在Windows Schannel TLS阶段断开，Cohere则报证书吊销检查离线。
它说明该代理端口并非整体不可达，但不同上游域名/Windows证书链的实际连通性不一致；
curl/Schannel与FreeLLMAPI Node TLS不是同一客户端栈，因此不能据此定位是StarVPN代理、系统证书状态还是具体provider服务器。
FreeLLMAPI官方说明中，heuristic cooldown probe约每60秒扫描，并且仅在provider验证成功时提前清除cooldown；
该信息支持等待/观察可恢复窗口，不构成新的推理可用性证明。
[FreeLLMAPI cooldown & probe documentation](https://github.com/tashfeenahmed/freellmapi/blob/main/docs/en/architecture/02-quota-and-cooldown-engine.md)

同一分钟内对官方OVH `/v1/models`做协议对照：经`socks5h://127.0.0.1:7890`返回HTTP 200，经`http://127.0.0.1:7890`则Windows Schannel在TLS握手失败。7890监听进程已由只读Windows进程查询确认为`XingchenCore.exe`（星辰VPN核心）。故不同时间的curl结果不能作为“FreeLLMAPI代理协议设错”的证据，现有SOCKS5H配置与本次探测一致；provider health log仍在同一时段报告OVH Node请求断开。仅可判为各上游/客户端TLS路径有时段性差异，不能据此指认StarVPN配置错误或直接更改其协议。

2026-10-21继续核验FreeLLMAPI 0.16.4原生日志：Google Gemini多次返回`403 Your project has been denied access`，属于Google项目授权拒绝；
BlockRun custom曾明确返回免费容量耗尽429；
当日`auto:reliable`的一条请求先由Kilo Poolside路由返回429，再回退到AI Horde的Behemoth-X模型并返回`406 Model None not known`。
同一时段Host使用本机FreeLLMAPI `/v1`接口，`/api/ping`成功、带统一密钥读取到87个目录条目；
请求日志已显示进入Kilo和AI Horde上游，因此没有证据表明本次是Chronicle endpoint/API认证失败，但AI Horde的精确model映射来源仍未知。
该日志文件在2026-10-16至10-21记录580条代理请求（10-21为23条），日志不含调用方身份，不能把全部请求归给Harness；
不过反复真实测试很可能贡献了部分流量并放大免费额度/冷却压力。
今后诊断不再重复打`auto`链，先单个免费路由、单次小请求；
不要用`ready`状态代替真实推理证明。

2026-10-21后续真实模型诊断：`TestResults/20261021-175115`用单模型`gpt-oss-20b`探针成功经`ovh/gpt-oss-20b`返回` supported-village-tools-quest`（891输入/103输出tokens，Native命令0）；
这只证明一次远端分类可用。
随后EYC隔离切片`175453`在90秒请求期限下遇`Retry-After=85`，尚未等待即快速失败；
`175954`把期限提高到120秒后实际等待85.011秒并重试一次，但第二次仍未获得模型回答，FreeLLMAPI报`Retry-After=585`，Host按360秒上限立即安全终止。
两次EYC均0个有效模型决定/Native动作，源`save002.sav`哈希不变，临时副本、游戏进程和session清理成功，录像完整覆盖；
失败帧是战役地图上的通知/提示面板。
对应FreeLLMAPI日志在10:02和10:04记录两次`ovh/gpt-oss-20b` socket hang up，随后路由池将该模型置于cooldown。
与此同时，只读数据库确认代理启用、模式为forward、代理来源dashboard、地址`socks5h://127.0.0.1:7890`、无key级代理覆盖；
同一时段Windows curl经该SOCKS5H访问OVH与Kilo公开`/models`均HTTP 200。
故可排除“代理未设置/Host API认证错误”，但Node Provider TLS路径与Windows Schannel表现不同或具有间歇性，具体根因仍待定位，不把curl GET成功当作模型推理成功。
AI Horde公共文本模型目录当前没有日志所选`aphrodite/TheDrummer/Behemoth-X-123B-v2.1`（当前Behemoth项为不同名称/版本），支持此回退模型ID过时的判断，但其在FreeLLMAPI内部的映射来源尚未知；
不再重复调用`auto`链。

2026-10-21 FreeLLMAPI SOCKS传输A/B诊断（不修改安装应用）：FreeLLMAPI 0.16.4官方lockfile固定`socks-proxy-agent@10.0.0`，其SOCKS传输代码将`lookup: socksHostnameLookup`传给`https.request`；
应用本地DB确认代理开关已开、forward模式、dashboard来源为`socks5h://127.0.0.1:7890`且无key级覆盖。
[0.16.4 proxy.ts](https://github.com/tashfeenahmed/freellmapi/blob/v0.16.4/server/src/lib/proxy.ts) [0.16.4 package-lock](https://github.com/tashfeenahmed/freellmapi/blob/v0.16.4/package-lock.json)。
通过7890下载npm tarball并以registry SHA-512校验后，在同机Node 20.18.1、同一OVH URL对照：手工SOCKS5H→TLS GET为HTTP 200；
`socks-proxy-agent@8.0.4`不加自定义lookup为200、加callback `callback(null, hostname, 4)`为`ECONNRESET`；
`@10.0.0`加/不加callback均`ECONNRESET`；
`@10.1.0`不加callback为200、加callback又`ECONNRESET`。
Kilo TLS握手在这些代理Agent下可完成。
该A/B高置信指向FreeLLMAPI的SOCKS client/dependency/lookup组合，而非用户忘配7890或Chronicle endpoint/auth错误；
仍未在实际Electron进程替换依赖后复验，故不称为已修复。
FreeLLMAPI当前`main`源码仍传lookup callback且lockfile仍锁10.0.0；
v0.16.6 release notes没有该传输路径修复，盲目升级不解决已证实的代码形状问题。
[当前main proxy.ts](https://github.com/tashfeenahmed/freellmapi/blob/main/server/src/lib/proxy.ts) [v0.16.6 release notes](https://github.com/tashfeenahmed/freellmapi/releases)。
本轮未更改FreeLLMAPI安装文件/DB，也未启动第二个代理服务。
后续若要让真实Campaign路由稳定，需要FreeLLMAPI在`socks5h`上移除/调整该lookup override并更新依赖，或用户授权做可回滚的本地应用补丁；
在此之前不重复发自动回退模型请求。

2026-10-21 实机复核修订先前Node依赖A/B结论：FreeLLMAPI 0.16.4的SOCKS代码形状和`socks-proxy-agent@10.0.0`仍是待查线索，但外部Node A/B不足以归因Electron应用。
用户已授权后，我临时替换app.asar验证移除lookup并加入10.1.0对应的SOCKS事件行为：FreeLLMAPI启动、`/api/ping`成功，应用原生SOCKS探测到Kilo模型目录HTTP 200/2.922秒；
真实Host模型探针`TestResults/20261021-192550`仍由OVH请求在约3.1秒报`socket hang up`，FreeLLMAPI冷却后以HTTP 429结束，未产生有效决策或Native动作。
恢复原app.asar并核对原始SHA-256 `C0FFD46F35B1AB2A1F6B79B54AFC18B40D626718198C69E236199736E5E5D3EF`，原版成功重启；
同一原生SOCKS探测在未修改版本对Kilo也HTTP 200/2.008秒。
因此该候选补丁未证明改进，也未解释OVH推理断连，不保留。
FreeLLMAPI最终安装文件、数据库及SOCKS5H设置均原样；
该模型源站/额度冷却原因仍未判定，不再反复调用真实模型或改代理协议。

FreeLLMAPI模型路由现况（2026-10-21/22）：原版FreeLLMAPI的单请求`gpt-oss-20b→ovh/gpt-oss-20b`曾一次成功完成JSON Schema分类（`TestResults/20261021-194935`，891/160 tokens，Native 0）；
后续EYC测试多次遭OVH socket hang-up及冷却池429。
Kilo `north-mini-code`路由曾报告pool exhausted/Soonest reset约64,800秒且无上游尝试（`201348`）。
最近`TestResults/20261022-035531`从原版`save002`隔离副本重试EYC：首次OVH连接约3秒socket hang-up，85秒后重试再次断连，FreeLLMAPI返回Retry-After=585的冷却/耗尽错误；
0个有效模型决定或Native动作，最终画面录像568/568帧覆盖、源存档未变且进程/副本清理通过。
这再次确认`/v1/models`的`ready`不是实时推理可用证明；
原版FreeLLMAPI通用SOCKS探测可通，具体模型上游仍间歇不可用。
Host已实现按`/v1/models.supported_parameters`选择JSON Schema或工具调用的适配（见下段），Kilo策略尚待冷却解除后的真实模型验证；
不再重试OVH直连以免重复启动游戏和消耗配额。

最新隔离EYC模型整合运行`TestResults/20261022-034131`从`save002`逐字节副本开始，非自然新战役门禁。
真实`gpt-oss-20b→ovh/gpt-oss-20b`完成4个有效决策（5757/637输入/输出tokens）：识别EYC目标、在俘虏wait页按Native菜单启用`resume`、再选择原版`menu_captivity_end_prison_escape/mno_continue`，捕俘恢复子流程核验MainHero返回自由MapState后，Journal调度器选择未完成Gold目标。
原版time自然推进使CampaignDay 91080.216→91082.894，Gold仍32、Renown 5、Party 0；
后续Gold子流程请求遇OVH socket hang-up及FreeLLMAPI 429/Retry-After=85，在任何Gold Native动作前安全失败。
因此此次证明真实模型可把EYC识别→原版俘虏恢复→目标重规划串接，并未证明金币子目标完成或整个Quest完成。
6分左右连续视频100%覆盖/1826帧，Timeline已索引且MP4清理；
source save hash前后相同，临时副本和Session/游戏进程清理通过。
正式两个自然StoryMode新战役门禁仍未运行/通过。

2026-10-22 为FreeLLMAPI直接模型增加能力感知的结构化输出选择：在模型目录声明`response_format`时保留原严格JSON Schema；
若没有它但同时声明`tools`和`tool_choice`，Host改用单一强制`submit_chronicle_decision`函数格式并把arguments交给原有本地`NormalizeDecision`/当前动作目录验证，工具绝不被当作Native动作执行；
两类能力都缺失时在推理前安全拒绝。
FreeLLMAPI `auto`路由仍发送JSON Schema，以让路由器避开不兼容候选。
此选择遵循LangChain正式文档中ProviderStrategy优先、无原生结构化输出时使用ToolStrategy并校验输出的模式；
Kilo官方OpenAI-compatible Gateway文档确认`tool_choice`接受`required`。
[LangChain Structured output](https://docs.langchain.com/oss/python/langchain/structured-output) [Kilo Gateway API Reference](https://kilo.ai/docs/gateway/api-reference)。
本机FreeLLMAPI目录读取到`north-mini-code`有`tools/tool_choice`、无`response_format`，`thedrummer-behemoth-128b-v3-q4-k-m`无两者；
`TestResults/20261022-032333` AgentHostPackage通过（Provider合同178项，模型调用0、Native命令0），覆盖工具调用构造/解析、目录外动作拒绝和无兼容格式时的请求前失败。
Kilo路由池当前报告耗尽，故此新协议尚未由真实模型或游戏实测；
不能据此宣称EYC完成。

2026-10-21 20:35Z同一时段请求形态对照：Windows `curl` 经`socks5h://127.0.0.1:7890`访问OVH `/v1/models` GET返回HTTP 200/TLS约0.46秒；向同一主机发送一个极小、无密钥的JSON-Schema `/v1/chat/completions` POST则以curl exit 56（`server closed abruptly (missing close_notify)`）、HTTP 000结束。它说明推理POST故障不只出现在FreeLLMAPI Node包装器，但因GET与POST行为不同，仍不能判定是星辰SOCKS代理、OVH匿名推理入口还是两者交互；没有模型响应/可用量回执、没有修改代理或应用设置，也没有游戏动作。只凭公开`/models`成功不得宣称推理可用。

2026-10-21 20:35Z同一时段请求形态对照：Windows `curl` 经`socks5h://127.0.0.1:7890`访问OVH `/v1/models` GET返回HTTP 200/TLS约0.46秒；
向同一主机发送一个极小、无密钥的JSON-Schema `/v1/chat/completions` POST则以curl exit 56（`server closed abruptly (missing close_notify)`）、HTTP 000结束。
紧接着不带`response_format`的最小chat POST通过同一SOCKS5H返回HTTP 200、模型`gpt-oss-20b`；
这提示请求格式或相关上游/代理路径可能影响推理请求，但只是一组单次对照，不能推翻先前JSON-Schema成功样本，也不能确定责任在星辰代理、OVH还是具体格式。
未改应用/代理设置、未用该文本探针对游戏发Native动作；
下一条实测优先用Host现有的直接Kilo `north-mini-code` required-tool-call路径，待Kilo池冷却窗口自然恢复后再做。

2026-10-22当前用户配置路由的无游戏Host烟测（`TestResults/20261022-044617`）用于核查先前失败是否由Harness操作造成：配置读取为FreeLLMAPI `nvidiallama-3.2-11b-vision`，目录快照为`ready`，真实请求随即由该custom/NVIDIA路由返回HTTP 429，响应明确为“Free model capacity exhausted”，`Retry-After=90`，没有模型决策/token或Native命令。Host在有界截止时间内拒绝等待该90秒，不启动游戏；FreeLLMAPI同秒日志以相同路由记录容量错误。故这次失败可归因于该免费上游当时容量/限额，而不是游戏输入、Bannerlord启动或已执行动作；模型目录`ready`仍不足以保证下一次推理可用。由于只收到上游限流响应，不能据此彻底证明所有请求字段均适配，但此错误不是格式拒绝（没有400/422或format错误证据）。

同日继续对照时发现Provider smoke的默认输出预算确有Harness偏差：一次性Host入口的默认值为256 tokens，而游戏MCM profile默认1024；
`Test-AgentHostProvider.ps1`现仅在用户未显式配置时使用1024，并在结果回执记录有效额度，`Check-Docs.ps1`增加防回归检查。
修后真实配置模型再测：NVIDIA Llama路由曾由服务端实际交付`nvidia/nemotron-3-super-120b`而非所请求模型，在1024 tokens下仍等待到上游120秒超时；
临时选取的Nemotron 3.5 Lightning也实际交付`nvidia/nemotron-3.5-lightning-nim`并正好耗尽1024输出tokens，形成截断，均无Native命令。
此前可用的Mistral Nemo在一次OVH socket断连/冷却后成功回包（872/33 tokens），但把“完成当前可见村庄工具委托”误分为`supported-map-arrival`，所以Provider smoke失败。
结论需分开：256额度是已修正的Harness偏差；
模型身份漂移、120秒超时、输出截断和错误目标分类分别是当前远端响应证据，尚未证明由同一根因造成；
本轮没有启动游戏或执行Native动作，不据此宣布产品决策链通过。

把目标分类上下文改为中性描述后，同一路由Mistral Nemo的复验仍选择`unsupported`，理由误称`VillageNeedsToolsIssue`不受支持；
这说明去掉“地图到达”偏置本身不足以解决分类。
对照较早的同一Mistral Nemo Provider烟测`TestResults/20261016-030055`曾以420输入/20输出tokens正确识别同一中文村庄委托；
当时分类Prompt只列2个支持范围，现在已扩展为7个。
无法仅凭跨日期样本把错误归因于Prompt长度，但将全部7个场景同时塞入每次分类并无必要：Host现改为只按当前`allowedControls`动态附加对应范围说明，并为地图/村庄委托/建家任务增加中文语义例子；
离线Host合同要求说明范围与允许控制严格一致。
随后的`TestResults/20261022-051502`真实响应（448/39 tokens）仍把中文目标判为unsupported，理由称模型无法从goal-only observation确认“具体可见任务”。
这暴露另一个输入契约矛盾：分类本应只判断目标类型，当前Native任务/地点可用性由Host在分类后核实；
现已把这个边界写进共享Prompt，并在村庄范围说明“支持类型”不等于“当前已观察到Issue”。
offline package合同通过。
将该范围/可用性区别进一步加入Prompt后的Provider smoke `TestResults/20261022-051835`未取得模型决定：OVH返回HTTP429、Retry-After=75且不适配180秒以内剩余预算，因此没有Native动作，也没有得到该新Prompt的实模结果。
该提示修正仍未获实模验证，不代表分类已解决。

`TestResults/20261022-052725`窄Native PostBattle实机切片通过：在隔离的`AgentBridgeLifecycle`测试存档中，Native hostile looter encounter→`str_order_attack`→BattleSimulation→`battlePause`/`battleSkip`/`battleFinish`完整发生；
Native telemetry记录MainHero Renown 20.000→22.562（Contribution 1600，奖励2.562）。
之后Native自动进入PartyState/Loot，8名可转移俘虏全部加入MainParty，再经`partyScreenDone`进入InventoryState/Loot；
为验证界面/按钮，本夹具战后特意调用仅测试用`seedVisualLoot`放入9件可见物品（不代表自然掉落），`inventoryTakeAll`清空后Native返回Map。
战斗流程CampaignDay保持91077.379，源夹具未变、游戏进程已停止；
整段MP4完整索引为Contact Sheet/Timeline后删除，保留5张Native截图和事件序列。
这个结果确认当前1.4.8 Native坐镇战斗确实能产生Renown，且PostBattle两层原版清理顺序已可自动执行；
它不是LLM决策、自然战利品或EYC长程任务通过的证据。

`TestResults/20261022-053115`TradeTransactions窄Native测试通过：从Town原版Trade菜单取当前`olives` Goods报价，在TradeVM中先draft再用原版`tradeConfirm`提交，验证金币959→950买入1件后950→957卖回、玩家该商品1→0、市场库存165→166；Native交易金额为7，CampaignDay保持91077.401175且timeControl仍为Stop。测试还验证过期报价/错误库存侧/超预算草案在Native确认前拒绝并回滚；`AgentBridgeLifecycle.sav`源SHA-256前后相同，游戏进程已停止。它确认AI可用的原版交易事务能净增7第纳尔，但样例是已有人物/市场状态的单笔夹具，不证明自然EYC中拥有可卖商品、能持续到2000或真实模型会选对报价。

随后`TestResults/20261022-054303`用`mistral-nemo`在`save002`的逐字节EYC临时副本尝试完整父循环（不是自然新战役门禁）：真实模型正确识别原版EYC目标，并选择`resume`；
随后的Native观察显示Captivity `Stop→UnstoppablePlay`，CampaignDay从91080.216自然走到91083.454，期间Vanilla自动出现`menu_captivity_end_prison_escape`；
引擎截图可见原版“继续……”选项。
模型等待未作弊快进世界，但在该新Continuation选项需要下一次决定时，OVH `Mistral-Nemo-Instruct-2407`发生socket hang-up，FreeLLMAPI进入cooldown，Host按HTTP429/Retry-After75有界重试后安全失败（Retry 1次、等待85.004秒、无可用模型决定）。
因此该切片没有通过下一原版选项/释放、没有任何EYC子目标进展；
收据记录目标循环决策1、Native动作0、总耗时416.532秒（含真实Campaign等待）、源档hash不变、临时Clone/游戏/session均清理、失败画面/完整视觉覆盖保留且MP4已删除。
这里支持“分类与自动等待衔接到原版逃离菜单”的部分结论；
Native继续动作、完整自治与最后失败根因仍未判定为模型/上游不可用，不应称为EYC通过。

同日后续按最新分类契约复验Provider smoke：`TestResults/20261022-053525`实际模型`mistral-nemo→ovh/Mistral-Nemo-Instruct-2407`用496/33输入/输出tokens将中文“完成当前可见的村庄工具委托”正确分类为`supported-village-tools-quest`，返回`json_schema`，模型调用1、Native命令0。它验证的是当前Prompt可正确分类该目标类型，并不证明地图Host下发行动或任务完成；前一段`051835`的429记录仍解释了当时失败，但不再代表最新提示词未实测。

最新真实模型长循环切片`TestResults/20261022-054303`仍从隔离的既有EYC `save002`副本开始，不是自然新战役门禁。
Mistral Nemo先分类为`supported-establish-your-clan`，随后选择原版显式`resume`；
Native地图从`prisoner_wait`/Stop进入`UnstoppablePlay`并自然推进约3.238 Campaign days，随后出现原版`menu_captivity_end_prison_escape`（游戏截图显示“继续……”）。
在需要下一次决策选择该当前原版继续选项时，OVH再次socket hang-up、FreeLLMAPI把路由置cooldown并回429/Retry-After=75；
Host安全失败前没有成功释放或推进EYC子目标。
Gate收据显示模型行动决策1、Native objective actions 0、Gold32/Renown5/Party0，Clone removed、`save002` hash相同、Bannerlord/Host/session clean；
失败屏截图和Timeline保留，MP4已移除。
此轮证明真实模型分类→显式时间选择→Native自然等待→转入原版逃离继续菜单能够衔接，但最后一个Provider故障阻断选择；
它不证明Captivity通过、目标推进或原版Quest完成。

2026-10-22自然StoryMode同进程MCM Host首轮真实评测（`TestResults/20261022-163050`、`164200`、`173044`、`174157`、`175650`、`172047`）：测试经原版`StoryModeNewGame`、原版角色创建及玩家允许的兄长Skip/确认开始，无保存/回载；可见截图/视频覆盖训练场对话、Skip、确认、自然激活EYC后的首个MapState地点菜单。现有MCM Host Start确实可在这个自然Campaign/同一Bannerlord PID启动本轮自包含Win64 Host，读取当前EYC并向FreeLLMAPI发真实模型决策。已观察的有效决策包括`Mistral Small 3.2`/`Mistral Nemo`分类为EYC、选择未完成的Companion或Renown目标；**未执行任何Native目标动作，EYC四项目标未推进，Host/游戏正常清理且正式档不变**，不能把这一门禁切片称为AI游戏已跑通。

该评测发现并修正一个玩家入口/观察理解缺口：Tutorial Skip后首个MapState不是无面板的自由地图，而是`training_field_menu`；
原生状态同时标`encounterActive=true`，其`encounteredPartyId`与`currentSettlementId`同为`tutorial_training_field`，画面显示可用原版“离开”选项。
错误的`encounterActive`布尔判断使Companion子流程把训练场当作劫匪/战斗而中止（164200，Native动作0）。
共同状态判定`AgentHostCampaignStateFacts`现仅在当前Native地点菜单ID与地点ID匹配时将它归为location menu，真正遭遇仍保持fail-closed；
GoldSale/Recruitment/Companion/BattleSimulation各自只允许当前原版Leave菜单动作退出。
另一次模型在Renown路线下返回了`MenuId="MenuId"`的无效menuSelect提案（173044）：BattleSimulation原菜单Leave动作目录此前只列参数名，未枚举当前真实`MenuId`/enabled Leave `OptionId`；
现schema精确绑定可见菜单和可用退出选项，并由Package合同测试覆盖。

后续把`auto`路由临时换成只读模型目录中`execution_status=ready`且此前真实回复过的`mistral-nemo`，避免每个请求自动扇出到多家不稳定Provider；但同程第一次仍在需要BattleSimulation Native菜单决策时遭FreeLLMAPI该路由TLS/socket断连，Host以`provider-timeout`停止（175650；Native动作0）。自动路由运行的FreeLLMAPI日志亦显示多家socket hang-up及45秒fallback超时，故这是清楚的上游/传输失败收据，不是修复后菜单动作被真实模型拒绝的证据。`AgentHostPackage`在`TestResults/20261022-180417`已重新Build并通过共享状态/四个目标子流程的自检；真实模型尚未用一份成功返回的menuSelect再次实测该修复。下一次只在FreeLLMAPI有实际可用响应时重跑该单个自然起点切片，不重复provider smoke、不回退本地模型，也不注入动作。

`TestResults/20261022-181338`进一步做直连路由对照：MCM配置保持原样，Harness临时让同进程Host使用只读目录中`ready`的`gpt-oss-20b`，实际FreeLLMAPI返回一条EYC分类成功（921/138 tokens，`supported-establish-your-clan`）；
下一次同一路由请求约3秒`socket hang up`后由FreeLLMAPI返回HTTP429/Retry-After=85，Host的单请求90秒总Deadline判定该等待无法放进剩余期限并fail-closed。
结果为模型决定1、Native objective actions 0、无任务/资源变化，Campaign/Host/session/临时包均清理、自然存档未保存。
这个样本不是Quest/Host执行器失败，也没验证训练场Leave动作；
与`175650`的Mistral-Nemo“分类+选择Renown后第三请求TLS断开”并列，证据定位为当前上游路由不稳定。
测试专用模型覆盖不改MCM全局设置，避免默认`auto`的fallback fan-out；
目前最小真实状态只能推进到EYC分类，状态菜单后的首个Native动作等待后续可用Provider再实测。

同一阶段再用Harness生命周期临时指定的`gpt-oss-20b`做自然新StoryMode直连对照，`TestResults/20261022-181338`只收到一条真实模型分类（921输入/138输出tokens，route `ovh/gpt-oss-20b`，结果`supported-establish-your-clan`）。
第二次模型请求约3秒`socket hang up`，FreeLLMAPI随后向Host返回HTTP429/Retry-After=85；
单次90秒deadline判定退避装不进剩余时间而fail-closed，未进入目标规划或任何Native objective action；
Campaign/正式存档状态未变、Host/游戏/session/本轮唯一GUID包均清理。
模型目录`ready`仍非实时调用可用证明。
`AgentHostPackage`合同`TestResults/20261022-181136`已覆盖Native训练场地点Leave目录及精确参数枚举，Package自检通过；
直接模型覆盖仅属于本轮Harness，不更改MCM `auto`设置。
现在真实MCM Host已经能从自然首个MapState启动，实际只观察到EYC范围分类，没有目标后验/Native动作成功证据；
下一次待上游有可用响应时窄测同一入口，不重复打模型，也不把此切片称作门禁通过。

2026-10-22 训练场出口顺序校正：此前一次窄试验`TestResults/20261022-193820`在兄长对话尚未结束时过早模拟Native Leave Area，触发`MissionGauntletConversationView.OnConversationEndOneShot`空引用崩溃。
报告栈已保存；
根因是Harness输入时机，而非有证据指向原版正常玩家流程。
Harness现按可见的“点击继续”节奏每1.5秒推进一次原版对话，只有ConversationManager已结束且Mission仍留在训练场时才考虑Tab/Leave Area兜底。
修正后`TestResults/20261022-194410`通过：新建StoryMode、兄长Skip/确认、两次原生对话推进、EYC自然激活、首个`training_field_menu`上的原版Leave选项离开；
CampaignDay/Stop档位保持、无保存、录像覆盖与7张引擎截图有效、无崩溃、进程清理。
第二次`TestResults/20261022-195530`同样通过，并在结构化收据中明确记为`brother-dialogue-path-no-tab-fallback`。
两次成功样本都没有使用Tab兜底，所以训练场Tab分支仍未单独验证。
测试只证明跳过教程开局和该地点菜单的Native退出，不是AI/真实模型或EYC完成通过。

2026-10-22自然StoryMode真实Host复测`TestResults/20261022-200511`：新Campaign经兄长官方Skip、教程自然结束、EYC原版激活；同一PID的MCM Host启动并通过版本/Campaign连接。首个模型请求使用经先前实际请求确认的远端`gpt-oss-20b`，FreeLLMAPI最终路由`ovh`返回HTTP429/Retry-After=85秒，单请求90秒Deadline判断冷却不可容纳后安全停止。Host收据确认模型/输入/输出tokens均0、真实决定0、Native目标动作0；不应归因提示词或Host动作。自然StoryMode进程无崩溃、未保存、源/正式存档清单不变，Host/游戏/session/临时包清理；连续录像831/831帧并提取24关键帧后删除MP4。`/v1/models`的`ready`不等于上游当前可用；本轮不重试同一受限路线，不使用本地模型。门禁仍未推进任何EYC目标，也没有真实模型规划证据。

2026-10-22远端模型切片与Harness反馈改进：`TestResults/20261022-203216`、`205226` 使用FreeLLMAPI NVIDIA远端路由后，真实模型各成功两步：把目标分类为`supported-establish-your-clan`，随后选择当前未完成的`partySize`目标（合计约1.9k prompt tokens/135 completion tokens）；
但PartySize Native子流程未执行动作并返回通用失败。
`205226`暴露Lifecycle收据在序列化`objectiveRuns`时抛`SerializationException`，导致关键Native子流程原因丢失。
现将子流程终止原因/失败码/动作数/决策数以无自由文本的`objective-subflow-result`事件写进现有`AgentHostProgress.jsonl`，同时把顶层`decisions`映射为收据的`decisionCount`；
并把Campaign自动启动标记改为一次性，避免每帧重复日志。
Build、Docs与`AgentHostPackage`合同测试`TestResults/20261022-214809`通过，但尚未用一次成功的真实模型/子流程再次实测新版诊断收据。

后续服务商轮换与诊断修正：`TestResults/20261022-220746`显示Google `gemini-2.5-flash`虽在本机目录标`ready`，实际上游返回HTTP404 `model_not_found`；`TestResults/20261022-221321`和`222136`再次对NVIDIA路由得到429/Retry-After=85秒，均0模型tokens/0Native动作，`212742`的Poolside/OpenRouter也为429。`AgentHostProgress.jsonl`现在有无自由文本的`objective-subflow-result`条目，Lifecycle收据不再尝试把复杂`objectiveRuns`数组强制序列化，从而避免诊断器自身出错；`AgentHostPackage`合同测试通过。当前上游不可用/模型目录过时，未宣称任务推进。下次优先选择一个真实能回答的远端路由，在真实Game/Host任务中验证新收据并修正partySize child failure；不调用本地模型或无法审计的`auto`。

补充一次显式`free-router`远端路线测试`TestResults/20261022-232153`：FreeLLMAPI返回HTTP429/Retry-After=85秒，prompt/completion tokens=0，模型决定/Native动作均0。至此从一次现有NVIDIA真实成功（完成分类和PartySize选择）到随后的NVIDIA、Poolside/OpenRouter、Free Router限流与Google模型名失效，证据呈现为供应商/目录状态，而非可据此断言的模型规划质量。当前无可用真实远端响应，保持目标门禁未完成；等待FreeLLMAPI既有远端路由恢复或新增一条已由服务端确认的远端路由，不使用本机推理。

源码对比还确认真实模型选中`partySize`后，“objective-subflow-failed”缺少具体码的直接原因是招募子流程`BuildResult`接受`failure`与`failureCode`参数却没有写入结果JSON；这解释的是**诊断信息为何丢失**，并不等于已找到导致子流程停止的原始原因。现已补写字段，并用假Native非MapState场景验证必须返回`recruitment-map-unavailable`、不调用模型且不产生Native动作；另外Fake Native路线完整通过训练场`training_field_leave`→Town `recruitOptions`→Native招募→Journal目标。`TestResults/20261022-234200` Docs、`234305` Build与`234329` AgentHostPackage合同测试均通过。该新增路线仍是Host/Native adapter合同测试，不是Campaign实测；真实PartySize子流程终止码需在远端模型供应商恢复后用安全Host进度事件实测。

FreeLLMAPI官方目录将NVIDIA Llama 3.2 11B Vision和Poolside Laguna S 2.1分别列为NVIDIA与OpenRouter远端服务，可复核来源：[NVIDIA模型目录](https://freellmapi.co/free-nvidia-api) · [Poolside Laguna S 2.1](https://freellmapi.co/uk/model/poolside-laguna-s-2-1)。

2026-10-23本机FreeLLMAPI目录核验：通用`gpt-oss-20b`当前为`ready`，但已知真实调用曾被路由到OVH并受到429限制；
独立模型ID `openai-gpt-oss-20b` 当前为`needsKey/no_key`且不可用。
FreeLLMAPI产品页把此独立ID标为Groq提供的GPT-OSS 20B路线（[模型页](https://freellmapi.co/uk/model/gpt-oss-20b)）；
它不是本地推理，也不同于通用`gpt-oss-20b`。
即使该路线尚不可用，本机目录已声明其context_length为128000、supported_parameters包括`response_format`；
因此路由可用后Host应走既有JSON Schema结构化响应协议，而非tool-call回退。
Harness的自然StoryMode真实模型参数现允许显式选择该ID，避免测试意外落回OVH/自动多路由；
在Groq key添加并且目录确认此路由可用前，不请求该模型。
目录就绪仍不等于实时上游调用成功；
首个真实请求应在自然StoryMode Host循环内完成，而非另做一次模型烟测。

自然新战役模型切片`TestResults/20261023-001618`用固定NVIDIA远端ID完成原版StoryMode创建、兄长Tutorial Skip、EYC自然激活、首个MapState Host就绪；
5张Native开局截图不同，连续引擎录屏821/821帧，录像缩帧检查后删除，Bannerlord/Host/临时档清理且没有存档写入。
Native初始EYC为活动，MainHero 1000 Gold/20 Renown、MainParty 1/20。
Host真实首请求收到FreeLLMAPI HTTP429/Retry-After=85，`retryAfterFitsDeadline=false`；
本轮90秒单请求期限剩余预算不适合再等85秒重试，所以0有效模型决策、0模型token、0 Native目标动作，最后安全失败。
收据的`provider-http-error`及真实上游429定位为服务商容量/速率限制，不是Host/原版教程交互失败；
本轮没有评估模型决策质量或Native目标执行。
基于明确Retry-After证据，FreshStoryMode实测的Harness默认单请求期限已从90调整为120秒，与Host上限一致，使约85秒退避可容纳一次重试；
这不是循环拉长超时，超过剩余预算的退避仍会立即停止。
下一次待Groq专属路由加入后优先用自然EYC首请求验证，也会验证这个有界重试合同。

`TestResults/20261023-002830`在该120秒预算下复测：自然StoryMode skip/MapState/EYC激活、Host就绪、5个开局截图与1852/1852录像帧、Build/AgentHostPackage均通过；Bannerlord干净退出、无崩溃、未写入存档。NVIDIA真实请求先收到HTTP429/Retry-After=85，Host按FreeLLMAPI明确头部等待85006ms并实际发起一次重试；第二次响应的Retry-After=585无法装入剩余期限，按设计安全失败。总结果仍为0模型token/0决策/0 Native动作；已验证的是Harness有界重试行为，不是模型或EYC任务进度，持续失败根因仍是该免费上游当前限流/耗尽。

`TestResults/20261023-003908`的Poolside自然EYC调用也在首个请求遇429；Harness按Retry-After实际等待85011ms并重试一次，第二次仍收到429，余下Retry-After无法装入120秒期限。0模型Token/0决策/0动作，Game/Host干净退出、无崩溃/存档写入、录像1847/1847帧。此次仍是OpenRouter上游限流，不是动作协议失败。

`TestResults/20261023-004523`的Free Router自然StoryMode实测首轮终于得到有效模型响应：真实模型经`kilo/openrouter/free`返回`supported-establish-your-clan`分类，1602输入/277输出tokens。HostReady后该请求用了约100秒，120秒测试自动停止窗仅留下约20秒；在后续目标选择前触发`host-stop-requested`，所以0 Native动作/0 EYC进度。Skip、自然激活、开局视觉、Build/Package均通过，1847帧覆盖，游戏无崩溃/存档写入且进程清理。该失败是测试窗口过短，不是模型分类/Provider失败。为允许真实模型继续从分类到目标规划与首条Native动作，FreshStoryMode测试窗口现扩大为Host Ready后360秒、整轮外限600秒，单次请求仍120秒；这只扩大Harness有界诊断范围，不改变玩家MCM启动后的正常Agent寿命，也不等于完整Quest门禁通过。

`TestResults/20261023-005450`在扩窗后再次测free-router，模型首请求改为`provider-tool-call-missing`，没有决策/Token/Native动作；
之前该路由能成功给一次分类，但再次调用未返回必需工具调用，说明此动态free-router的工具协议一致性不足。
`TestResults/20261023-010053`换到支持JSON Schema的通用`gpt-oss-20b`后，FreeLLMAPI经`ovh/gpt-oss-20b`真实完成`supported-establish-your-clan`分类（921/149 tokens）；
随后第二个请求遇HTTP429/Retry-After=85，但在约50秒等待/调用后已不够120秒重试预算，0 Native动作。
新证据说明将Host窗口扩到360秒仍不够；
FreshStoryMode测试专用默认单请求期限现进一步调整为180秒，保留360秒总观察窗和600秒外限，让明确85秒退避有机会重试。
还需通过下一次自然EYC实测验证长窗下是否能完成目标选择及原版动作，不把分类成功计为游戏进展。

`TestResults/20261023-010655`用全新StoryMode与`gpt-oss-20b`检验扩大窗口：原版教程Skip及确认被选择，RGL最后记录`I called EndMission`；
持续引擎录像约4分钟处仍显示训练场项目列表和原版“按住Tab离开训练场”提示。
此轮未出现`fresh-storymode-e2e-ready`，也没有启动Host；
同时Harness缺少Skip后第一张MapState快照，因此不能仅以这个收据判定原版EYC未激活或训练场出口的确切Native状态。
**已证实的Harness问题**是Host启动门禁硬性等待EYC活动Quest，违反Issue #130“从首个稳定Campaign MapState接管”的边界；
下一步改为记录首个Skip后MapState并在那里启动真实Host。
若Native此时尚无EYC Quest，仅当当前Native状态明确是Tutorial已结束的`tutorial_training_field`/`training_field_menu`且`training_field_leave`确实启用时，允许模型从当前菜单选项中作一次原版`menuSelect`，随后重新读状态；
不满足这些精确条件就安全停止，不用Harness预设选项或时钟宏。
该区分经新自然实测复核后再收口。

`TestResults/20261023-015624`验证首MapState接管后，Native自然已激活EYC；
真实`gpt-oss-20b→ovh/gpt-oss-20b`完成目标分类（927/138 tokens）和目标选择（`gold`，1088/204 tokens），之后GoldSale在首个Native动作前以`gold-sale-free-map-required`停止。
源码差异定位为GoldSale入口的`IsFreeCampaignMap`仍把原版训练场地点菜单的`encounterActive=true`直接当敌对遭遇拒绝；
共享`AgentHostCampaignStateFacts`已经能以当前菜单/定居点身份区分真实地点菜单和敌队。
现将这个GoldSale前置检查改用共享事实分类，并在AgentHostPackage增加“training_field_menu 是合法Campaign Map入口而真实敌对encounter仍拒绝”的回归。
此次没有执行Native动作或推进Journal；
下一次同一自然起点应验证模型选择当前启用的`training_field_leave`后重新观察并继续Gold目标，而不是把模型目标选择误报成金币进展。
Skip后MapState/Quest激活状态由新的视频关键帧和Native快照同时记录；
在Quest未激活的变体中，第一地图模型接管与训练场Leave bootstrap也有单独的严格状态/选项门禁。

后续自然实测`TestResults/20261023-014459`验证新的第一MapState捕获：skip后首个MapState `menuId=training_field_menu`、settled截图通过，Native EYC Quest此时已经active，故未实际调用bootstrap菜单动作；
真实模型完成EYC scope分类（927/140 tokens，`ovh/gpt-oss-20b` JSON Schema），第二个目标规划请求遇OVH HTTP429。
Host先按85秒重试一次，随后又收到Retry-After=75；
这次约50秒的上游调用+85秒等待耗尽180秒单请求预算，未作Native动作。
无崩溃/存档写入、录像完整覆盖、进程清理。
为让下次请求有足够预算验证一个约50–100秒模型响应后再等85秒，本地FreshStoryMode单请求默认再从180增至300秒，仍受Host Ready后360秒和整轮600秒双上限约束。
下次需要获得模型目标选择与训练场菜单的原版`menuSelect`证据；
该回合当前尚未证明菜单bootstrap在自然运行中实际触发。

`TestResults/20261023-015624`在新的首MapState接管路径里，Host收到Native training-field menu和活动EYC；真实模型完成分类（927/138）与Gold目标选择（1088/204）。Gold子流程没有再以`gold-sale-free-map-required`提前中止，说明它已进入后续流程；但第三次远端请求没有在Host的360秒自动停止前返回，收据为`host-stop-requested`、累计0个Native动作。此样本证明初始菜单分类和目标调度，不证明离开训练场、售卖物品或Journal进度。按照这次实际约239秒的两次有效决策加一次未完成的下一请求，FreshStoryMode Harness专用Host窗口从360扩为600秒，单请求300秒、整个启动/清理外限900秒；这仍只是有限实测窗口，产品自身不启用这个自动停止值。

`TestResults/20261023-025858`用全新StoryMode和Mistral Nemo再次验证首MapState接管：真实模型完成EYC目标分类、选择Renown、从当前训练场菜单调用原版`training_field_leave`（1个Native动作）；附近无敌队，BattleSimulation依当前观察安全返回`no-safe-action`，父循环再选择Gold。Gold子流程在0动作下以`gold-sale-free-map-required`失败，FreshStoryMode总收据为4次决策、5279输入/151输出token，仍未推进任何Journal目标。引擎关键帧`TestResults/20261023-025858/Temp/TimelineFrames/036-menuSelect-MapState---after.jpg`显示离开训练场后的原版“通知”弹窗，只有一个“好”按钮。

原弹窗的精确Native类型并非未知：独立自然StoryMode原版菜单测试`TestResults/20261022-194410/Temp/FreshStoryMode.native-menu-leave.json`捕获到同一训练场退出后的PostAction状态：`context.inquiryOpen=true`、`supported=true`、`kind=YesNoInquiry`、标题“通知”、单个显示且启用的affirmative“好”、negative隐藏、`pauseGameActiveState=false`；
正文说明离开训练场后发现受伤者并收到与“涅雷采斯的愚行”有关的物件，EYC保持活动。
原测试结果log却输出InquiryOpen=false/Inquiry=null，因为FreshCampaignObserver的PostAction快照本来就是扁平`{..., context:...}`，汇总代码错误读取成`.state.context`；
该错误掩盖了已经保存的准确证据。
这是Harness报告路径错误，不是游戏/Native observer遗漏。
现在汇总改读`.context`，Docs静态检查防止回退；
尚未重跑该游戏阶段来生成修正后的新收据。
游戏/源存档未崩溃或写入，原收据进程清理通过。

针对该失配，AgentHost现在在任一EYC子流程失败且fresh Native状态明确显示当前Inquiry仍打开时（包括该子流程此前已执行动作的情况），读取当前可支持的Campaign Map `YesNoInquiry`，把真实标题/文案/可见且启用的按钮交给模型；
一回合只允许模型选择当前可见/启用的 affirmative/negative，Host隐藏并绑定Native一次性token，调用已存在的原版`respondInquiry` handler后重新观察。
若弹窗未关闭、转成另一种模态、当前Map/活动EYC状态不成立或模型选择无效，则安全失败；
只有确认已回到无模态、无遭遇且EYC仍active的MapState后，父循环才重新读取Journal并发起全新的父级模型规划，永不自动恢复/重放已经失败的子流程。
受限进度轨迹现另存当前modal类型/标题/截断文案/按钮可见性与时钟暂停标志，排除一次性token；
Host自检覆盖单按钮通知、隐藏token、隐藏选项拒绝、未知Inquiry类型关闭失败，以及此前已执行一动作后，弹窗回调成功并由新父级模型计划恢复、没有自动重放旧子流程。

`TestResults/20261023-032442`AgentHostPackage Build/ProviderContract SelfTest与打包通过（195个Host契约场景；
早期父循环测试覆盖失败子流程0动作时处理Inquiry再规划）。
随后发现只允许0动作失败会卡住“子流程先执行一动作、后被模态挡住”的同类恢复路径，因此父循环现可在任意子流程失败后检查fresh Native `inquiryOpen`；
仅当模型响应、Native handler完成、Map/EYC无模态状态重读确认后，父循环才请求新的规划决定，绝不自动重放旧子流程。
`TestResults/20261023-142313`AgentHostPackage Build/ProviderContract SelfTest与打包通过（195个场景），其中Fake集成样例模拟原子流程已经提交1个动作后弹出单按钮Inquiry，再由模型fake选择affirmative；
Host调用Native responder、重读EYC/Map、发起新的父模型计划后才二次调用目标执行器，完整动作计数3，且无隐式重放。
该结果仍是假Native/Fake Provider集成，不是FreeLLMAPI真实模型处理这条训练场通知的游戏内证据；
Gold或其它Journal目标仍无进展。

`TestResults/20261023-033645`重新运行`FreshStoryModeNativeMenuLeaveEvaluation`，确认报告提取修正真实生效：6张原版引擎帧/训练场Skip和Exit动作均通过，post-action汇总现在显示`InquiryOpenAfter=true`、标题“通知”、受支持`YesNoInquiry`、affirmative“好”可见且启用、negative不可见、`pauseGameActiveState=false`；
CampaignDay前后91077.374962、clock Stop、EYC仍active，源存档未写入、Bannerlord/BLSE进程清理通过。
原版快照保留其运行内token以支持精确Native回放，但简化summary只输出玩家可见文本和按钮，不复制一次性token。
`TestResults/20261023-035447`再次通过相同窄阶段，确认摘要继续报告InquiryOpenAfter=true且不含token字段。
两次测试都不调用模型，只验证原版可见状态和Harness提取，不等于真实模型已处理Inquiry。

`TestResults/20261023-040924`首次尝试模型外的真实Native Inquiry回调集成：从另一个全新StoryMode自然教程skip与原版training-field leave开始，在新观察到的活动单按钮`YesNoInquiry`上通过`Agent-Cli.ps1 respondInquiry`仅提交当前affirmative token。
**首次尝试因没有CLI session而安全失败**；
没有Native命令发送，session/命令文件保持清洁。
修正后`TestResults/20261023-041539`通过：原版`SingleQueryPopUpVM.ExecuteAffirmativeAction`回执完成，fresh MapState证实Inquiry关闭且仍是原版EYC活动任务，CampaignDay仍91077.375/clock Stop，整次期间无LLM调用、无正式存档写入、游戏进程/测试session/命令响应文件均清理。
结果仅验证Native Handler/CLI桥，不能计为真实模型动作或EYC目标进展；
下一次带可用FreeLLMAPI模型的Campaign评测应从真实弹窗让AgentHost自行选按钮，并验证父循环确实回到Gold目标。

`FreshStoryModeNativeInquiryResponseEvaluation`首次通过后，当前一项原版入口链已经由同一新战役串接证明：教程skip→自然EYC激活→Native training-field Leave→原版通知Inquiry→产品协议`respondInquiry`→Native affirmative callback→Inquiry关闭。Harness之所以首次因`No active Chronicle Agent session`在发送前失败，是CLI客户端要求的session文件与无AgentHost的原版Native集成测试不匹配；新阶段只在无活动/无现存session时CreateNew一个绑定当前Bannerlord PID的临时CLI桥session，用生产的同一`Agent-Cli.ps1`与Native Protocol调用，然后按PID精确清理，不启AgentHost、不请求LLM。测试记录已验证回调后Quest仍active、EYC仍active、时钟/日期不变。它验证桥接的可执行性，真实AI自主选择与父循环恢复仍未验证。

`TestResults/20261023-033959`以同一真实Mistral Nemo远端路由重跑FreshStoryMode Model Evaluation：官方新StoryMode/教程skip/EYC自然激活、稳定MapState Host接管与完整录像均通过；
Host第一条模型请求约211秒后以`provider-http-error`终止，0输入/输出tokens、0模型决策、0 Native动作，FreeLLMAPI receipt为HTTP 502、`lastSuccessfulRoute=ovh`、唯一fallback尝试`ovh/Mistral-Nemo-Instruct-2407 key1`在`json_schema`格式失败。
FreeLLMAPI随后目录把`mistral-nemo`标成`exhausted`。
这不是Agent对弹窗的拒绝或原生动作问题：请求没有返回到Host以生成决策，真实弹窗仍留在原版Inquiry状态；
不重放这次失败请求。
Campaign无崩溃/保存，Bannerlord/Host清理通过。
当前可继续先用另一个明确远端FreeLLMAPI模型做单次provider诊断；
目录`ready`仍不能视作上游已可用。

为先确认是否只有Nemo不可用，在不启动游戏的情况下各做一次受限`AgentHostProvider`真实远端诊断：`TestResults/20261023-034916`指定`gpt-oss-20b`、`20261023-035105`指定`gpt-oss-120b`，两次FreeLLMAPI都返回HTTP429/Retry-After=85，`lastSuccessfulRoute=ovh`；
0模型决策/0token/0Native命令。
FreeLLMAPI目录中gpt-oss-20b随后也变为`exhausted`，gpt-oss-120b虽仍标ready但这次真实请求同样限流。
再对独立`kilo-auto`做一次provider smoke（`TestResults/20261023-035715`），网关直接返回HTTP429、`freeLlmApiPoolExhausted=true`和RetryAfter 43200秒，仍0 tokens/0决策/0动作。
由此当前证据足以停止继续试打这些被实测限流的路由，而不是通过重复调用消耗上游配额：本轮被验证的多个“ready”远端别名实际落到OVH或耗尽的FreeLLMAPI池并返回502/429，真实LLM下一步应等待服务状态恢复或使用已在FreeLLMAPI添加的其它Provider key。
当前没有证据证明Groq key已添加，不能假定其路由可用。

FreeLLMAPI 官方 CLI 现已从 Electron Local Storage 的本地 dashboard session（仅进程内、未显示/持久化）完成只读`keys list`调用：提供商key状态为`custom`/`aihorde`/`ovh`/`kilo`/`google`，其中Groq未配置。`/api/models`安全元数据表有9个Groq模型行，其中GPT-OSS 20B/120B已注册但`keyCount=0`；本次实际尝试的模型即使目录标`ready`也返回限流。FreeLLMAPI AIHorde候选确认为35行但没有Tools能力；安装版Host的结构化输出预检不支持这类模型，不能假装它们可以驱动当前Agent，也未添加未验证的纯文本JSON绕过。

另有当前`custom`端点指向BlockRun，配置了Nemotron、Cohere North和Poolside等6个远端模型，均声明支持Tools。BlockRun官方模型目录把Nemotron 3.5 Lightning列在免费模型中；不过`TestResults/20261023-144206`真实FreeLLMAPI请求收到HTTP429/Retry-After=85，等待85秒后`144805`重测仍同样429，因此不再重复调用。该情况定位为BlockRun当前按IP/上游限流，而非本地模型或Host动作错误。[BlockRun官方免费/计费模型目录](https://blockrun.ai/docs/api-reference/models)

`TestResults/20261024-024213`首次从自然新建StoryMode运行真实模型Host接管，Preflight/Build/Smoke/AgentHostPackage、教程skip、EYC自然激活、连续录像、无存档写入与进程清理均通过。
`gpt-oss-20b→ovh/gpt-oss-20b`第一条EYC范围分类成功（923输入/144输出token）；
随后在原版“通知”弹窗前/弹窗处的下一决策请求，FreeLLMAPI本机日志记录OVH `socket hang up`（约3秒），随后FallbackLoop报告该路由cooldown且未再尝试上游；
Host按重试策略之后的请求仍遇同类断连，最终`provider-http-error`、共1条有效模型决策、0条Native动作。
该运行只确认真实模型理解了EYC目标类型，**没有**证明模型按按钮、抵达棕色龙旗卡片、提交家族名或完成BannerEditor。
33帧索引图显示地图“通知/好”弹窗停留；
本次没有触发棕色卡片。
游戏无崩溃/正式存档修改，录像3126/3126帧覆盖后已压缩为索引图并删除视频。
失败证据来自FreeLLMAPI app log中与同一时间窗/模型对应的OVH断连及路由冷却，归因在上游/代理调用链而非Native交互逻辑；
在该模型恢复前不重复同一路由。
用户已确认棕色卡片显示时地图时间与队伍移动停止，这和`PauseActiveState=true`契约一致。

换用`mistral-small-3.2-24b`的自然纵切`TestResults/20261024-025912`则是另一种失配：Preflight/Build/Smoke/Package及远端调用都通过，真实模型用两次有效决策分类EYC并选择Companion目标；
之后Host于0 Native动作以`provider-control-unavailable`终止，日志中模型第3次响应成功到达FreeLLMAPI但未写进有效决策trace，因此其具体返回控制值未知，不能凭错误码断言模型原因。
连续帧与Native开局快照确认玩家仍在`training_field_menu`、EYC已active、唯一合理的当前离开入口`training_field_leave`可用。
代码核对发现父循环仅在Quest未active时调用`AgentHostStoryModeBootstrapLoop`，而原版Skip可先激活EYC、同时仍停在训练场菜单；
于是模型被错误地放进Companion子流程处理一个开局Bootstrap。
另一个源代码事实是该Companion prompt允许输出`control=stop`，但当前allowedControls只有移动等待时才列`observeAgain`，Host只在列表中验证的control会通过；
这与`provider-control-unavailable`相符但不证明第3次究竟返回了哪个control。
修复方向：目标规划前，对精确training-field MapState无论EYC已active与否，都让模型通过专用Native menuSelect完成训练场Leave；
后验必须同时确认已离开训练场且原版EYC仍active。
随后再进入StoryMode姓名/旗帜设置和目标循环。
此轮未发生崩溃、存档写入或Native动作，不能算游戏逻辑通过。

按源码核对实现上述Bootstrap后，`TestResults/20261024-032743`真实Campaign的前两类问题实际跨过：模型先分类EYC、再选原版`training_field_leave`，Native `menuSelect`完成，状态确认已回Map/离开训练场且EYC active；
接着模型对原版“通知”选择唯一可见affirmative“好”，Native callback成功，出现真实第一块旗帜`SceneNotification`。
但该卡片此刻`hasActiveNotification=true/isShown=true`，同时`isReady=false/canContinue=false`；
Host当时错误地将尚未完成异步加载的精确StoryMode卡片判成`storymode-setup-scene-notification-unsupported`，3个模型决策、2个Native动作，尚未继续该卡片。
用户确认卡片显示后世界时间与移动暂停；
这一测试保持Campaign `Stop`，没有调时。
**这是UI等待适配问题，不是未知通知类型，也不是按钮操作失败。
**

现有`AgentHostStoryModeSetupLoop`对精确`FindingFirstBannerPieceSceneNotificationItem`及`storymode-clan-name-setup`但尚未Ready的状态，改为Host内250ms只读轮询，不请求模型、不发Native动作、不改变时钟；
仅在新鲜Native帧同时报告Ready与canContinue后才问模型并调用原版Close handler。
假Native集成现特意让卡片先返回一次未Ready，再变为Ready，验证等待后完整走过姓名/旗帜链、没有额外LLM调用。
`TestResults/20261024-033437`AgentHostPackage/Build通过。
真实Mistral Small自然战役尚未重跑此等待修复；
下一次仍需验证模型能点卡片、提交有效家族名、完成Banner Done和后续Inquiry后回到Map。
早先的`provider-arguments-invalid-json`会由Host严格修复为当前唯一且值在Native允许列表中的单选参数对象；
其他字符串/多参数/非枚举值依旧拒绝，Fake Package合同通过，尚未将此修复算作真实模型证据。

`TestResults/20261024-034735`是首个真实模型确实走完这段开局链的自然战役样本：Mistral Small经OVH完成EYC分类、Native训练场Leave、原版“通知” affirmative、等待场景卡片Native Ready、调用`SceneNotificationVM.ExecuteClose`、由Native校验并提交模型家族名“盖·马拉大”、在BannerEditor保留当前旗帜并调用Native Done、再选择原版“潜行教程”affirmative；
Host回读已返回MapState，累计6个Native动作。
CampaignDay保持91077.375/clock Stop，Gold仍1000、Renown仍20、Roster仍1，没有改Quest进度、没有存档写入或崩溃；
引擎录像全覆盖后压为时间线关键帧并删除。
这里证明新链的真实模型—Host—Native交互可运行，但**并未完成EYC四目标**：父级随后选择Companion目标，子流程在0动作以`provider-control-unavailable`结束，Model HTTP调用已成功；
当前Provider合同拒绝未列control且原始拒绝值未保留。
Companion prompt确实允许`control=stop`，而此前该Loop catalog只在行动中列`observeAgain`，故这是明确的prompt/catalog不一致，虽无法从脱敏收据反证该次返回的一定是stop。
现增加仅当`stop`列在当前`allowedControls`时才规范化的安全退出控制，Companion将它报告为`interrupted`且Native动作必须为0；
其后父循环仅把该free-Map Companion路线标记不可用，并转而重新规划其它未完成目标，不伪称Companion已完成。
`TestResults/20261024-042131`Host Package/Build覆盖“允许的stop→非成功中断、0 Native动作”、未列stop仍拒绝、以及只对Companion safe stop开放重规划且不掩盖捕获/其它目标失败，均通过。
**该父级重规划修改还没有真实模型Campaign复测**；
后续继续验证其它目标是否可有效接续，不将本次阶段级`FreshStoryModeModelEvaluation Passed=true`误当整个Host或Issue已通过。

第二次父级重规划的真实样本`TestResults/20261024-042450`进一步定位了下一层问题：按当前提交的安全策略，Companion子流程在无Native动作时以`stop`中断并将该路由标记不可用；fresh objective planner随后仍返回了已排除的`companions`，Host以`establish-clan-objective-selection-invalid`安全失败，没有执行任何新Native动作。首段真实设置仍完整通过，Campaign世界状态未变。当前代码已对目标选择增加**最多一次**“仅选当前allowedActions未完成目标”的模型纠正请求；Host Provider Package回归覆盖“先选被排除的Companion→收到当前列表反馈→改选唯一保留的PartySize、0 Native planner动作”。`TestResults/20261024-044153`Build/AgentHostPackage通过；该纠正尚无真实模型运行证据。

该一般性纠正的真实复测`TestResults/20261024-044451`证明Mistral Small仍会重复选择已排除的`companions`，随后Host以`establish-clan-objective-selection-invalid`停止；沒有执行新Native动作，源战役未改动。现在的修订把**当前可选ObjectiveId值本身**写进唯一一次纠正反馈，并仍从当前Native Journal/支持集合构建目录；Package通过后再做真实复测。不可将“模型回了一个值”当作选择已满足当前有效目录。

`TestResults/20261024-050131`以`f2a8d58`及未提交Host修订再测真实Mistral路线：原版tutorial skip、active-EYC训练场Leave、通知答复、Ready后龙旗卡片、模型家族名Native提交、BannerEditor Done和后续tutorial答复均完成；
随后Companion子流程安全stop，且宿主进入父级重新规划请求。
此请求在FreeLLMAPI→OVH候选处`socket hang up`，FreeLLMAPI冷却；
600秒Harness窗口在模型重规划结果返回前结束，Host `host-stop-requested`，本样本没有证明父级已重选，也没有任何EYC Journal资源进展。
游戏无崩溃/正式存档写入，视频完整切片后清理，Host/游戏进程收尾。
故当前真实已验证边界是全开局链+对子目标的安全stop；
由于provider故障，精确allowed-objective correction反馈的真实响应仍未知，下一轮应先有单次可用路由或提高当前真实测试窗口可用时间，再判断模型是否会在被排除Companion后转选其它Journal目标。

`TestResults/20261024-052148`是父级精确ObjectiveId纠正第一次真实生效的样本：真实模型仍先选择已被标记不可用的Companion；
Host只发一条明确列出剩余候选的纠正请求，模型随后改选PartySize，未重放Companion也未发其Native动作。
原版开局链再度真实完成，Gold/PartySize/Renown/Companions仍未有Journal进展。
随后PartySize Recruitment子流程在第一个Native招募动作前以`provider-control-unavailable`终止。
源码对照显示Recruitment提示允许`control=stop`，但其allowedControls仍只在移动中暴露`observeAgain`；
这与先前Companion同类，实际模型“stop”因此不能按安全中断协议消费。
现已给Recruitment也添加明示的stop目录项/零动作`recruitment-model-stopped`中断，并让父循环在free Map仅将PartySize route标记不可用后重规划；
Package假回归和真实Campaign复测待跑。

`TestResults/20261024-052148`证明父级可从Companion安全stop后重新规划：模型起初重复选已排除Companion，随后在精确候选列表纠正下选中PartySize。真实主线开局姓名/旗帜链再次完整通过；随后Recruitment子流程在Native动作前再次给出`provider-control-unavailable`。源码对应的第二处同类协议缺陷也已确认：Recruitment提示允许`control=stop`，但其allowedControls只在移动中列`observeAgain`。现为Recruitment列出stop并把它映射为零动作的安全中断，父循环只将该PartySize路由标记不可用再重规划；`TestResults/20261024-053836`Build/AgentHostPackage回归通过。此Recruitment stop修复尚无真实模型Campaign证据。

`TestResults/20261024-054410`用真实FreeLLMAPI Mistral Small从全新自然StoryMode再次走完教程跳过后的训练场Leave、原版通知、龙旗卡片、模型生成家族名、BannerEditor保留默认旗帜与后续教程Inquiry；
Native回到Map后，模型先选Companion并用允许的`stop`无动作安全退出。
父规划再次选已排除Companion后，精确候选反馈成功引导它改选PartySize，第一次真实Campaign证明该修正可被模型遵循。
PartySize接着只执行`mapSettlementTargets`观察（全程Gold 1000、Renown 20、Party 1，EYC Journal无进展）；
下一FreeLLMAPI请求遇OVH socket hang-up及路由冷却，Host在10分钟生命周期停止窗结束，累计12个模型决策/7个Native动作，无崩溃、正式存档写入或遗留进程。
收据的Harness `Passed=true`只表示其观测/清理条件通过，不表示Quest完成；
现增加单独的`StoryModeOriginalEstablishYourClanCompleted`字段，只有Host回执同时为completed且`goalVerified=true`才为真。
此次字段修改不能回填旧收据，旧样本的原版Quest完成状态仍明确为未完成。

为让下一次真实门禁尝试覆盖多项Native行动，而非在10分钟人为窗口内只记录一两步，FreshStoryMode模型评测的Harness-only自动停止窗现提高到7200秒，并匹配Host自治循环已有的7200秒硬预算；测试外限为7500秒。只在带Harness临时目录的`agent-host-lifecycle-test`运行下生效，正常MCM Agent不会被此窗中止。下一次可用远端评测将试用FreeLLMAPI `auto:reliable`，不是把目录ready视为可用：每一条真实回复都须记录它实际路由到的Provider，并按当时的成功率排序决定候选；FreeLLMAPI官方说明`auto:reliable`偏重近期成功率、结构化响应候选会按`response_format`能力过滤，真实效果仍以本机请求收据为准。[FreeLLMAPI routing strategies](https://github.com/lov0u/freellmapi/blob/main/docs/api.md#routing-strategies-auto)

`TestResults/20261024-061135`用`auto:reliable`真实自然战役验证了FreeLLMAPI会先实际路由/回退（Google别名404、Qwen socket断连后曾由OVH GPT-OSS接续）；
AI完整完成Native姓名/默认旗帜开局、自然移动到两个不同Town，并通过`town_backstreet`→`town_tavern`进入Town Tavern Mission。
第二个Town的Native `missionSceneAgents`返回了一位符合源码候选过滤条件的Wanderer Hero；
视觉关键帧也显示AI在酒馆3D场景中，真实模型随后却选择`stop`。
当时Host把`stop`放在Mission可用控制中，但父循环只允许无遭遇的free Map终止子路线，所以Host按保护规则失败退出，没有把Mission当作已完成或自动改选动作；
EYC四目标仍为Gold1000/Renown20/Party1/Companion0。
这个样本把下一处真实缺口收敛为Mission内退出/重规划协议，而不是模型路由或Banner设置：Host现只在Map暴露子目标`stop`，Mission目录在Wanderer Navigate/Interact同时始终列原版`missionLeave`；
Mission模型误回stop/未列控制时，按当前Native动作目录最多纠正两次，执行Native Leave并回Map后才允许父循环重规划。
`TestResults/20261024-064520`Build/AgentHostPackage已通过211项Provider合同，其中Fake Native/Provider样例验证Mission内stop→恢复请求明确列出`missionLeave`→原版Leave回Map后才允许安全stop；
修复后的真实模型Campaign仍待重跑，产品全Quest门禁仍未完成。

新修复后的真实重跑`TestResults/20261024-065616`证实上一条Mission边界已跨过：教程后开局setup、模型选EYC Companion、到`town_ES3`后Native `missionSceneAgents`只返回25个本地非Hero市民、没有Wanderer；
模型用原版missionLeave返回Map，再用当前Backstreet/Town Leave离开聚落，随后在Town菜单安全stop。
Host父循环却再次失败。
对应Native收据给出`gameState=MapState, menuId=town, encounterActive=true, encounteredPartyId=currentSettlementId=town_ES3`；
共享`AgentHostCampaignStateFacts.IsNativeLocationMenu`已证明这是一张原版地点菜单，不是敌队遭遇，但父循环仍用原始`encounterActive`布尔判定freeMap，误把可replan地点挡掉。
现改为复用共享遭遇分类，并加回归：Town Native location menu允许安全replan、真劫匪encounter仍拒绝。
该Campaign仍无EYC Journal进度；
此最新父循环修正已进入`TestResults/20261024-065342`后的源码，需要再跑真实模型验证 parent 确实选中PartySize/其他目标。

`TestResults/20261024-072241`复测上述free-map修正后，父循环确实从Companion安全stop转到Renown，再转到Gold；
但Gold目标在模型耗时约45秒期间，Native Map UI状态变为`escapeMenuOpen=true`。
此前新鲜观察中Escape overlay为false；
Native的`move` handler按原版前置拒绝，收据确认时钟/日期和队伍移动均未改变，并记录无额外Native目标状态。
引擎关键帧显示Campaign Escape overlay与Host失败提示，但它是命令拒绝前已打开还是失败提示阶段才出现，当前时序证据尚不能定论。
代码核对发现现有Native focus-loss Escape guard只安装于`visual-capture`，本自然模型评测使用`agent-host-lifecycle-test`，故本测试PID从未记录guard安装标记；
这是明确的Harness覆盖缺口，焦点丢失是强可能解释但尚非单收据证明。
现已把同一focus-loss guard扩展到隔离的`agent-host-lifecycle-test`和`fresh-campaign-renown`模式，并要求真实StoryMode/新战役收据证明guard安装；
不改变正常玩家模式或屏蔽玩家手动开Escape。
`TestResults/20261024-075426`的SubModule build/readiness gate通过，`TestResults/20261024-075449`Docs通过，SubModule审阅hash同步到`HarnessResearchReadiness.ps1`。

`TestResults/20261024-075801`自然StoryMode长测实际记录`harness-focus-loss-escape-guard-installed|scope=agent-host-lifecycle-test`，此前“通知/棕色点击继续卡片/姓名/旗帜/潜行教程”链由真实模型完整完成，随后模型由训练场地图移动到萨哥特，经过Town/backstreet进入酒馆Mission。
该样本的Escape overlay拒绝没有复现，说明这一组测试条件下工具没有再阻断地图移动；
但guard是否为唯一原因不能由单次运行证明。
模型累计35个有效决策、13个Native动作、94622输入与3806输出token；
原版EYC四项仍无进度。
连续录像索引覆盖66帧并删除586MB原始MP4，画面末帧在酒馆Wanderer旁明确显示Native `F 交谈`提示，表明走到了可交谈的位置；
Host随后以`provider-decision-field-unavailable`结束Companion子目标。
该时间窗的FreeLLMAPI日志出现OVH截断/断连和多次真实回退；
Native原始模型文本未持久化，故目前不能区分最终缺字段是上游模型输出还是Provider解析边界。
Host未伪报聘用/任务进度，未写正式存档，无崩溃，进程清理通过；
Harness阶段`Passed=true`仅表示测试门禁和清理完成，`StoryModeOriginalEstablishYourClanCompleted=false`。

根据该运行与Host源码，Companion子流程在Native导航/Leave租约活动期间曾让模型反复选择短`observeAgain`等待；这是无需模型决策的Native等待，产生额外延迟与token。现在Host在已观察到Mission导航、Leave或地图切换租约活动时改为每秒只读轮询Native，直到租约结束后再向模型请求下一步；未匹配当前动作目录的模型回复最多进行两次无副作用纠正，再安全终止，不允许无界调用或重放之前动作。Fake Native/Provider合同验证活动导航期间模型调用数不增加、租约完成后才继续Tavern交互，以及两次未列导航目标后安全终止且没有发出越权Native动作。最新代码`TestResults/20261024-085955`的Build及AgentHostPackage通过（212项Provider合同、16项CampaignLoop合同、9项BattleSimulation合同；模型调用0、Native命令0）；该改动尚待下一次真实Campaign复测，不改变正常玩家的Native交互或时钟。

对`TestResults/20261024-075801`的另一项真实失败，父Host曾因为Companion Mission内的可恢复结构化回复错误直接结束整个自治循环，即使当时是无对话的友好酒馆、当前MainHero仍能安全退出。
现在任何已集成目标若遇到Recoverable Provider错误且新鲜状态是无对话/弹窗、非移动的自由Campaign Map，父Host暂时屏蔽本轮失败路线并用新的Journal计划选择其它目标；
不重放该子流程动作。
若错误发生在Companion的友好Town/Tavern `StartUp` Mission内，父Host通过当前Native `missionLeave`租约退出一次；
它逐秒只读等到自由Map且原版EYC仍活动后才重新规划。
遇到Conversation、Battle/Encounter、Captivity、非聚落Mission、退出未成功或返回状态不清均安全失败，不执行回退。
`TestResults/20261024-085955`Fake Parent/Native/Provider集成合同已实际验证“Companion provider失败→Native酒馆退出→只在自由Map重规划Gold→Journal进度变化后Companion路由重新开放→Native原版Quest完成验证”，Package Build通过；
这是主循环容错合同，不表示真实Campaign已按此恢复。
真实外部模型和游戏内录像复验仍待后续纵向运行。

`TestResults/20261024-090339`是新父Host恢复逻辑尚未编译入本次包时的下一次自然纵测：真实模型完成完整原版Tutorial-skip/name/banner开局，第一次Companion搜索没有可雇Wanderer时经Native Leave返回Map并重规划到PartySize；
第二目标随后因`provider-decision-ambiguous`退出，故EYC仍活动且无Gold/Party/Renown/Companion进度。
记录40个决策、30个Native动作、145388输入/2301输出token；
引擎录像完整19602/19602帧并生成126个时间线帧后删除762MB原视频，没有崩溃、正式保存命令或遗留游戏/Host进程，原版EYC总门禁未通过。
**另有比玩法失败更重要的Harness安全错误**：Native日志确认09:18:22调用`AutoSaveCurrentGame: saveauto1`，`Test-AgentFreshCampaign`最终`SaveDirectoryMetadataUnchanged=false`；
这是原版自动保存覆盖当前本地`saveauto1.sav`，不是Agent显式Save。
Steam云日志显示该槽已与远端版本发生SHA冲突，云端旧副本没有下载到本机远端缓存；
没有覆盖/删除任何现存版本，也尚未恢复远端版本。
源码已确认`SandBoxSaveManager.IsAutoSaveDisabled()`仅在`BannerlordConfig.AutoSaveInterval == -1`时为真。
FreshCampaign Harness已在游戏启动前暂时写入`-1`、保存原设置备份、正常结束后恢复，并让未来Harness启动恢复异常中断的备份；
这条保护随后由`TestResults/20261024-101825`真实复验通过：`AutoSaveInterval`在10→-1→10之间变化，原版日志未见`AutoSaveCurrentGame`，Save目录manifest未变且进程清理通过。

`TestResults/20261024-101825`是加上父Host自然恢复后首次实测新战役纵向闭环。
用户确认家族命名与旗帜编辑也必须由AI自主完成；
真实模型从Tutorial Skip后的第一张Campaign MapState接管，先原版选择`training_field_leave`，依次处理自动通知、棕色SceneNotification“点击继续”、提交模型生成的家族名`盖·图格里克`，并在`BannerEditorState`选择`bannerEditorDone`保留默认旗帜。
随后模型在同一Campaign中完成Companion失败后的父级重规划、PartySize零动作停止后的重规划、Renown无安全动作停止后的重规划，并在费卡翁通过原版交易出售1件谷物，将金币从1000实增到1024；
Native Journal当前四项目标均未完成。
共36个模型决策、29个Native动作、109850输入/899输出tokens；
无崩溃、Native自动存档或正式存档写入，游戏/Host清理完成，然而父循环随后报`ObjectDisposedException`并以`establish-clan-autonomy-unexpected-error`终止，所以Harness阶段`Passed=true`并不等于产品门禁通过，`goalVerified=false`。
旧结果只保留异常类型，没有调用栈；
现已让父循环失败收据保留`exception.ToString()`以便精确定位。
`TestResults/20261024-110127` Docs及`20261024-110158` Build/AgentHostPackage通过；
需用这一可诊断版本复测该Campaign转换，未定位异常并完成原版Quest之前不关闭EYC Issue #130。

`TestResults/20261024-110509`在模型改选PartySize后，真实Campaign进入波罗斯Town；Native RecruitmentVM返回当前数名志愿兵均不可招募，Host此前每轮仍重新暴露`recruitOptions`，模型连续重复同一个无副作用查询且没有状态变化。为避免继续消耗模型请求等待其碰到160决策上限，结束该测试自有Host；该回合按计划标记为中止而非通过，Native自动存档仍禁用/恢复成功、无崩溃/正式存档写入且客户端清理通过。基于源码和当前原版菜单事实，Recruitment Host现在在当前RecruitmentVM没有任何可负担且可用报价时只暴露本Town/Village已启用的原版Leave，再从地图观察其他聚落；`TestResults/20261024-113258`的Build和AgentHostPackage合同通过，真实该路径仍待Campaign复验。

`TestResults/20261024-113451`自然实测重复确认了前述Host失败并取得调用栈：AI自主完成教程跳过、模型家族命名`铁·格额尔`与默认旗帜确认；
父Host选择Renown、在当前无安全敌军时安全重规划Gold，并通过Native Town交易卖出1单位谷物，金币1000→1030、Gold Journal推进。
随后父Host在让模型为下一目标重新规划时失败；
调用栈指向共享`HttpClient`已释放。
代码事实证明Gold子循环用`using(provider)`错误地处理了由Campaign父级创建并持有的共享决策Provider，子循环一返回就销毁客户端。
现已去掉子循环对借用Provider的Dispose，并给Gold子循环合同测试加入Dispose计数回归；
`TestResults/20261024-115735` Docs、`20261024-115810` Build/AgentHostPackage通过。
此次仍只完成Gold一个子目标，不是EYC完成；
下一次自然Campaign必须验证Gold后父级能再次调用模型并继续重规划。
全程AutoSaveInterval为10→-1→10，无原版AutoSave调用、正式存档写入、崩溃或遗留游戏进程。

`TestResults/20261024-120135`是Provider生命周期修复后的最新自然战役复测：启动、教程跳过、EYC自然激活、AI家族命名`Khergit`与默认旗帜编辑通过。
模型执行Companion路线并在不同Town间原版移动；
路上实际遭遇5人敌对Mountain Bandits，Native日志/状态记录其`encounter_meeting`对话及当前敌对队伍。
旧父循环将它作为`companion-campaign-interruption`直接终止；
未进入坐镇指挥，也未产生主线进度。
全轮26模型决策、24 Native动作，Original EYC未完成；
Native自动存档无调用、设置10→-1→10恢复、manifest不变，无崩溃/正式保存/遗留进程。
根因不是Provider或走位：Companion子流程明确发现`IsActiveEncounter`就安全退出，而父级没有通用遭遇处理路由。
现仅对Native当前状态明确列出“敌对Bandit队伍”的意外地图遭遇，父级调用既有BattleSimulation适配，验证返回自由地图与更新后的Quest Journal后再规划；
非敌对遭遇和领主队伍不走这条新路径。
`TestResults/20261024-130547` Docs及`20261024-130639` Build/AgentHostPackage通过，真实验证该父级遭遇恢复待下一轮自然Campaign。

`TestResults/20261024-140535`再次证明真实模型能完成原版Gold出售（Native Journal前后1000→约1029），但随后父级规划请求遇`provider-response-truncated`而退出；这一收据尚未验证“Gold子目标返回后父级继续规划”。基于此明确的无Native动作Provider错误，已为目标规划和StoryMode启动UI/Inquiry阶段加入每次最多一次、要求精简结构化响应的安全重试；不会重放前一条Native动作。该次收据不包含修复后的重试结果，需后续真实运行复核。

`TestResults/20261024-152024`是加入planner重试后复测：AI完成开局/旗帜、一次Gold原版交易令Journal前进，再次Gold路线遇到当前Town无可出售Goods后按原版`tradeCancel`退出；父级确实从Gold失败重规划到PartySize，AI安全选择`stop`后父级在Renown无当前安全敌军且其它已集成目标暂不可用时停止。金币真实变化1000→1029，但EYC未完成；所有未集成目标仍有未完成进度，不能把Run-Harness `Passed=true`误读为通关。该次不再因共享HttpClient被释放或在Gold完成后立刻退出，但Provider截断重试在该样本未被触发。依据真实Town交易结果，Gold无货现在仅在Native自由地图状态下将该路线暂时标为当前不可用，父级可以改选其它目标；下一步仍需完善无货后的跨聚落销售/资源路径和更广的EYC目标覆盖。存档/自动存档/崩溃/进程清理门禁均通过。

`TestResults/20261024-173205`真实`auto:reliable`纵测确认AI在无可售货物时能通过Native城镇菜单离开并搜索多个Town，但遇敌后坐镇子流程因旧菜单ID不匹配而停下。
`TestResults/20261024-190745`真实模型复测中，AI完成Tutorial后续原版界面、卖出1单位谷物（Gold 1000→1024并经原版Journal后验），之后在Town间移动时遭遇`looters_595`并由模型选当前Native Fight回答。
Native encounter菜单实际`attack=enabled`而`str_order_attack=disabled`；
实验性Host误把`attack`当作坐镇fallback提交，Native post-action进入`MissionState`、`battleSimulationActive=false`，时间线显示战斗Mission加载画面，Host没有Mission动作便安全停止。
后续反编译本机1.4.8 `MenuHelper.EncounterOrderAttackCondition`查明：两侧均须有兵力、对侧有Leader，玩家MapEvent侧至少有1名健康的非MainHero成员才提供“派遣部队”选项；
若当前MainParty自身没有此类成员但同侧别的Party有兵，按钮文本会是“交由其他人处理”；
士气不足也会将选项禁用。
坐镇回调是`EncounterOrderAttack`→`PlayerEncounter.InitSimulation`→`MapState.StartBattleSimulation`，与`attack`的实时Mission回调不同。
该Run的当前MainParty人数为1且坐镇选项禁用，但Observer没有收齐该MapEvent各侧完整Roster/士气，故不能把本次禁用单因归结为缺兵；
设计上应先从Journal驱动的PartySize/Companion增长路线取得可能的战斗兵力，再在实际Encounter重读原版选项确认是否开放坐镇，而不是AI临时学会3D战斗。
已撤销错误fallback，只在当前`str_order_attack`确实enabled时开放BattleSimulation；
仅`attack`enabled时目录为空/拒绝。
父级EYC目标规划现在也有来源明确的提示：Renown当前只能由Native Send Troops模拟路线取得，PartySize/Companions未达标时考虑先发展队伍，但最终仍以Journal和运行时菜单为准、不固定目标顺序。
`TestResults/20261024-210753`Build与AgentHostPackage通过（226个Provider、16个Campaign、9个BattleSimulation合同场景；
模型调用0、Native命令0），包括“实时attack启用但Send Troops禁用时拒绝该动作”的回归；
这验证了工具不会再误入实时Mission，不代表真实模型会遵循新的目标排序提示。
该Run共63个模型决策、48个Native动作、196922输入/3284输出tokens；
Gold完成一次，Renown/PartySize/Companions仍未达成，`goalVerified=false`。
存档目录未变、AutoSave 10→-1→10恢复、Native无AutoSave记录、没有崩溃，游戏/Host/session清理通过；
阶段`Passed=true`只表示Harness流程与清理正常。
用户再次明确确认原版通知后的棕色“点击继续”卡片出现时Campaign时间和队伍移动都停住；
仍按阻塞式Native场景通知处理，等待ready再走原版回调，不注入时钟动作。

`TestResults/20261024-211418`在更新规划提示后的真实新战役里，模型先选择Companions并安全`stop`（0动作），随后重新规划PartySize；
真实模型调用地图目标观察并向当前可见村庄`village_ES3_2`发出Native移动，接下来一次`observeAgain`后PartySize子流程以`recruitment-map-unavailable`终止。
Native实际终止GameState/Menu未保留在子流程结果中，因此这个错误码不足以说明是任务切换、遭遇或其它界面造成；
本轮不能据此更改游戏动作逻辑。
为封闭这一证据缺口，Recruitment子流程现在把起始/最终Native状态缩成脱敏summary随结果返回，Progress trace复用已有Summary字段，不持久化一次性Inquiry token；
回归确保非Map起始失败能保留`MenuState/town`而不调用模型/Native动作。
`TestResults/20261024-214327`Build与AgentHostPackage通过（226 Provider、16 Campaign、9 BattleSimulation合同），但真实失配仍需用新收据确认。
该自然运行14个模型决策，91,319输入/327输出tokens；
Gold/Renown/PartySize/Companions均未达标，`goalVerified=false`，没有崩溃或正式保存，AutoSave 10→-1→10恢复且Save目录manifest不变，游戏/Host进程清理。
Harness阶段`Passed=true`不代表原版Quest已完成。

`TestResults/20261024-215927`使用更新后的Native状态摘要重跑同一自然StoryMode后，行为链更清晰：AI完成原版开局设置；
第一次Companions路线以`provider-decision-field-unavailable`失败，父级重新规划PartySize；
PartySize子流程在萨哥特Backstreet选择Native Leave退出聚落，再由模型用`stop`安全结束，并有前后Native地图状态收据；
父级再规划Gold，在萨哥特卖出1份谷物、Gold 1000→1024并确认Journal进度；
之后再次选择Companions，在酒馆Mission内产生FreeLLMAPI/OVH HTTP 502，旧父循环以`provider-http-error`安全失败，`goalVerified=false`。
这次没有复现`recruitment-map-unavailable`；
新的Native状态摘要显示PartySize实际执行了Backstreet退出到自由地图，而不是隐藏Mission/遭遇。
为避免502截断同伴子流程后即终止整轮，现在仅对明确的FreeLLMAPI上游HTTP 502/503/504开启父级恢复；
只有当前状态经Native检查为友好Town/Tavern Mission、无对话/Inquiry/逃脱界面/捕获或活动导航时，才执行一次原版`missionLeave`，确认回到自由Map及原版Quest仍active后重新规划，不重放前面动作。
HTTP 401、429及其它配置/限流错误不走此恢复。
Fake Parent/Native/Provider合同已把错误设置为真实502并检验Leave→新规划、无动作重放及不可安全离开时拒绝。
`TestResults/20261024-230120`Build/AgentHostPackage通过（227 Provider合同、16 Campaign合同、9 BattleSimulation合同；
模型调用0、Native命令0），该502恢复修复尚待真实Campaign验证。
全轮32个模型决策、24个Native动作、90460输入/2169输出tokens；
Original EYC未完成，AutoSave 10→-1→10恢复、无Native AutoSave/正式存档写入/崩溃/进程遗留。
阶段`Passed=true`仍不等于完成建立家族任务。

`TestResults/20261025-114027`是`20261025-113726`打包后开始的又一次自然StoryMode实测。
源流程完整启动、AI完成教程后原版开局界面；
经过Town游走和一次Gold原版交易后遭遇`mountain_bandits_816`。
模型选择原版Fight对话，但Native encounter中`attack=enabled`、`str_order_attack=disabled`；
新BattleSimulation catalog没有暴露实时`attack`，故父Host以`incident-bandit-battle-failed`安全停止，Battle子结果为`no-safe-action`且后验仍是MapState encounter，没有进入实时Mission。
这证明防止误入实时战斗的修复在自然遇敌运行中生效；
它也揭示当前只有1人的队伍会在Native Send Troops条件不满足时无法通过现有Renown路径。
该轮执行到CaptureEnd后流程没有生成最终`summary.json`/retention receipt，Timeline视频帧提取未完成，故该run标作中断，不计为完整测试通过；
Host/游戏/ffmpeg进程现已消失。
中断留下了Harness AutoSave备份，配置仍为`-1`；
确认当时无Bannerlord进程后，通过同一Harness恢复函数恢复为原值10并删除其专属备份。
由于未生成完整收尾摘要，本轮Save目录最终manifest仍未核验，不能声称该轮存档不变。
原始录屏和已生成的接触表/时间线帧按不完整测试证据保留待后续Retention处理，不作为成功自动卸载记录。

`TestResults/20261024-231601`使用父级502/503/504安全恢复后第三次自然新战役。
真实模型完成开局原版界面，Companions首轮结构化决定失败后父级重规划PartySize；
AI随后安全停止PartySize并重规划Gold，卖出1单位谷物，Gold 1000→1025。
Gold跨两个无货Town后在ES6再次交易子流程以通用`provider-http-error`失败，真实Native末态是普通Town `MapState`（`town_ES6`，无捕获/Inquiry/Escape），父级没有重新规划；
由于该收据仅记通用failureCode，当前不能判定这次不重规划是正确地碰到429/认证等非恢复状态，还是Transient 5xx判别没有按预期触发，不能臆断新恢复代码失效。
为分开这两种情形，Harness lifecycle的子目标进度收据现在增加只含数字的`providerHttpStatus`（仅在错误码是`provider-http-error`时从已经脱敏的错误摘要提取），继续排除原始错误正文/密钥；
若是502/503/504，允许当前安全地图重规划或酒馆Native Leave；
若是429/认证/其它HTTP码则不恢复。
`TestResults/20261025-113217` Build/AgentHostPackage通过，合同版本升至7.305，227个Provider场景，含“只记HTTP状态码、仍不写入自由文本错误”的ProgressTrace自检；
这轮本地合同未请求模型、未发Native动作，真实HTTP分支仍待下一次自然Campaign确认。
自然战役本身无崩溃/正式保存/Native自动保存，设置10→-1→10恢复，Save目录manifest未变，主机和游戏进程退出；
Host `goalVerified=false`，没有达到StoryMode任务完成门禁。

`TestResults/20261024-184509`在新构建版本中再次从自然新战役起步，真实模型完成EYC分类、原版训练场离开、通知回应、Ready后的棕色卡片继续、家族名“风影”提交、Banner Editor Done和教程Inquiry；
这再次实证AI可自主穿过整段开局UI链，卡片前后CampaignDay保持91077.375。
父级随后规划遇FreeLLMAPI 502（当轮实际`gpt-oss-20b→ovh/gpt-oss-20b`，含一次fallback失败），Host安全停止，总计7个模型决策、6个Native动作、5534输入/314输出tokens，`goalVerified=false`；
没有进入Bandit encounter，故该轮不验证刚修的`attack`菜单路径。
游戏录像正常结束、原版自动存档保护/进程清理按Harness阶段收尾；
不可把阶段`Passed=true`当作EYC成功。
下一次Campaign仍需拿到同一Bandit遭遇的真实Native `attack`选择与BattleSimulation回Map证据，且如果单次provider HTTP 502持续阻断目标规划，先检查免费上游路由状态而不是把它误归因给Agent动作或升级模型。

`TestResults/20261025-135818`自然StoryMode评估中，真实模型完成教程跳过后原版通知、龙旗碎片继续、家族名称“盖·巴图”提交、BannerEditor Done及后续Inquiry，之后Campaign父循环自然启动EYC四目标。
该轮Companion执行器在酒馆反复收到不可解析的`AgentIndex`参数（`"1"`后为`"[1]"`）并以`companion-action-recovery-exhausted`退出；
PartySize执行器当时位于Town Backstreet，Native菜单仍列出`town_backstreet_back`安全退出项，但模型返回`stop`，子流程0动作退出；
父循环随后继续尝试Renown，在一次Native退出动作后遇到FreeLLMAPI HTTP 429（状态仅记数值、上游文本未保留），故`goalVerified=false`。
自然Campaign无崩溃、正式保存或Native自动存档，AutoSave设置恢复、存档目录manifest未变、进程清理通过。
该证据指出一个严格局限的AgentHost改进点：在PartySize目录仍有可执行的安全Native动作时，先拒绝`stop`且不发游戏命令，以当前目录向模型给一次恢复反馈；
重复停止仍安全中止，Host不代替模型执行。
测试也发现招募循环原实现的for循环同时按iteration和decision递减预算，实际可用决策数约为配置的一半，现改成仅以已发模型决策计数为门槛。
`TestResults/20261025-150951` Build/AgentHostPackage通过（228 Provider、16 Campaign、9 BattleSimulation场景；
模型调用0、Native命令0），包含“premature stop→当前菜单选项反馈→原版离开→RecruitmentVM→招募→Journal确认”的模拟回归；
这不是实机或真实模型复验。
需要下一轮自然Campaign确认修复后模型是否会按目录行动，且后续仍要通过两个独立新战役完成原版Quest。

`TestResults/20261025-151729`使用真实`auto:reliable` FreeLLMAPI模型从全新自然StoryMode起步。
AI在教程跳过后的原版链中自行接受通知/潜行教程、继续棕色龙旗卡片、提交家族名“哈拉图”、确认BannerEditor默认旗帜并回到地图；
原版EYC自然激活。
该轮PartySize最初从Town Backstreet通过Native `town_backstreet_back`返回聚落菜单，读取RecruitmentVM并实际招入1名兵，Gold 1000→980、Party 1→2；
后来在Town再执行一笔Native谷物销售，Gold 980→1007并由子流程验证Journal金币进展。
Host所加“有安全菜单动作时拒绝stop并要求一次新决策”在实机确实触发，但模型连续两次返回stop，因此以`recruitment-model-stopped-with-safe-actions` fail closed；
画面显示Town菜单仍有原版“招募志愿兵”，队伍目标仍未完成。
Companion路线另有参数格式恢复耗尽，Renown路线在当前无可用Bandit目标时安全结束；
最终`goalVerified=false`，没有伪报建族完成。
总计39个模型决策、25条Native动作；
全程自动存档设置10→-1→10恢复、无Native自动存档/崩溃/存档目录变化，进程清理和完整录像帧覆盖21463/21463通过。
关键帧`TestResults/20261025-151729/Temp/TimelineFrames/126-capture-MapState---after.jpg`显示了Host失败横幅、波罗斯城镇菜单、2人队伍与1007金币，支持“模型停在可见菜单状态”的结论。

因为151729的恢复提示只列动作类型，没解释当前唯一安全动作的用途，PartySize恢复反馈现按当前目录补充具体解释：`recruitOptions`只读取Native RecruitmentVM报价、不招兵也不花金币；`menuSelect`提示使用当前启用的原版选项；地图目标查询提示只读且不移动。`TestResults/20261025-161254` Build/AgentHostPackage通过（228 Provider、16 Campaign、9 BattleSimulation场景；模型调用0、Native命令0），包括读招募选项提示的回归。它仍未由新的真实模型战役验证；之后继续完成EYC必须保留“真实Journal进度+最终原版Quest完成”，不能把一次成功招募或金币交易当作过关。

`TestResults/20261025-164902`真实新Campaign验证了父循环在多个目标受阻时继续工作的路径：教程后原版命名/默认旗帜链完成；
Companion两次失败；
PartySize收到两个stop后临时不可用；
父级随后在ES3通过原版交易卖出谷物并由Journal验证Gold进展，又重新尝试Companion、PartySize和Gold。
之后普通地图移动自然遇到`looters_339`，Battle子流程走原版威胁对话选择Fight，但Native菜单仅`attack`启用、`str_order_attack`禁用，现有动作层不进入实时Mission，于是以`incident-bandit-battle-failed`安全结束，`goalVerified=false`。
主队当时只有MainHero一人，没有坐镇指挥条件；
Native在战斗菜单里仍显示攻击/投降等选项，但本Agent只支持Send Troops，未把这些选项伪装成已解决战斗。
该轮69个模型决策、50条Native命令；
无崩溃、正式保存、Native自动存档或存档目录变更，AutoSave 10→-1→10恢复，游戏进程清理通过，连续录像覆盖33923/33923帧并按Harness规则压成126张时间线关键帧后删除MP4。
父循环的安全重规划已由真实模型运行验证；
战斗适配/新增士兵的可持续路径仍是未完成门禁。

针对164902中Backstreet的模型stop阻断招兵，PartySize现在只在精确条件下用原版导航返回：模型已经收到一次恢复提示后再次停止、State仍是MapState的`town_backstreet`、目录只有当前启用的`town_backstreet_back` Leave时，Host调用当前原版菜单处理器一次，并后验要求同一Settlement的`town` Map菜单、EYC仍活动、没有Inquiry或真实敌对Encounter，然后继续模型招募循环。其他位置或返回验证失败一律不做替代动作。`TestResults/20261025-182805` Build/AgentHostPackage通过（228 Provider、16 Campaign、9 BattleSimulation场景；模型调用0、Native命令0），假Native/Provider测试以“模型stop两次→Native backstreet leave→Town菜单→招募报价→一名志愿兵→Journal达标”覆盖这条恢复；它尚未由新的真实Campaign运行验证。

`TestResults/20261025-162307`对上述具体恢复提示作真实新战役复验。
AI再次自然完成Tutorial-skip后的通知、棕色龙旗卡片、模型命名“哈拉图”、BannerEditor Done与后续Inquiry，并自然激活原版EYC；
Companion子目标由模型安全停止（2条Native动作，未声称招募）。
PartySize在波罗斯Town菜单启动时，原版`recruit_volunteers`选项可用、MainParty仍为1人、Gold 1000；
真实模型连续两次选择stop，Host按安全边界没有发出任何PartySize动作，结果为`recruitment-model-stopped-with-safe-actions`。
当时父循环不识别这个新终止名，导致整轮停止而没有继续其它目标。
该次14个模型决策、8条Native动作、没有Gold/Renown/Party/Journal进展，`goalVerified=false`；
不应把Host按约束安全中断称为模型完成或原版问题。
无游戏崩溃、正式保存/自动存档或保存目录变化，AutoSave 10→-1→10恢复且进程清理通过。
现在父循环只在可用free Map上把这个PartySize路线临时加入`unavailableObjectives`，继续其他未完成目标；
之后Native Journal进展可清空临时阻塞集合，重试该目标。
`TestResults/20261025-164525` Build/AgentHostPackage通过（228 Provider、16 Campaign、9 BattleSimulation场景；
模型调用0、Native命令0），该父循环修复的真实Campaign效果待下一轮验证。

`TestResults/20261025-183732`使用`f0c68e9`后的真实`auto:reliable`模型评估。
AI自行完成Skip Tutorial后的通知/旗帜卡片/家族名“Khergit”/默认Banner Done/后续Inquiry并自然激活原版EYC。
Companion首次安全停止后，PartySize在Town主菜单调用一次RecruitmentVM报价观察，模型仍stop两次；
父级将该目标临时标为不可用，继续到Gold，真实Native Grain sale从1000→1029并由Journal确认。
之后复试Companion时收到FreeLLMAPI HTTP429，遵循门禁不重试非网关限流、不回放动作，整个Host以`provider-http-error`结束，`goalVerified=false`；
本轮没有遇到`town_backstreet`，所以没有验证新Backstreet专用Leave恢复。
总计29个模型决定、19条Native命令；
无崩溃、正式存档、自动存档或存档目录变更，AutoSave 10→-1→10恢复，游戏/Host清理和录像覆盖15257/15257通过。
它真实证明“PartySize受阻→父级继续Gold并获得原版Journal进度”，不证明士兵增长、Renown、同伴招募或Quest完成。

该轮的Companion Native命令收据还显示模型输出`missionNavigateToAgent`时把当前观察到的数值索引/时长格式化为带方括号的字符串，Native动作边界未接受该参数，后续请求又触到429，未产生雇佣或Journal进度。现在只在Host规范化后数值仍精确存在当前`missionSceneAgents`的候选索引及动作`argumentValues`时允许执行：如`"[4]"`、`"**4**"`及反引号包裹的4可解析为4，但绝不扩展候选或接受任意数字；负向测试确认`"[5]"`即使可解析，未在本轮候选中也被拒。`TestResults/20261025-193149`Build/AgentHostPackage通过；这是自托管参数合同，不代表模型已成功导航/招募。后续自然Campaign仍需确认真实参数格式恢复，且最终以Original EYC Journal/Quest验收。

`TestResults/20261025-194213`使用`a88f2a6`的真实模型再次从自然新StoryMode运行。
真实模型完成开局命名“Khergit”和默认旗帜、PartySize尝试后安全stop、Gold出售粮食，随后遭遇`looters_366`。
它选择原版Fight对话和Native `str_order_attack`后，成功用BattleSimulation执行`battleSkip`/`battleFinish`，返回地图并验证原版Encounter结束；
这一局开战时MainParty仍只有1名成员。
Native源码此前显示坐镇选项条件是MapEvent玩家侧有健康非MainHero战斗成员，因此该观察证明“MainParty总人数1必然禁用坐镇”的简单推断不成立，实际合格成员来自同一事件其他友军还是其他Roster上下文仍未收集，不能猜来源。
战后Clan Renown仍为20，Party仍为1；
随后Renown目标无当前Bandit候选，原版Journal未推进，完整StoryMode Quest最终以所有当前路线不可用安全结束（`goalVerified=false`），未进实时战斗Mission。
总计69个模型决策、42条Native命令；
无崩溃/正式存档/自动存档，AutoSave 10→-1→10恢复，存档目录manifest不变，游戏进程清理，录像覆盖31132/31132帧。
该轮是首次自然Campaign中真正完成坐镇指挥模拟的证据，但不是Renown增长或EYC通关证明；
Backstreet-only Host fallback没有被触发，模型本轮选择了当前Native返回选项。

该轮的PartySize模型在Town菜单执行了一次RecruitmentVM报价查询，然后安全停止；此前的Objective子流程收据只记录停止码/队伍与金币，不包含Offer数据，因此不能判定它当时看到了没有可负担志愿兵，还是看到了报价却拒绝继续。新的Harness `AgentHostProgress.jsonl`对子目标只增加脱敏聚合量（Gold、队伍人数/容量、报价总数、可用及可负担数量、最低可负担价格），不保存Notable/Troop ID、名称或自由文本。它只改善诊断，不替模型选择/招募；`TestResults/20261025-193149`自测试检查这一信息边界。

`TestResults/20261025-214713`使用`auto:reliable`真实路由从全新自然StoryMode开始。
AI完成教程跳过后的棕色龙旗卡片、家族名“盖·克鲁沙白”、默认旗帜确认及后续Inquiry，原版EYC自然激活。
首个PartySize尝试共9个决策、1个动作，在取得`RecruitmentVM`报价前遇`provider-response-truncated`，故本次无法判断志愿兵报价是否可用。
父级继续到Companions：AI进入ES3酒馆，在Tavern Mission中进行了33个原版动作/51个决策；
完整Progress trace里有21次`missionNavigateToAgent`与17次`missionSceneAgents`，输入263908 token，随后以`companion-action-recovery-exhausted`结束。
酒馆连续关键帧显示角色在场景中移动，但未留下成功对话/招募后验。
父级继续Gold并通过原版粮食交易使金币1000→1027、Journal前进；
再次尝试Companions时又执行5个动作后遭FreeLLMAPI HTTP429，最终`goalVerified=false`。
全Run共64个模型决策、51条已执行Native动作、累计模型用量约321780输入/4647输出token；
未完成Original Quest。
自动存档10→-1→10恢复、存档目录manifest未变，无原版自动存档调用/崩溃/遗留游戏或录屏进程。
Harness `Passed=true`仅说明各阶段、保护与收尾完成；
两次Companion失败说明当前循环没有持续有效推进，不能因父级重规划后Gold成功而算作闭环。

该Run还证明单看模型决策和屏幕关键帧，仍无法回答重复导航有没有缩短到目标的实际距离：progress trace原先不保存Native导航收据及之后的新观察之间的距离关联。当前Harness增量给子流程结果增加脱敏`companionNavigationSummary`，只汇总扫描/导航次数、重复同一目标次数、起始距离与后续观测距离范围、可交互观察次数、交互尝试及成功打开对话次数；目标身份/姓名只用于内存关联，不落盘。它与上述已增加的`recruitmentOfferSummary`一样只诊断，不下达替代动作。下一轮自然运行需核验此摘要是否能区分“接近路径无进展”和“已可交谈但模型没交互”；若仍未进入RecruitmentVM，则不能从offer摘要推断招聘条件。

`TestResults/20261025-232055`在`18b8642`构建后再次从自然StoryMode开局，AI完成教程后续通知、棕色龙旗卡片、家族名“盖·加尔多”、默认旗帜确认及后续Inquiry，EYC自然激活。
真实模型把PartySize候选选为当前可见村庄`village_ES3_2`；
原版Map旅行后进入Village `MissionState`，Host在11个目标决策、2个PartySize动作后以`recruitment-map-unavailable`安全失败。
截图`TimelineFrames/054-capture-MapState---after.jpg`显示角色进入村庄3D场景，和“帝国农民”处在一段原版“点击继续”对话中；
当帧未见可选回答。
此状态不是坐镇遭遇或已进入RecruitmentVM，当前不能断言该对话是否要求接取新任务，也不能假设自动离开。
Gold/Party/Renown/Companion均未推进，原版Quest未完成，`goalVerified=false`。
Party子流程收据中两种新增摘要均为null，分别因为未读取RecruitmentVM报价、未进入Companion酒馆路线；
因此这个Run并未实测两项摘要。
整轮8条Native动作、11次真实模型决策、约86346输入/535输出token；
画面录制覆盖5768/5768帧并转换为54张关键帧后删除视频。
无崩溃/正式存档/Native自动存档，AutoSave 10→-1→10恢复、Save目录manifest不变，游戏/Host/ffmpeg进程清理通过。
Harness `Passed=true`只证明启动、收尾和证据门禁完成，不能当作产品目标成功。

`TestResults/20261026-010410`是在Observer schema 27和PartySize自动VillagersInNeed恢复改动合入后跑的真实`auto:reliable`Campaign。
AI自行完成教程后续通知/旗帜卡片/家族名/旗帜确认；
Companion多次受阻，Gold在ES3售卖粮食，PartySize在town_ES6读取到8个Volunteer报价，其中7个可用且当前Gold可负担，之后FreeLLMAPI 502阻断了招募决定。
当前StoryMode自然流没有再次进village_ES3_2，所以CharacterId gate和村民“先处理别的事”分支未得到实机验证。
Host最终在81个模型决策、53条Native动作、269511输入/7461输出Token后停止，EYC未完成。
复核Root receipt和My Documents AgentRuns response events发现Native snapshot含`"characterName":"劫匪""heroId":null`：AgentObserver新增CharacterName后漏了下一字段分隔逗号，导致原版Bandit对话MapState响应成为无效JSON，Host在NativeMailbox读取时终止。
已补`prependComma=true`，并让Check-Docs锁定该分隔符约束；
`TestResults/20261026-024216`AgentHostPackage通过（233 Provider、16 Campaign、9 BattleSimulation自测，模型/Native命令0），`TestResults/20261026-024428`Docs通过。
下一项窄验证应重新运行一个原版当前地图对话的Native切片，确认当前Character/Hero字段序列化可被Host解析；
随后再用真实AI自然到村验证schema27 CharacterId识别和拒绝Villa启动路线。
全Run未崩溃、未写正式存档/Native自动存档，AutoSave 10→-1→10恢复、存档目录manifest不变，进程和视频清理通过；
阶段`Passed=true`不代表EYC完成。

`TestResults/20261026-024929`EncounterSurrender窄Native回归在当前schema27的实际Bandit会话中读取到`conversation.characterId=looter`、`characterName=劫匪`、`heroId=null`，随后通过原版Fight/SendTroops前置、Surrender、captivity后验并成功收尾；源档SHA一致、Host/游戏进程停止。它正好覆盖`TestResults/20261026-010410`触发过的非Hero对话对象类型并确认补逗号后的Snapshot是完整JSON，不代表StoryMode村民拒绝分支已实机通过。

## 主要来源

- Voyager: https://github.com/MineDojo/Voyager
- Mineflayer: https://github.com/PrismarineJS/mineflayer
- Malmo: https://github.com/microsoft/malmo
- MineRL: https://github.com/minerllabs/minerl
- MineDojo: https://github.com/MineDojo/MineDojo
- MineStudio: https://github.com/CraftJarvis/MineStudio
- DEPS: https://github.com/CraftJarvis/MC-Planner
- GITM: https://github.com/OpenGVLab/GITM
- VPT: https://github.com/openai/Video-Pre-Training
- STEVE-1: https://github.com/Shalev-Lifshitz/STEVE-1
- JARVIS-1: https://github.com/CraftJarvis/JARVIS-1
- Mindcraft: https://github.com/mindcraft-bots/mindcraft
- MCU: https://github.com/CraftJarvis/MCU


TestResults/20261026-174205使用FreeLLMAPI本机目录为
eady的qwen3.8-27b执行无游戏真实模型分类：路由到ovh/Qwen3.8-27B，完成 supported-village-tools-quest分类，527输入/188输出tokens，0 Native命令。随后自然StoryMode首次真实接管仍未产生命令：Host对当前EYC菜单状态选择
equired_tool_call输出格式，FreeLLMAPI回HTTP 502（allbackAttempts=1）、0决策/0动作；Campaign在教程跳过后自然激活EYC，未改存档/关闭Autosave恢复/游戏无崩溃，Host退出后交还玩家控制。这说明无游戏分类成功不等于带行动目录的模型可用，且provider失败发生于Native动作前；qwen3.8-27b随后目录标记exhausted，停止重试。

TestResults/20261026-180613将当前配置临时覆盖为FreeLLMAPI qwen3.6-27b做一条无游戏生产分类请求，收到HTTP429/Retry-After=85秒，因本次Provider Smoke显式90秒请求预算不足以覆盖85秒等待加最小20秒重试预算而安全失败，没有模型决策或Native命令；目录此前标ready不代表当前可执行。该模型的FreshStoryMode Host单请求预算为300秒，可覆盖此已观察等待窗；下次自然StoryMode单次尝试使用qwen3.6-27b验证完整Campaign Host实际可恢复性，不重复重试qwen3.8或缩短Retry-After。


TestResults/20261026-173814的FreeLLMAPI默认用户路由
vidiallama-3.2-11b-vision在无游戏Provider Smoke中返回HTTP503，0决策/0动作；模型目录虽然显示ready，但真实上游调用未成功。TestResults/20261026-174205把请求限制为一次小型EYC目标分类，qwen3.8-27b经ovh/Qwen3.8-27B成功返回 supported-village-tools-quest分类（527输入/188输出token，0 Native命令）。随后完整自然StoryMode TestResults/20261026-175234却在输出格式切换到
equired_tool_call时收到HTTP502，0决策/0动作；
该模型当前已被FreeLLMAPI标为exhausted。
这个差异说明分类Smoke不能证明行动目录请求协议可用。
TestResults/20261026-180613的qwen3.6-27bSmoke收到429 Retry-After=85秒，但单次Smoke有90秒总预算，按Native最小重试预算判定不可等待并停止，没有重放。
之后完整自然战役 TestResults/20261026-181615采用300秒生产请求预算，自然激活EYC；
模型请求先等85秒再发，下一次429带Retry-After=585秒，超出本次300秒界限，Host以provider-http-error结束，0决策/0Native动作。
TestResults/20261026-182645FreeLLMAPI uto:reliable路由尝试17次后仍HTTP502，日志摘要可读到的候选包括custom OpenAI gpt-4.1-nano额度不足及Google Gemini 3.5/3.6/3.8 forbidden；
TestResults/20261026-183324查询gemma-4-31b-it时本地目录已标xhausted，Harness在发出推理前安全拒绝。
上述几次完整自然Campaign均在Tutorial skip/EYC激活后失败，未发Native命令，无存档修改/崩溃，Host/Game/Autosave恢复通过。
当前直接障碍从Host协议/游戏交互前移为FreeLLMAPI上游可用凭据/额度或模型路由能力；
先恢复至少一个可承担结构化工具请求的可用免费Provider，再继续两个StoryMode通关门禁，不再重复上述已失败路由。


TestResults/20261026-184919再次对FreeLLMAPI当时目录标ready的qwen3.6-27b做无游戏真实Provider Smoke，单请求预算150秒；上游两次返回429，第一次Retry-After=85秒已实际等待约85秒，第二次Retry-After=75秒加最小重试预算超出剩余时限而安全停止。结果是0决策/0Native命令；之后目录状态由ready转exhausted，未发起StoryMode，也没有重放此前请求。该复测确认提升Smoke时间预算仍未获得可用Qwen响应；当前应先恢复/添加有效上游Provider key，不继续对Qwen/OVH路线试探。


经FreeLLMAPI上游文档核验了一个可供用户配置的候选：FreeLLMAPI注册了需用户Key的Groq OpenAI兼容提供商（[FreeLLMAPI平台目录](https://github.com/tashfeenahmed/freellmapi/blob/main/docs/en/providers/01-supported-platforms.md)）；
Groq官方qwen/qwen3.8-27b页面列出Tool Use与JSON Schema能力（[Groq Qwen 3.8文档](https://console.groq.com/docs/model/qwen/qwen3.8-27b)）。
Groq文档同时说明Tool Use与Structured Outputs不在同一请求中并用；
Chronicle Provider当前根据目录能力二选一输出格式，仍须真实AllowedActions smoke验证。
FreeLLMAPI尚未配置/实测Groq Key，且当前Qwen别名曾被路由到OVH，所以这只是待验候选，不是当前可用路由。
拿到一个免费上游Key后，先走无游戏结构化动作请求，确认X-Routed-Via和Native动作格式，再启动自然StoryMode，不再把
eady或分类Smoke当作闭环证据。


TestResults/20261026-191500改用FreeLLMAPI keyless kilo-auto做单次Provider Smoke；模型目录曾显示ready，Host未到游戏/Native层，网关返回HTTP429并标记reeLlmApiPoolExhausted=true、Retry-After=82800秒（约23小时），0决策/0Native命令。该Kilo池已因IP/共享free额度耗尽，不重试。至此本机当前可见的OVH Qwen、Groq候选未配置、NVIDIA、Gemma与Kilo路线中，尚无可完成结构化模型调用的上游；继续轮询/换模型ID不能替代有效Provider密钥。

## 运行日志（不进入默认上下文）

2026-10-26 起的每次真实运行、诊断与续跑记录在 [RUNLOG.md](RUNLOG.md)。本文件只保留持久技术事实、机制契约、未知、分母定义与验收规则；新的运行记录写进 RUNLOG，不再回流到此处。
### 自主运行对手夹具与 visual 模式边界

`visual-opponent-fixture` 生成的敌队是 `chronicle_harness_looters`（3 名 looter，敌方 AI 开启，`SetMoveEngageParty` 主动交战），MainParty 名册与背包保持不变，且不播种 `seedVisualLoot`。`mod/AgentObserver.cs:430-435` 的 `mapPartyTargets` 无半径上限，所以模型看到这支队伍表示它当时确实可见；没有看到时也不能归因于观察口径太窄。

三处 visual Harness 特权的模式判断原本各写一份列表，新增模式漏改会分别导致输入锁拒绝、`captureFrame` 被拒和失败帧缺失。现在 `mod/HarnessScreenModes.cs::IsCurrent()` 是唯一来源；`smoke` 仍只属于输入锁例外。`SubModule.cs` 的 fixture 构造通过 `CreateDisposableHostileFixture` 参数化，但保留旧 battle-fixture 断言所需的 19/11 敌人与单人主角语义；其 canonical hash 在 `harness/HarnessResearchReadiness.ps1` 中精确审查。

真实模型证据：`TestResults/20261126-live-host-opponent3` 看见并进入两次战斗，但 1 对 3 时自动驾驶撤退，40 决策后仍未形成可卖战利品；`20261126-live-host-opponent4` 的 1 敌夹具没有战斗事件。这些是决策层缺口，不是 Native 拾取/出售链缺口（后者由 `BattleLootSale` 17/17 证明）。


契约 7.733 目录事实：原生 `HandleMove`（`mod/Actions/ChronicleAgentProtocol.Actions.Map.cs`:169-174）要求 Campaign Map 无 Native 菜单、Escape 菜单、Inquiry、active Encounter，且 `MobileParty.MainParty.CurrentSettlement == null`；村庄/城镇菜单打开时（例如 `menuId=village`、`encounterActive=true` 但 `encounteredPartyId==currentSettlementId`，此时 `AgentHostCampaignStateFacts.IsActiveEncounter` 为 false 因其属 `IsNativeLocationMenu`）`AgentHostCampaignLoop.BuildActionCatalog` 原先仍只发裸 `move`，模型只能反复被拒。契约要求：该状态目录只列当前 `available && enabled && isLeave` 菜单选项的单个 `menuSelect`（`MenuId`=当前 `menuId`，`OptionId`=这些 leave id），Host 侧预先拒绝 `move` 并给 `host-action-blocked-by-open-native-menu`，原生拒绝回执给 `native-action-blocked-by-open-native-menu` 并附 leave 恢复步骤；无可用 leave 时动作与控件目录都为空，循环停止而非重发被拒 move。市场/任务菜单选项仍只属于各自目标切片，不在战役循环出现。配套传输事实：`NativeMailboxClient.ExecuteCampaignActionAsync` 的战役白名单原本只有 mapSettlementTargets/continueSceneNotification/incidentSelect/move，Host 一旦列出 `menuSelect` 就会以 `native-action-not-in-campaign-loop-scope` 失败；契约要求 `ValidateCampaignAction` 允许 `menuSelect` 且仅接受两个非空 `menuId`/`optionId`。另：招募 catalog 的 `legalTuples` 里 `cost`/`ownerName` 是展示字段，不是动作参数；provider 只能发送 `arguments` 数组声明过的键，否则 `provider-argument-unavailable`。

契约 7.734 成功路径事实：原版 Journal 的最后一个目标一旦在交易内达成，`Campaign.QuestManager.Quests.Where(IsOngoing)` 立刻不再包含 `rebuild_player_clan_storymode_quest`（`mod/AgentObserver.cs:52`），因此"售出后任务不在 state.quests 中"是**完成**的正常表现，不是非法状态。判定必须以原生 `storyModeEstablishClanStatus.status == completed` 为准（`mod/AgentObserver.cs:344-353` 从 QuestManager 出 active，否则读 StoryMode 阶段的 Journal 历史）。只有该证据齐备才允许跳过售出后 Journal 复读，并把售出前快照标为 pre-action。

契约 7.735 验收事实：确定性 provider 真机在 `TestResults/20261128-054224-deterministic-eyc` 达成 `native-establish-your-clan-quest-success-verified`，收尾原生观测为 `storyModeEstablishClanStatus={status:completed, source:native-old-quest-journal, title:建立你的家族}`、quests 只剩两条支线任务、gold 2319 / members 25 / renown 76.3。因此 EYC 切片的验收不能套用"单次到达"预算（该 run 有 4 次成功 move），也不能要求 provider 输出 done，并且必须在 `objectiveSnapshot` 缺失时接受 `completionEvidence`。

契约 7.736 路线耗尽事实：一次 safe-settlement 刷新到达一个没有新机会的定居点，不能证明 `renown`/`partySize` 路线在地图上不存在；`TestResults/20261128-060255-deterministic-eyc` 就是单次刷新被打断后立即报 `no-current-integrated-route-available`。父循环现在保有 `MaxSafeSettlementRefreshAttempts=3` 次有界刷新，失败的目的地进入 `excludedSettlementIds` 以免原地重试，已到达或已路由战斗时不重试。

契约 7.737 取证供给事实：专属 save 克隆的字节不变不等于"世界状态未注入"——`visual-opponent-fixture` 会在运行时生成一支一次性敌对 bandit，用于保证 Renown 路线有可追击机会；夹具回执必须写 `NoGameWorldStateInjected=false` 与 `InjectedWorldState`，不能用文件哈希相同冒充无注入。机会供给由夹具负责，看见/追击/战斗/胜利/renown 增量/招募/出售仍必须由 Host 的真实原生动作与回执证明。

契约 7.738 游戏内 UI 事实：玩家明确表示 HTML 决策时间线难用，要求游戏内专属 UI 并区分普通/调试信息层。Host 每次 provider 决策/失败写 `%Documents%\Mount and Blade II Bannerlord\AgentRuns\ChronicleAgent\agent-live-status.json`（原子替换、debug 观察截断 24KB）；mod 用非焦点 GlobalLayer 上的 GauntletLayer 读取它，F7 显示/隐藏、F6 普通/调试，面板永不抢焦点或阻塞输入（`ScreenManager.AddGlobalLayer(..., isFocusable: false)`）。面板只是观察窗：胜负/奖励仍以原生回执为准。

契约 7.739 接管事实：玩家按 F10 接管身体时，mod 写 `agent-control.json`（`hold=true`，`reason=player-takeover`），Host 在写下一个原生动作命令前等待该文件释放，`reason=escape-menu` 用于 ESC 菜单打开期间；F10 再按一次交还，F9 结束 Agent。Agent 拥有输入时 `GameKey.IsDown/IsPressed` 在 `MapHotKeyCategory` 上被前缀拦截（`MapTimeStop`/`MapTimeTogglePause`/`MapTimeFastForward`/`MapTimeNormal`），ESC 不在拦截范围。真机截图取证见 TestResults/20261128-081358 与 20261128-081633。

契约 7.776 事实：自动化运行（CHRONICLE_HARNESS_MODE 非空）下 mod 强制 WS_EX_NOACTIVATE + SW_SHOWNOACTIVATE，且 WM_MOUSEACTIVATE 返回 MA_NOACTIVATE(3)，窗口不再抢前台/抓指针；harness/HarnessWindowGuard.ps1 让 Agent-Cli 启动前记住用户前台窗口、启动后 60 秒内交还。实测加载期 44 秒采样 STOLEN_SAMPLES=0/22，FINAL_STOLEN=no，mod 日志 noActivate=True|captureMode=True（TestResults/_tmp/probe-foreground5.log）。玩家非 harness 启动仍为普通可交互窗口。

契约 7.775 事实（基线）：自由地图静置 60 秒 campaignDay 恒 91077.375（tc=Stop）；回答询问并发 move（completed, target=town_ES3）后再静置 60 秒仍是 91077.375、moving=False、tc=StoppablePlay（TestResults/_tmp/probe-clock-baseline.log、probe-move-rate.log）。焦点/时钟锁/模式/遭遇/询问/菜单均已排除，下一步在 mod 内加 tick 计数与 CampaignDt 暴露，判定引擎是否在 tick。

契约 7.774 事实（进展）：`inquiryOpen` 改为直接取 `ChronicleInquiryAdapter.IsInquiryOpen`（并发布 `inquiryActiveGameState`）；隐藏询问是 StoryMode 通知（kind=YesNoInquiry, storyModeStartupKind=tutorial-skip-notification）。用 `respondInquiry -InquiryToken ... -InquiryChoice affirmative` 答掉后，`move` 首次被原生接受（completed, target=town_ES3），但 `moving=False`、`campaignDay` 仍 91077.375、`timeControlModeLocked=False`；保持窗口前台同样如此（TestResults/_tmp/probe-focus.log）→ 焦点不是原因。下一步量基线：自由地图静置 60 秒 campaignDay 走多少。

契约 7.773 事实（决定性）：`training_field_leave` 一次即可清空 menuId 且 encounterActive=false；但 move 仍被拒，守卫自报 `inquiryOpen=True`（来自 ChronicleInquiryAdapter.IsInquiryOpen）而观察层 `context.inquiryOpen=false`——两个事实源矛盾，守卫用 adapter 侧。7.768–7.772 的时间冻结最终都归因于这只隐藏的 Native 询问。下一步让观察层与 adapter 同源并把它答掉。

契约 7.772 事实（决定性，无模型探针 TestResults/_tmp/probe-move.log）：夹具加载后 `menu=training_field_menu, encounter=True, tc=Stop`，`HandleMove` 前置守卫（ChronicleAgentProtocol.Actions.Map.cs:172）直接拒绝 move（status=rejected），因此队伍不动、campaignDay 恒为 91077.375。7.768–7.771 的“时间冻结”由此解释；下一步夹具必须先把训练场遭遇走完（training_field_leave 直到 encounterActive=false 且 menuId 空）再进定居点菜单。

契约 7.771 事实：对照实验排除了窗口失焦——保持游戏前台 95 秒后同一夹具仍 `town-trade-move-time-frozen`（campaignDay 恒 91077.375，TestResults/20261128-194846）。等待记录同时显示 `gameState=MapState, inquiryOpen=false, escapeMenuOpen=false, paused=false, timeControlMode=StoppablePlay, partyIsMoving=false`（30 次一致）。下一步要用 `harnessMapDiagnostics` 读引擎侧 PartyMoveMode/IsMoving/时间速度，与观察层对比。

契约 7.770 事实：等待窗口放大到 300 并以 campaignDay 是否变化判定冻结（连续 30 次不变 → `town-trade-move-time-frozen`）。真机 `TestResults/20261128-194528` 证明发起 move 后 Campaign 时间 30 秒内一格未走（91077.375 首尾相同），而等待里 `timeControlMode=StoppablePlay`、决策观察里是 `Stop`——不是距离远，是时间冻住。下一步验证是否为窗口失焦/最小化导致的引擎暂停（对照实验：保持游戏前台再跑同一夹具）。

契约 7.769 事实：`TownTradeActions` 增加 `resume`、`ValidateTownTradeAction` 放行 `resume{}`，循环在 `IsStalledNativeSettlementMove` 为真时发原生 resume；真机 `TestResults/20261128-193905` 该分支从未命中（无 `town-trade-move-resumed`）——该判定要求 `timeControlMode == "Stop"`（AgentHostNativeMapMovementMonitor.cs:196），运行期实际是 `StoppablePlay`，但 campaignDay 不动且 isMoving=false。需先查 StoppablePlay 下时间不推进的成因。

契约 7.768 事实（决定性）：贸易切片 45 次等待中 `partyIsMoving=false`、`campaignDay` 恒为 91077.375、`timeControlMode=StoppablePlay`，而决策观察里是 `Stop`——`move` 回执 completed 但队伍没进入移动，时间也没推进。EYC 的 run 里 campaignDay 会变（91077.489），说明移动链路在那边是通的。下一步二选一：发起 move 前恢复正常时钟并记录该显式动作，或把这条切片改为只买当前已开市城镇（把移动需求移出）。

契约 7.767 事实：`BuildActionCatalog` 在“已在定居点且菜单未打开”时改为提供 `menuSelect{MenuId: ResolveSettlementMenuId(...), OptionId: trade}`；移动中改为被动等待（`town-trade-passive-move-wait`，1s 重读，上限 MaxPassiveMoveWaits=45，超出抛 `town-trade-move-never-arrived`）。真机 `TestResults/20261128-192424`：3 决策/2 动作，move 发出后 45 秒窗口内队伍始终没到达——新边界是“移动没有推进”，需先查 `timeControlMode` 与 `party.isMoving` 再定修法。

契约 7.766 事实：mod 的 `menuSelect` 现在可在“队伍站在定居点且无当前菜单”时按请求 `menuId` 激活该菜单（激活后必须 `StringId` 匹配，否则拒绝）。真机 `TestResults/20261128-185210` 结果不变（4 决策/2 动作，`town-trade-no-safe-native-action`，`menuId=<none>`），说明循环未发出 `menuSelect`——缺的是 `BuildActionCatalog` 在 MapState 下、站在城镇且菜单未打开时的候选。该 mod 能力尚未被真机触发。

契约 7.765 事实（进展）：贸易循环起始判定报出确切事实后，真正拦住它的是打开的 Native 询问（`inquiry=True`）；夹具用 `respondInquiry -InquiryToken -InquiryChoice` 解析后，真机 `TestResults/20261128-184706` 首次执行原生动作：`decisions=4, actionsExecuted=2`，停在 `town-trade-no-safe-native-action`（`buyOfferCount=0`，自由地图无报价）。另修：mod 发布的空 `partyScreen` 节点按无屏处理（`IsInactivePartyScreen`）。

契约 7.764 事实：夹具改为按 `harnessActivateSettlementMenu` 回执的 `optionIds` 选 trade 项并校验 `partyScreenMode`；真机 `TestResults/20261128-183050` 仍然 `resultKind=town-trade-buy` + `failureCode=town-trade-free-map-or-native-trade-required`（1 决策/0 动作），而夹具侧 `partyScreenMode` 匹配 `Trade` 未抛错——循环前置判定与夹具判定用的不是同一事实源，需对齐观察字段。

契约 7.763 事实（已达成）：根因是 `harness/Test-AgentLiveModelLoop.ps1` 的 town-trade 分支残留“优先 all-supported”逻辑，导致请求恒为 42 个动作；改回只用 catalog `town-trade` profile 后，真机 `TestResults/20261128-182551` 得到 `allowedActionNames=9`、`townTradeSetMatched=true`、`resultKind=town-trade-buy`，切片**首次真正进入循环**（决策 1/动作 0），随后以 `town-trade-free-map-or-native-trade-required` 停止——夹具没真正进入原生 Trade 屏。

契约 7.762 事实：mod 支持 `CHRONICLE_AGENT_ALLOWED_ACTIONS` 覆盖（字符串替换请求里的 `allowedActionNames`），live 测试在启动游戏前设置该变量；真机 `TestResults/20261128-181659` 仍收到 42 个动作（`townTradeSetMatched=false`，`resultKind` 仍为 autonomy）——环境变量未到达 mod。Agent-Cli 内无 `Start-Process`/`Process.Start`，游戏可能由 Harness 之外的路径拉起。下一步改走 Harness 能写的 `MCM/Global/ChronicleFramework/ChronicleAgentSettings.json` 增加“每切片动作集”字段。

契约 7.761 事实（决定性）：Host trace `campaign-request-action-set` 显示真机收到的 `allowedActionNames` 与 `mod/AgentHostRuntimeController.cs:448` 的请求串逐项一致（含 missionSceneAgents/partyLootTransferOne/barterAutoBalance），`townTradeSetMatched=false`——即 Host 由 **mod 运行时控制器**启动并携带它自己的动作集，Harness live 测试里的 `$allowedActions` 从未生效。这解释了 7.758–7.760 的全部失效。修复方向：让 mod 启动 Host 时接受 Harness 指定的动作集，或由 Harness 直接接管 Host 启动。

契约 7.760 追加核对：`TownTradeActions` 常量与 Host catalog 的 `town-trade` profile **完全一致**（9 个：mapSettlementTargets, move, menuSelect, tradeOptions, trade, tradeConfirm, tradeCancel, tradeCancelChanges, inventoryDone），所以上一轮“集合不相等”的推断不成立；但加上“请求含 TownTradeActions 即走贸易循环”的覆盖后真机仍跑 EYC（`resultKind=storymode-establish-your-clan-autonomy-loop`），说明实际请求里携带的动作名并非这 9 个（覆盖未触发即为证据）。下一步要抓请求侧的真实 `allowedActionNames`（例如在 Host 落盘请求体），而不是继续猜条件。该覆盖改动已 `git stash`（可恢复），未提交。

契约 7.760 已证实（证据 `TestResults/20261128-160403` 的 `AgentHostCampaignLoopResult.json`）：`resultKind = storymode-establish-your-clan-autonomy-loop`，`goalClassification` 无值——那次运行执行的是 **EYC autonomy 循环**，城镇贸易循环从未被调用。因此 7.758 的“贸易切片跑起来了”正式撤回；`-TownTradeFromStoryMode` 在 StoryMode 存档上只会跑 EYC。要拿到买入收据，必须改用**不带原版 EYC 任务的自由战役夹具**（或先关闭该 Quest），并确认 `resultKind` 是 town-trade。

契约 7.760 补充（重要）：`AgentHostTownTradeLoop` 的被动等待显式传 `monitorVisibleBandits: false`（`AgentHostTownTradeLoop.cs:152`），真正会产出该打断码的是父级 `AgentHostCampaignLoop.cs:1040-1058`，且仅在 `HasObservedEstablishYourClanQuest(...)` 为真时开启。配合“本轮无任何 `town-trade-*` 阶段记录”，最可能的真相是：StoryMode 夹具下 Host 把目标分类成 autonomy 路线，实际跑的是 EYC 父循环（含 gold 子流程），贸易循环根本没被调用——之前的“贸易切片跑起来了（9 决策/16 动作）”应据此降级为未证实。下一步必须先看 `goalClassification` 与 `objectiveRuns` 再判定。

契约 7.760 机制事实（未实现）：`AgentHostNativeMapMovementMonitor` 是被动监视器——可见敌对匪徒出现时发原生 Pause 并回传 `native-visible-hostile-bandit-interrupted-settlement-move` 作为“交给遭遇流程”的信号；贸易循环把它当终止条件才是问题所在。下一步按其语义做有界交接（遭遇→既有战斗入口；已清除→清 move 重挑城镇），有界次数后仍按原码终止。

契约 7.759 收正：`native-visible-hostile-bandit-interrupted-settlement-move` 由 `agenthost/AgentHostNativeMapMovementMonitor.cs:34` 产生（移动监视器），不是父级分派入口；7.759 里“打断发生在进入循环之前”的说法据此存疑，下一步应直接在移动监视器/其调用方实现打断收敛，而不是另加一层。

契约 7.759 事实：`AgentHostTownTradeLoop` 新增有界遭遇等待（最多 20×1s，写 `town-trade-encounter-waited`）；真机 `TestResults/20261128-160403` 仍在 10 决策/17 动作以 `native-visible-hostile-bandit-interrupted-settlement-move` 结束且无 `town-trade-*` 阶段，证明打断发生在进入循环之前，循环内等待未被走到。

契约 7.758 事实：TownTrade 在 StoryMode 夹具下改请求 Host 发布的 `all-supported` 集（非 StoryMode 仍用 `town-trade`）；真机 `TestResults/20261128-160008` 动作集校验通过并真正进入贸易循环（9 决策/16 动作），被可见敌对匪徒打断于 `native-visible-hostile-bandit-interrupted-settlement-move`。循环目前只有 `town-trade-encounter-out-of-scope` 的拒绝，缺 EYC 那样的打断收敛。

契约 7.757 事实：TownTrade 夹具准备新增“先退出 `training_field_menu`”一步；真机 `TestResults/20261128-155612` 夹具通过、Host 启动后立即失败于 `establish-clan-autonomy-action-set-unavailable`（决策 1、动作 0）——StoryMode 存档让目标分类走 autonomy，而切片请求的是 TownTradeActions，动作集不等即拒。需改请求 `AllSupportedActions` 或改用无 EYC 任务的贸易夹具。

契约 7.756 事实：`harnessActivateSettlementMenu` 回执新增 `optionIds`（`GameMenuOption.IdString`）。真机 `TestResults/20261128-155311` 显示该存档读进来时停在 `training_field_menu`（选项 `training_field_enter`/`training_field_leave`），并不在村庄菜单——前几轮“菜单没打开/选项名不对”的归因不成立，TownTrade 夹具必须先走完教程退出路径再进定居点菜单。

契约 7.755 事实：新增 Harness-only `harnessActivateSettlementMenu`（`GameMenu.ActivateGameMenu(menuId)` + 回读 `CurrentMenuContext.GameMenu.StringId` 校验，visual-capture/Harness temp/MapState 限定），CLI 同名通道；TownTrade 夹具先激活菜单再 `menuSelect trade`。真机 `TestResults/20261128-155006` 仍报 `menu option not found`（`HandleMenuSelect`）——菜单能激活，但该菜单没有 `trade` 选项；下一步要读菜单实际选项 id。

契约 7.754 补充取证（未实施）：反编译确认 `TaleWorlds.CampaignSystem.GameMenus.GameMenu` 提供 `public static void ActivateGameMenu(string menuId)`、`SwitchToMenu(string)`、`ExitToLast()`，且 `Campaign` 内部正是调用 `GameMenu.ActivateGameMenu(genericStateMenu)` 来设置 `CurrentMenuContext`。因此 TownTrade 夹具准备的正路是激活定居点菜单 id（village/town）后再走 `menuSelect trade`，而不是 `move`。

下一步线索（未实施）：mod 已有 `GameMenu.ActivateGameMenu("menu_captivity_end_wilderness_escape")` 先例（`mod/HarnessCaptivityObservationFixture.cs:66`），定居点菜单大概率可用同法激活（village/town 菜单 id），之后再走已有 `menuSelect trade`；这需要一个 Harness-only mod 动作 + CLI 通道 + 真机验证，是产出城镇贸易买入收据的前置。

契约 7.754 事实：TownTrade 夹具的“重进城”兜底（`mapSettlementTargets` + `move` 到当前定居点后 `menuSelect trade`）无效——真机 `TestResults/20261128-154050` 仍报 `menu option not found`，原生不会因 `move` 重新设置 `CurrentMenuContext`。买入收据仍缺，需要真正的定居点菜单入口。

契约 7.753 事实：CLI 新增 `menuSelect`（`-MenuId`/`-OptionId`），TownTrade 夹具准备用它打开贸易屏并回读 `partyScreenMode`；真机 `TestResults/20261128-153608` 在准备阶段失败：`menu option not found`（`HandleMenuSelect`），因为读档后 `menuId` 为空、原生没有当前菜单。买入收据仍缺；下一步是补“进入定居点菜单”的原生动作。

契约 7.752 事实：评测脚本新增 `-TownTradeFromStoryMode`（克隆源存档并传 `-TownTradeLoop`），live 测试新增 TownTrade 前置条件（自由地图或已发布 trade 选项的定居点菜单）。真机 `TestResults/20261128-152713` 在入口处确定性拒绝（未发模型动作），因为现成夹具停在定居点但菜单关闭；买入收据仍缺。

契约 7.751 事实：遭遇入口分支（`IsNativeMissionScene` → `WaitForHandledMissionModeAsync`）不再接管 `mode=StartUp` 的地点任务（`IsStartUpLocationMission`），Town/Tavern 继续走 Leave/对话/交易路径；会话表面放行同样排除 StartUp。此改动修复了 b96b29d 就已存在的 `companion-provider-failure-recovery-selftest-failed`（`--provider-self-test` 现为 EXIT=0）。town-trade 分派接受 `AllSupportedActions`，为 EYC 复用买入腿准备；但该 slice 仍无 evaluation wrapper，live 直跑被“地图夹具不得停在定居点”拒绝。

契约 7.750 事实：Mission 会话选项 id（adg:NNN）无语义，确定性 provider 改为按 Host 发布的 `optionTexts` 选离开/拒绝语义，无匹配时取最后一项（原版非承诺分支在末尾）；该规则先于通用动作优先级生效。真机 `TestResults/20261128-145609`：`adg:125 → adg:129 → adg:132`，`returnedToMap=true`，队伍首次从藏身处遭遇退回地图，随后跑满 160 决策/177 动作至 `gold-sale-budget-exhausted`，金币 1000→1011。

契约 7.749 事实：Harness 启动的 Host 是 `agenthost/bin/Release/net8.0/ChronicleAgentHost.dll`，新增 `Assert-AgentHostBinaryIsFresh` 在 Release DLL 早于源码时于启动游戏前抛错（7.748 的“未验证”即由此产生）。Stealth 场景（`villa_singular_c`）的 Mission 会话会发布 clickable 选项而 `ConversationAgents` 为空、`IsConversationInProgress=false`，`DoOption` 必抛 `ArgumentOutOfRangeException … UpdateSpeakerAndListenerAgents`（4 次 400ms 重试同错）；观察因此新增 `conversation.addressable/flowActive`，Host 以 `native-mission-conversation-surface-not-addressable` 结束目标而不是重试或换台词（真机 `TestResults/20261128-144808`，18 决策/24 动作）。

契约 7.748 事实（未验证）：入口门改按**会话表面**放行（`HasHandledMissionConversation`：`mission.conversation` 的 `inProgress`／`sentenceText`／clickable 选项任一存在即算可行动），Stealth 等非 Conversation 模式只要发布会话就进入同一有界分支；会话表面中途消失写 `objective-mission-conversation-surface-ended` 重新规划。真机 `TestResults/20261128-141945` 复跑仍以 `native-mission-entry-mode-unavailable` 结束（18 决策/24 动作），失败 detail 同时显示 `mode=Stealth` 与两个 clickable 选项——代码判定未经验证，先要固定“运行中的 Host 是哪个二进制”的证据链。



契约 7.747 事实：Host `ResolveMissionConversationAsync` 用原生 clickable 选项驱动 Mission 会话（上限 16 决策，只接受目录内 OptionId），`NativeMailboxClient` 白名单新增 `missionConversationSelect/Continue`。真机 `TestResults/20261128-140539`：6 决策 6 动作 `returnedToMap=true`，对话首次走通。随后 `mode=Stealth`（`villa_singular_c`）场景 60s 无受支持模式 → `native-mission-entry-mode-unavailable`，`missionLeave` 只接受友好地点 Mission，Stealth 无有界动作面。

契约 7.746 Mission 会话事实：Mission 内会话管理器是 `TaleWorlds.CampaignSystem.Conversation.ConversationManager` 的**另一个实例**（地图会话同类不同实例），`dialogueSelect` 打不到，`missionLeave` 只对 Tavern 生效。Mission 观察新增 `conversation{inProgress,sentenceText,hero,options}`；mod 新增 `missionConversationSelect`/`missionConversationContinue` 动作。Host 有界循环待接入。

契约 7.745 任务场景事实：遭遇可直接进入 `MissionState`；`IsNativeMissionScene`+`WaitForHandledMissionModeAsync`（60s 等 `Deployment`/`Battle`/`Conversation`）统一入口，战斗交给 `AgentHostBattleMissionLoop`。Mission 内 `Conversation` 场景下 `missionLeave` 被 Native 拒绝（`TestResults/20261128-132409`，四次 rejected），`dialogueSelect`/`dialogueContinue` 只作用于 `Campaign.Current.ConversationManager`，故当前无法通过对话场景；下一步是 mod 侧 Mission 会话表面。

契约 7.744 玩家窗口事实：引擎 `display_mode=0` 的原生窗口是 `style=0x14CA0000`（有标题栏、无 `WS_THICKFRAME`）+ `exStyle=0x08000100`（自带 `WS_EX_NOACTIVATE`）；`display_mode=1/2` 是 `0x94000000` 无边框 popup。玩家默认固定 `display_mode=0 / 1600x900 / 60fps`。`mod/AgentGameWindow.cs` 追加 `WM_MOUSEACTIVATE→MA_ACTIVATE`（点击置顶）、`ITaskbarList::AddTab`（任务栏）、`WM_NCHITTEST` 边缘 6px 缩放钩子，且不再保留 `WS_EX_NOACTIVATE`；捕获期的非激活由 harness 通过 `CHRONICLE_HARNESS_NONACTIVATING_WINDOW` 自己加撤。真机样本 `2026-11-28T05:09:46Z|pid=34808`。

契约 7.743 玩家窗口事实：`mod/AgentGameWindow.cs` 在加载后把本进程主窗口规范化为可交互窗口——去 `WS_POPUP`，补 `WS_CAPTION|WS_THICKFRAME|WS_SYSMENU|WS_MINIMIZEBOX|WS_MAXIMIZEBOX`，加 `WS_EX_APPWINDOW`、去 `WS_EX_TOOLWINDOW`；`WS_EX_NOACTIVATE` 只在 `CHRONICLE_HARNESS_MODE` 非空（捕获运行）时保留，玩家会话移除。诊断行 `agent-window-style|caption=…|thickFrame=…|appWindow=…|toolWindow=…|noActivate=…|captureMode=…`；真机样本 `2026-11-28T04:39:00Z|pid=41776`（captureMode=True）。

契约 7.742 窗口交还事实：Harness 捕获只保证窗口可见且不抢光标（`WS_EX_NOACTIVATE` + `SetWindowPos(...,0x0057)`），**不再移动/改尺寸/改 z 序**，也不再改写 `engine_config.txt` 的 `display_mode/display_width/display_height/max_framerate`；`Applied` 的几何条件是 `$geometryPreserved`（客户区 ≥320x200）。玩家拿回窗口用 `harness/Reset-GameWindow.ps1`（清 `WS_EX_NOACTIVATE`、抬前台、复位 1600x900/窗口化/60fps）。

契约 7.741 从零开局闭环事实：卖出切片遇到打开的 Native 遭遇时返回 `native-visible-hostile-bandit-interrupted-settlement-move` 交回父循环（不再是 `gold-sale-encounter-out-of-scope` / `gold-sale-free-map-required`）；父循环用 `IsEncounterInterruptionTermination` + `MaxEncounterClearedReplans=12` 在“重读到的地图已自由且原版任务仍 active”时写 `objective-encounter-interruption-already-cleared-replanned` 继续规划；`eyc-objective-attempt-checkpoint-write` 失败降级为 `eyc-objective-attempt-checkpoint-write-deferred`（建议性路由记忆，不是任务进度）。真机依据：`TestResults/20261128-11xxxx-deterministic-eyc-ChronicleEycDev-opening-20261126/AgentHostCampaignRun-01/Temp/AgentHostCampaignLoopResult.json`，开局检查点 `ChronicleEycDev-opening-20261126`（1000 金／1 人／声望 20）下四目标仍未达成，边界见 RUNLOG。

契约 7.740 输入门禁事实：Agent 持有身体时，玩家对 `Input.IsDown/IsPressed/IsReleased/IsKeyDown/IsKeyPressed/IsKeyReleased` 与 `Key.IsDown/...` 的读取（含鼠标键）全部被前缀拦成 false，只有 `Escape`、`F6`、`F7`、`F9` 和当前绑定的交接键例外；每次拦截写 `agent-input-guard|blocked=<键名>|total=<次数>`。真机交接闭环：`TestResults/20261128-101606`（InputToggle 场景 Passed=true，requests=1、resumes=1、holdEntered=1、holdReleased=2、hostStarts=1、probePass 行含 blockedSpace=True|blockedMouse=True）。Host 启动前折叠大小写重复的环境变量名（NO_PROXY 与 no_proxy 并存会让 ProcessStartInfo.EnvironmentVariables 抛异常），并给 StartOwnedHost 加异常兜底写 agent-host-start-exception。采集类 harness 阶段会把窗口临时改成 840x472/30fps，被强杀会残留；harness/Reset-EngineDisplayConfig.ps1 用于修复玩家侧显示设置。

契约 7.732 修正：EYC Renown 停滞的真因不是世界死锁，而是确定性 provider 的"leave 优先"启发式在遭遇菜单每次选逃跑；原生遭遇菜单提供 `str_order_attack`（Send Troops/BattleSimulation）时该选项才是推进 Renown 的正当路径。修正后真机完成原生战斗全链并达成 renown 50/50。招募动作 legalTuples 中 `confirmPartySizeWarning` 可能编码为 `[0]`（单元素数组），provider 必须展开为标量 0 才能通过 Host schema。四目标闭环剩余 partySize 招募未达，属招募子流程选择逻辑，不虚报通过。

契约 7.731 修正与边界：move 的 SettlementId 与 pursue 的 PartyId 实际在 decision request 的 observation.state.nearbySettlements / nearbyParties 中，无需跨步骤记忆；此前"目标不在 request"的结论已作废。确定性 provider 从当前 Native 观察推导目标后，真机首次完成原生城镇到达验证（safeSettlementRefresh completed native-settlement-arrival-verified）并处理途中劫匪中断。四目标闭环仍未达成的剩余原因是真实世界死锁：renown 停在 47-49/50、可见劫匪消耗完后反复 no-safe-action，partySize 容量锁需家族等级提升而家族等级需 renown 50。这是世界状态与 3B 小模型能力边界，确定性 provider 已完整驱动 Host→Native 链，不虚报闭环通过。

契约 7.730 闭环边界事实：确定性 provider 只接收当前决策请求的 observation/allowedActions/allowedControls，不含跨步骤原生回执。move 动作的 SettlementId 必须来自上一步 mapSettlementTargets 的原生 receipt（含 safe visible target ID），该数据只在完整 Host result 的 trace、不在 provider decision request 里。无状态规则 provider 因此无法选择 move 目标，会反复提交空参数动作直到预算耗尽。要完成四目标闭环，provider 需要跨步骤记忆（读取 previousActionReceipt 或 Host 在 decision request 暴露候选 ID），这不是简单启发式能覆盖；当前记为阶段①的确定性自跑边界，不虚报闭环通过。

契约 7.729 工具链事实：确定性 provider 是零外部凭据的规则化 OpenAI-compatible 端点，只在 loopback 提供 /v1/models 与 /v1/chat/completions。它返回与真实 provider-decision 一致的 decision JSON（目标分类 goalClassification、规划 selectEstablishYourClanObjective+ObjectiveId、动作 action+arguments；招募用完整 legalTuples）。它用于阶段①"自己能跑通"的真实 Host→Native 自跑验收，不改变 Host 决策校验、原生动作门禁或成本优先产品契约，也不代表真实模型能力。

契约 7.728 工具链事实：决策时间线面板收敛为唯一持久入口 `TestResults/DecisionTimeline.html`，默认扫描已有 run 的 `Temp/AgentHostProgress.jsonl` 并内置 run 切换器与 hash 深链；刷新命令 `pwsh -File harness/Run-Harness.ps1 -Phase DecisionTimeline`（无 run 参数）或 `pwsh -File harness/Export-AgentDecisionTimeline.ps1`。该面板只回放 Host 已经产出的观察/决策/子流程收据，不修改游戏状态、不代替产品界面。
契约 7.727 可见性事实：Harness 每次真实运行都写 `Temp/AgentHostProgress.jsonl`（逐条 provider-decision 含 observation/decision/allowedActions/token，以及 objective-subflow-result）。`Export-AgentDecisionTimeline.ps1` 把它导出为自包含 HTML 时间线，让模型和用户都能逐条看到"当时看到什么→决定做什么→原生后果"，不依赖浏览器 CLI 或外部服务；这是观察/测试入口，不改变游戏内玩家可见界面。
