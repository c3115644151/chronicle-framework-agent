using System.Text.Json.Nodes;

namespace ChronicleFramework.AgentHost;

// The hero's growth is the one thing a player can watch accumulate across a run, so the live status keeps the
// latest receipt for the panel instead of leaving it buried in the trace.
internal static class AgentHostGrowthRecord
{
    private static readonly object Gate = new();
    private static JsonObject? _last;

    internal static void Record(JsonObject receipt)
    {
        lock (Gate)
        {
            _last = (JsonObject)receipt.DeepClone();
        }
    }

    internal static JsonObject? Snapshot()
    {
        lock (Gate)
        {
            return _last is null ? null : (JsonObject)_last.DeepClone();
        }
    }
}
