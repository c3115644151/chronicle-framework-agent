using System;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Encounters;

namespace ChronicleFramework;

// Travel at 1x speed is why the player watches a party that looks like it is standing still: the agent never
// touches the clock, so one Native move resolves over minutes of real time. While the Host owns input and a
// Native move is in flight, hold the game's own fast-forward and drop back to play as soon as anything needs
// the player (arrival, encounter, menu, inquiry, Escape menu or a player takeover).
internal static class ChronicleAgentTravelPace
{
    private static bool _fastForward;
    private static CampaignTimeControlMode _restoreMode = CampaignTimeControlMode.StoppablePlay;
    private static DateTime _lastProbeUtc = DateTime.MinValue;
    private static string? _latchedTarget;

    private static bool HasHostilePartyInSight(MobileParty mainParty)
    {
        try
        {
            // Only a party close enough to force a decision matters; a bandit at the edge of sight
            // would otherwise keep the pace off for the whole trip.
            var range = Math.Max(6f, mainParty.SeeingRange * 0.35f);
            foreach (var party in MobileParty.All)
            {
                if (party is null || !party.IsActive || !party.IsBandit || ReferenceEquals(party, mainParty)) continue;
                if (party.Position.Distance(mainParty.Position) <= range) return true;
            }
        }
        catch { }
        return false;
    }
    internal static void Tick()
    {
        try
        {
            var campaign = Campaign.Current;
            var mainParty = MobileParty.MainParty;
            if (campaign is null || mainParty is null) return;
            var hostOwnsInput = ChroniclePlayerInputOwnership.AgentOwnsInputForPace;
            // A hostile party in sight is exactly when the Host asks for a stopped decision window, and a
            // fast-forward underneath that pause turns a valid chase into a failed verification.
            var hostileInSight = HasHostilePartyInSight(mainParty);
            var moving = mainParty.IsMoving && !campaign.TimeControlModeLock && mainParty.CurrentSettlement is null &&
                         !hostileInSight && !PlayerEncounter.IsActive &&
                         !ChronicleInquiryAdapter.IsInquiryOpen;
            // Why the pace is not taking over is the whole question when the player says the party looks frozen:
            // record the three guards instead of guessing from a missing log line.
            if (!hostOwnsInput || !moving)
            {
                if ((DateTime.UtcNow - _lastProbeUtc).TotalSeconds >= 5 &&
                    (mainParty.IsMoving || campaign.TimeControlMode == CampaignTimeControlMode.StoppableFastForward))
                {
                    _lastProbeUtc = DateTime.UtcNow;
                    ChronicleDiagnostics.Write("agent-travel-pace-skipped|hostOwnsInput=" + hostOwnsInput +
                        "|moving=" + mainParty.IsMoving + "|timeControlLock=" + campaign.TimeControlModeLock +
                        "|hostileInSight=" + hostileInSight + "|encounter=" + PlayerEncounter.IsActive +
                        "|inquiry=" + ChronicleInquiryAdapter.IsInquiryOpen + "|settlement=" + (mainParty.CurrentSettlement?.StringId ?? "none") +
                        "|mode=" + campaign.TimeControlMode);
                }
            }            // Once the Host stops the clock for its own decision, the pace must not push it back:
            // that race produced visible-hostile-native-pause-unverified.
            if (campaign.TimeControlMode == CampaignTimeControlMode.Stop && _fastForward)
            {
                _fastForward = false;
                _latchedTarget = mainParty.TargetSettlement?.StringId;
                ChronicleDiagnostics.Write("agent-travel-pace-latched|target=" + _latchedTarget);
            }
            var latched = _latchedTarget is not null && string.Equals(_latchedTarget, (mainParty.TargetSettlement?.StringId), StringComparison.Ordinal);
            if (hostOwnsInput && moving && !latched)
            {
                if (campaign.TimeControlMode != CampaignTimeControlMode.StoppableFastForward)
                {
                    _restoreMode = campaign.TimeControlMode;
                    campaign.TimeControlMode = CampaignTimeControlMode.StoppableFastForward;
                    if (!_fastForward) ChronicleDiagnostics.Write("agent-travel-pace|fastForward=true");
                    _fastForward = true;
                }
                return;
            }
            if (!_fastForward) return;
            _fastForward = false;
            if (campaign.TimeControlMode == CampaignTimeControlMode.StoppableFastForward)
                campaign.TimeControlMode = CampaignTimeControlMode.StoppablePlay;
            ChronicleDiagnostics.Write("agent-travel-pace|fastForward=false|restore=" + _restoreMode);
        }
        catch (Exception exception)
        {
            ChronicleDiagnostics.Write("agent-travel-pace-failed|type=" + exception.GetType().Name);
        }
    }
}
