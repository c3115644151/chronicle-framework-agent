using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using TaleWorlds.Engine.GauntletUI;
using TaleWorlds.GauntletUI;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.ScreenSystem;

namespace ChronicleFramework;

// One always-available, in-game view of what the agent is doing. It reads the Host live-status snapshot so the
// player never has to leave the game or open a separate page to understand the agent.
internal static class ChronicleAgentStatusPanel
{
    private const string MovieName = "ChronicleAgentStatus";
    private const float PollIntervalSeconds = 0.25f;
    // F is the panel key the player asked for; F7 stays as the legacy binding.
    private static readonly InputKey[] OpenKeys = { InputKey.F, InputKey.F7 };
    private const string HarnessShowVariable = "CHRONICLE_HARNESS_SHOW_STATUS_PANEL";
    private const string HarnessDetailVariable = "CHRONICLE_HARNESS_STATUS_DETAIL";
    private const string HarnessSnapshotPathVariable = "CHRONICLE_HARNESS_STATUS_SNAPSHOT_PATH";
    private static readonly InputKey[] DetailKeys = { InputKey.F6 };
    private const string IdleHint = "F 面板 · P 暂停/继续 · K 收回控制 · ESC 菜单暂停 · F9 结束";
    private const int ValueWidth = 44;
    private static ChronicleAgentStatusVM _viewModel;
    private static GauntletLayer _gauntletLayer;
    private static GlobalLayer _globalLayer;
    private static float _pollElapsed;
    private static bool _openPressed;
    // P is the player's own pause: the Host honours the same control file it uses for takeover, so
    // pausing never races an in-flight Native action.
    private static readonly InputKey[] PauseKeys = { InputKey.P };
    private const string PlayerPauseReason = "player-pause";
    private static bool _pausePressed;
    private static bool _playerPaused;
    private static bool _detailPressed;
    private static bool _initializationFailedLogged;
    private static bool _harnessAutoShown;

    internal static bool IsOpen => _viewModel?.IsPanelOpen == true;
    internal static bool IsDetailed => _viewModel?.IsDetailed == true;

    internal static void Tick(float dt)
    {
        TryInitialize();
        if (!_harnessAutoShown && _viewModel is not null &&
            (Environment.GetEnvironmentVariable(HarnessShowVariable) == "1" ||
             Environment.GetEnvironmentVariable(HarnessDetailVariable) == "1"))
        {
            _harnessAutoShown = true;
            if (Environment.GetEnvironmentVariable(HarnessDetailVariable) == "1") _viewModel.IsDetailed = true;
            Show();
            ChronicleDiagnostics.Write("agent-status-panel-auto-shown|detail=" + _viewModel.IsDetailed);
        }
        PollKeys();
        if (_viewModel is null) return;
        _pollElapsed += dt;
        if (_pollElapsed < PollIntervalSeconds) return;
        _pollElapsed = 0f;
        RefreshFromSnapshot();
    }

    internal static void Show()
    {
        TryInitialize();
        if (_viewModel is null) return;
        _viewModel.IsPanelOpen = true;
        RefreshFromSnapshot();
    }

    internal static void Hide()
    {
        if (_viewModel is null) return;
        _viewModel.IsPanelOpen = false;
    }

    internal static void Release()
    {
        try
        {
            if (_globalLayer is not null) ScreenManager.RemoveGlobalLayer(_globalLayer);
        }
        catch (Exception exception)
        {
            ChronicleDiagnostics.Write("agent-status-panel-release-failed|type=" + exception.GetType().Name);
        }
        finally
        {
            _globalLayer = null;
            _gauntletLayer = null;
            _viewModel = null;
        }
    }

    private static void TryInitialize()
    {
        if (_viewModel is not null) return;
        if (ScreenManager.TopScreen is null) return;
        try
        {
            _viewModel = new ChronicleAgentStatusVM();
            _gauntletLayer = new GauntletLayer("ChronicleAgentStatus", 4100);
            _gauntletLayer.LoadMovie(MovieName, _viewModel);
            _globalLayer = new ChronicleAgentStatusGlobalLayer(_gauntletLayer!);
            ScreenManager.AddGlobalLayer(_globalLayer, isFocusable: false);
            ChronicleDiagnostics.Write("agent-status-panel-ready");
        }
        catch (Exception exception)
        {
            _viewModel = null;
            _gauntletLayer = null;
            _globalLayer = null;
            if (_initializationFailedLogged) return;
            _initializationFailedLogged = true;
            ChronicleDiagnostics.Write("agent-status-panel-unavailable|type=" + exception.GetType().Name + "|message=" + exception.Message);
        }
    }

    private static void PollKeys()
    {
        if (_viewModel is null) return;
        var pauseDown = IsAnyDown(PauseKeys);
        if (pauseDown && !_pausePressed)
        {
            _playerPaused = !_playerPaused;
            if (_playerPaused)
            {
                ChronicleAgentControlChannel.SetHold(true, PlayerPauseReason);
                ChronicleDiagnostics.Write("agent-status-panel-pause|paused=true");
            }
            else
            {
                ChronicleAgentControlChannel.ClearHold();
                ChronicleDiagnostics.Write("agent-status-panel-pause|paused=false");
            }
            RefreshFromSnapshot();
        }
        _pausePressed = pauseDown;
        var openDown = IsAnyDown(OpenKeys);
        if (openDown && !_openPressed)
        {
            _viewModel.IsPanelOpen = !_viewModel.IsPanelOpen;
            if (_viewModel.IsPanelOpen) RefreshFromSnapshot();
        }
        _openPressed = openDown;
        var detailDown = IsAnyDown(DetailKeys);
        if (detailDown && !_detailPressed && _viewModel.IsPanelOpen)
        {
            _viewModel.IsDetailed = !_viewModel.IsDetailed;
            RefreshFromSnapshot();
        }
        _detailPressed = detailDown;
    }

    private static bool IsAnyDown(InputKey[] keys)
    {
        for (var index = 0; index < keys.Length; index++)
        {
            if (Input.IsKeyDown(keys[index])) return true;
        }
        return false;
    }

    internal static void RefreshNow()
    {
        if (_viewModel is null) return;
        RefreshFromSnapshot();
    }

    private static void RefreshFromSnapshot()
    {
        if (_viewModel is null) return;
        try
        {
            var path = ChronicleLiveStatusPath();
            if (!File.Exists(path))
            {
                _viewModel.Title = "Chronicle · AI 待机";
                _viewModel.Body = BuildMissingBody();
                return;
            }
            var snapshot = JObject.Parse(File.ReadAllText(path));
            _viewModel.Title = _viewModel.IsDetailed
                ? BuildDetailedTitle(snapshot)
                : "Chronicle · " + DescribeRunState(Text(snapshot, "status"));
            _viewModel.Body = _viewModel.IsDetailed ? BuildDetailedBody(snapshot) : BuildNormalBody(snapshot);
        }
        catch (Exception exception)
        {
            _viewModel.Body = "状态快照暂时不可读：" + exception.GetType().Name;
        }
    }

    internal static string ChronicleLiveStatusPath()
    {
        var overridePath = Environment.GetEnvironmentVariable(HarnessSnapshotPathVariable);
        return string.IsNullOrWhiteSpace(overridePath) ? ChronicleAgentControlChannel.LiveStatusPath() : overridePath;
    }

    internal static string BuildMissingBody() =>
        string.Join(Environment.NewLine,
            "AI 未在运行。",
            "按 F10 让 AI 接管当前战役。",
            "",
            IdleHint);

    // The card only carries what the map UI cannot tell the player: what the agent is doing right now,
    // why it believes that, and where the current goal stands. Gold, troops and the map day are already
    // on screen natively, so repeating them here only adds noise.
    internal static string BuildNormalBody(JObject root)
    {
        var progress = Object(root, "progress");
        var lines = new List<string>();
        AppendCallToAction(lines, root);
        lines.Add("任务     " + QuestHeadline(progress));
        lines.Add("正在做   " + DescribePhase(Text(root, "phase")));
        lines.Add("");
        lines.Add("F 展开 · P 暂停 · K 收回控制 · F9 结束");
        return string.Join(Environment.NewLine, lines);
    }

    // The Host's thinking line repeats the action before the reason; the panel already shows the action.
    private static string RationaleOnly(string? thinking)
    {
        if (string.IsNullOrWhiteSpace(thinking)) return "（模型没有给理由）";
        var text = thinking!.Trim();
        var separator = text.IndexOf(" — ", StringComparison.Ordinal);
        if (separator >= 0) text = text.Substring(separator + 3).Trim();
        return text.Length == 0 ? "（模型没有给理由）" : text;
    }

    // Menu option identifiers are Native; the panel names the ones a player meets on these routes.
    private static string OptionLabel(string? optionId) => optionId switch
    {
        null or "" => string.Empty,
        "trade" => "查看交易",
        "town_leave" => "离开城镇",
        "village_leave" => "离开村庄",
        "leave" => "离开",
        "str_order_attack" => "下令进攻",
        "join_encounter_help_attackers" => "加入战斗",
        "join_encounter_leave" => "不掺和",
        "try_to_get_away_accept" => "尝试脱身",
        "try_to_get_away_reject" => "不脱身",
        _ => optionId!
    };

    // The Host reports its phase as an English identifier. The panel is for the player, so the known
    // phases get a stable Chinese label and anything unknown keeps its raw text instead of being dropped.
    private static string DescribePhase(string? phase)
    {
        if (string.IsNullOrWhiteSpace(phase)) return "等待下一步决策";
        var text = phase!.Trim();
        if (text.IndexOf("waiting for the player", StringComparison.OrdinalIgnoreCase) >= 0) return "已暂停 · 等你交还控制";
        if (text.IndexOf("resuming", StringComparison.OrdinalIgnoreCase) >= 0) return "继续决策";
        if (text.IndexOf("native action", StringComparison.OrdinalIgnoreCase) >= 0) return "执行一个原生动作";
        if (text.IndexOf("provider", StringComparison.OrdinalIgnoreCase) >= 0) return "等待模型返回";
        if (text.IndexOf("observation", StringComparison.OrdinalIgnoreCase) >= 0) return "读取游戏状态";
        return text;
    }

    private static string DescribeDecision(JToken? decision)
    {
        // The snapshot may carry the decision as an object or as a JSON string; both must read the same.
        if (decision is JValue text && text.Type == JTokenType.String)
            decision = ParseDecisionString(text.Value<string>());
        if (decision is not JObject node) return "—";
        var action = Text(node, "action") ?? "—";
        var arguments = node["arguments"] as JObject;
        if (arguments is null || arguments.Count == 0) return action;
        var parts = new List<string>();
        foreach (var pair in arguments)
        {
            var value = pair.Value?.ToString(Newtonsoft.Json.Formatting.None)?.Trim('"');
            if (!string.IsNullOrWhiteSpace(value)) parts.Add(pair.Key + "=" + value);
        }
        return parts.Count == 0 ? action : action + " · " + string.Join(" ", parts);
    }

    private static JToken? ParseDecisionString(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        try { return JToken.Parse(raw!); } catch { return null; }
    }

    // Long text is wrapped by the widget, not cut: a truncated reason is worse than a taller card.
    private static string Full(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return "—";
        var trimmed = value!.Trim();
        return trimmed.Length <= 400 ? trimmed : trimmed.Substring(0, 400) + "…";
    }

    internal static string BuildDetailedBody(JObject root)
    {
        var progress = Object(root, "progress");
        var budget = Object(root, "budget");
        var debug = Object(root, "debug");
        var lines = new List<string>();
        AppendCallToAction(lines, root);
        lines.Add("【目标】");
        var objectives = ObjectiveLines(progress);
        if (objectives.Count == 0) lines.Add("  暂无任务进度");
        else lines.AddRange(objectives);
        var growth = GrowthLine(progress);
        if (growth.Length > 0)
        {
            lines.Add(growth);
            lines.Add("");
        }
        lines.Add("【正在做】" + DescribePhase(Text(root, "phase")));
        lines.Add("【这一步】" + DescribeDecision(debug?["decision"]));
        lines.Add("【为什么】" + RationaleOnly(Text(root, "thinking")));
        lines.Add("");
        lines.Add("【最近】");
        var recent = RecentLines(progress);
        if (recent.Count == 0) lines.Add("  暂无动作");
        else lines.AddRange(recent);
        lines.Add("");
        lines.Add("【操作】F6 简洁 · F 收起 · P 暂停/继续 · K 收回控制 · F9 结束");
        lines.Add("【环境】" + Fallback(Text(progress, "gameState")) + MenuLabel(Text(progress, "menuId")) + HoldSuffix(Text(root, "holdReason")) +
            AttentionSuffix(Text(root, "attention")));
        lines.Add("【用量】模型 " + Trim(Text(root, "modelId"), 26) + " · Token " + Raw(budget, "promptTokens") + "+" + Raw(budget, "completionTokens") +
            " · 动作 " + Raw(budget, "allowedActionCount") + " / 控制 " + Raw(budget, "allowedControlCount"));
        return string.Join(Environment.NewLine, lines);
    }

    // A run that never shows the character changing reads as pointless repetition, so the panel states what the
    // hero actually gained: level and the points the agent has really spent (player feedback m26794).
    private static string GrowthLine(JObject progress)
    {
        var growth = Object(progress, "growth");
        if (growth == null) return string.Empty;
        var level = Raw(growth, "level");
        var focus = Raw(growth, "focusSpent");
        var attributes = Raw(growth, "attributesSpent");
        var perks = Raw(growth, "perksSelected");
        var troops = Raw(growth, "troopsUpgraded");
        if (level == "—" && focus == "—" && attributes == "—" && perks == "—" && troops == "—") return string.Empty;
        var gear = Raw(growth, "gearEquipped");
        return "【成长】等级 " + level + " · 专精 +" + focus + " · 属性 +" + attributes + " · Perk +" + perks +
            " · 升兵 +" + troops + " · 换装 +" + gear;
    }

    // The player's eye lands on one thing first: whether the agent needs them. Everything else is context.
    private static void AppendCallToAction(List<string> lines, JObject root)
    {
        var status = Text(root, "status");
        var hold = Text(root, "holdReason");
        var attention = Text(root, "attention");
        if (!string.IsNullOrWhiteSpace(attention) && attention != "none")
        {
            lines.Add("需要你   " + TranslateAttention(attention));
            lines.Add("");
            return;
        }
        if (string.Equals(status, "held", StringComparison.Ordinal))
        {
            lines.Add(string.Equals(hold, "player-pause", StringComparison.Ordinal) ? "已暂停 · 你按了 P，再按 P 继续" : "已暂停 · 等你交还控制（K）");
            lines.Add("");
        }
    }

    private static string TranslateAttention(string? attention) => attention switch
    {
        null => string.Empty,
        var text when text.IndexOf("action catalog", StringComparison.OrdinalIgnoreCase) >= 0 => "它想做的动作不在当前可用列表里",
        var text when text.IndexOf("provider did not answer", StringComparison.OrdinalIgnoreCase) >= 0 => "模型没有可靠回答，正在重试",
        var text when text.IndexOf("route is available", StringComparison.OrdinalIgnoreCase) >= 0 => "当前没有安全的推进路线",
        var text => text
    };

    // The quest line names the story the player is in; the objective headline says how far along it is.
    private static string QuestHeadline(JObject? progress)
    {
        var objective = ObjectiveHeadline(progress);
        if (objective is null) return "这个存档没有进行中的家族任务";
        var progressText = objective.Replace("正在做   ", string.Empty);
        return "建立你的家族 · " + progressText;
    }
    // The four Establish Your Clan legs in the game's own terms, with the current/target pair the Journal uses.
    private static string? ObjectiveHeadline(JObject? progress)
    {
        var objectives = progress?["objectives"] as JArray;
        if (objectives is null || objectives.Count == 0) return null;
        foreach (var row in objectives.Children().OfType<JObject>())
        {
            if (row["met"]?.Value<bool>() == true) continue;
            var label = ObjectiveLabel(row["id"]?.Value<string>());
            if (label is null) continue;
            return "正在做   " + label + " " + Friendly(row["current"]?.ToString()) + " / " + Friendly(row["target"]?.ToString());
        }
        return "正在做   四个目标都已达成";
    }

    private static List<string> ObjectiveLines(JObject? progress)
    {
        var lines = new List<string>();
        if (progress?["objectives"] is not JArray objectives) return lines;
        foreach (var row in objectives.Children().OfType<JObject>())
        {
            var label = ObjectiveLabel(row["id"]?.Value<string>());
            if (label is null) continue;
            var met = row["met"]?.Value<bool>() == true;
            lines.Add("  " + label + (label.Length >= 4 ? "  " : "    ") + Friendly(row["current"]?.ToString()) + " / " +
                Friendly(row["target"]?.ToString()) + (met ? "  ✓" : string.Empty));
        }
        return lines;
    }

    private static string? ObjectiveLabel(string? id) => id switch
    {
        "gold" => "金币",
        "partySize" => "队伍",
        "renown" => "声望",
        "companions" => "同伴",
        _ => id
    };

    // Recent Native steps, newest last, in verbs a player recognises instead of raw action identifiers.
    private static List<string> RecentLines(JObject? progress)
    {
        var lines = new List<string>();
        if (progress?["recent"] is not JArray recent) return lines;
        var steps = recent.Children().OfType<JObject>().ToList();
        var start = Math.Max(0, steps.Count - 5);
        for (var index = start; index < steps.Count; index++) lines.Add("  " + DescribeStep(steps[index]));
        return lines;
    }

    private static string DescribeStep(JObject step)
    {
        var action = step["action"]?.Value<string>();
        var control = step["control"]?.Value<string>();
        if (action is null)
            return control switch
            {
                "observeAgain" => "等待游戏继续（不干预时间）",
                "stop" => "主动停下，交给玩家",
                "done" => "认为这一段做完了",
                _ => control ?? "无"
            };
        var verb = ActionVerb(action);
        var arguments = step["arguments"] as JObject;
        var details = new List<string>();
        if (arguments is not null)
        {
            var optionId = arguments["OptionId"]?.ToString();
            if (!string.IsNullOrWhiteSpace(optionId)) details.Add(OptionLabel(optionId));
            foreach (var key in new[] { "SettlementId", "ItemId", "amount", "AgentIndex", "partyId", "TroopType", "troopType", "LootType" })
            {
                var value = arguments[key]?.ToString();
                if (!string.IsNullOrWhiteSpace(value)) details.Add(value);
            }
            var menuId = arguments["MenuId"]?.ToString();
            if (!string.IsNullOrWhiteSpace(menuId) && string.IsNullOrWhiteSpace(optionId)) details.Add("菜单 " + menuId);
            var placeName = step["placeName"]?.Value<string>();
            if (!string.IsNullOrWhiteSpace(placeName)) details.Add("去" + placeName);
        }
        return details.Count == 0 ? verb : verb + " · " + string.Join(" ", details);
    }

    private static string ActionVerb(string action) => action switch
    {
        "move" => "赶路",
        "menuSelect" => "选菜单",
        "tradeOptions" => "看报价",
        "trade" => "出价",
        "tradeConfirm" => "确认交易",
        "dialogueSelect" => "对话选项",
        "dialogueContinue" => "继续对话",
        "mapPartyTargets" => "查看附近队伍",
        "mapSettlementTargets" => "查看附近城镇",
        "pursue" => "追击",
        "battleSkip" => "推进战斗",
        "battleFinish" => "结束战斗",
        "partyTakeAll" => "拾取战利品",
        "recruit" => "招募",
        "recruitOptions" => "查看可招募者",
        "hire" => "雇用同伴",
        "missionNavigateToAgent" => "走向某人",
        "missionInteract" => "搭话",
        "rest" => "休整",
        "enterSettlement" => "进城",
        _ => action
    };

    private static string Friendly(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return "—";
        if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
            return number.ToString("0.#", CultureInfo.InvariantCulture);
        return value!;
    }
    private static string Rule(string _) => "──────────────────────────────";

    // A fixed label column keeps every value at the same x offset, which is what makes the card readable.
    private static string Row(string label, string value)
    {
        var padded = label.Length >= 6 ? label : label + new string(' ', 6 - label.Length);
        return "  " + padded + "  " + Trim(value, ValueWidth);
    }

    internal static string BuildDetailedTitle(JObject root) =>
        "Chronicle · 详细" + (string.Equals(Text(root, "status"), "held", StringComparison.Ordinal) ? " · 已暂停" : string.Empty);

    private static string DescribeRunState(string? status) => status switch
    {
        "held" => "已暂停 · 等你交还控制",
        "resuming" => "已恢复 · 继续决策",
        "provider-failure" => "运行中 · 等待重试",
        _ => "运行中"
    };

    private static string HoldSuffix(string? holdReason) =>
        string.IsNullOrWhiteSpace(holdReason) ? string.Empty : " · 保持 " + holdReason;

    private static string AttentionSuffix(string? attention) =>
        string.IsNullOrWhiteSpace(attention) || attention == "none" ? string.Empty : "（" + attention + "）";

    private static string MenuLabel(string? menuId) => string.IsNullOrWhiteSpace(menuId) ? string.Empty : " / " + menuId;

    private static JObject? Object(JObject? root, string name) => root?[name] as JObject;

    private static string? Text(JObject? root, string name) => root?[name]?.Value<string?>();

    private static string Fallback(string? value) => string.IsNullOrWhiteSpace(value) ? "—" : value!;

    private static string Number(JObject? root, string name)
    {
        var token = root?[name];
        if (token is null || (token.Type != JTokenType.Float && token.Type != JTokenType.Integer)) return "—";
        return token.Value<double>().ToString("0.#", CultureInfo.InvariantCulture);
    }

    private static string Raw(JObject? root, string name)
    {
        var token = root?[name];
        if (token is null || token.Type == JTokenType.Null) return "—";
        return token.ToString(Newtonsoft.Json.Formatting.None);
    }

    private static string Trim(string? value, int limit)
    {
        if (string.IsNullOrWhiteSpace(value)) return "—";
        var trimmed = value.Trim();
        return trimmed.Length <= limit ? trimmed : trimmed.Substring(0, limit) + "…";
    }
}

// Wraps the Gauntlet layer so the panel lives above game screens without taking focus.
internal sealed class ChronicleAgentStatusGlobalLayer : GlobalLayer
{
    internal ChronicleAgentStatusGlobalLayer(ScreenLayer layer)
    {
        Layer = layer;
    }
}

// The panel never takes focus or blocks input: it is a read-only window into the agent.
internal sealed class ChronicleAgentStatusVM : ViewModel
{
    private string _title = "Chronicle · AI 待机";
    private string _body = ChronicleAgentStatusPanel.BuildMissingBody();
    private bool _isDetailed;
    private bool _isPanelOpen;

    [DataSourceProperty]
    public string Title
    {
        get => _title;
        set
        {
            if (_title == value) return;
            _title = value;
            OnPropertyChanged(nameof(Title));
        }
    }

    [DataSourceProperty]
    public string Body
    {
        get => _body;
        set
        {
            if (_body == value) return;
            _body = value;
            OnPropertyChanged(nameof(Body));
        }
    }

    public bool IsDetailed
    {
        get => _isDetailed;
        set
        {
            if (_isDetailed == value) return;
            _isDetailed = value;
            OnPropertyChanged(nameof(IsDetailed));
            ChronicleAgentStatusPanel.RefreshNow();
        }
    }

    public bool IsPanelOpen
    {
        get => _isPanelOpen;
        set
        {
            if (_isPanelOpen == value) return;
            _isPanelOpen = value;
            OnPropertyChanged(nameof(IsPanelOpen));
            OnPropertyChanged(nameof(IsVisible));
        }
    }

    [DataSourceProperty]
    public bool IsVisible => _isPanelOpen;
}
