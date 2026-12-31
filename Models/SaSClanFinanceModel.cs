using ServeAsSoldier.Core;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.ComponentInterfaces;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.Settlements.Workshops;

namespace ServeAsSoldier.Models;

// SaS-FEATURE: Soldier's wage, Standard Bearer's share of it and negotiated pay added to the player clan's income and paid out of the lord's clan, only on days the lord's clan can pay and his own troops are not left without any pay; the real daily pay-out is settled once, with the player's clan (EnlistmentBehavior.SettleWageDay): the gold leaves the lord's clan there and days without pay are counted | gate: IsEnlisted | Wrapper: wraps the active ClanFinanceModel (Default or War Sails); SaS lines come after the base model's lines
internal class SaSClanFinanceModel : ClanFinanceModel
{
    public override int PartyGoldLowerThreshold => BaseModel.PartyGoldLowerThreshold;

    public override ExplainedNumber CalculateClanGoldChange(Clan clan, bool includeDescriptions = false, bool applyWithdrawals = false, bool includeDetails = false)
    {
        ExplainedNumber result = BaseModel.CalculateClanGoldChange(clan, includeDescriptions, applyWithdrawals, includeDetails);
        AddWageIncome(clan, ref result);
        // applyWithdrawals = the real daily pay-out (ClanVariablesCampaignBehavior.DailyTickClan); every other call is a forecast (tooltips, clan screen).
        // The clans are paid at different times of the day, and the lord's gold changes in between: one check decides for both, so no gold is lost or made.
        if (!applyWithdrawals)
            AddWageExpense(clan, ref result);
        else if (clan != null && clan == Clan.PlayerClan && EnlistRules.IsEnlisted)
            EnlistmentBehavior.SettleWageDay(EnlistmentBehavior.LordCanPay());
        return result;
    }

    public override ExplainedNumber CalculateClanIncome(Clan clan, bool includeDescriptions = false, bool applyWithdrawals = false, bool includeDetails = false)
    {
        ExplainedNumber result = BaseModel.CalculateClanIncome(clan, includeDescriptions, applyWithdrawals, includeDetails);
        AddWageIncome(clan, ref result);
        return result;
    }

    public override ExplainedNumber CalculateClanExpenses(Clan clan, bool includeDescriptions = false, bool applyWithdrawals = false, bool includeDetails = false)
    {
        ExplainedNumber result = BaseModel.CalculateClanExpenses(clan, includeDescriptions, applyWithdrawals, includeDetails);
        AddWageExpense(clan, ref result);
        return result;
    }

    public override ExplainedNumber CalculateTownIncomeFromTariffs(Clan clan, Town town, bool applyWithdrawals = false) =>
        BaseModel.CalculateTownIncomeFromTariffs(clan, town, applyWithdrawals);

    public override int CalculateTownIncomeFromProjects(Town town) =>
        BaseModel.CalculateTownIncomeFromProjects(town);

    public override int CalculateNotableDailyGoldChange(Hero hero, bool applyWithdrawals) =>
        BaseModel.CalculateNotableDailyGoldChange(hero, applyWithdrawals);

    public override int CalculateVillageIncome(Clan clan, Village village, bool applyWithdrawals = false) =>
        BaseModel.CalculateVillageIncome(clan, village, applyWithdrawals);

    public override int CalculateOwnerIncomeFromCaravan(MobileParty caravan) =>
        BaseModel.CalculateOwnerIncomeFromCaravan(caravan);

    public override int CalculateOwnerIncomeFromWorkshop(Workshop workshop) =>
        BaseModel.CalculateOwnerIncomeFromWorkshop(workshop);

    public override float RevenueSmoothenFraction() =>
        BaseModel.RevenueSmoothenFraction();

    // Player clan: tier wage, Standard Bearer's share and the negotiated raise, each on its own line.
    private static void AddWageIncome(Clan clan, ref ExplainedNumber goldChange)
    {
        if (!EnlistRules.IsEnlisted || clan == null || clan != Clan.PlayerClan || !EnlistmentBehavior.LordCanPay())
            return;
        // LordCanPay refreshed DailyWage (tier wage, Standard Bearer's share).
        int tierWage = EnlistmentBehavior.TierWage(EnlistmentState.Tier);
        goldChange.Add(tierWage, Texts.SoldierWage);
        int perkWage = EnlistmentState.DailyWage - tierWage;
        if (perkWage != 0)
            goldChange.Add(perkWage, DefaultPerks.Polearm.StandardBearer.Name);
        int raise = EnlistmentBehavior.WageRaise();
        if (raise > 0)
            goldChange.Add(raise, Texts.NegotiatedPay);
    }

    // Lord's clan: the same amount as the player's wage lines, as one expense line.
    private static void AddWageExpense(Clan clan, ref ExplainedNumber goldChange)
    {
        if (!EnlistRules.IsEnlisted || clan == null || clan != EnlistRules.Lord?.Clan || !EnlistmentBehavior.LordCanPay())
            return;
        goldChange.Add(-(EnlistmentState.DailyWage + EnlistmentBehavior.WageRaise()), Texts.EnlistedSoldierWages);
    }
}
