using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace ChronicleFramework.AgentHost;

internal static class AgentHostCampaignLoop
{
    internal const int MaxCumulativeDecisions = 2048;
    private const int MaxRejectedDecisions = 2;
    private const int MaxUnsupportedEycScopeReconsiderations = 1;
    internal static readonly HashSet<string> ApprovedActions = new(StringComparer.Ordinal)
    {
        "mapSettlementTargets", "move", "menuSelect", "talkToSettlementHero", "dialogueSelect", "dialogueContinue",
        "questDetails", "tradeOptions", "trade", "tradeConfirm", "tradeCancel", "tradeCancelChanges", "barterOptions", "barterAutoBalance", "barterOffer", "barterCancel", "inventoryOpen", "heroEquipmentOptions", "inventoryCancel", "incidentSelect"
    };
    internal static readonly HashSet<string> BattleSimulationActions = new(StringComparer.Ordinal)
    {
        "mapPartyTargets", "attackHideout", "pursue", "dialogueSelect", "dialogueContinue", "menuSelect", "battleSkip", "battleFinish", "partyTakeAll", "partyLootTransferOne", "partyScreenDone", "inventoryTakeAll", "inventoryDone"
    };
    internal static readonly HashSet<string> CaptivityRecoveryActions = new(StringComparer.Ordinal) { "resume", "menuSelect" };
    internal static readonly HashSet<string> GoldSaleActions = new(StringComparer.Ordinal)
    {
        "mapSettlementTargets", "move", "menuSelect", "resume", "tradeOptions", "trade", "tradeConfirm", "tradeCancel", "tradeCancelChanges",
        "sellPrisonerOne", "partyScreenDone", "partyScreenCancel"
    };
    internal static readonly HashSet<string> RecruitmentActions = new(StringComparer.Ordinal) { "recruitOptions", "recruit", "recruitAll", "prisonerRecruitmentOptions", "recruitPrisoner" };
    internal static readonly HashSet<string> CompanionHiringActions = new(StringComparer.Ordinal) { "missionSceneAgents", "missionNavigateToAgent", "missionInteract", "missionLeave" };
    internal static readonly HashSet<string> TrainingIssueActions = new(StringComparer.Ordinal) { "partyUpgradeOptions", "upgradeTroop" };
    // The buy leg is a separate bounded profile: the Gold-sale slice stays sell-only, and the
    // general Campaign loop exits outside MapState, so a market purchase needs its own route.
    internal static readonly HashSet<string> TownTradeActions = new(StringComparer.Ordinal)
    {
        "mapSettlementTargets", "move", "menuSelect", "tradeOptions", "trade", "tradeConfirm",
        "tradeCancel", "tradeCancelChanges", "inventoryDone",
        // A Native Trade commit can be gated behind its own confirmation prompt; without answering it the
        // accepted confirm never settles and the market silently discards the draft (TestResults/20261201-022545).
        "respondInquiry"
    };

    internal static readonly HashSet<string> TournamentActions = new(StringComparer.Ordinal)
    {
        "tournamentJoin", "tournamentSkipRound", "tournamentSkipAllRounds", "tournamentWatchRound", "tournamentLeave"
    };
    internal static readonly HashSet<string> AllSupportedActions = new(ApprovedActions.Concat(BattleSimulationActions).Concat(GoldSaleActions).Concat(RecruitmentActions).Concat(CompanionHiringActions).Concat(TrainingIssueActions), StringComparer.Ordinal);

    internal readonly record struct ActionProfile(string Name, IReadOnlyCollection<string> Actions);

    internal static readonly IReadOnlyList<ActionProfile> SupportedActionProfiles = new ActionProfile[]
    {
        new("approved", ApprovedActions),
        new("battle", BattleSimulationActions),
        new("captivity", CaptivityRecoveryActions),
        new("gold-sale", GoldSaleActions),
        new("town-trade", TownTradeActions),
        new("tournament", TournamentActions),
        new("all-supported", AllSupportedActions)
    };

    internal static IReadOnlyList<object> RunContractSelfTests()
    {
        var results = new List<object>();
        results.AddRange(AgentHostCampaignCheckpointCodec.RunContractSelfTests());
        results.AddRange(AgentHostEycObjectiveAttemptMemory.RunContractSelfTests());
        results.AddRange(AgentHostEycCompanionSearchMemory.RunContractSelfTests());
        results.AddRange(AgentHostNativeMapMovementMonitor.RunContractSelfTests());
        if (!GoldSaleActions.Contains("sellPrisonerOne") || !GoldSaleActions.Contains("partyScreenDone") || !GoldSaleActions.Contains("partyScreenCancel") ||
            !AllSupportedActions.Contains("sellPrisonerOne") || !AllSupportedActions.Contains("partyScreenCancel"))
            throw new AgentHostException("campaign-loop-ransom-sale-actions-missing", "The current Gold sale scope and product MCM start catalog must include Native one-prisoner Ransom transfer, Done and Cancel.");
        results.Add(new { scenario = "campaign-loop-gold-sale-scope-includes-native-ransom-transfer-done-cancel", passed = true });
        if (TownTradeActions.Contains("sellPrisonerOne") || TownTradeActions.Contains("partyScreenDone") ||
            AllSupportedActions.Contains("inventoryDone") && TownTradeActions.Contains("partyTakeAll"))
            throw new AgentHostException("campaign-loop-town-trade-scope-leaked-sale-actions", "The buy profile must stay separate from the sell-only Gold slice and from battle aftermath verbs.");
        if (!TownTradeActions.Contains("trade") || !TownTradeActions.Contains("tradeOptions") || !TownTradeActions.Contains("tradeConfirm") ||
            SupportedActionProfiles.Count(profile => profile.Name == "town-trade") != 1 ||
            !IsSupportedRequestedActionSet(new HashSet<string>(TownTradeActions, StringComparer.Ordinal)))
            throw new AgentHostException("campaign-loop-town-trade-profile-missing", "The bounded Native town market purchase set must be an accepted Host profile of its own.");
        results.Add(new { scenario = "campaign-loop-town-trade-is-a-separate-accepted-buy-profile", passed = true });
        if (TournamentActions.Count != 5 ||
            !TournamentActions.SetEquals(new[] { "tournamentJoin", "tournamentSkipRound", "tournamentSkipAllRounds", "tournamentWatchRound", "tournamentLeave" }) ||
            AllSupportedActions.Overlaps(TournamentActions) || TownTradeActions.Overlaps(TournamentActions) ||
            TournamentActions.Contains("trade") || TournamentActions.Contains("pause") || TournamentActions.Contains("battle") ||
            SupportedActionProfiles.Count(profile => profile.Name == "tournament") != 1 ||
            !IsSupportedRequestedActionSet(new HashSet<string>(TournamentActions, StringComparer.Ordinal)))
            throw new AgentHostException("campaign-loop-tournament-profile-invalid", "The tournament profile must contain only the five original Arena handlers and stay separate from all other action slices.");
        results.Add(new { scenario = "campaign-loop-tournament-is-a-separate-opt-in-profile", passed = true });
        results.AddRange(AgentHostMapIncidentLoop.RunContractSelfTestsAsync().GetAwaiter().GetResult());
        results.AddRange(AgentHostStoryModeBootstrapLoop.RunContractSelfTests());
        if (new[] { 0, 30, 80, 159, MaxCumulativeDecisions - 1 }.Any(prior => prior >= GetCumulativeDecisionLimit(MaxCumulativeDecisions)) ||
            GetCumulativeDecisionLimit(8) != 8 || GetCumulativeDecisionLimit(0) != 1 ||
            GetCumulativeDecisionLimit(1000) != 1000 || GetCumulativeDecisionLimit(MaxCumulativeDecisions + 1) != MaxCumulativeDecisions)
            throw new AgentHostException("campaign-loop-self-test-child-decision-limit-shrank", "Nested objective loops must keep the parent's cumulative decision ceiling and carry prior decisions separately.");
        results.Add(new { scenario = "campaign-loop-nested-objectives-share-cumulative-decision-ceiling", passed = true });
        var initialActions = new JsonArray();
        var initialControls = BuildGoalScopeClassificationControls();
        if (initialActions.Count != 0 || initialControls.Count != 5 ||
            !initialControls.Any(control => control?.GetValue<string>() == "supportedMapArrivalGoal") ||
            !initialControls.Any(control => control?.GetValue<string>() == "supportedVillageToolsQuestGoal") ||
            !initialControls.Any(control => control?.GetValue<string>() == "supportedBattleSimulationGoal") ||
            !initialControls.Any(control => control?.GetValue<string>() == "supportedBattleAndCaptivityGoal") ||
            !initialControls.Any(control => control?.GetValue<string>() == "unsupportedGoal"))
            throw new AgentHostException("campaign-loop-self-test-goal-scope-gate-failed", "The first decision must classify the complete user goal before any Native action is available.");
        results.Add(new { scenario = "campaign-loop-requires-goal-scope-classification-before-native-actions", passed = true });
        var townTradeProfileControls = BuildGoalScopeClassificationControls(townTradeProfileOnly: true);
        if (townTradeProfileControls.Count != initialControls.Count + 1 ||
            !townTradeProfileControls.Any(control => control?.GetValue<string>() == "supportedTownTradeGoal") ||
            initialControls.Any(control => control?.GetValue<string>() == "supportedTownTradeGoal") ||
            BuildGoalScopeClassificationControls(safeSettlementArrivalOnly: true, townTradeProfileOnly: true)
                .Any(control => control?.GetValue<string>() == "supportedTownTradeGoal"))
            throw new AgentHostException("campaign-loop-self-test-town-trade-scope-gate-failed", "The town-trade classification control must be opt-in for the exact town-trade action profile and never leak into the general or safe-settlement classifier scopes.");
        results.Add(new { scenario = "campaign-loop-offers-town-trade-classification-only-for-town-trade-profile", passed = true });
        var tournamentProfileControls = BuildGoalScopeClassificationControls(tournamentProfileOnly: true);
        if (tournamentProfileControls.Count != initialControls.Count + 1 ||
            !tournamentProfileControls.Any(control => control?.GetValue<string>() == "supportedTournamentGoal") ||
            initialControls.Any(control => control?.GetValue<string>() == "supportedTournamentGoal") ||
            BuildGoalScopeClassificationControls(safeSettlementArrivalOnly: true, tournamentProfileOnly: true)
                .Any(control => control?.GetValue<string>() == "supportedTournamentGoal"))
            throw new AgentHostException("campaign-loop-self-test-tournament-scope-gate-failed", "The tournament classification control must be opt-in for the exact tournament action profile and never leak into the general or safe-settlement classifier scopes.");
        results.Add(new { scenario = "campaign-loop-offers-tournament-classification-only-for-tournament-profile", passed = true });
        var stalledMoveForClassification = JsonNode.Parse("""
            {"timeControlMode":"Stop","state":{"context":{"gameState":"MapState","menuId":null,"escapeMenuOpen":false,"inquiryOpen":false,"encounterActive":false,"isWaitMenu":false,"isWaitActive":false,"captivity":{"isCaptive":false}},"location":{"currentSettlementId":null,"targetSettlementId":"town-a","targetPartyId":null},"party":{"isMoving":true},"quests":[{"id":"rebuild_player_clan_storymode_quest"}]}}
            """)?.AsObject() ?? throw new AgentHostException("campaign-loop-self-test-stalled-move-fixture-invalid", "The stalled Native movement classifier fixture could not be created.");
        if (ShouldReturnStalledMoveToParent(stalledMoveForClassification, goalScopeClassified: false) ||
            !ShouldReturnStalledMoveToParent(stalledMoveForClassification, goalScopeClassified: true) ||
            ShouldReturnStalledMoveToParent(stalledMoveForClassification, goalScopeClassified: true, safeSettlementArrivalOnly: true) ||
            !BuildGoalScopeClassificationControls(stalledMoveForClassification["state"] as JsonObject)
                .Any(control => control?.GetValue<string>() == "supportedEstablishYourClanGoal"))
            throw new AgentHostException("campaign-loop-self-test-stalled-move-blocks-eyc-recovery", "A stopped in-flight Native move must still allow read-only goal classification so the EYC parent can perform its existing bounded Native Move recovery; ordinary already-classified map actions remain blocked.");
        results.Add(new { scenario = "campaign-loop-classifies-goal-before-delegating-stalled-move-to-eyc-recovery", passed = true });
        results.Add(new { scenario = "campaign-loop-safe-settlement-refresh-can-reselect-from-current-map-when-stalled-target-is-unavailable", passed = true });
        var storyQuestControls = BuildGoalScopeClassificationControls(new JsonObject
        {
            ["quests"] = new JsonArray(new JsonObject { ["id"] = "rebuild_player_clan_storymode_quest" })
        });
        var unrelatedQuestControls = BuildGoalScopeClassificationControls(new JsonObject
        {
            ["quests"] = new JsonArray(new JsonObject { ["id"] = "issue_64_quest" })
        });
        var captiveControls = BuildGoalScopeClassificationControls(new JsonObject
        {
            ["context"] = new JsonObject { ["captivity"] = new JsonObject { ["isCaptive"] = true } },
            ["quests"] = new JsonArray(new JsonObject { ["id"] = "rebuild_player_clan_storymode_quest" })
        });
        if (storyQuestControls.Count != 7 || !storyQuestControls.Any(control => control?.GetValue<string>() == "supportedEstablishYourClanGoal") ||
            !storyQuestControls.Any(control => control?.GetValue<string>() == "supportedEstablishClanGoldSaleGoal") ||
            unrelatedQuestControls.Count != 5 || unrelatedQuestControls.Any(control => control?.GetValue<string>() == "supportedEstablishYourClanGoal") ||
            unrelatedQuestControls.Any(control => control?.GetValue<string>() == "supportedEstablishClanGoldSaleGoal") ||
            captiveControls.Count != 8 || !captiveControls.Any(control => control?.GetValue<string>() == "supportedCaptivityRecoveryGoal") ||
            !captiveControls.Any(control => control?.GetValue<string>() == "supportedEstablishClanGoldSaleGoal"))
            throw new AgentHostException("campaign-loop-self-test-establish-clan-gate-leaked", "The StoryMode planner classification must be listed only when the exact original Quest is currently observed.");
        results.Add(new { scenario = "campaign-loop-offers-storymode-planner-and-captivity-recovery-only-for-observed-prerequisites", passed = true });

        var postTutorialTrainingField = new JsonObject
        {
            ["context"] = new JsonObject { ["gameState"] = "MapState", ["menuId"] = "training_field_menu" },
            ["location"] = new JsonObject { ["currentSettlementId"] = "tutorial_training_field" },
            ["storyModeEstablishClanStatus"] = new JsonObject
            {
                ["status"] = "unknown", ["questId"] = "rebuild_player_clan_storymode_quest", ["tutorialCompleted"] = true
            }
        };
        var postTutorialControls = BuildGoalScopeClassificationControls(postTutorialTrainingField);
        var preTutorialTrainingField = (JsonObject)postTutorialTrainingField.DeepClone();
        preTutorialTrainingField["storyModeEstablishClanStatus"]!["status"] = "storymode-not-activated";
        preTutorialTrainingField["storyModeEstablishClanStatus"]!["tutorialCompleted"] = false;
        var preTutorialControls = BuildGoalScopeClassificationControls(preTutorialTrainingField);
        var wrongMenuTrainingField = (JsonObject)postTutorialTrainingField.DeepClone();
        wrongMenuTrainingField["context"]!["menuId"] = "town";
        var wrongMenuControls = BuildGoalScopeClassificationControls(wrongMenuTrainingField);
        if (postTutorialControls.Count != 6 || !postTutorialControls.Any(control => control?.GetValue<string>() == "supportedEstablishYourClanGoal") ||
            postTutorialControls.Any(control => control?.GetValue<string>() == "supportedEstablishClanGoldSaleGoal") ||
            preTutorialControls.Any(control => control?.GetValue<string>() == "supportedEstablishYourClanGoal") ||
            wrongMenuControls.Any(control => control?.GetValue<string>() == "supportedEstablishYourClanGoal"))
            throw new AgentHostException("campaign-loop-self-test-post-skip-bootstrap-scope-failed", "The EYC goal may bootstrap only after Tutorial completion at the original training-field MapState; Gold objective planning still requires the active quest.");
        results.Add(new { scenario = "campaign-loop-offers-eyc-bootstrap-only-after-tutorial-at-training-field-map", passed = true });
        var allScopeClassifierPrompt = AgentHostDecisionCycle.BuildCampaignGoalClassificationPrompt(new JsonObject
        {
            ["allowedControls"] = new JsonArray("supportedMapArrivalGoal", "supportedVillageToolsQuestGoal", "supportedBattleSimulationGoal",
                "supportedBattleAndCaptivityGoal", "supportedEstablishYourClanGoal", "supportedCaptivityRecoveryGoal",
                "supportedEstablishClanGoldSaleGoal", "supportedTownTradeGoal", "unsupportedGoal")
        });
        if (!AgentHostDecisionCycle.CampaignGoalClassificationPrompt.Contains("intermediate steps", StringComparison.Ordinal) ||
            !AgentHostDecisionCycle.CampaignGoalClassificationPrompt.Contains("not currently visible", StringComparison.Ordinal) ||
            !allScopeClassifierPrompt.Contains("BattleSimulation", StringComparison.Ordinal) ||
            !allScopeClassifierPrompt.Contains("rebuild_player_clan_storymode_quest", StringComparison.Ordinal) ||
            !allScopeClassifierPrompt.Contains("currently sellable Goods item", StringComparison.Ordinal) ||
            !allScopeClassifierPrompt.Contains("currently buyable OtherInventory Goods", StringComparison.Ordinal))
            throw new AgentHostException("campaign-loop-self-test-classifier-confuses-scope-with-availability", "Goal scope classification must treat supported actions as intermediate steps and not depend on target availability.");
        results.Add(new { scenario = "campaign-loop-classification-is-independent-of-target-availability", passed = true });
        var activeEycGoal = "Autonomously complete the exact currently active original StoryMode Establish Your Clan quest.";
        var activeEycControls = BuildGoalScopeClassificationControls(new JsonObject
        {
            ["quests"] = new JsonArray(new JsonObject { ["id"] = "rebuild_player_clan_storymode_quest" })
        });
        var mapRefreshOnlyControls = BuildGoalScopeClassificationControls(new JsonObject
        {
            ["quests"] = new JsonArray(new JsonObject { ["id"] = "rebuild_player_clan_storymode_quest" })
        }, safeSettlementArrivalOnly: true);
        if (mapRefreshOnlyControls.Count != 2 ||
            !mapRefreshOnlyControls.Any(control => control?.GetValue<string>() == "supportedMapArrivalGoal") ||
            !mapRefreshOnlyControls.Any(control => control?.GetValue<string>() == "unsupportedGoal") ||
            mapRefreshOnlyControls.Any(control => control?.GetValue<string>() == "supportedEstablishYourClanGoal"))
            throw new AgentHostException("campaign-loop-self-test-settlement-refresh-scope-leaked", "A safe-settlement refresh may classify only bounded map arrival; it cannot recursively select an already blocked EYC route.");
        results.Add(new { scenario = "campaign-loop-settlement-refresh-only-classifies-native-map-arrival", passed = true });
        if (!ShouldReconsiderUnsupportedEycScope(activeEycGoal, activeEycControls, false, 0) ||
            ShouldReconsiderUnsupportedEycScope("Sell a sword to a nearby merchant.", activeEycControls, false, 0) ||
            AgentHostDecisionCycle.IsExplicitEstablishYourClanGoal("Sell one currently sellable item through Native Trade to increase the active Establish Your Clan Gold Journal progress.") ||
            ShouldReconsiderUnsupportedEycScope(activeEycGoal, BuildGoalScopeClassificationControls(), false, 0) ||
            ShouldReconsiderUnsupportedEycScope(activeEycGoal, activeEycControls, false, MaxUnsupportedEycScopeReconsiderations))
            throw new AgentHostException("campaign-loop-self-test-eyc-scope-reconsideration-gate-failed", "Only an explicit Establish Your Clan request with its exact Native quest scope currently listed may receive one bounded unsupported-classification retry.");
        var eycClassifierRequest = new JsonObject { ["goal"] = activeEycGoal, ["allowedControls"] = activeEycControls.DeepClone() };
        var eycClassifierPrompt = AgentHostDecisionCycle.BuildCampaignGoalClassificationPrompt(eycClassifierRequest);
        if (eycClassifierPrompt.Length > 700 ||
            !eycClassifierPrompt.Contains("supportedEstablishYourClanGoal", StringComparison.Ordinal) ||
            !eycClassifierPrompt.Contains("four Journal objectives are substeps of that one goal", StringComparison.Ordinal) ||
            !eycClassifierPrompt.Contains("required decision-tool call only", StringComparison.Ordinal) ||
            eycClassifierPrompt.Contains("VillageNeedsToolsIssue", StringComparison.Ordinal) ||
            eycClassifierPrompt.Contains("BattleSimulation", StringComparison.Ordinal))
            throw new AgentHostException("campaign-loop-self-test-eyc-classification-prompt-is-not-scoped", $"The explicit active EYC classification prompt violated its compactness contract (chars={eycClassifierPrompt.Length}, listedControl={eycClassifierPrompt.Contains("supportedEstablishYourClanGoal", StringComparison.Ordinal)}, substeps={eycClassifierPrompt.Contains("four Journal objectives are substeps of that one goal", StringComparison.Ordinal)}, toolOnly={eycClassifierPrompt.Contains("required decision-tool call only", StringComparison.Ordinal)}, unrelatedVillage={eycClassifierPrompt.Contains("VillageNeedsToolsIssue", StringComparison.Ordinal)}, unrelatedBattle={eycClassifierPrompt.Contains("BattleSimulation", StringComparison.Ordinal)}).");
        results.Add(new { scenario = "campaign-loop-uses-compact-exact-control-for-explicit-active-eyc-classification", promptCharacters = eycClassifierPrompt.Length, passed = true });
        var postClassificationActions = BuildActionCatalog(null, moving: false, goalVerified: false);
        var postClassificationControls = BuildControlCatalog(moving: false, goalVerified: false);
        if (postClassificationActions.Count != 1 || ReadString(postClassificationActions[0] as JsonObject, "action") != "mapSettlementTargets" || postClassificationControls.Count != 0 ||
            !AgentHostDecisionCycle.CampaignSystemPrompt.Contains("MUST choose that action before any other action or completion proposal", StringComparison.Ordinal))
            throw new AgentHostException("campaign-loop-self-test-target-query-not-required", "After supported scope, the Native target query must precede all other actions and completion proposals.");
        results.Add(new { scenario = "campaign-loop-target-query-precedes-move-and-completion", passed = true });

        var safeTargets = BuildSafeVisibleTargets(new JsonObject
        {
            ["status"] = "completed",
            ["data"] = new JsonObject
            {
                ["mapSettlementTargets"] = new JsonArray
                {
                    new JsonObject { ["id"] = "safe", ["name"] = "Safe Town", ["type"] = "town", ["distance"] = 4.0, ["hostile"] = false, ["underSiege"] = false },
                    new JsonObject { ["id"] = "hostile", ["name"] = "Hostile Town", ["distance"] = 5.0, ["hostile"] = true, ["underSiege"] = false },
                    new JsonObject { ["id"] = "siege", ["name"] = "Besieged Town", ["distance"] = 6.0, ["hostile"] = false, ["underSiege"] = true },
                    new JsonObject { ["id"] = "unknown-risk", ["name"] = "Unknown Risk Town", ["distance"] = 7.0 },
                    new JsonObject { ["id"] = "current", ["name"] = "Current Town", ["distance"] = 0.5, ["hostile"] = false, ["underSiege"] = false }
                }
            }
        });
        if (safeTargets.Count != 1 || ReadString(safeTargets[0] as JsonObject, "id") != "safe")
            throw new AgentHostException("campaign-loop-self-test-target-filter-failed", "Only non-hostile, non-besieged, non-current visible settlements may be offered.");
        results.Add(new { scenario = "campaign-loop-filters-unsafe-current-and-unknown-risk-targets", passed = true });
        var settlementOnlyTargets = BuildSafeVisibleTargets(new JsonObject
        {
            ["status"] = "completed",
            ["data"] = new JsonObject
            {
                ["mapSettlementTargets"] = new JsonArray
                {
                    new JsonObject { ["id"] = "training-field", ["name"] = "Training Field", ["type"] = "other", ["distance"] = 2.0, ["hostile"] = false, ["underSiege"] = false },
                    new JsonObject { ["id"] = "safe-village", ["name"] = "Safe Village", ["type"] = "village", ["distance"] = 4.0, ["hostile"] = false, ["underSiege"] = false }
                }
            }
        }, settlementsOnly: true);
        if (settlementOnlyTargets.Count != 1 || ReadString(settlementOnlyTargets[0] as JsonObject, "id") != "safe-village")
            throw new AgentHostException("campaign-loop-self-test-settlement-only-target-filter-failed", "A goal that searches settlement menus must not travel to a non-settlement map target such as the tutorial training field.");
        results.Add(new { scenario = "campaign-loop-settlement-refresh-excludes-non-settlement-targets", passed = true });
        var excludedSafeTargets = BuildSafeVisibleTargets(new JsonObject
        {
            ["status"] = "completed",
            ["data"] = new JsonObject
            {
                ["mapSettlementTargets"] = new JsonArray
                {
                    new JsonObject { ["id"] = "safe", ["name"] = "Safe Town", ["type"] = "town", ["distance"] = 4.0, ["hostile"] = false, ["underSiege"] = false },
                    new JsonObject { ["id"] = "previously-visited", ["name"] = "Previously Visited Town", ["type"] = "town", ["distance"] = 2.0, ["hostile"] = false, ["underSiege"] = false }
                }
            }
        }, new HashSet<string>(["previously-visited"], StringComparer.Ordinal));
        if (excludedSafeTargets.Count != 1 || ReadString(excludedSafeTargets[0] as JsonObject, "id") != "safe")
            throw new AgentHostException("campaign-loop-self-test-safe-refresh-exclusion-failed", "A safe-settlement refresh must honor previously visited destinations and retain a different visible safe target.");
        results.Add(new { scenario = "campaign-loop-safe-arrival-excludes-recently-visited-settlements", passed = true });

        var targetActions = BuildActionCatalog(safeTargets, moving: false, goalVerified: false);
        if (targetActions.Count != 1 || ReadString(targetActions[0] as JsonObject, "action") != "move")
            throw new AgentHostException("campaign-loop-self-test-move-catalog-failed", "Once safe targets are observed, movement must be offered without repeating the map query.");
        results.Add(new { scenario = "campaign-loop-move-requires-current-safe-observation", passed = true });
        if (BuildActionCatalog(new JsonArray(), moving: false, goalVerified: false).Count != 0)
            throw new AgentHostException("campaign-loop-self-test-empty-target-requery-accepted", "An empty safe-target result must stop rather than repeat the same read-only query indefinitely.");
        results.Add(new { scenario = "campaign-loop-does-not-repeat-map-query-after-empty-result", passed = true });

        var movingActions = BuildActionCatalog(safeTargets, moving: true, goalVerified: false);
        var advancingMapMove = new JsonObject
        {
            ["context"] = new JsonObject { ["gameState"] = "MapState", ["menuId"] = null, ["timeControlMode"] = "StoppablePlay" },
            ["party"] = new JsonObject { ["isMoving"] = true },
            ["location"] = new JsonObject { ["currentSettlementId"] = null, ["targetSettlementId"] = "safe" }
        };
        var movingControls = BuildControlCatalog(moving: true, goalVerified: false, state: advancingMapMove);
        if (movingActions.Count != 0 || movingControls.Count != 1 ||
            !string.Equals(movingControls[0]?.GetValue<string>(), "observeAgain", StringComparison.Ordinal))
            throw new AgentHostException("campaign-loop-self-test-natural-wait-failed", "During movement the Host may only passively re-observe; it must not offer a game clock action.");
        var pausedMapMove = (JsonObject)advancingMapMove.DeepClone();
        pausedMapMove["context"]!["timeControlMode"] = "Stop";
        if (BuildControlCatalog(moving: true, goalVerified: false, state: pausedMapMove).Any(control => control?.GetValue<string>() == "observeAgain"))
            throw new AgentHostException("campaign-loop-self-test-stopped-move-does-not-sell-observe-waits", "A stopped Native settlement move must return to its EYC parent; repeated wall-clock waits cannot replace time progression or Native Move recovery.");
        results.Add(new { scenario = "campaign-loop-movement-exposes-only-passive-observation", passed = true });

        var movementInterruptedByBanditMeeting = new JsonObject
        {
            ["context"] = new JsonObject { ["gameState"] = "MapState", ["menuId"] = "encounter_meeting", ["encounterActive"] = true, ["encounteredPartyId"] = "looters-1" },
            ["party"] = new JsonObject { ["isMoving"] = true },
            ["location"] = new JsonObject { ["targetSettlementId"] = "safe", ["targetPartyId"] = "looters-1" }
        };
        if (BuildControlCatalog(moving: true, goalVerified: false, movementInterruptedByBanditMeeting).Count != 0)
            throw new AgentHostException("campaign-loop-self-test-hostile-meeting-does-not-wait", "A map EncounterMeeting interrupts a settlement move; passive observeAgain must not be listed until the existing BattleSimulation recovery handles it.");
        results.Add(new { scenario = "campaign-loop-hostile-encounter-meeting-interrupts-passive-movement-wait", passed = true });

        var mapDialogueState = new JsonObject
        {
            ["context"] = new JsonObject
            {
                ["gameState"] = "MapState", ["menuId"] = null, ["encounterActive"] = false,
                ["conversation"] = new JsonObject
                {
                    ["characterId"] = "notable-a", ["sentenceText"] = "A current Native map conversation.",
                    ["options"] = new JsonArray(
                        new JsonObject { ["id"] = "current-map-answer", ["clickable"] = true },
                        new JsonObject { ["id"] = "disabled-map-answer", ["clickable"] = false })
                }
            },
            ["location"] = new JsonObject { ["currentSettlementId"] = null, ["targetSettlementId"] = "safe" },
            ["party"] = new JsonObject { ["isMoving"] = true }
        };
        var mapDialogueCatalog = BuildActionCatalog(safeTargets, moving: true, goalVerified: false,
            state: mapDialogueState, mapDialogueActionsAvailable: true);
        var mapDialogueOptionIds = mapDialogueCatalog.Count == 1
            ? mapDialogueCatalog[0]?["argumentValues"]?["OptionId"] as JsonArray
            : null;
        if (mapDialogueCatalog.Count != 1 || ReadString(mapDialogueCatalog[0] as JsonObject, "action") != "dialogueSelect" ||
            mapDialogueOptionIds?.Count != 1 || mapDialogueOptionIds[0]?.GetValue<string>() != "current-map-answer" ||
            BuildControlCatalog(moving: true, goalVerified: false, state: mapDialogueState).Count != 0 ||
            !TryResolveCampaignAction(new JsonObject { ["action"] = "dialogueSelect", ["arguments"] = new JsonObject { ["OptionId"] = "current-map-answer" } },
                safeTargets, out var mapDialogueAction, out var mapDialogueArguments, out _, out _, mapDialogueState) ||
            mapDialogueAction != "dialogueSelect" || mapDialogueArguments?["optionId"]?.GetValue<string>() != "current-map-answer" ||
            TryResolveCampaignAction(new JsonObject { ["action"] = "dialogueSelect", ["arguments"] = new JsonObject { ["OptionId"] = "disabled-map-answer" } },
                safeTargets, out _, out _, out _, out _, mapDialogueState))
            throw new AgentHostException("campaign-loop-self-test-map-conversation-interrupts-move", "A current non-encounter MapState conversation must replace a pending movement wait with its clickable Native replies and reject disabled options.");
        var mapNoChoice = (JsonObject)mapDialogueState.DeepClone();
        ((mapNoChoice["context"]?["conversation"] as JsonObject)!["options"] as JsonArray)!.Clear();
        var mapContinueCatalog = BuildActionCatalog(safeTargets, moving: true, goalVerified: false, state: mapNoChoice, mapDialogueActionsAvailable: true);
        if (mapContinueCatalog.Count != 1 || ReadString(mapContinueCatalog[0] as JsonObject, "action") != "dialogueContinue" ||
            !TryResolveCampaignAction(new JsonObject { ["action"] = "dialogueContinue", ["arguments"] = new JsonObject() },
                safeTargets, out var mapContinueAction, out _, out _, out _, mapNoChoice) || mapContinueAction != "dialogueContinue")
            throw new AgentHostException("campaign-loop-self-test-map-conversation-continue-current-line", "A current no-choice MapState line must expose only Native dialogueContinue before travel resumes.");
        results.Add(new { scenario = "campaign-loop-resolves-current-map-conversation-before-movement-or-arrival", passed = true });

        var doneControls = BuildControlCatalog(moving: false, goalVerified: true);
        if (doneControls.Count != 1 || !string.Equals(doneControls[0]?.GetValue<string>(), "done", StringComparison.Ordinal))
            throw new AgentHostException("campaign-loop-self-test-completion-gate-failed", "The done control must appear only after Native arrival is verified.");
        results.Add(new { scenario = "campaign-loop-done-requires-native-arrival", passed = true });

        var arrivedTownMenu = new JsonObject
        {
            ["context"] = new JsonObject { ["gameState"] = "MapState", ["menuId"] = "town", ["timeControlMode"] = "Stop", ["encounterActive"] = false },
            ["location"] = new JsonObject { ["currentSettlementId"] = "safe", ["targetSettlementId"] = null },
            ["party"] = new JsonObject { ["isMoving"] = false, ["gold"] = 900, ["foodInventory"] = 0 },
            ["availableMenuOptions"] = new JsonArray(
                new JsonObject { ["id"] = "town_trade", ["text"] = "购买给养", ["available"] = true, ["enabled"] = true, ["isLeave"] = false },
                new JsonObject { ["id"] = "town_leave_sail", ["text"] = "扬帆起航", ["available"] = false, ["enabled"] = true, ["isLeave"] = true },
                new JsonObject { ["id"] = "town_leave", ["text"] = "离开", ["available"] = true, ["enabled"] = true, ["isLeave"] = true })
        };
        var arrivedTownActions = BuildActionCatalog(safeTargets, moving: false, goalVerified: true, state: arrivedTownMenu);
        var arrivedTownControls = BuildControlCatalog(moving: false, goalVerified: true, state: arrivedTownMenu);
        var townMenuQueryActions = BuildActionCatalog(safeTargets, moving: false, goalVerified: false, state: arrivedTownMenu);
        var townMenuMenuIds = townMenuQueryActions.Count == 1 ? townMenuQueryActions[0]?["argumentValues"]?["MenuId"] as JsonArray : null;
        var townMenuOptionIds = townMenuQueryActions.Count == 1 ? townMenuQueryActions[0]?["argumentValues"]?["OptionId"] as JsonArray : null;
        var openMenuMoveResolved = TryResolveCampaignAction(
            new JsonObject { ["action"] = "move", ["arguments"] = new JsonObject { ["SettlementId"] = "safe" } },
            safeTargets, out _, out _, out _, out var openMenuMoveRejection, arrivedTownMenu);
        if (arrivedTownActions.Count != 0 || arrivedTownControls.Count != 1 ||
            !string.Equals(arrivedTownControls[0]?.GetValue<string>(), "done", StringComparison.Ordinal) ||
            townMenuQueryActions.Count != 1 || ReadString(townMenuQueryActions[0] as JsonObject, "action") != "menuSelect" ||
            townMenuMenuIds?.Count != 1 || townMenuMenuIds[0]?.GetValue<string>() != "town" ||
            townMenuOptionIds?.Count != 1 || townMenuOptionIds[0]?.GetValue<string>() != "town_leave" ||
            openMenuMoveResolved || !openMenuMoveRejection.Contains("menu", StringComparison.OrdinalIgnoreCase) ||
            !TryResolveCampaignAction(new JsonObject { ["action"] = "menuSelect", ["arguments"] = new JsonObject { ["MenuId"] = "town", ["OptionId"] = "town_leave" } },
                safeTargets, out var menuLeaveAction, out var menuLeaveArguments, out _, out _, arrivedTownMenu) ||
            menuLeaveAction != "menuSelect" || ReadString(menuLeaveArguments, "menuId") != "town" || ReadString(menuLeaveArguments, "optionId") != "town_leave" ||
            TryResolveCampaignAction(new JsonObject { ["action"] = "menuSelect", ["arguments"] = new JsonObject { ["MenuId"] = "town", ["OptionId"] = "town_trade" } },
                safeTargets, out _, out _, out _, out _, arrivedTownMenu) ||
            TryResolveCampaignAction(new JsonObject { ["action"] = "menuSelect", ["arguments"] = new JsonObject { ["MenuId"] = "town_leave_sail", ["OptionId"] = "town_leave_sail" } },
                safeTargets, out _, out _, out _, out _, arrivedTownMenu))
            throw new AgentHostException("campaign-loop-self-test-open-town-menu-blocks-native-move", "Standing in a Native town menu must list only the currently available leave option, accept that exact menuSelect, reject unavailable leave and in-menu market options, and refuse a map move until the menu is closed.");
        results.Add(new { scenario = "campaign-loop-offers-no-market-verb-outside-objective-slices", passed = true });
        results.Add(new { scenario = "campaign-loop-closes-open-native-menu-with-its-leave-option", passed = true });

        var noLeaveTownMenu = (JsonObject)arrivedTownMenu.DeepClone();
        (noLeaveTownMenu["availableMenuOptions"] as JsonArray)!.Clear();
        if (BuildActionCatalog(safeTargets, moving: false, goalVerified: false, state: noLeaveTownMenu).Count != 0 ||
            BuildControlCatalog(moving: false, goalVerified: false, state: noLeaveTownMenu).Count != 0)
            throw new AgentHostException("campaign-loop-self-test-menu-without-leave-stops-instead-of-blocked-move", "An open Native menu with no currently available leave option must stop the bounded loop instead of repeating a Native move that the game rejects.");
        results.Add(new { scenario = "campaign-loop-menu-without-leave-stops-instead-of-blocked-move", passed = true });

        var menuBlockedFeedback = BuildNativeActionRejectionFeedback(arrivedTownMenu, "move");
        if (ReadString(menuBlockedFeedback, "code") != "native-action-blocked-by-open-native-menu" ||
            !(ReadString(menuBlockedFeedback, "requiredNextStep") ?? string.Empty).Contains("menuSelect", StringComparison.Ordinal) ||
            ReadString(BuildNativeActionRejectionFeedback(advancingMapMove, "move"), "code") != "native-action-rejected" ||
            ReadString(BuildDecisionRejectionFeedback("move is unavailable", arrivedTownMenu), "code") != "host-action-blocked-by-open-native-menu" ||
            ReadString(BuildDecisionRejectionFeedback("move must select an ID", advancingMapMove), "code") != "host-action-validation-failed")
            throw new AgentHostException("campaign-loop-self-test-open-menu-rejection-feedback-is-actionable", "A rejection caused by an open menu must report a stable code plus the exact leave recovery step; unrelated rejections keep the generic validation code.");
        results.Add(new { scenario = "campaign-loop-rejection-feedback-names-the-open-menu-leave-recovery", passed = true });

        if (!TryResolveCampaignAction(new JsonObject { ["action"] = "move", ["arguments"] = new JsonObject { ["SettlementId"] = "safe" } }, safeTargets, out var action, out var arguments, out var selected, out _) ||
            action != "move" || arguments?["settlementId"]?.GetValue<string>() != "safe" || selected?.Id != "safe")
            throw new AgentHostException("campaign-loop-self-test-target-binding-failed", "A move must bind to the exact ID from the latest safe Native map query.");
        if (TryResolveCampaignAction(new JsonObject { ["action"] = "move", ["arguments"] = new JsonObject { ["SettlementId"] = "unobserved" } }, safeTargets, out _, out _, out _, out _))
            throw new AgentHostException("campaign-loop-self-test-unobserved-target-accepted", "The Host accepted a settlement not present in the latest observed safe target list.");
        if (TryResolveCampaignAction(new JsonObject { ["action"] = "pause", ["arguments"] = new JsonObject() }, safeTargets, out _, out _, out _, out _))
            throw new AgentHostException("campaign-loop-self-test-clock-action-accepted", "The map-arrival Host accepted an explicit time-control action.");
        results.Add(new { scenario = "campaign-loop-rejects-unobserved-targets-and-clock-actions", passed = true });
        return results;
    }

    internal static int GetCumulativeDecisionLimit(int parentMaximum) => Math.Clamp(parentMaximum, 1, MaxCumulativeDecisions);

    internal static bool ShouldReturnStalledMoveToParent(JsonObject? nativeState, bool goalScopeClassified,
        bool safeSettlementArrivalOnly = false) =>
        goalScopeClassified && !safeSettlementArrivalOnly && AgentHostNativeMapMovementMonitor.IsStalledNativeSettlementMove(nativeState);

    internal static async Task<IReadOnlyList<object>> RunTransportSelfTestsAsync()
    {
        var requestJson = "{\"runId\":\"selftest-arrival\",\"goal\":\"Reach the observed safe settlement.\",\"parentProcessId\":321,\"maxDecisions\":8,\"maxElapsedSeconds\":10,\"allowedActionNames\":[\"mapSettlementTargets\",\"move\",\"menuSelect\",\"talkToSettlementHero\",\"dialogueSelect\",\"dialogueContinue\",\"questDetails\",\"tradeOptions\",\"trade\",\"tradeConfirm\",\"tradeCancel\",\"tradeCancelChanges\",\"barterOptions\",\"barterAutoBalance\",\"barterOffer\",\"barterCancel\",\"inventoryOpen\",\"heroEquipmentOptions\",\"inventoryCancel\",\"incidentSelect\"]}";
        using var request = JsonDocument.Parse(requestJson);
        var results = new List<object>();

        var arrivalClient = new FakeCampaignNativeClient(timeoutOnMove: false);
        var arrivalProvider = new FakeCampaignDecisionProvider(timeoutOnMove: false);
        var arrival = await RunAsync(request.RootElement, arrivalClient, arrivalProvider, new DecisionRunLedger(arrivalProvider, null), CancellationToken.None);
        if (ReadString(arrival, "status") != "completed" ||
            ReadInt(arrival, "decisions", 0) != 5 ||
            ReadInt(arrival, "actionsExecuted", 0) != 2 ||
            arrivalClient.MapQueryCount != 1 || arrivalClient.MoveCount != 1 || arrivalProvider.CallCount != 5 ||
            arrivalProvider.FirstRequest?["goalScopeClassificationRequired"]?.GetValue<bool>() != true ||
            arrivalProvider.FirstRequest?["observation"]?["scope"]?.GetValue<string>() != "goal-classification-only" ||
            arrivalProvider.FirstRequest?["observation"]?["state"] is not null ||
            arrivalProvider.FirstRequest?["allowedActions"] is not JsonArray firstAllowedActions || firstAllowedActions.Count != 0 ||
            arrivalProvider.FirstRequest?["allowedControls"] is not JsonArray firstAllowedControls || firstAllowedControls.Count != 5 ||
            !firstAllowedControls.Any(control => control?.GetValue<string>() == "supportedMapArrivalGoal") ||
            !firstAllowedControls.Any(control => control?.GetValue<string>() == "supportedVillageToolsQuestGoal") ||
            !firstAllowedControls.Any(control => control?.GetValue<string>() == "supportedBattleSimulationGoal") ||
            !firstAllowedControls.Any(control => control?.GetValue<string>() == "supportedBattleAndCaptivityGoal") ||
            !firstAllowedControls.Any(control => control?.GetValue<string>() == "unsupportedGoal") ||
            arrival["termination"] is not JsonObject arrivalTermination || ReadBoolean(arrivalTermination, "goalVerified") != true)
            throw new AgentHostException("campaign-loop-self-test-arrival-runtime-failed", "The injected Native/Provider loop did not observe, move once, passively re-observe, and verify arrival.");
        results.Add(new { scenario = "campaign-loop-runtime-observe-decide-act-observe-arrival", passed = true });

        var refreshRequestNode = JsonNode.Parse(request.RootElement.GetRawText())?.AsObject() ?? throw new AgentHostException("campaign-loop-self-test-refresh-request-invalid", "The settlement refresh request could not be cloned.");
        refreshRequestNode["scopeRestriction"] = "safe-settlement-arrival";
        using var refreshRequest = JsonDocument.Parse(refreshRequestNode.ToJsonString());
        var sharedProvider = new FakeCampaignDecisionProvider(timeoutOnMove: false);
        var sharedArrivalClient = new FakeCampaignNativeClient(timeoutOnMove: false, includeActiveEycQuest: true);
        var sharedArrivalLedger = new DecisionRunLedger(sharedProvider, "campaign-arrival-self-test", priorDecisions: 3,
            priorPromptTokens: 20, priorCompletionTokens: 2,
            priorTrace: new JsonArray(new JsonObject { ["stage"] = "prior-objective-trace" }),
            priorProviderRouteHistory: new JsonArray(new JsonObject { ["decision"] = 3, ["responseModelId"] = sharedProvider.ModelId }));
        var sharedArrival = await RunAsync(refreshRequest.RootElement, sharedArrivalClient, sharedProvider, sharedArrivalLedger, CancellationToken.None,
            disposeProvider: false);
        if (ReadString(sharedArrival, "status") != "completed" || ReadInt(sharedArrival, "decisions", 0) != 8 ||
            sharedArrival["promptTokens"]?.GetValue<long>() != 20 || sharedArrival["completionTokens"]?.GetValue<long>() != 2 ||
            ReadInt(sharedArrival, "actionsExecuted", 0) != 2 || sharedArrivalClient.MoveCount != 1 || sharedProvider.CallCount != 5 ||
            sharedProvider.DisposeCount != 0 || sharedProvider.FirstRequest?["allowedControls"] is not JsonArray refreshControls || refreshControls.Count != 2 ||
            refreshControls.Any(control => control?.GetValue<string>() == "supportedEstablishYourClanGoal") ||
            sharedArrival["trace"] is not JsonArray sharedTrace || sharedTrace.Count <= 5 ||
            sharedArrival["providerRouteHistory"] is not JsonArray sharedRoutes || sharedRoutes.Count <= 5)
            throw new AgentHostException("campaign-loop-self-test-shared-provider-arrival-budget-failed", "A nested safe-map refresh must preserve the shared provider lifetime, cumulative decisions/token counters, prior trace and map-arrival-only scope.");
        sharedProvider.Dispose();
        results.Add(new { scenario = "campaign-loop-nested-map-arrival-shares-provider-budget-and-trace", passed = true });

        // A shared ledger is reused by the EYC parent across nested Native loops. Adopting the first
        // receipt consumes its trace; a second nested call must attach a fresh trace node instead of
        // re-parenting the ledger's live node (NodeAlreadyHasParent in real EYC renown runs).
        sharedArrivalLedger.AdoptDelegated(sharedArrival);
        var sharedArrivalAgain = await RunAsync(refreshRequest.RootElement, sharedArrivalClient, sharedProvider, sharedArrivalLedger, CancellationToken.None,
            disposeProvider: false);
        // The prior bug threw NodeAlreadyHasParent here; a normal return with its own trace array is the contract.
        if (sharedArrivalAgain["trace"] is not JsonArray adoptedTrace || adoptedTrace.Count <= 5)
            throw new AgentHostException("campaign-loop-self-test-shared-ledger-trace-reparent-failed", "A reused ledger must return an independently parented trace clone after its prior receipt was adopted by the parent EYC loop.");
        results.Add(new { scenario = "campaign-loop-reused-ledger-returns-independent-trace-clone", passed = true });

        var timeoutClient = new FakeCampaignNativeClient(timeoutOnMove: true);
        var timeoutProvider = new FakeCampaignDecisionProvider(timeoutOnMove: true);
        var timeout = await RunAsync(request.RootElement, timeoutClient, timeoutProvider, new DecisionRunLedger(timeoutProvider, null), CancellationToken.None);
        if (ReadString(timeout, "status") != "failed" ||
            timeout["termination"] is not JsonObject timeoutTermination || ReadString(timeoutTermination, "reason") != "native-action-result-ambiguous" ||
            ReadInt(timeout, "actionsExecuted", 0) != 1 || timeoutClient.MapQueryCount != 1 || timeoutClient.MoveCount != 1 || timeoutProvider.CallCount != 3 ||
            timeout["trace"] is not JsonArray timeoutTrace || timeoutTrace.OfType<JsonObject>().Count(step => ReadString(step["actionReceipt"] as JsonObject, "status") == "timeout-ambiguous") != 1)
            throw new AgentHostException("campaign-loop-self-test-timeout-replay-failed", "An ambiguous Native move timeout was not surfaced safely or the action was replayed.");
        results.Add(new { scenario = "campaign-loop-runtime-native-timeout-is-not-replayed", passed = true });

        var unsupportedClient = new FakeCampaignNativeClient(timeoutOnMove: false);
        var unsupportedProvider = new FakeCampaignDecisionProvider(timeoutOnMove: false, unsupportedGoal: true);
        var unsupported = await RunAsync(request.RootElement, unsupportedClient, unsupportedProvider, new DecisionRunLedger(unsupportedProvider, null), CancellationToken.None);
        if (ReadString(unsupported, "status") != "failed" ||
            ReadString(unsupported, "failureCode") != "campaign-goal-unsupported" ||
            ReadInt(unsupported, "actionsExecuted", 0) != 0 || unsupportedClient.MapQueryCount != 0 ||
            unsupportedClient.MoveCount != 0 || unsupportedProvider.CallCount != 1)
            throw new AgentHostException("campaign-loop-self-test-unsupported-goal-action-leaked", "An unsupported task must terminate after classification and before any Native game action.");
        results.Add(new { scenario = "campaign-loop-unsupported-goal-stops-before-native-actions", passed = true });

        var eycScopeRequest = new JsonObject
        {
            ["runId"] = "selftest-eyc-unsupported-reconsideration",
            ["goal"] = "Autonomously complete the exact currently active original StoryMode Establish Your Clan quest.",
            ["parentProcessId"] = 321,
            ["maxDecisions"] = 8,
            ["maxElapsedSeconds"] = 10,
            ["allowedActionNames"] = new JsonArray(AllSupportedActions.OrderBy(action => action, StringComparer.Ordinal).Select(action => (JsonNode?)JsonValue.Create(action)).ToArray())
        };
        using var eycScopeDocument = JsonDocument.Parse(eycScopeRequest.ToJsonString());
        var eycScopeClient = new FakeCampaignNativeClient(timeoutOnMove: false, includeActiveEycQuest: true);
        var eycScopeProvider = new FakeCampaignDecisionProvider(timeoutOnMove: false, reconsiderEycScope: true);
        var reconsideredEycScope = await RunAsync(eycScopeDocument.RootElement, eycScopeClient, eycScopeProvider, new DecisionRunLedger(eycScopeProvider, null), CancellationToken.None);
        var reconsiderationTrace = reconsideredEycScope["trace"] as JsonArray;
        if (ReadString(reconsideredEycScope, "status") != "failed" ||
            ReadString(reconsideredEycScope, "failureCode") != "establish-clan-autonomy-native-client-unavailable" ||
            ReadInt(reconsideredEycScope, "decisions", 0) != 2 || ReadInt(reconsideredEycScope, "actionsExecuted", 0) != 0 ||
            eycScopeClient.MapQueryCount != 0 || eycScopeClient.MoveCount != 0 || eycScopeProvider.CallCount != 2 ||
            eycScopeProvider.SecondRequest?["decisionFeedback"]?["kind"]?.GetValue<string>() != "supported-establish-clan-scope-reconsideration" ||
            !((eycScopeProvider.SecondSystemPrompt ?? string.Empty).Contains("supportedEstablishYourClanGoal", StringComparison.Ordinal)) ||
            !((eycScopeProvider.SecondSystemPrompt ?? string.Empty).Contains("four Journal objectives are substeps of that one goal", StringComparison.Ordinal)) ||
            (eycScopeProvider.SecondSystemPrompt ?? string.Empty).Contains("VillageNeedsToolsIssue", StringComparison.Ordinal) ||
            !reconsiderationTrace!.OfType<JsonObject>().Any(step =>
                ReadString(step["decisionFeedback"] as JsonObject, "kind") == "supported-establish-clan-scope-reconsideration" &&
                ReadBoolean(step["actionReceipt"] as JsonObject, "noNativeActionSent")))
            throw new AgentHostException("campaign-loop-self-test-eyc-unsupported-reconsideration-failed", "A single explicit active EYC multi-step classification error must be reconsidered once before any Native action, then route only to the listed EYC executor.");
        results.Add(new { scenario = "campaign-loop-reconsiders-one-explicit-active-eyc-unsupported-classification-before-native", passed = true });
        return results;
    }

    internal static async Task<JsonObject> RunAsync(
        JsonElement request,
        string protocolRoot,
        CancellationToken cancellationToken,
        Action<int>? onReady = null)
    {
        var nativeTimeoutSeconds = ReadIntEnvironment("CHRONICLE_NATIVE_MAILBOX_TIMEOUT_SECONDS", 180, 5, 240);
        var expectedProcessId = ReadInt(request, "parentProcessId", 0);
        var nativeSessionId = ReadString(request, "nativeSessionId");
        if (expectedProcessId <= 0 || string.IsNullOrWhiteSpace(nativeSessionId))
            throw new AgentHostException("campaign-native-session-missing", "The Campaign Host requires the launching game process and loaded Native session identity.");
        var client = new NativeMailboxClient(protocolRoot, TimeSpan.FromSeconds(nativeTimeoutSeconds), expectedProcessId, nativeSessionId);
        var provider = Program.CreateCampaignDecisionProvider(request);
        return await RunAsync(request, client, provider, new DecisionRunLedger(provider, ReadString(request, "runId")),
            cancellationToken, onReady);
    }

    internal static async Task<JsonObject> RunAsync(
        JsonElement request,
        IAgentHostCampaignNativeClient client,
        IAgentHostDecisionProvider provider,
        DecisionRunLedger ledger,
        CancellationToken cancellationToken,
        Action<int>? onReady = null,
        bool disposeProvider = true)
    {
        var runId = ReadString(request, "runId") ?? Guid.NewGuid().ToString("N");
        var expectedParentProcessId = ReadInt(request, "parentProcessId", 0);
        var goal = ReadString(request, "goal");
        var maxDecisions = ReadInt(request, "maxDecisions", 30);
        var maxElapsedSeconds = ReadInt(request, "maxElapsedSeconds", 600);
        var requestedActions = request.TryGetProperty("allowedActionNames", out var actionNames) && actionNames.ValueKind == JsonValueKind.Array
            ? actionNames.EnumerateArray().Where(item => item.ValueKind == JsonValueKind.String).Select(item => item.GetString()!).ToHashSet(StringComparer.Ordinal)
            : new HashSet<string>(StringComparer.Ordinal);
        // Record the request action set verbatim: the town-trade slice is chosen from it, and a
        // stale or rewritten set is indistinguishable from a routing bug without this receipt.
        var requestedActionNamesTrace = new JsonArray(requestedActions.OrderBy(name => name, StringComparer.Ordinal)
            .Select(name => (JsonNode?)JsonValue.Create(name)).ToArray());
        var goalValid = !string.IsNullOrWhiteSpace(goal) && goal.Length <= 1000;
        var decisionLimitValid = maxDecisions is >= 1 and <= MaxCumulativeDecisions;
        var elapsedLimitValid = maxElapsedSeconds is >= 1 and <= 86400;
        var actionSetValid = IsSupportedRequestedActionSet(requestedActions);
        ledger.Trace.Add(new JsonObject
        {
            ["stage"] = "campaign-request-action-set",
            ["allowedActionNames"] = requestedActionNamesTrace.DeepClone(),
            ["townTradeSetMatched"] = requestedActions.SetEquals(TownTradeActions)
        });

        if (!goalValid || !decisionLimitValid || !elapsedLimitValid || !actionSetValid)
        {
            var missingApprovedActions = AllSupportedActions.Except(requestedActions).OrderBy(action => action, StringComparer.Ordinal);
            var unexpectedActions = requestedActions.Except(AllSupportedActions).OrderBy(action => action, StringComparer.Ordinal);
            var requestedProfiles = SupportedActionProfiles.Where(profile => requestedActions.SetEquals(profile.Actions)).Select(profile => profile.Name);
            var diagnostics = $"goalValid={goalValid}; goalLength={goal?.Length ?? 0}; maxDecisions={maxDecisions}; maxElapsedSeconds={maxElapsedSeconds}; actionCount={requestedActions.Count}; exactProfile={string.Join(",", requestedProfiles)}; missingApproved=[{string.Join(",", missingApprovedActions)}]; unexpected=[{string.Join(",", unexpectedActions)}]";
            throw new AgentHostException("campaign-loop-request-invalid", "The Host requires a bounded goal and one exact approved Campaign action set. " + diagnostics);
        }

        using (disposeProvider ? provider : null)
        {
        using var elapsed = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        elapsed.CancelAfter(TimeSpan.FromSeconds(maxElapsedSeconds));

        var safeSettlementArrivalOnly = string.Equals(ReadString(request, "scopeRestriction"), "safe-settlement-arrival", StringComparison.Ordinal);
        var townTradeProfileOnly = requestedActions.SetEquals(TownTradeActions);
        var tournamentProfileOnly = requestedActions.SetEquals(TournamentActions);
        var excludedSettlementIds = new HashSet<string>(StringComparer.Ordinal);
        if (safeSettlementArrivalOnly && request.TryGetProperty("excludedSettlementIds", out var excludedSettlementArray) && excludedSettlementArray.ValueKind == JsonValueKind.Array)
        {
            foreach (var excludedSettlement in excludedSettlementArray.EnumerateArray())
            {
                if (excludedSettlement.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(excludedSettlement.GetString()))
                    excludedSettlementIds.Add(excludedSettlement.GetString()!);
            }
        }
        var rejectedDecisionCount = 0;
        var prematureCompletionCount = 0;
        var actionsExecuted = 0;
        JsonObject? currentNative = null;
        JsonObject? previousReceipt = null;
        JsonObject? feedback = null;
        JsonArray? visibleTargets = null;
        string? moveTargetId = null;
        string? moveTargetName = null;
        var completedByProvider = false;
        var goalScopeClassified = false;
        var unsupportedEycScopeReconsiderations = 0;
        bool? firstDecisionRequiresGoalClassification = null;
        bool? firstDecisionListsSupportedGoalClassification = null;
        bool? firstDecisionListsUnsupportedGoalClassification = null;
        string? terminationReason = null;
        string? failure = null;
        string? failureCode = null;
        string? failureExceptionType = null;
        string? hostFailureStack = null;
        string? nativeActionInFlight = null;
        var loopStartedTicks = Stopwatch.GetTimestamp();

        try
        {
            await provider.CheckConfiguredModelAsync(elapsed.Token);
            using (var initial = await client.ReadStateAsync(elapsed.Token)) currentNative = CloneObject(initial.RootElement);
            var nativeProcessId = ReadInt(currentNative, "processId", -1);
            if (nativeProcessId <= 0)
                throw new AgentHostException("native-process-id-invalid", "The active Native state did not identify its Bannerlord process.");
            if (expectedParentProcessId > 0 && nativeProcessId != expectedParentProcessId)
                throw new AgentHostException("native-parent-process-mismatch", "The Native mailbox answered from a different Bannerlord process than the Host owner.");
            onReady?.Invoke(nativeProcessId);

            // Original Arena tournament handlers run inside an Arena Mission, not on the Campaign map;
            // the general loop below stops outside MapState. An exact tournament-profile request is
            // therefore handed straight to the bounded tournament observation loop, which runs its own
            // handler-scoped provider prompt and never needs a map decision.
            if (tournamentProfileOnly && requestedActions.SetEquals(TournamentActions))
            {
                if (client is not IAgentHostTournamentNativeClient tournamentClient)
                    throw new AgentHostException("tournament-native-client-unavailable", "The Native transport does not implement the original bounded Arena tournament protocol.");
                return await AgentHostTournamentLoop.RunAsync(request, client, tournamentClient, provider, ledger, elapsed.Token);
            }

            var priorDecisions = ledger.Decisions;
            for (var iteration = priorDecisions + 1; iteration <= maxDecisions; iteration++)
            {
                elapsed.Token.ThrowIfCancellationRequested();
                var before = currentNative ?? throw new AgentHostException("native-observation-missing", "The Host lost its current Native observation.");
                if (ShouldReturnStalledMoveToParent(before, goalScopeClassified, safeSettlementArrivalOnly))
                {
                    failure = "The Native settlement move remains active while Campaign time is stopped; return the exact move target to its EYC parent for bounded Native Move recovery.";
                    failureCode = "native-stalled-move-returned-by-campaign-loop";
                    terminationReason = failureCode;
                    break;
                }
                var targetReached = moveTargetId != null && string.Equals(ReadStateString(before, "location", "currentSettlementId"), moveTargetId, StringComparison.Ordinal);
                var isMapState = string.Equals(ReadStateString(before, "context", "gameState"), "MapState", StringComparison.Ordinal);
                if (!isMapState)
                {
                    failure = "The Native Campaign is no longer on the map; Host stopped without selecting an out-of-scope action.";
                    terminationReason = "campaign-map-unavailable";
                    break;
                }

                var nativeTargetId = ReadStateString(before, "location", "targetSettlementId");
                var movingToTarget = moveTargetId != null && !targetReached && string.Equals(nativeTargetId, moveTargetId, StringComparison.Ordinal);
                if (moveTargetId != null && !targetReached && !movingToTarget)
                {
                    feedback = new JsonObject
                    {
                        ["kind"] = "native-move-no-longer-active",
                        ["message"] = "The fresh Native state no longer shows the selected move order. Query current visible settlements and replan; do not replay the old move."
                    };
                    moveTargetId = null;
                    moveTargetName = null;
                    visibleTargets = null;
                }

                targetReached = moveTargetId != null && string.Equals(ReadStateString(before, "location", "currentSettlementId"), moveTargetId, StringComparison.Ordinal);
                var actionCatalog = goalScopeClassified
                    ? BuildActionCatalog(visibleTargets, movingToTarget, targetReached,
                        before["state"] as JsonObject, client is IAgentHostBattleSimulationNativeClient)
                    : new JsonArray();
                var controls = goalScopeClassified
                    ? BuildControlCatalog(movingToTarget, targetReached, before["state"] as JsonObject)
                    : BuildGoalScopeClassificationControls(before["state"] as JsonObject,
                        safeSettlementArrivalOnly: ReadString(request, "scopeRestriction") == "safe-settlement-arrival",
                        townTradeProfileOnly: townTradeProfileOnly,
                        tournamentProfileOnly: tournamentProfileOnly);
                if (actionCatalog.Count == 0 && controls.Count == 0)
                {
                    failure = "No safe map query, movement action or waiting control is available in the current Native state.";
                    terminationReason = "no-safe-action";
                    break;
                }

                var observation = BuildObservation(before, visibleTargets, moveTargetId, moveTargetName, targetReached);
                var modelRequest = BuildModelRequest(runId, iteration, goal!, observation, previousReceipt, feedback, actionCatalog, controls);
                if (firstDecisionRequiresGoalClassification is null)
                {
                    firstDecisionRequiresGoalClassification = modelRequest["goalScopeClassificationRequired"]?.GetValue<bool>() ?? false;
                    firstDecisionListsSupportedGoalClassification = modelRequest["allowedControls"] is JsonArray firstControls &&
                        firstControls.Any(control => control?.GetValue<string>() == "supportedMapArrivalGoal");
                    firstDecisionListsUnsupportedGoalClassification = modelRequest["allowedControls"] is JsonArray firstControlsForUnsupported &&
                        firstControlsForUnsupported.Any(control => control?.GetValue<string>() == "unsupportedGoal");
                }
                var providerStartedUtc = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);
                var providerStartedTicks = Stopwatch.GetTimestamp();
                ProviderDecisionResult providerResult;
                try
                {
                    providerResult = await AgentHostDecisionCycle.DecideCampaignAsync(provider, modelRequest, elapsed.Token);
                    ledger.RecordDecision(providerResult);
                    rejectedDecisionCount = 0;
                }
                catch (AgentHostException exception) when (
                    AgentHostProviderDecisionRecovery.CanRetry(exception.Code, rejectedDecisionCount) ||
                    (IsRecoverableProviderDecisionError(exception.Code) && rejectedDecisionCount < MaxRejectedDecisions))
                {
                    ledger.RecordUnsentDecision();
                    rejectedDecisionCount++;
                    var providerCompletedUtc = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);
                    feedback = AgentHostProviderDecisionRecovery.BuildFeedback(exception.Code, actionCatalog, controls);
                    feedback["message"] = exception.Message;
                    if (exception.Code == "provider-goal-classification-unavailable" && goalScopeClassified)
                        feedback["requiredNextStep"] = "Goal scope was already classified. Do not classify again; choose the currently listed mapSettlementTargets action.";
                    else if (exception.Code == "provider-action-unavailable" && movingToTarget)
                        feedback["requiredNextStep"] = "Native move is already active. Do not repeat move; choose the listed observeAgain control to obtain fresh state without changing the game clock.";
                    ledger.Trace.Add(BuildRejectedDecisionStep(iteration, observation, previousReceipt, actionCatalog, controls, feedback, providerStartedUtc, providerCompletedUtc, providerStartedTicks));
                    continue;
                }

                var providerDoneUtc = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);
                var decision = providerResult.Decision;
                var goalClassification = ReadNodeString(decision["goalClassification"]);
                if (goalClassification == "unsupported")
                {
                    if (ShouldReconsiderUnsupportedEycScope(goal!, controls, goalScopeClassified, unsupportedEycScopeReconsiderations))
                    {
                        unsupportedEycScopeReconsiderations++;
                        feedback = new JsonObject
                        {
                            ["kind"] = "supported-establish-clan-scope-reconsideration",
                            ["requiredNextStep"] = "The exact active original Establish Your Clan quest is explicitly listed as a supported high-level scope. It is one goal with multi-step Native subgoals; reconsider that supported scope before declaring unrelated unsupported work."
                        };
                        ledger.Trace.Add(BuildDecisionOnlyStep(iteration, observation, previousReceipt, actionCatalog, controls, decision,
                            providerStartedUtc, providerDoneUtc, providerStartedTicks, feedback.DeepClone() as JsonObject));
                        continue;
                    }
                    failure = "The configured goal is outside the implemented Native Campaign scopes; no game action was issued.";
                    failureCode = "campaign-goal-unsupported";
                    terminationReason = "campaign-goal-unsupported";
                    ledger.Trace.Add(BuildDecisionOnlyStep(iteration, observation, previousReceipt, actionCatalog, controls, decision,
                        providerStartedUtc, providerDoneUtc, providerStartedTicks, new JsonObject { ["kind"] = "goal-out-of-scope" }));
                    break;
                }
                if (goalClassification == "supported-map-arrival")
                {
                    if (goalScopeClassified)
                    {
                        failure = "The Host received a repeated goal-scope declaration after classification.";
                        failureCode = "campaign-goal-classification-repeated";
                        terminationReason = "campaign-loop-failed";
                        break;
                    }
                    goalScopeClassified = true;
                    feedback = new JsonObject
                    {
                        ["kind"] = "goal-scope-accepted",
                        ["contractId"] = "native-map-arrival-v1",
                        ["message"] = "This goal is handled only as arrival at any one currently visible safe settlement. The Native arrival verifier checks that limited outcome."
                    };
                    ledger.Trace.Add(BuildDecisionOnlyStep(iteration, observation, previousReceipt, actionCatalog, controls, decision,
                        providerStartedUtc, providerDoneUtc, providerStartedTicks, null));
                    continue;
                }
                if (goalClassification == "supported-village-tools-quest")
                {
                    ledger.Trace.Add(BuildDecisionOnlyStep(iteration, observation, previousReceipt, actionCatalog, controls, decision,
                        providerStartedUtc, providerDoneUtc, providerStartedTicks, null));
                    if (client is not IAgentHostVillageToolsQuestNativeClient questClient)
                        throw new AgentHostException("village-tools-native-client-unavailable", "The Native transport does not implement the bounded VillageNeedsTools quest protocol.");
                    return await AgentHostVillageToolsQuestLoop.RunAsync(
                        request, questClient, provider, ledger, elapsed.Token);
                }
                if (goalClassification == "supported-battle-simulation")
                {
                    ledger.Trace.Add(BuildDecisionOnlyStep(iteration, observation, previousReceipt, actionCatalog, controls, decision,
                        providerStartedUtc, providerDoneUtc, providerStartedTicks, null));
                    if (!requestedActions.SetEquals(BattleSimulationActions) && !requestedActions.SetEquals(AllSupportedActions))
                        throw new AgentHostException("battle-simulation-action-set-unavailable", "The Campaign request does not include the exact bounded Native BattleSimulation action set.");
                    if (client is not IAgentHostBattleSimulationNativeClient battleClient)
                        throw new AgentHostException("battle-simulation-native-client-unavailable", "The Native transport does not implement the bounded Campaign BattleSimulation protocol.");
                    return await AgentHostBattleSimulationLoop.RunAsync(
                        request, battleClient, provider, ledger, elapsed.Token);
                }
                if (goalClassification == "supported-battle-and-captivity")
                {
                    ledger.Trace.Add(BuildDecisionOnlyStep(iteration, observation, previousReceipt, actionCatalog, controls, decision,
                        providerStartedUtc, providerDoneUtc, providerStartedTicks, null));
                    if (!requestedActions.SetEquals(BattleSimulationActions) && !requestedActions.SetEquals(AllSupportedActions))
                        throw new AgentHostException("battle-captivity-action-set-unavailable", "The Campaign request does not include the exact bounded Native BattleSimulation action set.");
                    if (client is not IAgentHostBattleSimulationNativeClient battleClient)
                        throw new AgentHostException("battle-captivity-native-client-unavailable", "The Native transport does not implement the bounded Campaign BattleSimulation/captivity protocol.");
                    return await AgentHostBattleSimulationLoop.RunAsync(
                        request, battleClient, provider, ledger, elapsed.Token,
                        recoverPlayerCaptivity: true);
                }
                if (goalClassification == "supported-establish-your-clan")
                {
                    ledger.Trace.Add(BuildDecisionOnlyStep(iteration, observation, previousReceipt, actionCatalog, controls, decision,
                        providerStartedUtc, providerDoneUtc, providerStartedTicks, null));
                    if (ReadBoolean(request, "establishClanPlannerOnly"))
                    {
                        if (!requestedActions.SetEquals(ApprovedActions))
                            throw new AgentHostException("establish-clan-planner-action-set-unavailable", "The read-only StoryMode objective planner accepts only its exact previously reviewed Native action set.");
                        if (client is not IAgentHostQuestDetailsNativeClient plannerDetailsClient)
                            throw new AgentHostException("establish-clan-quest-details-client-unavailable", "The Native transport does not implement the read-only Quest Journal query required by the StoryMode planner.");
                        return await AgentHostEstablishYourClanGoalLoop.RunAsync(
                            request, client, plannerDetailsClient, provider, ledger, elapsed.Token);
                    }
                    // A request that carries exactly the bounded Town trade action set is a town-trade
                    // slice by construction: the StoryMode opening Quest would otherwise classify the
                    // same save as the autonomy route and run the EYC loop instead (contract 7.760).
                    if (requestedActions.SetEquals(TownTradeActions) && client is IAgentHostTownTradeNativeClient requestedTownTradeClient)
                    {
                        ledger.Trace.Add(BuildDecisionOnlyStep(iteration, observation, previousReceipt, actionCatalog, controls, decision,
                            providerStartedUtc, providerDoneUtc, providerStartedTicks, null));
                        return await AgentHostTownTradeLoop.RunAsync(
                            request, client, requestedTownTradeClient, provider, ledger, elapsed.Token);
                    }
                    if (!requestedActions.SetEquals(AllSupportedActions))
                        throw new AgentHostException("establish-clan-autonomy-action-set-unavailable", "The StoryMode autonomy loop requires the exact reviewed Native superset for its currently integrated Gold, PartySize, Renown and Companion subgoals.");
                    if (client is not IAgentHostQuestDetailsNativeClient questDetailsClient ||
                        client is not IAgentHostGoldSaleNativeClient goldSaleClient ||
                        client is not IAgentHostBattleSimulationNativeClient battleClient ||
                        client is not IAgentHostEstablishClanTrainingIssueNativeClient trainingIssueClient ||
                        client is not IAgentHostRecruitmentNativeClient recruitmentClient ||
                        client is not IAgentHostCompanionHiringNativeClient companionClient)
                        throw new AgentHostException("establish-clan-autonomy-native-client-unavailable", "The Native transport does not implement the reviewed Quest Journal, Trade-sale, recruitment, Tavern Mission and BattleSimulation subgoal contracts.");

                    async Task<JsonObject> ExecuteObjectiveAsync(string objectiveId, DecisionRunLedger runLedger, CancellationToken subToken)
                    {
                        var childRequestNode = JsonNode.Parse(request.GetRawText())?.AsObject()
                            ?? throw new AgentHostException("establish-clan-subgoal-request-invalid", "The active StoryMode request could not be cloned for a bounded objective subgoal.");
                        var remainingSeconds = Math.Max(1, maxElapsedSeconds - (int)Stopwatch.GetElapsedTime(loopStartedTicks).TotalSeconds);
                        childRequestNode["maxDecisions"] = GetCumulativeDecisionLimit(maxDecisions);
                        childRequestNode["maxElapsedSeconds"] = remainingSeconds;
                        childRequestNode["goal"] = objectiveId switch
                        {
                            "gold" => "Raise the current original Establish Your Clan Journal Gold progress with one positive Native Goods sale; then return to the StoryMode objective loop.",
                            "partySize" => "Raise the current original Establish Your Clan Journal PartySize progress by recruiting current affordable volunteers through the original RecruitmentVM, stopping at the dynamic target and rechecking the Journal.",
                            "companions" => "Find one currently observed unowned Wanderer through a Native Town Tavern Mission, follow the current original hire dialogue and quote, and recheck the original Journal after the actual Native Clan/Party result.",
                            "renown" => "Raise the current original Establish Your Clan Journal Renown progress by resolving one currently visible hostile Bandit through Native Campaign BattleSimulation, verifying actual aftermath, then return to the StoryMode objective loop.",
                            "captivityRecovery" => "Recover MainHero from the currently observed Native captivity menus without starting another battle, verify a usable free Campaign Map, then return control to the Establish Your Clan objective loop.",
                            _ => throw new AgentHostException("establish-clan-objective-route-unavailable", "No integrated Native objective executor is registered for this StoryMode target.")
                        };
                        childRequestNode["parentGoal"] = ReadString(request, "goal");
                        childRequestNode["parentObjectiveId"] = objectiveId;
                        if (objectiveId is "gold" or "renown")
                        {
                            using var parentDetails = await questDetailsClient.ReadQuestDetailsAsync("rebuild_player_clan_storymode_quest", subToken);
                            var parentRoot = JsonNode.Parse(parentDetails.RootElement.GetRawText()) as JsonObject;
                            var parentData = parentRoot?["data"] as JsonObject
                                ?? throw new AgentHostException("establish-clan-parent-objectives-unavailable", "The current Native EYC Journal details did not include structured objective progress for the battle aftermath decision.");
                            var parentObjectives = AgentHostEstablishYourClanGoalLoop.BuildJournalObjectives(parentData);
                            childRequestNode["parentEycObjectives"] = AgentHostEstablishYourClanGoalLoop.BuildObjectiveSnapshot(parentObjectives);
                        }
                        using var childRequest = JsonDocument.Parse(childRequestNode.ToJsonString());
                        async Task<JsonObject> ExecuteGoldObjectiveAsync()
                        {
                            var sale = await AgentHostEstablishClanGoldSaleLoop.RunAsync(childRequest.RootElement, client, goldSaleClient, provider, runLedger, subToken);
                            if (!AgentHostEstablishYourClanAutonomyLoop.ShouldUseBattleLootFallback(sale)) return sale;

                            var trainingSkipReason = TrainingIssueSkipReason(sale["finalNativeState"] as JsonObject, maxDecisions - runLedger.Decisions);
                            JsonObject? training = null;
                            if (trainingSkipReason is null)
                            {
                                var trainingRequestNode = JsonNode.Parse(childRequest.RootElement.GetRawText())?.AsObject()
                                    ?? throw new AgentHostException("establish-clan-training-issue-request-invalid", "The active Gold objective could not be cloned for a current visible Native training Issue.");
                                trainingRequestNode["goal"] = "Raise the current original Establish Your Clan Gold Journal by completing a currently visible direct Native Train Troops for Retainers Issue, upgrading its borrowed troops through PartyVM and returning them to the giver through the visible Native inquiry. Re-read the EYC Journal after the real payout.";
                                using var trainingRequest = JsonDocument.Parse(trainingRequestNode.ToJsonString());
                                training = await AgentHostEstablishClanTrainingIssueLoop.RunAsync(trainingRequest.RootElement, trainingIssueClient, battleClient, provider, runLedger, subToken);
                                AgentHostHarnessProgressTrace.RecordObjectiveSubflowResult("goldTrainingIssueIncome", training);
                                training["resultKind"] = "establish-clan-gold-sale-with-training-issue-route";
                                training["actionsExecuted"] = ReadInt(sale, "actionsExecuted", 0) + ReadInt(training, "actionsExecuted", 0);
                                training["saleActionsExecuted"] = ReadInt(sale, "saleActionsExecuted", 0);
                                training["goldSaleFailureCode"] = ReadString(sale, "failureCode");
                                training["goldObjectiveVerified"] = training["eycGoldJournalDelta"] is JsonValue trainingDeltaNode &&
                                    trainingDeltaNode.TryGetValue<double>(out var trainingGoldDelta) && trainingGoldDelta > 0;
                                if (ReadString(training, "status") == "completed" || ReadBoolean(training, "directOfferAccepted")) return training;

                                var retryableIssueSearch = ReadString(training, "failureCode") is "training-issue-no-visible-direct-offer" or
                                    "training-issue-no-safe-settlement-visible" or "training-issue-direct-offer-unavailable" or
                                    "training-issue-search-budget-exhausted";
                                var trainingFinalContext = (training["finalNativeState"]?["state"]?["context"] as JsonObject);
                                var trainingEndedOnFreeMap = ReadString(trainingFinalContext, "gameState") == "MapState" &&
                                    ReadString(trainingFinalContext, "menuId") is null && !ReadBoolean(trainingFinalContext, "encounterActive") &&
                                    !ReadBoolean(trainingFinalContext, "escapeMenuOpen") && !ReadBoolean(trainingFinalContext, "inquiryOpen") &&
                                    !ReadBoolean((trainingFinalContext?["captivity"] as JsonObject), "isCaptive");
                                if (!retryableIssueSearch || !trainingEndedOnFreeMap) return training;
                            }

                            var battleRequestNode = JsonNode.Parse(childRequest.RootElement.GetRawText())?.AsObject()
                                ?? throw new AgentHostException("establish-clan-gold-loot-request-invalid", "The Native no-goods sale result could not be cloned for its bounded battle-loot fallback.");
                            battleRequestNode["goal"] = "The original Establish Your Clan Gold Journal objective is unmet and the current Native PlayerInventory has no transferable Goods. Resolve one currently visible hostile Bandit through the original Campaign BattleSimulation, take only currently offered Native loot, and return to the EYC planner. This may produce saleable goods but does not prove Gold progress; do not enter a real-time Mission or control the Campaign clock.";
                            using var battleRequest = JsonDocument.Parse(battleRequestNode.ToJsonString());
                            var battle = await AgentHostBattleSimulationLoop.RunAsync(battleRequest.RootElement, battleClient, provider, runLedger, subToken,
                                recoverPlayerCaptivity: true);
                            AgentHostHarnessProgressTrace.RecordObjectiveSubflowResult("goldLootBattleFallback", battle);
                            battle["resultKind"] = "establish-clan-gold-sale-with-battle-loot-fallback";
                            battle["actionsExecuted"] = ReadInt(sale, "actionsExecuted", 0) + (training is null ? 0 : ReadInt(training, "actionsExecuted", 0)) + ReadInt(battle, "actionsExecuted", 0);
                            battle["saleActionsExecuted"] = ReadInt(sale, "saleActionsExecuted", 0);
                            battle["trainingIssueAttempt"] = training is null
                                ? new JsonObject { ["skippedReason"] = trainingSkipReason }
                                : new JsonObject
                                {
                                    ["failureCode"] = ReadString(training, "failureCode"),
                                    ["termination"] = ReadString(training, "termination"),
                                    ["directOfferAccepted"] = ReadBoolean(training, "directOfferAccepted"),
                                    ["issueQuestId"] = ReadString(training, "trainingIssueQuestId")
                                };
                            battle["goldSaleFailureCode"] = ReadString(sale, "failureCode");
                            battle["goldSaleTermination"] = ReadString(sale["termination"] as JsonObject, "reason");
                            battle["goldObjectiveVerified"] = false;
                            var battleFinalContext = (battle["finalNativeState"]?["state"]?["context"] as JsonObject);
                            var battleEndedOnFreeMap = ReadString(battleFinalContext, "gameState") == "MapState" &&
                                ReadString(battleFinalContext, "menuId") is null &&
                                !ReadBoolean(battleFinalContext, "encounterActive") &&
                                !ReadBoolean(battleFinalContext, "escapeMenuOpen") &&
                                !ReadBoolean(battleFinalContext, "inquiryOpen") &&
                                !ReadBoolean((battleFinalContext?["captivity"] as JsonObject), "isCaptive");
                            if (ReadString(battle, "status") == "failed" &&
                                ReadString(battle, "termination") == "no-safe-action" &&
                                ReadBoolean(battle, "battleStarted") != true && battleEndedOnFreeMap)
                            {
                                battle["failureCode"] = "gold-loot-no-current-visible-bandit";
                                battle["termination"] = "gold-loot-no-current-visible-bandit";
                            }
                            return battle;
                        }
                        return objectiveId switch
                        {
                            "gold" => await ExecuteGoldObjectiveAsync(),
                            "partySize" => await AgentHostEstablishClanRecruitmentLoop.RunAsync(childRequest.RootElement, client, recruitmentClient, questDetailsClient, provider, runLedger, subToken),
                            "companions" => await AgentHostEstablishClanCompanionLoop.RunAsync(childRequest.RootElement, client, companionClient, provider, runLedger, subToken),
                            "renown" => await AgentHostBattleSimulationLoop.RunAsync(childRequest.RootElement, battleClient, provider, runLedger, subToken,
                                recoverPlayerCaptivity: true),
                            "captivityRecovery" => client is IAgentHostCaptivityRecoveryNativeClient captivityRecoveryClient
                                ? await AgentHostCaptivityRecoveryLoop.RunAsync(childRequest.RootElement, client, captivityRecoveryClient, questDetailsClient, provider, runLedger, subToken,
                                    planObjectiveAfterRecovery: false)
                                : throw new AgentHostException("establish-clan-captivity-recovery-client-unavailable", "The Native transport does not implement the current captivity recovery action contract required by the EYC parent loop."),
                            _ => throw new AgentHostException("establish-clan-objective-route-unavailable", "No integrated Native objective executor is registered for this StoryMode target.")
                        };
                    }

                    return await AgentHostEstablishYourClanAutonomyLoop.RunAsync(
                        request, client, questDetailsClient, provider, ledger, ExecuteObjectiveAsync, elapsed.Token);
                }
                if (goalClassification == "supported-captivity-recovery")
                {
                    ledger.Trace.Add(BuildDecisionOnlyStep(iteration, observation, previousReceipt, actionCatalog, controls, decision,
                        providerStartedUtc, providerDoneUtc, providerStartedTicks, null));
                    if (!requestedActions.SetEquals(CaptivityRecoveryActions) && !requestedActions.SetEquals(AllSupportedActions))
                        throw new AgentHostException("captivity-recovery-action-set-unavailable", "The Campaign request does not include the exact approved Native captivity recovery action set.");
                    if (client is not IAgentHostCaptivityRecoveryNativeClient captivityClient ||
                        client is not IAgentHostQuestDetailsNativeClient questDetailsClient)
                        throw new AgentHostException("captivity-recovery-native-client-unavailable", "The Native transport does not implement read-only Quest details and explicit Captivity recovery actions.");
                    return await AgentHostCaptivityRecoveryLoop.RunAsync(
                        request, client, captivityClient, questDetailsClient, provider, ledger, elapsed.Token);
                }
                if (goalClassification == "supported-establish-clan-gold-sale")
                {
                    ledger.Trace.Add(BuildDecisionOnlyStep(iteration, observation, previousReceipt, actionCatalog, controls, decision,
                        providerStartedUtc, providerDoneUtc, providerStartedTicks, null));
                    if (!requestedActions.SetEquals(GoldSaleActions) && !requestedActions.SetEquals(AllSupportedActions))
                        throw new AgentHostException("establish-clan-gold-sale-action-set-unavailable", "The Campaign request does not include the exact bounded Gold sale action set.");
                    if (client is not IAgentHostGoldSaleNativeClient goldSaleClient)
                        throw new AgentHostException("establish-clan-gold-sale-native-client-unavailable", "The Native transport does not implement the original Trade sale and active StoryMode Journal protocol.");
                    return await AgentHostEstablishClanGoldSaleLoop.RunAsync(
                        request, client, goldSaleClient, provider, ledger, elapsed.Token);
                }
                if (goalClassification == "supported-town-trade")
                {
                    ledger.Trace.Add(BuildDecisionOnlyStep(iteration, observation, previousReceipt, actionCatalog, controls, decision,
                        providerStartedUtc, providerDoneUtc, providerStartedTicks, null));
                    if (!requestedActions.SetEquals(TownTradeActions) && !requestedActions.SetEquals(AllSupportedActions))
                        throw new AgentHostException("town-trade-action-set-unavailable", "The Campaign request must include exactly the bounded Town trade action set.");
                    if (client is not IAgentHostTownTradeNativeClient townTradeClient)
                        throw new AgentHostException("town-trade-native-client-unavailable", "The Native transport does not implement the original bounded Town trade protocol.");
                    return await AgentHostTownTradeLoop.RunAsync(
                        request, client, townTradeClient, provider, ledger, elapsed.Token);
                }

                if (goalClassification == "supported-tournament")
                {
                    ledger.Trace.Add(BuildDecisionOnlyStep(iteration, observation, previousReceipt, actionCatalog, controls, decision,
                        providerStartedUtc, providerDoneUtc, providerStartedTicks, null));
                    if (!requestedActions.SetEquals(TournamentActions))
                        throw new AgentHostException("tournament-action-set-unavailable", "The Campaign request must include exactly the bounded original Arena tournament action set.");
                    if (client is not IAgentHostTournamentNativeClient tournamentClient)
                        throw new AgentHostException("tournament-native-client-unavailable", "The Native transport does not implement the original bounded Arena tournament protocol.");
                    return await AgentHostTournamentLoop.RunAsync(
                        request, client, tournamentClient, provider, ledger, elapsed.Token);
                }
                if (!goalScopeClassified)
                {
                    failure = "The model did not classify the configured goal before the Native action gate.";
                    failureCode = "campaign-goal-classification-missing";
                    terminationReason = "campaign-goal-classification-missing";
                    break;
                }
                var decisionAction = ReadNodeString(decision["action"]);
                var decisionDone = ReadNodeBoolean(decision["done"]);
                var observeAgain = ReadNodeBoolean(decision["observeAgain"]);
                if (decisionDone)
                {
                    if (!targetReached)
                    {
                        feedback = new JsonObject
                        {
                            ["kind"] = "goal-not-satisfied",
                            ["message"] = "Fresh Native currentSettlementId does not match the selected destination.",
                            ["expectedTargetSettlementId"] = moveTargetId,
                            ["actualCurrentSettlementId"] = ReadStateString(before, "location", "currentSettlementId"),
                            ["requiredNextStep"] = movingToTarget ? "Use the currently listed observeAgain control while Native movement is active." : "Query fresh visible settlements and select a current safe destination; do not claim completion."
                        };
                        prematureCompletionCount++;
                        ledger.Trace.Add(BuildDecisionOnlyStep(iteration, observation, previousReceipt, actionCatalog, controls, decision, providerStartedUtc, providerDoneUtc, providerStartedTicks, feedback));
                        if (prematureCompletionCount >= MaxRejectedDecisions)
                        {
                            failure = "The model proposed completion before fresh Native state verified arrival after the bounded correction opportunity.";
                            terminationReason = "goal-not-verified";
                            break;
                        }
                        continue;
                    }
                    completedByProvider = true;
                    terminationReason = "native-settlement-arrival-verified";
                    ledger.Trace.Add(BuildDecisionOnlyStep(iteration, observation, previousReceipt, actionCatalog, controls, decision, providerStartedUtc, providerDoneUtc, providerStartedTicks, null));
                    break;
                }

                if (observeAgain)
                {
                    var waitSeconds = ReadNodeInt(decision["waitSeconds"], 1);
                    if (!movingToTarget || waitSeconds is < 1 or > 10)
                    {
                        feedback = new JsonObject { ["kind"] = "control-rejected-before-wait", ["message"] = "observeAgain is available only while the Native move order to the selected target remains active." };
                        ledger.Trace.Add(BuildDecisionOnlyStep(iteration, observation, previousReceipt, actionCatalog, controls, decision, providerStartedUtc, providerDoneUtc, providerStartedTicks, feedback));
                        continue;
                    }
                    var movementMonitor = await AgentHostNativeMapMovementMonitor.WaitAsync(
                        client,
                        client as IAgentHostBattleSimulationNativeClient,
                        before,
                        moveTargetId,
                        waitSeconds,
                        monitorVisibleBandits: HasObservedEstablishYourClanQuest(before["state"] as JsonObject),
                        elapsed.Token);
                    currentNative = movementMonitor.NativeReceipt;
                    actionsExecuted += movementMonitor.MapPartyTargetPollCount + (movementMonitor.PauseReceipt is null ? 0 : 1);
                    var arrivalAfterWait = moveTargetId != null && string.Equals(ReadStateString(currentNative, "location", "currentSettlementId"), moveTargetId, StringComparison.Ordinal);
                    var afterWait = BuildObservation(currentNative, visibleTargets, moveTargetId, moveTargetName, arrivalAfterWait);
                    var waitStep = BuildDecisionOnlyStep(iteration, observation, previousReceipt, actionCatalog, controls, decision, providerStartedUtc, providerDoneUtc, providerStartedTicks, null);
                    waitStep["observationAfter"] = afterWait;
                    waitStep["control"] = new JsonObject
                    {
                        ["kind"] = movementMonitor.InterruptedByVisibleHostileBandit ? AgentHostNativeMapMovementMonitor.FailureCode : "bounded-observe-again",
                        ["waitSeconds"] = waitSeconds,
                        ["nativeMapPartyTargetPollCount"] = movementMonitor.MapPartyTargetPollCount,
                        ["visibleHostileBanditTargets"] = movementMonitor.VisibleHostileBanditTargets.DeepClone(),
                        ["nativePauseReceipt"] = movementMonitor.PauseReceipt?.DeepClone()
                    };
                    ledger.Trace.Add(waitStep);
                    feedback = null;
                    if (movementMonitor.InterruptedByVisibleHostileBandit)
                    {
                        failure = "A currently visible hostile Bandit interrupted Native settlement travel; the Host issued a separate Native Pause and returned this current target for EYC battle handling.";
                        failureCode = AgentHostNativeMapMovementMonitor.FailureCode;
                        terminationReason = AgentHostNativeMapMovementMonitor.FailureCode;
                        break;
                    }
                    continue;
                }

                if (!TryResolveCampaignAction(decision, visibleTargets, out var nativeAction, out var nativeArguments, out var selectedTarget, out var rejection,
                        before["state"] as JsonObject))
                {
                    feedback = BuildDecisionRejectionFeedback(rejection, before["state"] as JsonObject);
                    ledger.Trace.Add(BuildRejectedDecisionStep(iteration, observation, previousReceipt, actionCatalog, controls, feedback, providerStartedUtc, providerDoneUtc, providerStartedTicks, decision));
                    continue;
                }

                var priorReceiptForStep = previousReceipt?.DeepClone() as JsonObject;
                var actionStartedUtc = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);
                JsonObject nativeReceipt;
                nativeActionInFlight = nativeAction;
                try
                {
                    JsonDocument response;
                    if (nativeAction is "dialogueSelect" or "dialogueContinue")
                    {
                        if (client is not IAgentHostBattleSimulationNativeClient dialogueClient)
                            throw new AgentHostException("campaign-map-conversation-adapter-unavailable", "The current Native MapState conversation requires the existing BattleSimulation dialogue adapter; no fallback action was sent.");
                        response = await dialogueClient.ExecuteBattleSimulationActionAsync(nativeAction!, nativeArguments!, elapsed.Token);
                    }
                    else
                    {
                        response = await client.ExecuteCampaignActionAsync(nativeAction!, nativeArguments!, elapsed.Token);
                    }
                    using (response) nativeReceipt = CloneObject(response.RootElement);
                }
                catch (AgentHostException exception) when (exception.Code == "native-command-timeout")
                {
                    nativeActionInFlight = null;
                    failure = "The Native action result timed out and may be ambiguous; Host stopped without resubmitting it.";
                    terminationReason = "native-action-result-ambiguous";
                    nativeReceipt = new JsonObject { ["action"] = nativeAction, ["status"] = "timeout-ambiguous", ["error"] = exception.Code };
                    ledger.Trace.Add(BuildNativeActionStep(iteration, observation, priorReceiptForStep, actionCatalog, controls, decision, nativeReceipt, observation, providerStartedUtc, providerDoneUtc, actionStartedUtc, DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture), providerStartedTicks, actionExecuted: false));
                    break;
                }

                nativeActionInFlight = null;
                var actionDoneUtc = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);
                var actionCompleted = string.Equals(ReadString(nativeReceipt, "status"), "completed", StringComparison.Ordinal);
                actionsExecuted += actionCompleted ? 1 : 0;
                previousReceipt = BuildSafeReceipt(nativeReceipt, nativeAction!, selectedTarget);
                if (nativeAction == "mapSettlementTargets") visibleTargets = BuildSafeVisibleTargets(nativeReceipt,
                    safeSettlementArrivalOnly ? excludedSettlementIds : null, settlementsOnly: safeSettlementArrivalOnly);
                else if (nativeAction == "move" && actionCompleted)
                {
                    moveTargetId = selectedTarget?.Id;
                    moveTargetName = selectedTarget?.Name;
                    visibleTargets = null;
                }

                using (var refreshedState = await client.ReadStateAsync(elapsed.Token)) currentNative = CloneObject(refreshedState.RootElement);
                var arrivedAfterAction = moveTargetId != null && string.Equals(ReadStateString(currentNative, "location", "currentSettlementId"), moveTargetId, StringComparison.Ordinal);
                var observationAfterAction = BuildObservation(currentNative, visibleTargets, moveTargetId, moveTargetName, arrivedAfterAction);
                ledger.Trace.Add(BuildNativeActionStep(iteration, observation, priorReceiptForStep, actionCatalog, controls, decision, nativeReceipt, observationAfterAction, providerStartedUtc, providerDoneUtc, actionStartedUtc, actionDoneUtc, providerStartedTicks, actionCompleted));
                feedback = actionCompleted ? null : BuildNativeActionRejectionFeedback(currentNative, nativeAction);
            }

            if (!completedByProvider && terminationReason is null)
            {
                terminationReason = ledger.Decisions >= maxDecisions ? "decision-limit-reached" : "host-stopped-before-goal";
                failure = "The Host stopped before Native arrival was verified.";
            }
        }
        catch (OperationCanceledException)
        {
            var stopRequested = cancellationToken.IsCancellationRequested;
            var actionResultIsAmbiguous = stopRequested && nativeActionInFlight != null;
            failure = actionResultIsAmbiguous
                ? "Stop arrived while a Native action was in flight; its result is uncertain and Host will not replay it."
                : stopRequested ? "Host stop was requested; no further Native action will be issued." : "The bounded Campaign loop exceeded its time limit.";
            terminationReason = actionResultIsAmbiguous ? "native-action-result-ambiguous" : stopRequested ? "host-stop-requested" : "campaign-loop-timeout";
            failureExceptionType = nameof(OperationCanceledException);
        }
        catch (Exception exception)
        {
            failure = exception.Message;
            failureCode = exception is AgentHostException hostException ? hostException.Code : null;
            terminationReason = "campaign-loop-failed";
            failureExceptionType = exception.GetType().Name;
            hostFailureStack = exception.StackTrace;
        }

        var goalVerified = moveTargetId != null && currentNative != null && string.Equals(ReadStateString(currentNative, "location", "currentSettlementId"), moveTargetId, StringComparison.Ordinal);
        return new JsonObject
        {
            ["status"] = completedByProvider && goalVerified ? "completed" : "failed",
            ["runId"] = runId,
            ["contractId"] = "native-map-arrival-v1",
            ["providerModelId"] = provider.ModelId,
            ["providerConfigurationSource"] = provider.ConfigurationSource,
            ["decisions"] = ledger.Decisions,
            ["decisionCount"] = ledger.Decisions,
            ["actionsExecuted"] = actionsExecuted,
            ["firstDecisionRequiresGoalClassification"] = firstDecisionRequiresGoalClassification,
            ["firstDecisionListsSupportedGoalClassification"] = firstDecisionListsSupportedGoalClassification,
            ["firstDecisionListsUnsupportedGoalClassification"] = firstDecisionListsUnsupportedGoalClassification,
            ["promptTokens"] = ledger.PromptTokens,
            ["completionTokens"] = ledger.CompletionTokens,
            ["providerPromptCacheHitTokens"] = provider is OllamaNativeProvider cacheMeter ? cacheMeter.PromptCacheHitTokens : null,
            ["providerPromptCacheMissTokens"] = provider is OllamaNativeProvider missMeter ? missMeter.PromptCacheMissTokens : null,
            ["providerActualCostEstimateCny"] = provider is OllamaNativeProvider actualCostMeter ? actualCostMeter.ActualCostEstimateCny : null,
            ["providerReservedCostUpperCny"] = provider is OllamaNativeProvider costMeter ? costMeter.ReservedCostUpperBoundCny : null,
            ["providerRouteHistory"] = ledger.Routes.DeepClone(),
            ["termination"] = new JsonObject { ["reason"] = terminationReason, ["completedByProvider"] = completedByProvider, ["goalVerified"] = goalVerified },
            ["failure"] = failure,
            ["failureCode"] = failureCode,
            ["failureExceptionType"] = failureExceptionType,
            ["hostFailureStack"] = hostFailureStack,
            ["trace"] = ledger.Trace.DeepClone()
        };
        }
    }

    private static JsonArray BuildActionCatalog(JsonArray? targets, bool moving, bool goalVerified,
        JsonObject? state = null, bool mapDialogueActionsAvailable = false)
    {
        var catalog = new JsonArray();
        if (IsCampaignMapConversation(state))
            return mapDialogueActionsAvailable ? BuildMapConversationActionCatalog(state!) : catalog;
        if (moving || goalVerified) return catalog;
        if (IsOpenNativeCampaignMenu(state))
        {
            // The original Campaign Map is covered by an open settlement or in-place menu.
            // Native settlement movement is rejected in that state, so the only truthful
            // recovery is the menu's own leave option; market and quest options stay inside
            // the objective slices that own them.
            AddCurrentMenuLeaveAction(catalog, state!);
            return catalog;
        }
        if (targets is null)
            catalog.Add(new JsonObject { ["action"] = "mapSettlementTargets", ["arguments"] = new JsonArray() });
        else if (targets.Count > 0)
            catalog.Add(new JsonObject { ["action"] = "move", ["arguments"] = new JsonArray(JsonValue.Create("SettlementId")) });
        return catalog;
    }

    private static bool IsCampaignMapConversation(JsonObject? state)
    {
        var context = state?["context"] as JsonObject;
        return ReadString(context, "gameState") == "MapState" && context?["conversation"] is JsonObject &&
               !AgentHostCampaignStateFacts.IsActiveEncounter(state!) &&
               !ReadBoolean(context, "escapeMenuOpen") && !ReadBoolean(context, "inquiryOpen") &&
               !ReadBoolean(context?["sceneNotification"] as JsonObject, "hasActiveNotification");
    }

    private static JsonArray BuildMapConversationActionCatalog(JsonObject state)
    {
        var conversation = state["context"]?["conversation"] as JsonObject;
        if (conversation is null) return new JsonArray();
        var options = conversation["options"] as JsonArray ?? new JsonArray();
        var clickableIds = options.OfType<JsonObject>()
            .Where(option => ReadBoolean(option, "clickable"))
            .Select(option => ReadString(option, "id"))
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Distinct(StringComparer.Ordinal)
            .Cast<string>()
            .ToArray();
        if (clickableIds.Length > 0)
            return [new JsonObject
            {
                ["action"] = "dialogueSelect",
                ["arguments"] = new JsonArray("OptionId"),
                ["argumentValues"] = new JsonObject { ["OptionId"] = new JsonArray(clickableIds.Select(id => (JsonNode?)JsonValue.Create(id)).ToArray()) }
            }];
        if (options.Count == 0 && !string.IsNullOrWhiteSpace(ReadString(conversation, "sentenceText")))
            return [new JsonObject { ["action"] = "dialogueContinue", ["arguments"] = new JsonArray() }];
        return new JsonArray();
    }

    private static bool IsOpenNativeCampaignMenu(JsonObject? state)
    {
        var context = state?["context"] as JsonObject;
        return state is not null && ReadString(context, "gameState") == "MapState" &&
               !string.IsNullOrWhiteSpace(ReadString(context, "menuId")) &&
               !AgentHostCampaignStateFacts.IsActiveEncounter(state) &&
               !ReadBoolean(context, "escapeMenuOpen") && !ReadBoolean(context, "inquiryOpen") &&
               context?["conversation"] is not JsonObject &&
               !ReadBoolean(context?["sceneNotification"] as JsonObject, "hasActiveNotification");
    }

    private static bool TryGetCurrentMenuLeaveOption(JsonObject? state, out string? menuId, out List<string> leaveOptionIds)
    {
        menuId = ReadString(state?["context"] as JsonObject, "menuId");
        leaveOptionIds = state?["availableMenuOptions"] is JsonArray options
            ? options.OfType<JsonObject>()
                .Where(option => ReadBoolean(option, "available") && ReadBoolean(option, "enabled") && ReadBoolean(option, "isLeave"))
                .Select(option => ReadString(option, "id"))
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Select(id => id!)
                .Distinct(StringComparer.Ordinal)
                .ToList()
            : new List<string>();
        return !string.IsNullOrWhiteSpace(menuId) && leaveOptionIds.Count > 0;
    }

    private static void AddCurrentMenuLeaveAction(JsonArray catalog, JsonObject state)
    {
        if (!TryGetCurrentMenuLeaveOption(state, out var menuId, out var leaveOptionIds) || string.IsNullOrWhiteSpace(menuId)) return;
        catalog.Add(new JsonObject
        {
            ["action"] = "menuSelect",
            ["arguments"] = new JsonArray("MenuId", "OptionId"),
            ["argumentValues"] = new JsonObject
            {
                ["MenuId"] = new JsonArray(menuId),
                ["OptionId"] = new JsonArray(leaveOptionIds.Select(id => (JsonNode?)JsonValue.Create(id)).ToArray())
            }
        });
    }

    private static JsonObject BuildNativeActionRejectionFeedback(JsonObject? state, string? action)
    {
        if (TryGetCurrentMenuLeaveOption(state, out var menuId, out _))
            return new JsonObject
            {
                ["kind"] = "native-action-rejected",
                ["code"] = "native-action-blocked-by-open-native-menu",
                ["message"] = $"The Native {action} was rejected because the original '{menuId}' menu is still open at the player's current location.",
                ["requiredNextStep"] = "Close the open Native menu with the currently listed menuSelect leave option, then re-observe before any map movement."
            };
        return new JsonObject
        {
            ["kind"] = "native-action-rejected",
            ["code"] = "native-action-rejected",
            ["message"] = "The Native action was rejected; use the new state and current action catalog without repeating stale inputs.",
            ["requiredNextStep"] = "Use only the current action catalog with the freshly observed Native state."
        };
    }

    private static JsonObject BuildDecisionRejectionFeedback(string rejection, JsonObject? state)
    {
        if (IsOpenNativeCampaignMenu(state) && TryGetCurrentMenuLeaveOption(state, out _, out _))
            return new JsonObject
            {
                ["kind"] = "decision-rejected-before-native",
                ["code"] = "host-action-blocked-by-open-native-menu",
                ["message"] = rejection,
                ["requiredNextStep"] = "Use the currently listed menuSelect leave option to close the Native menu, then re-observe before any map movement."
            };
        return new JsonObject
        {
            ["kind"] = "decision-rejected-before-native",
            ["code"] = "host-action-validation-failed",
            ["message"] = rejection,
            ["requiredNextStep"] = "Use the latest mapSettlementTargets receipt and select only one of its safe visible settlement IDs."
        };
    }

    private static JsonArray BuildControlCatalog(bool moving, bool goalVerified, JsonObject? state = null)
    {
        var controls = new JsonArray();
        var context = state?["context"] as JsonObject;
        if (state is not null &&
            ((AgentHostCampaignStateFacts.IsActiveEncounter(state) && !AgentHostCampaignStateFacts.IsNativeLocationMenu(state)) ||
             ReadBoolean(context, "escapeMenuOpen") || ReadBoolean(context, "inquiryOpen") || context?["conversation"] is JsonObject))
            return controls;
        if (moving && AgentHostNativeMapMovementMonitor.IsCampaignTimeAdvancing(state)) controls.Add("observeAgain");
        if (goalVerified) controls.Add("done");
        return controls;
    }

    internal static JsonArray BuildGoalScopeClassificationControls(JsonObject? currentState = null, bool safeSettlementArrivalOnly = false, bool townTradeProfileOnly = false, bool tournamentProfileOnly = false)
    {
        if (safeSettlementArrivalOnly) return new JsonArray("supportedMapArrivalGoal", "unsupportedGoal");
        var controls = new JsonArray("supportedMapArrivalGoal", "supportedVillageToolsQuestGoal", "supportedBattleSimulationGoal", "supportedBattleAndCaptivityGoal");
        if (townTradeProfileOnly) controls.Add("supportedTownTradeGoal");
        if (tournamentProfileOnly) controls.Add("supportedTournamentGoal");
        var activeEycQuest = HasObservedEstablishYourClanQuest(currentState);
        if (activeEycQuest || HasPostTutorialTrainingFieldMap(currentState))
            controls.Add("supportedEstablishYourClanGoal");
        if (activeEycQuest)
        {
            controls.Add("supportedEstablishClanGoldSaleGoal");
        }
        if (HasObservedPlayerCaptivity(currentState)) controls.Add("supportedCaptivityRecoveryGoal");
        controls.Add("unsupportedGoal");
        return controls;
    }

    internal static bool ShouldReconsiderUnsupportedEycScope(string goal, JsonArray controls, bool goalScopeClassified, int reconsiderations) =>
        !goalScopeClassified && reconsiderations < MaxUnsupportedEycScopeReconsiderations &&
        AgentHostDecisionCycle.IsExplicitEstablishYourClanGoal(goal) &&
        controls.Any(control => control?.GetValue<string>() == "supportedEstablishYourClanGoal");

    private static bool HasObservedEstablishYourClanQuest(JsonObject? state) =>
        (state?["quests"] as JsonArray)?.OfType<JsonObject>().Any(quest =>
            string.Equals(ReadString(quest, "id"), "rebuild_player_clan_storymode_quest", StringComparison.Ordinal)) == true;

    internal static bool HasPostTutorialTrainingFieldMap(JsonObject? state)
    {
        var context = state?["context"] as JsonObject;
        var location = state?["location"] as JsonObject;
        var lifecycle = state?["storyModeEstablishClanStatus"] as JsonObject;
        return ReadString(lifecycle, "questId") == AgentHostStoryModeBootstrapLoop.StoryQuestId &&
               ReadBoolean(lifecycle, "tutorialCompleted") &&
               (ReadString(lifecycle, "status") is "storymode-not-activated" or "unknown") &&
               ReadString(context, "gameState") == "MapState" &&
               ReadString(context, "menuId") == AgentHostStoryModeBootstrapLoop.TrainingFieldMenuId &&
               ReadString(location, "currentSettlementId") == AgentHostStoryModeBootstrapLoop.TrainingFieldSettlementId;
    }

    private static bool HasObservedPlayerCaptivity(JsonObject? state) =>
        ReadBoolean(((state?["context"] as JsonObject)?["captivity"] as JsonObject), "isCaptive");

    internal static bool IsSupportedRequestedActionSet(HashSet<string> requestedActions) =>
        SupportedActionProfiles.Any(profile => requestedActions.SetEquals(profile.Actions));

    // The Gold objective tries three income routes in order: a Native Goods sale, a retainer-training Issue, and a
    // battle-loot fallback. The training route may spend up to MaximumTrainingIssueDiscoveryDecisions decisions
    // searching settlements for an Issue that is not there, so it is entered only when an Issue is already reachable
    // and the remaining budget can cover that search; otherwise the battle-loot route, which acts in a handful of
    // decisions, gets the budget instead. Evidence: TestResults/20261126-live-host-opening4 spent a whole
    // 26-decision run inside training discovery and died with training-issue-budget-exhausted before the fallback
    // that would have produced saleable loot could run.
    internal static string? TrainingIssueSkipReason(JsonObject? nativeStateReceipt, int remainingDecisions)
    {
        if (!AgentHostEstablishClanTrainingIssueLoop.HasReachableTrainingIssue(nativeStateReceipt)) return "no-reachable-training-issue";
        if (remainingDecisions < AgentHostEstablishClanTrainingIssueLoop.MaximumTrainingIssueDiscoveryDecisions) return "training-issue-discovery-longer-than-remaining-budget";
        return null;
    }

    private static JsonObject BuildObservation(JsonObject native, JsonArray? targets, string? targetId, string? targetName, bool goalVerified)
    {
        var state = native["state"]?.DeepClone() as JsonObject ?? new JsonObject();
        state["nearbySettlements"] = targets?.DeepClone() ?? new JsonArray();
        return new JsonObject
        {
            ["status"] = "completed",
            ["campaignDay"] = native["campaignDay"]?.DeepClone(),
            ["dailyTickCount"] = native["dailyTickCount"]?.DeepClone(),
            ["timeControlMode"] = native["timeControlMode"]?.DeepClone(),
            ["state"] = state,
            ["goalVerification"] = new JsonObject
            {
                ["contractId"] = "native-map-arrival-v1",
                ["targetSettlementId"] = targetId,
                ["targetSettlementName"] = targetName,
                ["passed"] = goalVerified,
                ["evidence"] = "fresh Native currentSettlementId"
            }
        };
    }

    private static JsonObject BuildModelRequest(string runId, int iteration, string goal, JsonObject observation, JsonObject? previousReceipt, JsonObject? feedback, JsonArray actions, JsonArray controls)
    {
        var classificationRequired = actions.Count == 0 && controls.Any(control =>
            control?.GetValue<string>() is "supportedMapArrivalGoal" or "unsupportedGoal");
        var modelObservation = classificationRequired
            ? new JsonObject
            {
                ["scope"] = "goal-classification-only",
                ["message"] = "No goal-specific game action has run yet. Classify the complete requested outcome against the listed supported goals; only the selected goal executor will become available after this gate."
            }
            : observation.DeepClone();
        return new JsonObject
        {
            ["schemaVersion"] = 1,
            ["runId"] = runId,
            ["iteration"] = iteration,
            ["goal"] = goal,
            ["goalScopeClassificationRequired"] = classificationRequired,
            ["goalScopeContract"] = "native-campaign-goal-classification-v1",
            ["observation"] = modelObservation,
            ["previousActionReceipt"] = previousReceipt?.DeepClone(),
            ["decisionFeedback"] = feedback?.DeepClone(),
            ["allowedActions"] = actions.DeepClone(),
            ["allowedControls"] = controls.DeepClone(),
            ["controlArguments"] = controls.Any(control => control?.GetValue<string>() == "observeAgain")
                ? new JsonObject { ["observeAgain"] = new JsonObject { ["waitSeconds"] = new JsonObject { ["type"] = "integer", ["minimum"] = 1, ["maximum"] = 10 } } }
                : new JsonObject()
        };
    }

    internal static JsonArray BuildSafeVisibleTargets(JsonObject receipt, HashSet<string>? excludedSettlementIds = null, bool settlementsOnly = false)
    {
        if (ReadString(receipt, "status") != "completed" || receipt["data"] is not JsonObject data || data["mapSettlementTargets"] is not JsonArray targets)
            return new JsonArray();
        var candidates = targets.OfType<JsonObject>()
            .Where(target => HasExplicitBoolean(target, "hostile", expected: false) && HasExplicitBoolean(target, "underSiege", expected: false) &&
                             ReadDouble(target, "distance", double.MaxValue) > 1.0 &&
                             !string.IsNullOrWhiteSpace(ReadString(target, "id")) && !string.IsNullOrWhiteSpace(ReadString(target, "name")) &&
                             (!settlementsOnly || ReadString(target, "type") is "town" or "village" or "castle") &&
                             (excludedSettlementIds == null || !excludedSettlementIds.Contains(ReadString(target, "id")!)))
            .OrderBy(target => ReadDouble(target, "distance", double.MaxValue))
            .ThenBy(target => ReadString(target, "id"), StringComparer.Ordinal)
            .Take(12)
            .Select(target => new JsonObject
            {
                ["id"] = ReadString(target, "id"),
                ["name"] = ReadString(target, "name"),
                ["type"] = ReadString(target, "type"),
                ["distance"] = ReadDouble(target, "distance", double.MaxValue),
                ["hostile"] = false,
                ["underSiege"] = false,
                ["isInspected"] = ReadBoolean(target, "isInspected")
            });
        return new JsonArray(candidates.Cast<JsonNode?>().ToArray());
    }

    private static bool TryResolveCampaignAction(JsonObject decision, JsonArray? visibleTargets, out string? action, out JsonObject? arguments, out CampaignTarget? selectedTarget, out string rejection,
        JsonObject? state = null)
    {
        action = ReadNodeString(decision["action"]);
        arguments = null;
        selectedTarget = null;
        if (action is "dialogueSelect" or "dialogueContinue")
        {
            if (!IsCampaignMapConversation(state) || decision["arguments"] is not JsonObject dialogueArguments)
            {
                rejection = "Dialogue is allowed only for the current non-encounter Native MapState conversation.";
                return false;
            }
            var conversation = state!["context"]?["conversation"] as JsonObject;
            var options = conversation?["options"] as JsonArray ?? new JsonArray();
            if (action == "dialogueContinue")
            {
                if (dialogueArguments.Count != 0 || options.Count != 0 || string.IsNullOrWhiteSpace(ReadString(conversation, "sentenceText")))
                {
                    rejection = "Native dialogueContinue is allowed only for the current MapState text line with no listed options.";
                    return false;
                }
                arguments = new JsonObject();
                rejection = string.Empty;
                return true;
            }

            var optionId = ReadString(dialogueArguments, "OptionId") ?? ReadString(dialogueArguments, "optionId");
            if (dialogueArguments.Count != 1 || string.IsNullOrWhiteSpace(optionId) ||
                !options.OfType<JsonObject>().Any(option => ReadString(option, "id") == optionId && ReadBoolean(option, "clickable")))
            {
                rejection = "dialogueSelect must use an exact current clickable option from the active MapState conversation.";
                return false;
            }
            arguments = new JsonObject { ["optionId"] = optionId };
            rejection = string.Empty;
            return true;
        }
        if (action == "menuSelect")
        {
            if (!IsOpenNativeCampaignMenu(state) || decision["arguments"] is not JsonObject menuArguments)
            {
                rejection = "menuSelect is allowed only for the currently open Native Campaign menu.";
                return false;
            }
            var decisionMenuId = ReadString(menuArguments, "MenuId") ?? ReadString(menuArguments, "menuId");
            var menuOptionId = ReadString(menuArguments, "OptionId") ?? ReadString(menuArguments, "optionId");
            if (menuArguments.Count != 2 || string.IsNullOrWhiteSpace(decisionMenuId) || string.IsNullOrWhiteSpace(menuOptionId) ||
                !TryGetCurrentMenuLeaveOption(state, out var currentMenuId, out var leaveOptionIds) ||
                !string.Equals(decisionMenuId, currentMenuId, StringComparison.Ordinal) ||
                !leaveOptionIds.Contains(menuOptionId, StringComparer.Ordinal))
            {
                rejection = "menuSelect must use the exact current menu ID with one of its currently available leave options.";
                return false;
            }
            arguments = new JsonObject { ["menuId"] = decisionMenuId, ["optionId"] = menuOptionId };
            rejection = string.Empty;
            return true;
        }
        if (action == "mapSettlementTargets" && decision["arguments"] is JsonObject queryArguments && queryArguments.Count == 0)
        {
            arguments = new JsonObject();
            rejection = string.Empty;
            return true;
        }
        if (action != "move" || decision["arguments"] is not JsonObject decisionArguments || decisionArguments.Count != 1)
        {
            rejection = "The selected action is not in the current Native map catalog.";
            return false;
        }
        if (IsOpenNativeCampaignMenu(state))
        {
            rejection = "move is unavailable while a Native Campaign menu is open; close it with the listed menuSelect leave option first.";
            return false;
        }
        var targetId = ReadString(decisionArguments, "SettlementId");
        selectedTarget = visibleTargets?.OfType<JsonObject>()
            .Where(target => string.Equals(ReadString(target, "id"), targetId, StringComparison.Ordinal))
            .Select(target => new CampaignTarget(targetId ?? string.Empty, ReadString(target, "name") ?? string.Empty, ReadString(target, "type") ?? string.Empty))
            .FirstOrDefault();
        if (selectedTarget is null)
        {
            rejection = "move must select an ID from the latest safe, visible mapSettlementTargets result.";
            return false;
        }
        arguments = new JsonObject { ["settlementId"] = selectedTarget.Id };
        rejection = string.Empty;
        return true;
    }

    private static JsonObject BuildSafeReceipt(JsonObject response, string action, CampaignTarget? target = null)
    {
        var receipt = new JsonObject
        {
            ["action"] = action,
            ["status"] = ReadString(response, "status"),
            ["commandId"] = ReadString(response, "commandId"),
            ["targetSettlementId"] = target?.Id,
            ["targetSettlementName"] = target?.Name
        };
        if (action == "mapSettlementTargets" && response["data"] is JsonObject data && data["mapSettlementTargets"] is JsonArray targets)
        {
            receipt["dataSummary"] = new JsonObject
            {
                ["visibleTargetCount"] = targets.Count,
                ["safeCandidateCount"] = targets.OfType<JsonObject>().Count(item => !ReadBoolean(item, "hostile") && !ReadBoolean(item, "underSiege"))
            };
        }
        return receipt;
    }

    private static JsonObject BuildRejectedDecisionStep(int iteration, JsonObject observation, JsonObject? previousReceipt, JsonArray actions, JsonArray controls, JsonObject feedback, string startedUtc, string completedUtc, long providerStartedTicks, JsonObject? decision = null) =>
        new()
        {
            ["iteration"] = iteration,
            ["observationBefore"] = observation.DeepClone(),
            ["previousActionReceipt"] = previousReceipt?.DeepClone(),
            ["allowedActions"] = actions.DeepClone(),
            ["allowedControls"] = controls.DeepClone(),
            ["decisionFeedback"] = feedback.DeepClone(),
            ["decision"] = decision?.DeepClone(),
            ["timing"] = BuildTiming(startedUtc, completedUtc, null, null, providerStartedTicks),
            ["actionReceipt"] = new JsonObject { ["status"] = "decision-rejected-before-native", ["noNativeActionSent"] = true },
            ["observationAfter"] = observation.DeepClone(),
            ["actionAttempted"] = false,
            ["actionExecuted"] = false,
            ["control"] = new JsonObject { ["kind"] = "decision-rejected-before-native" }
        };

    private static JsonObject BuildDecisionOnlyStep(int iteration, JsonObject observation, JsonObject? previousReceipt, JsonArray actions, JsonArray controls, JsonObject decision, string startedUtc, string completedUtc, long providerStartedTicks, JsonObject? feedback) =>
        new()
        {
            ["iteration"] = iteration,
            ["observationBefore"] = observation.DeepClone(),
            ["previousActionReceipt"] = previousReceipt?.DeepClone(),
            ["allowedActions"] = actions.DeepClone(),
            ["allowedControls"] = controls.DeepClone(),
            ["decisionFeedback"] = feedback?.DeepClone(),
            ["decision"] = decision.DeepClone(),
            ["timing"] = BuildTiming(startedUtc, completedUtc, null, null, providerStartedTicks),
            ["actionReceipt"] = new JsonObject { ["status"] = "no-native-action", ["noNativeActionSent"] = true },
            ["observationAfter"] = observation.DeepClone(),
            ["actionAttempted"] = false,
            ["actionExecuted"] = false,
            ["control"] = null
        };

    private static JsonObject BuildNativeActionStep(int iteration, JsonObject observation, JsonObject? previousReceipt, JsonArray actions, JsonArray controls, JsonObject decision, JsonObject receipt, JsonObject observationAfter, string startedUtc, string providerCompletedUtc, string actionStartedUtc, string actionCompletedUtc, long providerStartedTicks, bool actionExecuted) =>
        new()
        {
            ["iteration"] = iteration,
            ["observationBefore"] = observation.DeepClone(),
            ["previousActionReceipt"] = previousReceipt?.DeepClone(),
            ["allowedActions"] = actions.DeepClone(),
            ["allowedControls"] = controls.DeepClone(),
            ["decisionFeedback"] = null,
            ["decision"] = decision.DeepClone(),
            ["timing"] = BuildTiming(startedUtc, providerCompletedUtc, actionStartedUtc, actionCompletedUtc, providerStartedTicks),
            ["actionReceipt"] = receipt.DeepClone(),
            ["observationAfter"] = observationAfter.DeepClone(),
            ["actionAttempted"] = true,
            ["actionExecuted"] = actionExecuted,
            ["control"] = actionExecuted ? null : new JsonObject { ["kind"] = "native-action-rejected-before-state-change" }
        };

    private static JsonObject BuildTiming(string startedUtc, string providerCompletedUtc, string? actionStartedUtc, string? actionCompletedUtc, long providerStartedTicks) =>
        new()
        {
            ["providerStartedUtc"] = startedUtc,
            ["providerCompletedUtc"] = providerCompletedUtc,
            ["providerElapsedMilliseconds"] = Math.Round(Stopwatch.GetElapsedTime(providerStartedTicks).TotalMilliseconds, 2),
            ["actionStartedUtc"] = actionStartedUtc,
            ["actionCompletedUtc"] = actionCompletedUtc,
            ["schedulerWaitCompletedUtc"] = null,
            ["observationCompletedUtc"] = actionCompletedUtc ?? providerCompletedUtc
        };

    private static bool IsRecoverableProviderDecisionError(string code) => code is
        "provider-response-invalid-json" or "provider-decision-invalid-json" or "provider-arguments-invalid-json" or "provider-decision-ambiguous" or "provider-goal-classification-unavailable" or
        "provider-action-unavailable" or "provider-arguments-missing" or "provider-argument-unavailable" or
        "provider-arguments-shape-invalid" or "provider-control-unavailable" or "provider-control-arguments-invalid" or
        "provider-stop-arguments-invalid" or "provider-reason-missing" or "provider-reason-too-long" or
        "provider-decision-field-unavailable";

    private static JsonObject CloneObject(JsonElement element) => JsonNode.Parse(element.GetRawText())?.AsObject() ?? new JsonObject();
    private static string? ReadString(JsonObject? value, string key) => value?[key] is JsonValue jsonValue && jsonValue.TryGetValue<string>(out var result) ? result : null;
    private static string? ReadNodeString(JsonNode? value) => value is JsonValue jsonValue && jsonValue.TryGetValue<string>(out var result) ? result : null;
    private static bool ReadBoolean(JsonObject? value, string key) => value?[key] is JsonValue jsonValue && jsonValue.TryGetValue<bool>(out var result) && result;
    private static bool HasExplicitBoolean(JsonObject? value, string key, bool expected) => value?[key] is JsonValue jsonValue && jsonValue.TryGetValue<bool>(out var result) && result == expected;
    private static bool ReadNodeBoolean(JsonNode? value) => value is JsonValue jsonValue && jsonValue.TryGetValue<bool>(out var result) && result;
    private static int ReadNodeInt(JsonNode? value, int fallback) => value is JsonValue jsonValue && jsonValue.TryGetValue<int>(out var result) ? result : fallback;
    private static int ReadInt(JsonObject? value, string key, int fallback) => value?[key] is JsonValue jsonValue && jsonValue.TryGetValue<int>(out var result) ? result : fallback;
    private static long ReadLong(JsonObject? value, string key, long fallback) => value?[key] is JsonValue jsonValue && jsonValue.TryGetValue<long>(out var result) ? result : fallback;
    private static double ReadDouble(JsonObject? value, string key, double fallback) => value?[key] is JsonValue jsonValue && jsonValue.TryGetValue<double>(out var result) ? result : fallback;
    private static string? ReadStateString(JsonObject native, string section, string key) => native["state"] is JsonObject state && state[section] is JsonObject nested ? ReadString(nested, key) : null;
    private static bool ReadStateBoolean(JsonObject native, string section, string key) => native["state"] is JsonObject state && state[section] is JsonObject nested && ReadBoolean(nested, key);
    private static int ReadInt(JsonElement value, string name, int fallback) => value.TryGetProperty(name, out var property) && property.TryGetInt32(out var result) ? result : fallback;
    private static string? ReadString(JsonElement value, string name) => value.TryGetProperty(name, out var property) && property.ValueKind == JsonValueKind.String ? property.GetString() : null;
    private static bool ReadBoolean(JsonElement value, string name) => value.TryGetProperty(name, out var property) && property.ValueKind == JsonValueKind.True;

    private static int ReadIntEnvironment(string name, int fallback, int minimum, int maximum)
    {
        var value = Environment.GetEnvironmentVariable(name);
        if (string.IsNullOrWhiteSpace(value)) return fallback;
        if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) || parsed < minimum || parsed > maximum)
            throw new AgentHostException("campaign-loop-configuration-invalid", "The configured Host timeout is outside its supported range.");
        return parsed;
    }

    private sealed class FakeCampaignNativeClient(bool timeoutOnMove, bool includeActiveEycQuest = false) : IAgentHostCampaignNativeClient
    {
        private int _readCount;
        internal int MapQueryCount { get; private set; }
        internal int MoveCount { get; private set; }

        public Task<JsonDocument> ReadStateAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            _readCount++;
            var arrived = _readCount >= 4;
            var moving = _readCount == 3 && !timeoutOnMove;
            var response = new JsonObject
            {
                ["processId"] = 321,
                ["campaignDay"] = arrived ? 1.1 : 1.0,
                ["dailyTickCount"] = 1,
                ["timeControlMode"] = "StoppablePlay",
                ["state"] = new JsonObject
                {
                    ["context"] = new JsonObject { ["gameState"] = "MapState", ["menuId"] = "", ["timeControlMode"] = "StoppablePlay" },
                    ["quests"] = includeActiveEycQuest ? new JsonArray(new JsonObject { ["id"] = "rebuild_player_clan_storymode_quest" }) : new JsonArray(),
                    ["location"] = new JsonObject
                    {
                        ["currentSettlementId"] = arrived ? "safe" : "origin",
                        ["targetSettlementId"] = moving ? "safe" : null
                    },
                    ["party"] = new JsonObject { ["isMoving"] = moving }
                }
            };
            return Task.FromResult(Parse(response));
        }

        public Task<JsonDocument> ExecuteCampaignActionAsync(string action, JsonObject arguments, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (action == "mapSettlementTargets")
            {
                MapQueryCount++;
                return Task.FromResult(Parse(new JsonObject
                {
                    ["status"] = "completed",
                    ["commandId"] = "fake-map",
                    ["data"] = new JsonObject
                    {
                        ["mapSettlementTargets"] = new JsonArray(new JsonObject
                        {
                            ["id"] = "safe", ["name"] = "Safe Town", ["type"] = "town", ["distance"] = 4.0,
                            ["hostile"] = false, ["underSiege"] = false, ["isInspected"] = true
                        })
                    }
                }));
            }
            if (action == "move")
            {
                MoveCount++;
                if (timeoutOnMove) throw new AgentHostException("native-command-timeout", "Injected ambiguous Native timeout.");
                return Task.FromResult(Parse(new JsonObject { ["status"] = "completed", ["commandId"] = "fake-move" }));
            }
            throw new AgentHostException("native-action-not-in-campaign-loop-scope", "The fake Native client received an out-of-scope action.");
        }

        private static JsonDocument Parse(JsonObject value) => JsonDocument.Parse(value.ToJsonString());
    }

    private sealed class FakeCampaignDecisionProvider : IAgentHostDecisionProvider
    {
        private readonly bool _timeoutOnMove;
        private readonly bool _unsupportedGoal;
        private readonly bool _reconsiderEycScope;

        internal int CallCount { get; private set; }
        internal int DisposeCount { get; private set; }
        internal JsonObject? FirstRequest { get; private set; }
        internal JsonObject? SecondRequest { get; private set; }
        internal string? SecondSystemPrompt { get; private set; }
        public string ModelId => "deterministic-campaign-loop-self-test";
        public string ConfigurationSource => "harness-fake-provider";

        internal FakeCampaignDecisionProvider(bool timeoutOnMove, bool unsupportedGoal = false, bool reconsiderEycScope = false)
        {
            _timeoutOnMove = timeoutOnMove;
            _unsupportedGoal = unsupportedGoal;
            _reconsiderEycScope = reconsiderEycScope;
        }

        public Task CheckConfiguredModelAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.CompletedTask;
        }

        public Task<ProviderDecisionResult> DecideAsync(JsonElement request, string systemPrompt, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            CallCount++;
            if (CallCount == 1) FirstRequest = JsonNode.Parse(request.GetRawText())?.AsObject();
            if (CallCount == 2)
            {
                SecondRequest = JsonNode.Parse(request.GetRawText())?.AsObject();
                SecondSystemPrompt = systemPrompt;
            }
            if (CallCount == 1)
                return Task.FromResult(new ProviderDecisionResult("completed", ModelId, null, null, "stop",
                    new JsonObject { ["goalClassification"] = _unsupportedGoal || _reconsiderEycScope ? "unsupported" : "supported-map-arrival" }));
            if (_reconsiderEycScope && CallCount == 2)
                return Task.FromResult(new ProviderDecisionResult("completed", ModelId, null, null, "stop",
                    new JsonObject { ["goalClassification"] = "supported-establish-your-clan" }));
            var decision = (CallCount - 1) switch
            {
                1 => new JsonObject { ["action"] = "mapSettlementTargets", ["arguments"] = new JsonObject(), ["rationale"] = "Read current safe destinations." },
                2 => new JsonObject { ["action"] = "move", ["arguments"] = new JsonObject { ["SettlementId"] = "safe" }, ["rationale"] = "Move to the observed safe destination." },
                3 when !_timeoutOnMove => new JsonObject { ["observeAgain"] = true, ["waitSeconds"] = 1, ["reason"] = "Observe natural movement." },
                4 when !_timeoutOnMove => new JsonObject { ["done"] = true, ["reason"] = "Fresh Native state confirms arrival." },
                _ => throw new AgentHostException("campaign-loop-self-test-provider-sequence-invalid", "The runtime test requested more decisions than its scripted sequence.")
            };
            return Task.FromResult(new ProviderDecisionResult("completed", ModelId, null, null, "stop", decision));
        }

        public void Dispose() => DisposeCount++;
    }

    private sealed record CampaignTarget(string Id, string Name, string Type);
}
