using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace ChronicleFramework.AgentHost;

// The agent's own memory across runs. Every objective subflow that actually ran leaves one line here, and the
// planner reads the aggregation before choosing the next objective, so a route that already failed in this
// campaign is not blindly re-planned from zero. Numeric facts only: nothing here is written by a model.
internal static class AgentHostExperience
{
    internal const string FileName = "agent-experience.jsonl";
    internal const int MaxRetrievedCharacters = 600;
    internal const int MaxStoredLines = 4000;
    internal const string DisableVariable = "CHRONICLE_DISABLE_EXPERIENCE_MEMORY";

    internal static string StorePath(string protocolRoot) => Path.Combine(protocolRoot, FileName);

    // A Harness run keeps its memory inside that run's temporary directory, so an evaluation never inherits
    // experience from a previous one; an interactive run keeps it in the persistent AgentRuns directory.
    internal static string ResolveRoot()
    {
        var overrideRoot = Environment.GetEnvironmentVariable("CHRONICLE_EXPERIENCE_ROOT");
        if (!string.IsNullOrWhiteSpace(overrideRoot)) return Path.GetFullPath(overrideRoot!);
        var harnessTemp = Environment.GetEnvironmentVariable("CHRONICLE_HARNESS_TEMP");
        if (!string.IsNullOrWhiteSpace(harnessTemp)) return Path.GetFullPath(harnessTemp!);
        return NativeMailboxClient.GetDefaultProtocolRoot();
    }

    internal static bool IsEnabled =>
        !string.Equals(Environment.GetEnvironmentVariable(DisableVariable), "1", StringComparison.Ordinal);

    // The situation is deliberately coarse: the objective plus where the party stood. It has to be stable
    // enough that two runs of the same route land on the same key.
    internal static string BuildSituationKey(string objectiveId, string? gameState, string? menuId)
    {
        var state = string.IsNullOrWhiteSpace(gameState) ? "unknown-state" : gameState!.Trim();
        var menu = string.IsNullOrWhiteSpace(menuId) ? "no-menu" : menuId!.Trim();
        return objectiveId + "|" + state + "|" + menu;
    }

    // Only a subflow that actually executed something is worth remembering: a skipped or unavailable
    // objective teaches nothing about the route.
    internal static JsonObject? BuildEntry(string? objectiveId, JsonObject? payload)
    {
        if (payload is null || string.IsNullOrWhiteSpace(objectiveId)) return null;
        var status = ReadString(payload, "status");
        if (string.IsNullOrWhiteSpace(status)) return null;
        var actions = ReadInt(payload, "actionsExecuted", 0);
        if (actions <= 0) return null;
        // Native state arrives in three shapes depending on the caller: a flat context, a state wrapper, or
        // a full protocol response. The situation key must not depend on which one the subflow happened to use.
        var native = payload["nativeStateAfter"] as JsonObject ?? payload["finalNativeState"] as JsonObject;
        var context = native?["context"] as JsonObject
                      ?? (native?["state"] as JsonObject)?["context"] as JsonObject
                      ?? native;
        var entry = new JsonObject
        {
            ["utc"] = ReadString(payload, "utc") ?? DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture),
            ["objectiveId"] = objectiveId,
            ["status"] = status,
            ["termination"] = ReadString(payload, "termination"),
            ["failureCode"] = ReadString(payload, "failureCode"),
            ["actionsExecuted"] = actions,
            ["decisions"] = ReadInt(payload, "decisions", 0),
            ["renownDelta"] = ReadDouble(payload, "renownDelta"),
            ["situationKey"] = BuildSituationKey(objectiveId!, ReadString(context, "gameState"), ReadString(context, "menuId")),
            // Voyager's rule: only a self-verified outcome is a capability. A route that merely ran without a
            // Native error is stored, but it is not counted as a success.
            ["verified"] = ReadBoolean(payload["termination"] as JsonObject, "goalVerified") ||
                           (ReadString(payload["termination"] as JsonObject, "reason")?.EndsWith("-verified", StringComparison.Ordinal) ?? false)
        };
        return entry;
    }

    internal static void Record(string? objectiveId, JsonObject? payload, string? protocolRoot = null)
    {
        if (!IsEnabled) return;
        var entry = BuildEntry(objectiveId, payload);
        if (entry is null) return;
        try
        {
            var root = protocolRoot ?? ResolveRoot();
            Directory.CreateDirectory(root);
            var path = StorePath(root);
            TrimIfOversized(path);
            File.AppendAllText(path, entry.ToJsonString() + Environment.NewLine, Encoding.UTF8);
        }
        catch
        {
            // Memory must never change or block a decision; a broken store is silently skipped.
        }
    }

    private static void TrimIfOversized(string path)
    {
        if (!File.Exists(path)) return;
        var lines = File.ReadAllLines(path);
        if (lines.Length <= MaxStoredLines) return;
        var keep = lines.Skip(lines.Length - MaxStoredLines).ToArray();
        File.WriteAllLines(path, keep, Encoding.UTF8);
    }

    internal static List<JsonObject> ReadAll(string? protocolRoot = null)
    {
        var path = StorePath(protocolRoot ?? ResolveRoot());
        var entries = new List<JsonObject>();
        if (!File.Exists(path)) return entries;
        foreach (var line in File.ReadLines(path))
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            try
            {
                if (JsonNode.Parse(line) is JsonObject row) entries.Add(row);
            }
            catch
            {
                // A malformed line is a corrupt record, not a reason to drop the rest of the memory.
            }
        }
        return entries;
    }

    internal static JsonArray Aggregate(IEnumerable<JsonObject> entries)
    {
        var groups = new Dictionary<string, (int Attempts, int Completed, int Verified, int Interrupted, int Failed, int Decisions, string? LastFailure, string? LastStatus)>(StringComparer.Ordinal);
        foreach (var entry in entries)
        {
            var objectiveId = ReadString(entry, "objectiveId");
            if (string.IsNullOrWhiteSpace(objectiveId)) continue;
            var status = ReadString(entry, "status") ?? string.Empty;
            groups.TryGetValue(objectiveId!, out var current);
            var attempts = current.Attempts + 1;
            var completed = current.Completed + (status == "completed" ? 1 : 0);
            var verified = current.Verified + (status == "completed" && ReadBoolean(entry, "verified") ? 1 : 0);
            var interrupted = current.Interrupted + (status == "interrupted" ? 1 : 0);
            var failed = current.Failed + (status == "failed" ? 1 : 0);
            var decisions = current.Decisions + ReadInt(entry, "decisions", 0);
            var lastFailure = status == "failed" ? ReadString(entry, "failureCode") ?? ReadString(entry, "termination") : current.LastFailure;
            groups[objectiveId!] = (attempts, completed, verified, interrupted, failed, decisions, lastFailure, status);
        }
        var rows = new JsonArray();
        foreach (var pair in groups.OrderBy(key => key.Key, StringComparer.Ordinal))
        {
            rows.Add(new JsonObject
            {
                ["objectiveId"] = pair.Key,
                ["attempts"] = pair.Value.Attempts,
                ["completed"] = pair.Value.Completed,
                ["verified"] = pair.Value.Verified,
                ["interrupted"] = pair.Value.Interrupted,
                ["failed"] = pair.Value.Failed,
                ["averageDecisions"] = pair.Value.Attempts == 0 ? 0 : pair.Value.Decisions / pair.Value.Attempts,
                ["lastFailureCode"] = pair.Value.LastFailure,
                ["lastStatus"] = pair.Value.LastStatus
            });
        }
        return rows;
    }

    // The planner gets one short line per objective it could choose, inside a hard character budget so the
    // memory can never crowd out the observation it is meant to inform.
    internal static JsonArray BuildPlannerLines(IEnumerable<JsonObject> entries, int budgetCharacters = MaxRetrievedCharacters)
    {
        var lines = new JsonArray();
        var used = 0;
        foreach (var row in Aggregate(entries).OfType<JsonObject>())
        {
            var objectiveId = ReadString(row, "objectiveId") ?? string.Empty;
            if (objectiveId.Length == 0) continue;
            var attempts = ReadInt(row, "attempts", 0);
            var completed = ReadInt(row, "completed", 0);
            var failed = ReadInt(row, "failed", 0);
            var average = ReadInt(row, "averageDecisions", 0);
            var lastFailure = ReadString(row, "lastFailureCode");
            var text = objectiveId + ": " + attempts + " runs, " + completed + " done, " + failed + " failed" +
                       (average > 0 ? ", avg " + average + " decisions" : string.Empty) +
                       (string.IsNullOrWhiteSpace(lastFailure) ? string.Empty : ", last failure " + lastFailure);
            if (used + text.Length > budgetCharacters) break;
            used += text.Length;
            lines.Add(JsonValue.Create(text));
        }
        return lines;
    }

    private static string? ReadString(JsonObject? node, string name)
    {
        if (node is null) return null;
        return node[name] is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;
    }

    private static int ReadInt(JsonObject? node, string name, int fallback)
    {
        if (node is null) return fallback;
        return node[name] is JsonValue value && value.TryGetValue<int>(out var number) ? number : fallback;
    }

    private static bool ReadBoolean(JsonObject? node, string name)
    {
        if (node is null) return false;
        return node[name] is JsonValue value && value.TryGetValue<bool>(out var flag) && flag;
    }

    private static double ReadDouble(JsonObject? node, string name)
    {
        if (node is null) return 0;
        return node[name] is JsonValue value && value.TryGetValue<double>(out var number) ? number : 0;
    }

    internal static IReadOnlyList<object> RunContractSelfTests()
    {
        var directory = Path.Combine(Path.GetTempPath(), "ChronicleExperience-" + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(directory);
            if (ReadAll(directory).Count != 0)
                throw new AgentHostException("experience-store-empty-read-failed", "A store directory without a memory file must read as empty instead of failing.");
            if (BuildEntry("companions", new JsonObject { ["status"] = "completed" }) is not null)
                throw new AgentHostException("experience-store-write-gate-failed", "A subflow that executed no Native action must not be remembered.");
            if (BuildEntry("companions", new JsonObject { ["status"] = "completed", ["actionsExecuted"] = 4 }) is null)
                throw new AgentHostException("experience-store-write-gate-rejects-real-runs", "A subflow that executed Native actions must be remembered.");

            var payload = new JsonObject
            {
                ["objectiveId"] = "renown",
                ["status"] = "failed",
                ["failureCode"] = "no-safe-action",
                ["actionsExecuted"] = 4,
                ["decisions"] = 5,
                ["utc"] = "2026-11-29T12:00:00Z",
                ["nativeStateAfter"] = new JsonObject { ["gameState"] = "MapState", ["menuId"] = "town" }
            };
            var entry = BuildEntry("renown", payload)!;
            if (ReadString(entry, "situationKey") != "renown|MapState|town")
                throw new AgentHostException("experience-store-situation-key-failed", "The situation key must combine the objective with the Native state and menu so two equal routes land on the same key.");
            var wrapped = BuildEntry("townTrade", new JsonObject
            {
                ["objectiveId"] = "townTrade", ["status"] = "completed", ["actionsExecuted"] = 3,
                ["nativeStateAfter"] = new JsonObject { ["state"] = new JsonObject { ["context"] = new JsonObject { ["gameState"] = "MapState", ["menuId"] = "town" } } }
            })!;
            if (ReadString(wrapped, "situationKey") != "townTrade|MapState|town")
                throw new AgentHostException("experience-store-situation-key-failed", "The situation key must combine the objective with the Native state and menu so two equal routes land on the same key.");

            var entries = new List<JsonObject>
            {
                entry,
                BuildEntry("renown", new JsonObject { ["status"] = "completed", ["actionsExecuted"] = 9, ["decisions"] = 7 })!,
                BuildEntry("companions", new JsonObject { ["status"] = "completed", ["actionsExecuted"] = 2, ["decisions"] = 3 })!
            };
            var aggregate = Aggregate(entries).OfType<JsonObject>().ToArray();
            var renownRow = aggregate.Single(row => ReadString(row, "objectiveId") == "renown");
            if (aggregate.Length != 2 || ReadInt(renownRow, "attempts", 0) != 2 || ReadInt(renownRow, "completed", 0) != 1 ||
                ReadInt(renownRow, "failed", 0) != 1 || ReadInt(renownRow, "averageDecisions", 0) != 6 ||
                ReadString(renownRow, "lastFailureCode") != "no-safe-action")
                throw new AgentHostException("experience-store-aggregation-failed", "Aggregation must count attempts, completed and failed runs per objective, average the decisions and keep the last failure code.");

            // 60 characters fits the first objective line and leaves no room for the second one.
            var lines = BuildPlannerLines(entries, budgetCharacters: 60);
            if (lines.Count != 1)
                throw new AgentHostException("experience-store-budget-failed", "The planner memory must stop adding lines once the character budget is spent.");
            return [new { scenario = "experience-store-keeps-only-real-runs-and-feeds-a-budgeted-planner-memory", passed = true }];
        }
        finally
        {
            try { Directory.Delete(directory, recursive: true); } catch { }
        }
    }
}
