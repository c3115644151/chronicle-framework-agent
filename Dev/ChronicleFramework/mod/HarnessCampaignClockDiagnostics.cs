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
        json.Append(",\"campaignFields\":");
        AppendFields(json, campaign.GetType(), campaign);
        json.Append('}');
        return json.ToString();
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
