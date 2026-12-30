using System.Collections.Generic;
using HarmonyLib;
using ServeAsSoldier.Core;
using TaleWorlds.CampaignSystem;
using TaleWorlds.MountAndBlade;
// ReSharper disable UnusedType.Global
// ReSharper disable UnusedMember.Local
// ReSharper disable InconsistentNaming

namespace ServeAsSoldier.Patches;

// SaS-FEATURE: Enlisted player below officer tier fights as a plain soldier (no general/sergeant role, no order UI) | gate: IsEnlisted && !IsOfficer | Postfix: vanilla AfterStart only calls Team.SetPlayerRole(isPlayerGeneral, isPlayerSergeant); we overwrite it right after (the MapEvent flag must stay vanilla or the spawn context never allocates the player)
[HarmonyPatch(typeof(AssignPlayerRoleInTeamMissionController), nameof(AssignPlayerRoleInTeamMissionController.AfterStart))]
internal class AssignPlayerRoleInTeamMissionControllerAfterStartPatch
{
    // EnlistmentState is static and outlives the campaign (custom battles).
    internal static bool IsCommonSoldier => Campaign.Current != null && EnlistRules.IsEnlisted && !EnlistRules.IsOfficer;

    private static void Postfix()
    {
        if (IsCommonSoldier)
            Mission.Current?.PlayerTeam?.SetPlayerRole(false, false);
    }
}

// SaS-FEATURE: Below officer tier the player is no sergeant candidate: no formation lock and no NavalDLC ship captaincy (base ctor, covers NavalAssignPlayerRoleInTeamMissionController) | gate: IsEnlisted && !IsOfficer | Prefix: the ctor stores the list in a readonly field, so the argument is swapped for a copy without the player; the caller's list stays untouched
[HarmonyPatch(typeof(AssignPlayerRoleInTeamMissionController), MethodType.Constructor, typeof(bool), typeof(bool), typeof(bool), typeof(List<string>))]
internal class AssignPlayerRoleInTeamMissionControllerCtorPatch
{
    private static void Prefix(ref List<string> charactersInPlayerSideByPriority)
    {
        if (charactersInPlayerSideByPriority == null || !AssignPlayerRoleInTeamMissionControllerAfterStartPatch.IsCommonSoldier)
            return;
        List<string> others = new(charactersInPlayerSideByPriority);
        others.Remove(CharacterObject.PlayerCharacter.StringId);
        charactersInPlayerSideByPriority = others;
    }
}

// SaS-FEATURE: Below officer tier the order-of-battle formation choice is ignored (the player never becomes a formation's PlayerOwner / Captain) | gate: IsEnlisted && !IsOfficer | Prefix: rewrites chosenIndex to -1 (no choice) before vanilla assigns the player as sergeant
[HarmonyPatch(typeof(AssignPlayerRoleInTeamMissionController), nameof(AssignPlayerRoleInTeamMissionController.OnPlayerChoiceMade))]
internal class AssignPlayerRoleInTeamMissionControllerOnPlayerChoiceMadePatch
{
    private static void Prefix(ref int chosenIndex)
    {
        if (AssignPlayerRoleInTeamMissionControllerAfterStartPatch.IsCommonSoldier)
            chosenIndex = -1;
    }
}