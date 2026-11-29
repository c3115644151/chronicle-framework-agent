using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;

namespace ChronicleFramework;

// Diagnostic only: the campaign clock stays frozen while Campaign.Tick keeps running, so the gate lives in
// private native state. This dumps the candidate fields instead of guessing at them (contract 7.777).
internal static class ChronicleCampaignClockDiagnostics
{
    private static readonly string[] Interesting = { "tick", "pause", "dt", "time", "speed", "clock", "simulat", "wait", "hold" };

    internal static string BuildJson()
    {
        var campaign = Campaign.Current;
        var json = new System.Text.StringBuilder();
        json.Append("{\"schemaVersion\":1");
        if (campaign == null)
        {
            json.Append(",\"campaign\":null}");
            return json.ToString();
        }
        json.Append(",\"campaignTimeControlMode\":\"").Append(campaign.TimeControlMode).Append('"');
        json.Append(",\"simplifiedTimeControlMode\":\"").Append(campaign.GetSimplifiedTimeControlMode()).Append('"');
        json.Append(",\"isMainPartyWaiting\":").Append(campaign.IsMainPartyWaiting ? "true" : "false");
        json.Append(",\"timeControlModeLock\":").Append(campaign.TimeControlModeLock ? "true" : "false");
        json.Append(",\"campaignDay\":").Append(CampaignTime.Now.ToDays.ToString("R", CultureInfo.InvariantCulture));
        var mainParty = MobileParty.MainParty;
        json.Append(",\"mainPartyWaitMembers\":");
        var waitField = typeof(MobileParty).GetField("_isWaiting", BindingFlags.Instance | BindingFlags.NonPublic);
        json.Append(waitField?.GetValue(mainParty) is bool waiting && waiting ? "true" : "false");
        json.Append(",\"mainPartyIsMoving\":").Append(mainParty?.IsMoving == true ? "true" : "false");
        json.Append(",\"mainPartyAtSettlement\":");
        json.Append(mainParty?.CurrentSettlement == null ? "null" : "\"" + mainParty.CurrentSettlement.StringId + "\"");
        json.Append(",\"mainPartyDefaultBehavior\":\"").Append(mainParty?.DefaultBehavior.ToString() ?? "null").Append('"');
        if (mainParty != null)
        {
            // TickMapTime only advances StoppablePlay when ComputeIsWaiting() is false, so dump the
            // exact inputs of that predicate instead of inferring it from the map clock.
            json.Append(",\"mainPartyComputeIsWaiting\":").Append(mainParty.ComputeIsWaiting() ? "true" : "false");
            json.Append(",\"mainPartyPosition\":").Append(Point(mainParty.Position));
            json.Append(",\"mainPartyMoveTargetPoint\":").Append(Point(mainParty.MoveTargetPoint));
            json.Append(",\"mainPartyNextTargetPosition\":").Append(Point(mainParty.NextTargetPosition));
            json.Append(",\"mainPartyMoveTargetPartyId\":").Append(mainParty.MoveTargetParty == null ? "null" : "\"" + mainParty.MoveTargetParty.StringId + "\"");
            json.Append(",\"mainPartyPartyMoveMode\":\"").Append(mainParty.PartyMoveMode.ToString()).Append('"');
            json.Append(",\"mainPartyAiDisabled\":").Append(mainParty.Ai?.IsDisabled == true ? "true" : "false");
        }
        json.Append(",\"campaignFields\":");
        AppendFields(json, campaign.GetType(), campaign);
        AppendMapStateFields(json);
        json.Append('}');
        return json.ToString();
    }

    // The campaign clock stops on the map while Mission states keep ticking, so dump the whole
    // active MapState instead of guessing which of its private flags gates Campaign.Tick.
    private static void AppendMapStateFields(System.Text.StringBuilder json)
    {
        var manager = TaleWorlds.Core.Game.Current?.GameStateManager;
        var active = manager?.ActiveState;
        json.Append(",\"activeState\":\"").Append(active?.GetType().Name ?? "null").Append('"');
        json.Append(",\"activeStateIsActive\":").Append(active?.IsActive == true ? "true" : "false");
        // GameStateManager.OnTick sends OnIdleTick instead of OnTick while any disable request lives,
        // which stops Campaign.RealTick without touching any campaign flag. Name the holders.
        json.Append(",\"activeStateDisabledByUser\":").Append(manager?.ActiveStateDisabledByUser == true ? "true" : "false");
        json.Append(",\"activeStateDisableRequests\":[");
        var requestsField = manager?.GetType().GetField("_activeStateDisableRequests", BindingFlags.Instance | BindingFlags.NonPublic);
        if (requestsField?.GetValue(manager) is System.Collections.IEnumerable requests)
        {
            var firstRequest = true;
            foreach (var request in requests)
            {
                var target = (request as WeakReference)?.Target;
                if (!firstRequest) json.Append(',');
                firstRequest = false;
                json.Append("{\"type\":\"").Append(target?.GetType().FullName ?? "null").Append("\",\"name\":\"")
                    .Append(target?.ToString()?.Replace("\"", "'") ?? "null").Append("\"}");
            }
        }
        json.Append(']');
        if (active is not TaleWorlds.CampaignSystem.GameState.MapState mapState)
        {
            json.Append(",\"mapStateFields\":null}");
            return;
        }
        json.Append(",\"mapAtMenu\":").Append(mapState.AtMenu ? "true" : "false");
        json.Append(",\"mapStateFields\":{");
        var first = true;
        foreach (var field in typeof(TaleWorlds.CampaignSystem.GameState.MapState)
                     .GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
                     .OrderBy(field => field.Name))
        {
            object value;
            try { value = field.GetValue(mapState); }
            catch { continue; }
            if (value is not (null or bool or int or long or float or double or string or Enum)) continue;
            if (!first) json.Append(',');
            first = false;
            json.Append('"').Append(field.Name).Append("\":");
            AppendValue(json, value);
        }
        json.Append('}');
    }

    private static string Point(CampaignVec2 point) =>
        "{\"x\":" + point.X.ToString("R", CultureInfo.InvariantCulture) + ",\"y\":" + point.Y.ToString("R", CultureInfo.InvariantCulture) + "}";

    private static void AppendValue(System.Text.StringBuilder json, object value)
    {
        switch (value)
        {
            case null: json.Append("null"); break;
            case bool b: json.Append(b ? "true" : "false"); break;
            case float f: json.Append(f.ToString("R", CultureInfo.InvariantCulture)); break;
            case double d: json.Append(d.ToString("R", CultureInfo.InvariantCulture)); break;
            case int i: json.Append(i.ToString(CultureInfo.InvariantCulture)); break;
            case long l: json.Append(l.ToString(CultureInfo.InvariantCulture)); break;
            case string s: json.Append('"').Append(s.Replace("\\", "\\\\").Replace("\"", "\\\"")).Append('"'); break;
            default: json.Append('"').Append(value.ToString()).Append('"'); break;
        }
    }

    private static void AppendWaitMembers(System.Text.StringBuilder json, Campaign campaign)
    {
        json.Append('{');
        var first = true;
        foreach (var member in campaign.GetType().GetMembers(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
                     .Where(m => m.Name.IndexOf("wait", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                 m.Name.IndexOf("hold", StringComparison.OrdinalIgnoreCase) >= 0)
                     .OrderBy(m => m.Name))
        {
            if (!first) json.Append(',');
            first = false;
            json.Append('"').Append(member.Name).Append("\":\"").Append(member.MemberType.ToString()).Append('"');
        }
        json.Append('}');
    }

    private static void AppendFields(System.Text.StringBuilder json, Type type, object instance)
    {
        json.Append('{');
        var first = true;
        foreach (var field in type.GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
                     .Where(f => Interesting.Any(word => f.Name.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0))
                     .OrderBy(f => f.Name))
        {
            object value;
            try { value = field.GetValue(instance); }
            catch { continue; }
            if (!first) json.Append(',');
            first = false;
            json.Append('"').Append(field.Name).Append("\":");
            switch (value)
            {
                case null: json.Append("null"); break;
                case bool b: json.Append(b ? "true" : "false"); break;
                case float f2: json.Append(f2.ToString("R", CultureInfo.InvariantCulture)); break;
                case double d: json.Append(d.ToString("R", CultureInfo.InvariantCulture)); break;
                case int i: json.Append(i.ToString(CultureInfo.InvariantCulture)); break;
                case long l: json.Append(l.ToString(CultureInfo.InvariantCulture)); break;
                default:
                    json.Append('"').Append(value.ToString().Replace("\\", "\\\\").Replace("\"", "\\\"")).Append('"');
                    break;
            }
        }
        json.Append('}');
    }
}
