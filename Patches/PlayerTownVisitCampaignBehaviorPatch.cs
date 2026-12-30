using HarmonyLib;
using ServeAsSoldier.Core;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.GameMenus;
// ReSharper disable UnusedType.Global
// ReSharper disable UnusedMember.Local
// ReSharper disable InconsistentNaming

namespace ServeAsSoldier.Patches;

// Fragile: string-named private condition methods, re-verify against dnSpy on every game update.
// Checked against 1.5.7. "Leave" at sea belongs to the Naval DLC; what is hidden by option id instead lives in GameMenuOptionPatch.

// SaS-FEATURE: No vanilla "Leave" on town / castle / village menus while enlisted (SaS "Return to camp" goes straight back to party_wait) | gate: IsEnlisted | Postfix: condition result forced false
[HarmonyPatch(typeof(PlayerTownVisitCampaignBehavior), "game_menu_town_leave_on_condition")]
internal class PlayerTownVisitCampaignBehaviorTownTownLeaveOnConditionPatch
{
    private static void Postfix(ref bool __result) => __result &= !EnlistRules.IsEnlisted;
}

// SaS-FEATURE: No "Wait here for some time" in towns / castles / villages while enlisted (time runs with the lord, not the settlement) | gate: IsEnlisted | Postfix: condition result forced false
[HarmonyPatch(typeof(PlayerTownVisitCampaignBehavior), "game_menu_wait_here_on_condition")]
internal class PlayerTownVisitCampaignBehaviorWaitHereOnConditionPatch
{
    private static void Postfix(ref bool __result) => __result &= !EnlistRules.IsEnlisted;
}

// SaS-FEATURE: No vanilla "Return to Army" on settlement menus while enlisted (the lord's army is SaS-managed; vanilla would open army_wait_at_settlement) | gate: IsEnlisted | Postfix: condition result forced false
[HarmonyPatch(typeof(PlayerTownVisitCampaignBehavior), "game_menu_return_to_army_on_condition")]
internal class PlayerTownVisitCampaignBehaviorReturnToArmyOnConditionPatch
{
    private static void Postfix(ref bool __result) => __result &= !EnlistRules.IsEnlisted;
}

// SaS-FEATURE: No "Set Sail" from a village or a castle while enlisted | gate: IsEnlisted | Postfix: condition result forced false
[HarmonyPatch(typeof(PlayerTownVisitCampaignBehavior), "game_menu_set_sail_leave_on_condition")]   // villages and castles
internal class PlayerTownVisitCampaignBehaviorVillageSetSailLeaveOnConditionPatch
{
    private static void Postfix(ref bool __result) => __result &= !EnlistRules.IsEnlisted;
}


// SaS-FEATURE: No village "Disembark" while enlisted | gate: IsEnlisted | Postfix: condition result forced false
[HarmonyPatch(typeof(PlayerTownVisitCampaignBehavior), "game_menu_village_disembark_on_condition")]
internal class PlayerTownVisitCampaignBehaviorVillageDisembarkOnConditionPatch
{
    private static void Postfix(ref bool __result) => __result &= !EnlistRules.IsEnlisted;
}

// SaS-FEATURE: Town "Recruit troops" greyed out below officer tier while enlisted ("Needs tier N.") | gate: IsEnlisted && !IsOfficer | Postfix: disables the shown option, vanilla access checks kept
[HarmonyPatch(typeof(PlayerTownVisitCampaignBehavior), "game_menu_town_recruit_troops_on_condition")]
internal class PlayerTownVisitCampaignBehaviorTownRecruitTroopsOnConditionPatch
{
    private static void Postfix(MenuCallbackArgs args, bool __result) => DisableBelowOfficer(args, __result);

    internal static void DisableBelowOfficer(MenuCallbackArgs? args, bool shown)
    {
        if (args == null || !shown || !EnlistRules.IsEnlisted || EnlistRules.IsOfficer)
            return;
        args.IsEnabled = false;
        args.Tooltip = EnlistmentBehavior.NeedsTier(EnlistRules.OfficerTier);
    }
}

// SaS-FEATURE: Village "Recruit troops" greyed out below officer tier while enlisted ("Needs tier N.") | gate: IsEnlisted && !IsOfficer | Postfix: disables the shown option, vanilla access checks kept
[HarmonyPatch(typeof(PlayerTownVisitCampaignBehavior), "game_menu_recruit_volunteers_on_condition")]
internal class PlayerTownVisitCampaignBehaviorRecruitVolunteersOnConditionPatch
{
    private static void Postfix(MenuCallbackArgs args, bool __result) =>
        PlayerTownVisitCampaignBehaviorTownRecruitTroopsOnConditionPatch.DisableBelowOfficer(args, __result);
}