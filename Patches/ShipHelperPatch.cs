using System.Collections.Generic;
using HarmonyLib;
using Helpers;
using ServeAsSoldier.Core;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Naval;
using TaleWorlds.CampaignSystem.Party;
// ReSharper disable UnusedType.Global
// ReSharper disable UnusedMember.Local
// ReSharper disable InconsistentNaming

namespace ServeAsSoldier.Patches;

// SaS-FEATURE: Lord's sea raid on a village: the raid menus see the shallow-draft ships of the lord's side, so Attack! / Send ships are enabled for the shipless enlisted player | gate: IsInLordBattle | Postfix: vanilla reads only MobileParty.MainParty.Ships, which the enlisted player never has
[HarmonyPatch(typeof(ShipHelper), nameof(ShipHelper.GetOrderedNavalRaidShipsOfPlayerParty))]
internal class ShipHelperPatch
{
    // Vanilla's Take(3); StartSeaRaidMission also caps the selection at 3 ships.
    private const int MaxRaidShips = 3;

    private static void Postfix(ref List<Ship> __result)
    {
        if (!EnlistRules.IsInLordBattle)
            return;

        MapEvent battle = MobileParty.MainParty.MapEvent;
        List<Ship> ships = [];
        foreach (MapEventParty party in battle.PartiesOnSide(PartyBase.MainParty.Side))
        foreach (Ship ship in party.Ships)
            if (ship.ShipHull.CanNavigateShallowWater)
                ships.Add(ship);

        // Same order as vanilla: biggest main deck first.
        ships.Sort((a, b) => b.ShipHull.MainDeckCrewCapacity.CompareTo(a.ShipHull.MainDeckCrewCapacity));
        if (ships.Count > MaxRaidShips)
            ships.RemoveRange(MaxRaidShips, ships.Count - MaxRaidShips);
        __result = ships;
    }
}