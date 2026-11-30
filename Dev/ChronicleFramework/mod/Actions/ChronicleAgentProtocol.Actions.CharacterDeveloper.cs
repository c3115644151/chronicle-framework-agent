using System;
using System.Linq;
using System.Text;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.Extensions;

namespace ChronicleFramework;

internal sealed partial class ChronicleAgentProtocol
{
    private void HandleSpendHeroAttribute(ChronicleCampaignBehavior behavior, string commandId, string action, string command)
    {
        if (Game.Current?.GameStateManager?.ActiveState is not TaleWorlds.CampaignSystem.GameState.MapState)
            throw new InvalidOperationException("spendHeroAttribute requires the Campaign Map state");
        WriteResponse(commandId, action, "completed", behavior, null, SpendMainHeroAttribute(command));
    }

    private void HandleSelectPerk(ChronicleCampaignBehavior behavior, string commandId, string action, string command)
    {
        if (Game.Current?.GameStateManager?.ActiveState is not TaleWorlds.CampaignSystem.GameState.MapState)
            throw new InvalidOperationException("selectPerk requires the Campaign Map state");
        WriteResponse(commandId, action, "completed", behavior, null, SelectMainHeroPerk(command));
    }

    // A levelled hero used to keep every Attribute point and every open Perk choice forever, because no Native
    // path existed to spend them: the character could fight for days and never get stronger.
    private static string SpendMainHeroAttribute(string command)
    {
        var attributeId = ReadString(command, "attributeId");
        if (string.IsNullOrWhiteSpace(attributeId))
            throw new InvalidOperationException("attributeId must come from the current characterDevelopment observation");
        var hero = Hero.MainHero;
        if (hero?.HeroDeveloper == null) throw new InvalidOperationException("MainHero development is unavailable");
        var attribute = Attributes.All.FirstOrDefault(candidate => candidate != null &&
            string.Equals(candidate.StringId, attributeId, StringComparison.Ordinal));
        if (attribute == null) throw new InvalidOperationException("attributeId is not an active Campaign Attribute");

        var pointsBefore = hero.HeroDeveloper.UnspentAttributePoints;
        if (pointsBefore < 1) throw new InvalidOperationException("MainHero has no unspent Attribute points");
        var valueBefore = hero.GetAttributeValue(attribute);
        hero.HeroDeveloper.AddAttribute(attribute, 1);
        var valueAfter = hero.GetAttributeValue(attribute);
        var pointsAfter = hero.HeroDeveloper.UnspentAttributePoints;
        if (valueAfter != valueBefore + 1 || pointsAfter != pointsBefore - 1)
            throw new InvalidOperationException("native HeroDeveloper did not commit exactly one Attribute point");

        var json = new StringBuilder(256);
        json.Append('{');
        json.Append("\"attributeId\":\"").Append(Escape(attributeId)).Append('"');
        json.Append(",\"valueBefore\":").Append(valueBefore);
        json.Append(",\"valueAfter\":").Append(valueAfter);
        json.Append(",\"attributePointsBefore\":").Append(pointsBefore);
        json.Append(",\"attributePointsAfter\":").Append(pointsAfter);
        json.Append('}');
        return json.ToString();
    }

    private static string SelectMainHeroPerk(string command)
    {
        var perkId = ReadString(command, "perkId");
        if (string.IsNullOrWhiteSpace(perkId))
            throw new InvalidOperationException("perkId must come from the current characterDevelopment observation");
        var hero = Hero.MainHero;
        if (hero?.HeroDeveloper == null) throw new InvalidOperationException("MainHero development is unavailable");
        var perk = PerkObject.All.FirstOrDefault(candidate => candidate != null &&
            string.Equals(candidate.StringId, perkId, StringComparison.Ordinal));
        if (perk == null) throw new InvalidOperationException("perkId is not an active Campaign Perk");
        if (hero.GetPerkValue(perk) || (perk.AlternativePerk != null && hero.GetPerkValue(perk.AlternativePerk)))
            throw new InvalidOperationException("this Perk or its alternative is already owned");
        if (perk.RequiredSkillValue > hero.GetSkillValue(perk.Skill))
            throw new InvalidOperationException("MainHero skill level does not reach this Perk");

        hero.HeroDeveloper.AddPerk(perk);
        if (!hero.GetPerkValue(perk))
            throw new InvalidOperationException("native HeroDeveloper did not commit the selected Perk");

        var json = new StringBuilder(256);
        json.Append('{');
        json.Append("\"perkId\":\"").Append(Escape(perkId)).Append('"');
        json.Append(",\"skillId\":\"").Append(Escape(perk.Skill?.StringId)).Append('"');
        json.Append(",\"requiredSkillLevel\":").Append(perk.RequiredSkillValue);
        json.Append(",\"owned\":true");
        json.Append('}');
        return json.ToString();
    }
}
