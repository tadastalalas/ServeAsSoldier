using System;
using System.Collections.Generic;
using HarmonyLib;
using ServeAsSoldier.Core;
using ServeAsSoldier.Diagnostics;
using TaleWorlds.CampaignSystem.GameMenus;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.CampaignSystem.Naval;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
// ReSharper disable UnusedType.Global
// ReSharper disable UnusedMember.Local

namespace ServeAsSoldier.Patches;

// SaS-FEATURE: Lord's sea raid below officer tier: no ship/troop selection screen, vanilla's preselection (player, companions, top 3 ships) is confirmed and the lord's troops fill the rest | gate: IsInLordBattle && !IsOfficer | Prefix: skips the screen and calls onDone with vanilla's initial selections
[HarmonyPatch(typeof(MenuContext), nameof(MenuContext.OpenNavalTroopSelection))]
internal class MenuContextOpenNavalTroopSelectionPatch
{
    // Parameter names must match vanilla exactly (Harmony binds by name).
    private static bool Prefix(TroopRoster initialTroopSelections, List<Ship> initialShipSelections, Action<TroopRoster, List<Ship>> onDone)
    {
        if (!EnlistRules.IsInLordBattle || EnlistRules.IsOfficer || onDone == null || initialTroopSelections == null || initialShipSelections == null)
            return true;

        // Vanilla's screen calls onDone after it closes, outside the menu consequence; next tick mirrors that.
        SubModule.ExecuteActionOnNextTick(() => onDone(initialTroopSelections, initialShipSelections));
        SaSLogger.Debug($"[NavalRaid] selection screen skipped: {initialTroopSelections.TotalHealthyCount} men, {initialShipSelections.Count} ships.");
        return false;
    }
}

// SaS-FEATURE: Keep fight after the lord's won siege assault below officer tier: no troop selection screen, vanilla's preselection (strongest healthy troops of the lord's army) is confirmed | gate: IsInLordBattle && !IsOfficer | Prefix: skips the screen and calls onDone with vanilla's initial selection
[HarmonyPatch(typeof(MenuContext), nameof(MenuContext.OpenTroopSelection))]
internal class MenuContextOpenTroopSelectionPatch
{
    // Parameter names must match vanilla exactly (Harmony binds by name).
    private static bool Prefix(TroopRoster initialSelections, Action<TroopRoster> onDone)
    {
        if (!EnlistRules.IsInLordBattle || EnlistRules.IsOfficer || onDone == null || initialSelections == null
            || MobileParty.MainParty.MapEvent?.MapEventSettlement is not { CurrentSiegeState: Settlement.SiegeState.InTheLordsHall })
            return true;

        // Vanilla's screen calls onDone after it closes, outside the menu consequence; next tick mirrors that.
        SubModule.ExecuteActionOnNextTick(() => onDone(initialSelections));
        SaSLogger.Debug($"[LordsHall] selection screen skipped: {initialSelections.TotalManCount} men.");
        return false;
    }
}