using System.Collections.Generic;
using HarmonyLib;
using SandBox.Missions.MissionLogics;
using TaleWorlds.MountAndBlade;
// ReSharper disable UnusedType.Global
// ReSharper disable UnusedMember.Local
// ReSharper disable InconsistentNaming

namespace ServeAsSoldier.Patches;

// SaS-FEATURE: Below officer tier the game's automatic captain pick never makes the player a formation captain (no captain perks on its troops, no captain XP, no Battle Boosts captaincy) | gate: IsEnlisted && !IsOfficer | Postfix: without order of battle (BattleInitializationModelPatch) vanilla AssignBestCaptainsForTeam gives a formation to every hero of the player's team, the player included; this sorted candidate list is the only hook before the formations are handed out
// Protected override, named by string (nameof cannot reach it): signature (Team, ref List<Agent>), checked against 1.5.7.
// The only campaign assignment logic (SandBoxMissions); its override does not call the base method.
[HarmonyPatch(typeof(SandboxGeneralsAndCaptainsAssignmentLogic), "SortCaptainsByPriority")]
internal class SandboxGeneralsAndCaptainsAssignmentLogicPatch
{
    private static void Postfix(Team team, ref List<Agent> captains)
    {
        if (team == null || captains == null || !team.IsPlayerTeam || !AssignPlayerRoleInTeamMissionControllerAfterStartPatch.IsCommonSoldier)
            return;

        for (int i = captains.Count - 1; i >= 0; i--)
        {
            if (captains[i].IsPlayerTroop)
                captains.RemoveAt(i);
        }
    }
}
