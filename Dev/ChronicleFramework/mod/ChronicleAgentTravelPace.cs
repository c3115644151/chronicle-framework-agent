using System;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Encounters;

namespace ChronicleFramework;

// Travel at 1x speed is why the player watches a party that looks like it is standing still: the agent never
// touches the clock, so one Native move resolves over minutes of real time. While the Host owns input and a
// Native move is in flight, hold the game's own fast-forward and drop back to play as soon as anything needs
// the player (arrival, encounter, menu, inquiry, Escape menu, a player takeover or the Host's own lease).
internal static class ChronicleAgentTravelPace
{
    private static bool _fastForward;
    private static CampaignTimeControlMode _restoreMode = CampaignTimeControlMode.StoppablePlay;
    private static DateTime _lastProbeUtc = DateTime.MinValue;

    // A pursuit or a battle runs on Native time the Host must not fast-forward underneath, but only the
    // Host knows when that window opens. It writes agent-pace.json for the decision, and the lease carries
    // its own deadline so an abandoned child cannot pin the player at 1x forever.
    private static bool HostWantsStoppedWindow()
    {
        try
        {
            var overrideRoot = Environment.GetEnvironmentVariable("CHRONICLE_HARNESS_TEMP");
            var directory = string.IsNullOrWhiteSpace(overrideRoot) ? ChronicleAgentControlChannel.ProtocolRoot() : overrideRoot!;
            var path = System.IO.Path.Combine(directory, "agent-pace.json");
            if (!System.IO.File.Exists(path)) return false;
            var node = Newtonsoft.Json.Linq.JObject.Parse(System.IO.File.ReadAllText(path));
            if (node["allow"]?.ToObject<bool?>() != false) return false;
            var until = node["untilUtc"]?.ToObject<string>();
            if (string.IsNullOrWhiteSpace(until)) return true;
            return DateTimeOffset.TryParse(until, System.Globalization.CultureInfo.InvariantCulture,
                       System.Globalization.DateTimeStyles.RoundtripKind, out var deadline) &&
                   deadline > DateTimeOffset.UtcNow;
        }
        catch { return false; }
    }

    internal static void Tick()
    {
        try
        {
            var campaign = Campaign.Current;
            var mainParty = MobileParty.MainParty;
            if (campaign is null || mainParty is null) return;
            if (HostWantsStoppedWindow())
            {
                StopFastForward(campaign, "host-lease");
                return;
            }
            // A stop request nobody owns must not outlive the Host's decision window: FastForwardStop left
            // behind by a pause freezes the Campaign while mainParty.IsMoving stays true
            // (TestResults/20261130-184832 watched a moving party for minutes with a stopped clock), and the
            // restore path below cannot clear it because it only undoes this class's own fast-forward.
            if (campaign.TimeControlMode == CampaignTimeControlMode.FastForwardStop &&
                !campaign.TimeControlModeLock && !PlayerEncounter.IsActive &&
                !ChronicleInquiryAdapter.IsInquiryOpen && mainParty.CurrentSettlement is null &&
                !HostWantsStoppedWindow())
            {
                campaign.TimeControlMode = CampaignTimeControlMode.StoppablePlay;
                _fastForward = false;
                if ((DateTime.UtcNow - _lastProbeUtc).TotalSeconds >= 5)
                {
                    _lastProbeUtc = DateTime.UtcNow;
                    ChronicleDiagnostics.Write("agent-travel-pace|resume-from-fast-forward-stop|moving=" + mainParty.IsMoving);
                }
            }
            var hostOwnsInput = ChroniclePlayerInputOwnership.AgentOwnsInputForPace;
            // FastForwardStop is the engine's "stop the fast forward" request: the clock is held, and
            // pushing StoppableFastForward over it would fight the Host's own decision window.
            var moving = hostOwnsInput && mainParty.IsMoving && !campaign.TimeControlModeLock &&
                         mainParty.CurrentSettlement is null &&
                         campaign.TimeControlMode != CampaignTimeControlMode.Stop &&
                         campaign.TimeControlMode != CampaignTimeControlMode.FastForwardStop &&
                         !PlayerEncounter.IsActive &&
                         !ChronicleInquiryAdapter.IsInquiryOpen;
            // Why the pace is not taking over is the whole question when the player says the party looks frozen:
            // record the guards instead of inferring from a missing log line.
            if (!moving && (DateTime.UtcNow - _lastProbeUtc).TotalSeconds >= 5 &&
                (mainParty.IsMoving || campaign.TimeControlMode == CampaignTimeControlMode.StoppableFastForward))
            {
                _lastProbeUtc = DateTime.UtcNow;
                ChronicleDiagnostics.Write("agent-travel-pace-skipped|hostOwnsInput=" + hostOwnsInput +
                    "|moving=" + mainParty.IsMoving + "|timeControlLock=" + campaign.TimeControlModeLock +
                    "|encounter=" + PlayerEncounter.IsActive + "|inquiry=" + ChronicleInquiryAdapter.IsInquiryOpen +
                    "|settlement=" + (mainParty.CurrentSettlement?.StringId ?? "none") +
                    "|mode=" + campaign.TimeControlMode);
            }
            if (!moving)
            {
                StopFastForward(campaign, "restore");
                return;
            }
            if (campaign.TimeControlMode == CampaignTimeControlMode.StoppableFastForward) return;
            _restoreMode = campaign.TimeControlMode;
            campaign.TimeControlMode = CampaignTimeControlMode.StoppableFastForward;
            if (!_fastForward) ChronicleDiagnostics.Write("agent-travel-pace|fastForward=true");
            _fastForward = true;
        }
        catch (Exception exception)
        {
            ChronicleDiagnostics.Write("agent-travel-pace-failed|type=" + exception.GetType().Name);
        }
    }

    private static void StopFastForward(Campaign campaign, string reason)
    {
        if (!_fastForward) return;
        _fastForward = false;
        if (campaign.TimeControlMode == CampaignTimeControlMode.StoppableFastForward)
            campaign.TimeControlMode = CampaignTimeControlMode.StoppablePlay;
        ChronicleDiagnostics.Write("agent-travel-pace|fastForward=false|reason=" + reason + "|restore=" + _restoreMode);
    }
}
