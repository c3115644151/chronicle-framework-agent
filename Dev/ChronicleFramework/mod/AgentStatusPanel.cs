using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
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
    private const string IdleHint = "F 面板 · F6 详细 / 简洁 · K 收回控制 · ESC 菜单暂停 · F9 结束";
    private const int ValueWidth = 44;
    private static ChronicleAgentStatusVM _viewModel;
    private static GauntletLayer _gauntletLayer;
    private static GlobalLayer _globalLayer;
    private static float _pollElapsed;
    private static bool _openPressed;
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
        var debug = Object(root, "debug");
        var lines = new List<string>
        {
            "正在做   " + DescribePhase(Text(root, "phase")),
            "",
            "这一步   " + DescribeDecision(debug?["decision"]),
            "",
            "理由     " + Full(Text(root, "thinking")),
            "",
            "目标     " + Full(Text(progress, "focus")),
            "",
            "F6 详细 · F 隐藏 · K 收回控制 · F9 结束"
        };
        return string.Join(Environment.NewLine, lines);
    }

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
        var lines = new List<string>
        {
            "阶段   " + DescribePhase(Text(root, "phase")),
            "原生   " + Fallback(Text(progress, "gameState")) + MenuLabel(Text(progress, "menuId")) + HoldSuffix(Text(root, "holdReason")),
            "",
            "模型   " + Full(Text(root, "modelId")),
            "Token  " + Raw(budget, "promptTokens") + " + " + Raw(budget, "completionTokens"),
            "动作   " + Raw(budget, "allowedActionCount") + " / 控制 " + Raw(budget, "allowedControlCount"),
            "失败码 " + Fallback(Text(root, "failureCode")) + AttentionSuffix(Text(root, "attention")),
            "",
            "决策   " + DescribeDecision(debug?["decision"]),
            "",
            "F6 简洁 · F 隐藏 · K 收回控制 · F9 结束"
        };
        return string.Join(Environment.NewLine, lines);
    }

    private static string Rule(string _) => "──────────────────────────────";

    // A fixed label column keeps every value at the same x offset, which is what makes the card readable.
    private static string Row(string label, string value)
    {
        var padded = label.Length >= 6 ? label : label + new string(' ', 6 - label.Length);
        return "  " + padded + "  " + Trim(value, ValueWidth);
    }

    internal static string BuildDetailedTitle(JObject root) => "Chronicle · 详细 · " + Fallback(Text(root, "status"));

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
