using ServeAsSoldier.Core;
using TaleWorlds.CampaignSystem.ComponentInterfaces;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Localization;

namespace ServeAsSoldier.Models;

// SaS-FEATURE: "Visit <castle>" opens the castle menu at once, without the gate menu and its bribe | gate: IsEnlisted + EnlistRules.IsVisitingCastle | Wrapper: wraps the active SettlementAccessModel (Default or War Sails); the player is already inside with his lord
internal class SaSSettlementAccessModel : SettlementAccessModel
{
    // FullAccess + Direct: vanilla's castle_outside menu switches to "castle" by itself.
    public override void CanMainHeroEnterSettlement(Settlement settlement, out AccessDetails accessDetails)
    {
        BaseModel.CanMainHeroEnterSettlement(settlement, out accessDetails);
        if (EnlistRules.IsVisitingCastle(settlement))
            accessDetails = DirectAccess();
    }

    public override void CanMainHeroEnterLordsHall(Settlement settlement, out AccessDetails accessDetails)
    {
        BaseModel.CanMainHeroEnterLordsHall(settlement, out accessDetails);
        LiftGateBribe(settlement, ref accessDetails);
    }

    public override void CanMainHeroEnterDungeon(Settlement settlement, out AccessDetails accessDetails)
    {
        BaseModel.CanMainHeroEnterDungeon(settlement, out accessDetails);
        LiftGateBribe(settlement, ref accessDetails);
    }

    public override bool CanMainHeroAccessLocation(Settlement settlement, string locationId, out bool disableOption, out TextObject disabledText) =>
        BaseModel.CanMainHeroAccessLocation(settlement, locationId, out disableOption, out disabledText);

    public override bool CanMainHeroDoSettlementAction(Settlement settlement, SettlementAction settlementAction, out bool disableOption, out TextObject disabledText) =>
        BaseModel.CanMainHeroDoSettlementAction(settlement, settlementAction, out disableOption, out disabledText);

    public override bool IsRequestMeetingOptionAvailable(Settlement settlement, out bool disableOption, out TextObject disabledText) =>
        BaseModel.IsRequestMeetingOptionAvailable(settlement, out disableOption, out disabledText);

    // A castle takes this bribe only in the skipped gate menu: left in place, the hall and the dungeon could stay locked with no way to pay.
    // DefaultBribeCalculationModel asks the two methods above, so the price drops to 0 with it.
    private static void LiftGateBribe(Settlement settlement, ref AccessDetails accessDetails)
    {
        if (accessDetails.AccessLevel == AccessLevel.LimitedAccess && accessDetails.LimitedAccessSolution == LimitedAccessSolution.Bribe
            && EnlistRules.IsVisitingCastle(settlement))
            accessDetails = DirectAccess();
    }

    private static AccessDetails DirectAccess() => new() { AccessLevel = AccessLevel.FullAccess, AccessMethod = AccessMethod.Direct };
}
