using Helpers;
using ServeAsSoldier.Core;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.ComponentInterfaces;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Localization;

namespace ServeAsSoldier.Models;

// SaS-FEATURE: Healing while enlisted — SaS daily base × the player's Medicine; settlement, march, morale and nearby-village perk bonuses judged on the lord's party, perks taken from the player's party; battle survival chance judged on the lord's party (surgeon, perks) | gate: IsEnlisted | Wrapper: wraps the active PartyHealingModel (Default or War Sails), so its other healing (regulars, battle-end) stays for everyone
internal class SaSPartyHealingModel : PartyHealingModel
{
    private static readonly TextObject _baseText = Texts.ServingAsSoldierBase;
    private static readonly TextObject _medicineText = Texts.MedicineSkill;
    private static readonly TextObject _settlementText = Texts.InSettlement;

    public override float GetSurgeryChance(PartyBase party) =>
        BaseModel.GetSurgeryChance(party);

    // The hidden main party has no surgeon of its own: judge the player's survival on the lord's party.
    public override float GetSurvivalChance(PartyBase party, CharacterObject agentCharacter, DamageTypes damageType, bool canDamageKillEvenIfBlunt, PartyBase? enemyParty = null)
    {
        PartyBase? lordParty = EnlistRules.LordParty?.Party;
        if (lordParty != null && party != null && party == MobileParty.MainParty?.Party)
            party = lordParty;
        return BaseModel.GetSurvivalChance(party, agentCharacter, damageType, canDamageKillEvenIfBlunt, enemyParty);
    }

    public override int GetSkillXpFromHealingTroop(PartyBase party) =>
        BaseModel.GetSkillXpFromHealingTroop(party);

    public override ExplainedNumber GetDailyHealingForRegulars(PartyBase partyBase, bool isPrisoner, bool includeDescriptions = false) =>
        BaseModel.GetDailyHealingForRegulars(partyBase, isPrisoner, includeDescriptions);

    public override ExplainedNumber GetDailyHealingHpForHeroes(PartyBase partyBase, bool isPrisoners, bool includeDescriptions = false)
    {
        if (isPrisoners || EnlistRules.LordParty is not { } lordParty || partyBase != MobileParty.MainParty.Party)
            return BaseModel.GetDailyHealingHpForHeroes(partyBase, isPrisoners, includeDescriptions);

        Balance b = SubModule.Balance;
        MobileParty main = MobileParty.MainParty;
        ExplainedNumber result = new(b.HealDailyBase, includeDescriptions, _baseText);
        float medicineBonus = Hero.MainHero.GetSkillValue(DefaultSkills.Medicine) / b.HealMedicineSkillDivisor;
        result.AddFactor(medicineBonus, _medicineText);
        Settlement? settlement = lordParty.CurrentSettlement;
        if (settlement != null)
            result.AddFactor((1f + medicineBonus) * b.HealSettlementBonusFactor, _settlementText);

        if (!lordParty.IsMoving)
        {
            PerkHelper.AddPerkBonusForParty(DefaultPerks.Medicine.TriageTent, main, true, ref result);
            PerkHelper.AddPerkBonusForParty(DefaultPerks.Athletics.AGoodDaysRest, main, true, ref result);
        }
        else
        {
            PerkHelper.AddPerkBonusForParty(DefaultPerks.Medicine.WalkItOff, main, true, ref result);
            PerkHelper.AddPerkBonusForParty(DefaultPerks.Athletics.WalkItOff, main, true, ref result);
        }
        if (lordParty.Morale >= Campaign.Current.Models.PartyMoraleModel.HighMoraleValue)
            PerkHelper.AddPerkBonusForParty(DefaultPerks.Medicine.BestMedicine, main, true, ref result);

        if (settlement != null && !settlement.IsHideout)
        {
            if (settlement.IsTown)
                PerkHelper.AddPerkBonusForParty(DefaultPerks.Medicine.PristineStreets, main, false, ref result);
            PerkHelper.AddPerkBonusForParty(DefaultPerks.Medicine.GoodLogdings, main, true, ref result);
        }
        else if (IsRestingNearVillage(lordParty))
            PerkHelper.AddPerkBonusForParty(DefaultPerks.Medicine.BushDoctor, main, false, ref result);
        return result;
    }


    public override float GetSiegeBombardmentHitSurgeryChance(PartyBase party) =>
        BaseModel.GetSiegeBombardmentHitSurgeryChance(party);

    public override ExplainedNumber GetBattleEndHealingAmount(PartyBase partyBase, Hero hero) =>
        BaseModel.GetBattleEndHealingAmount(partyBase, hero);

    // Bush Doctor: the lord's party is stopped next to its last visited village, which is neither under raid nor raided.
    private static bool IsRestingNearVillage(MobileParty lordParty) =>
        !lordParty.IsMoving
        && lordParty.LastVisitedSettlement is { IsVillage: true, IsUnderRaid: false, IsRaided: false } village
        && village.GetPosition2D.DistanceSquared(lordParty.GetPosition2D) < SubModule.Balance.HealVillageMaxDistanceSquared;
}
