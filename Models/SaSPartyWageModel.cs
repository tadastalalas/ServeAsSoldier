using ServeAsSoldier.Core;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.ComponentInterfaces;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using Helpers;

namespace ServeAsSoldier.Models;

// SaS-FEATURE: Trade perk Content Trades (lower wages while waiting in settlements) counts the lord's settlement stay for the player's own troops (officers keep theirs) | gate: IsEnlisted + EnlistRules.StaySettlement | Wrapper: wraps the active PartyWageModel (Default, War Sails or Story Mode); Default adds the perk only while the party itself is in a settlement, and the hidden main party waits outside
internal class SaSPartyWageModel : PartyWageModel
{
    public override int MaxWagePaymentLimit => BaseModel.MaxWagePaymentLimit;

    public override int GetCharacterWage(CharacterObject character) => BaseModel.GetCharacterWage(character);

    // Every party, often (MobileParty.TotalWage): the main-party test comes first.
    public override ExplainedNumber GetTotalWage(MobileParty mobileParty, TroopRoster troopRoster, bool includeDescriptions = false)
    {
        ExplainedNumber result = BaseModel.GetTotalWage(mobileParty, troopRoster, includeDescriptions);
        if (mobileParty == MobileParty.MainParty && EnlistRules.StaySettlement != null)
            AddContentTrades(mobileParty, ref result);
        return result;
    }

    public override ExplainedNumber GetTroopRecruitmentCost(CharacterObject troop, Hero buyerHero, bool withoutItemCost = false) =>
        BaseModel.GetTroopRecruitmentCost(troop, buyerHero, withoutItemCost);

    // DefaultPartyWageModel's own line, which it adds only while the party's CurrentSettlement is set.
    private static void AddContentTrades(MobileParty mobileParty, ref ExplainedNumber result)
    {
        PerkHelper.AddPerkBonusForParty(DefaultPerks.Trade.ContentTrades, mobileParty, false, ref result);
    }
}
