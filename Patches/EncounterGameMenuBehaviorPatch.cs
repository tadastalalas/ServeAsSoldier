using HarmonyLib;
using ServeAsSoldier.Core;
using ServeAsSoldier.Diagnostics;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.GameMenus;
// ReSharper disable UnusedType.Global
// ReSharper disable UnusedMember.Local
// ReSharper disable InconsistentNaming

namespace ServeAsSoldier.Patches;

// SaS-FEATURE: No vanilla "Leave..." in the lord's battle menu (the player sits out only through "Wait in reserve") | gate: IsEnlisted (EnlistRules.IsInLordBattle) | Postfix: only the result is overridden; vanilla hides it for army members only, so this is needed when SaS joins the lord's side without an army (lord detached from another lord's army)
[HarmonyPatch(typeof(EncounterGameMenuBehavior), "game_menu_encounter_leave_on_condition")]
internal class EncounterGameMenuBehaviorEncounterLeaveOnConditionPatch
{
    private static void Postfix(ref bool __result)
    {
        if (EnlistRules.IsInLordBattle)
            __result = false;
    }
}

// SaS-FEATURE: No crash back on the map after the town arena (train with the troops / train the recruits): vanilla's town_outside opens with no encounter settlement → party_wait instead | gate: IsEnlisted && EncounterSettlement == null | Prefix: vanilla dereferences PlayerEncounter.EncounterSettlement on its first line, so it must be skipped; otherwise vanilla runs untouched
[HarmonyPatch(typeof(EncounterGameMenuBehavior), "game_menu_town_outside_on_init")]
internal class EncounterGameMenuBehaviorTownOutsideOnInitPatch
{
    private static bool Prefix(MenuCallbackArgs args)
    {
        if (!EnlistRules.IsEnlisted || PlayerEncounter.EncounterSettlement != null)
            return true;
        SaSLogger.Debug("town_outside opened with no encounter settlement while enlisted; switched to party_wait.");
        GameMenu.SwitchToMenu(EnlistmentBehavior.PartyWaitMenu);
        return false;
    }
}