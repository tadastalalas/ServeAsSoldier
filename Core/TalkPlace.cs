using System;
using ServeAsSoldier.Diagnostics;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.Settlements.Locations;

namespace ServeAsSoldier.Core;

// Where the partner of a map talk is while the lord's party is in a town or castle and the hidden main party waits outside it.
// Read only, for the look of the talk (Patches\MapConversationTableauDataPatch.cs, Compat\ArtemsConversationCompat.cs, the partner's clothes):
// the main party is not moved in, because dialog lines, menus and events read its settlement and encounter.
internal static class TalkPlace
{
    // Vanilla location id of the keep (LocationComplex, DefaultMapConversationDataProvider).
    private const string LordsHall = "lordshall";

    // The lord's town or castle, with the partner in it; null: talk where the main party is. Regulars and the weaponsmith count as the lord's
    // men. Villages stay out (lords leave them at once), and so does a running battle.
    internal static Settlement? SettlementOf(CharacterObject? partner)
    {
        if (partner == null || EnlistRules.StaySettlement is not { IsFortification: true } place || EnlistRules.IsLordInBattle)
            return null;
        Hero? hero = partner.HeroObject;
        return hero == null || hero.CurrentSettlement == place || hero.PartyBelongedTo == MobileParty.MainParty ? place : null;
    }

    // Id of the room vanilla puts the hero in when the player enters the settlement (keep, tavern, …); null: in the streets.
    // Not for heroes of the main party: vanilla's model reads PlayerEncounter.LocationEncounter for them, null here.
    internal static string? RoomOf(CharacterObject? partner, Settlement place)
    {
        if (partner?.HeroObject is not { } hero || hero.CurrentSettlement != place || hero.PartyBelongedTo == MobileParty.MainParty)
            return null;
        try
        {
            Location? room = Campaign.Current.Models.HeroAgentLocationModel.GetLocationForHero(hero, place, out _);
            return room?.StringId;
        }
        catch (Exception ex)
        {
            // Another mod's model: only the backdrop is lost, never the talk.
            SaSLogger.Error($"TalkPlace: no room for {hero.Name} in {place.Name}.", ex);
            return null;
        }
    }

    // Lords wear civilian clothes in the keep, as in vanilla's; not while it is besieged.
    internal static bool IsInPeacefulKeep(CharacterObject partner) =>
        SettlementOf(partner) is { IsUnderSiege: false } place && RoomOf(partner, place) == LordsHall;
}
