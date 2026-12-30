using System.Collections.Generic;
using ServeAsSoldier.Core;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.ComponentInterfaces;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.Siege;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace ServeAsSoldier.Models;

// SaS-FEATURE: Lord's sea raid on a village: the enlisted player can attack / send ships without War Sails' 15-men minimum | gate: IsInLordBattle | Wrapper: wraps the active EncounterModel (Default 1, War Sails 15); the raid menus and StartSeaRaidMission compare only the main party's healthy men against this value
internal class SaSEncounterModel : EncounterModel
{
    public override float NeededMaximumLandDistanceForEncounteringMobileParty => BaseModel.NeededMaximumLandDistanceForEncounteringMobileParty;

    public override float NeededMaximumNavalDistanceForEncounteringMobileParty => BaseModel.NeededMaximumNavalDistanceForEncounteringMobileParty;

    public override float MaximumAllowedLandDistanceForEncounteringMobilePartyInArmy => BaseModel.MaximumAllowedLandDistanceForEncounteringMobilePartyInArmy;

    public override float MaximumAllowedNavalDistanceForEncounteringMobilePartyInArmy => BaseModel.MaximumAllowedNavalDistanceForEncounteringMobilePartyInArmy;

    public override float NeededMaximumDistanceForEncounteringTown => BaseModel.NeededMaximumDistanceForEncounteringTown;

    public override float NeededMaximumDistanceForEncounteringBlockade => BaseModel.NeededMaximumDistanceForEncounteringBlockade;

    public override float NeededMaximumDistanceForEncounteringVillage => BaseModel.NeededMaximumDistanceForEncounteringVillage;

    public override float GetEncounterJoiningRadius => BaseModel.GetEncounterJoiningRadius;

    public override float GetSettlementBeingNearFieldBattleRadius => BaseModel.GetSettlementBeingNearFieldBattleRadius;

    public override float PlayerParleyDistance => BaseModel.PlayerParleyDistance;

    // The player alone is enough: the lord's troops crew the ships.
    public override int MinimumNumberOfMenForAttackingVillageViaScene
    {
        get
        {
            int minimum = BaseModel.MinimumNumberOfMenForAttackingVillageViaScene;
            return minimum > 1 && EnlistRules.IsInLordBattle ? 1 : minimum;
        }
    }

    public override bool IsEncounterExemptFromHostileActions(PartyBase side1, PartyBase side2) =>
        BaseModel.IsEncounterExemptFromHostileActions(side1, side2);

    public override bool CanMainHeroDoParleyWithParty(PartyBase partyBase, out TextObject explanation) =>
        BaseModel.CanMainHeroDoParleyWithParty(partyBase, out explanation);

    public override Hero GetLeaderOfSiegeEvent(SiegeEvent siegeEvent, BattleSideEnum side) =>
        BaseModel.GetLeaderOfSiegeEvent(siegeEvent, side);

    public override Hero GetLeaderOfMapEvent(MapEvent mapEvent, BattleSideEnum side) =>
        BaseModel.GetLeaderOfMapEvent(mapEvent, side);

    public override int GetCharacterSergeantScore(Hero hero) =>
        BaseModel.GetCharacterSergeantScore(hero);

    public override IEnumerable<PartyBase> GetDefenderPartiesOfSettlement(Settlement settlement, MapEvent.BattleTypes mapEventType) =>
        BaseModel.GetDefenderPartiesOfSettlement(settlement, mapEventType);

    public override PartyBase GetNextDefenderPartyOfSettlement(Settlement settlement, ref int partyIndex, MapEvent.BattleTypes mapEventType) =>
        BaseModel.GetNextDefenderPartyOfSettlement(settlement, ref partyIndex, mapEventType);

    public override MapEventComponent CreateMapEventComponentForEncounter(PartyBase attackerParty, PartyBase defenderParty, MapEvent.BattleTypes battleType) =>
        BaseModel.CreateMapEventComponentForEncounter(attackerParty, defenderParty, battleType);

    public override ExplainedNumber GetBribeChance(MobileParty defenderParty, MobileParty attackerParty) =>
        BaseModel.GetBribeChance(defenderParty, attackerParty);

    public override float GetSurrenderChance(MobileParty defenderParty, MobileParty attackerParty) =>
        BaseModel.GetSurrenderChance(defenderParty, attackerParty);

    public override float GetMapEventSideRunAwayChance(MapEventSide mapEventside) =>
        BaseModel.GetMapEventSideRunAwayChance(mapEventside);

    public override void FindNonAttachedNpcPartiesWhoWillJoinPlayerEncounter(List<MobileParty> partiesToJoinPlayerSide, List<MobileParty> partiesToJoinEnemySide) =>
        BaseModel.FindNonAttachedNpcPartiesWhoWillJoinPlayerEncounter(partiesToJoinPlayerSide, partiesToJoinEnemySide);

    public override bool CanPlayerForceBanditsToJoin(out TextObject explanation) =>
        BaseModel.CanPlayerForceBanditsToJoin(out explanation);

    public override bool IsPartyUnderPlayerCommand(PartyBase party) =>
        BaseModel.IsPartyUnderPlayerCommand(party);

    public override MBReadOnlyList<MobileParty> GetPartiesToTeleportOnMapEventFinalize(MapEvent mapEvent) =>
        BaseModel.GetPartiesToTeleportOnMapEventFinalize(mapEvent);
}
