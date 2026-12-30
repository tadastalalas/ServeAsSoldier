using HarmonyLib;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;
// ReSharper disable UnusedType.Global
// ReSharper disable UnusedMember.Local
// ReSharper disable InconsistentNaming

namespace ServeAsSoldier.Patches;

// SaS-FEATURE: Below officer tier the player is never his team's general: vanilla names the leader of the party that started the battle, the player when his own party attacks (cavalry sortie, random events), although SaS took the general role from him (AssignPlayerRoleInTeamMissionControllerPatch) | gate: IsEnlisted && !IsOfficer | Postfix: right after vanilla's pick and before the general's formation is built around it; vanilla's own fallback takes over (strongest other hero, else none)
// Private, named by string: SetGeneralAgentOfTeam(Team team), in 1.5.7 called from OnBattleSideSpawned.
// Battle Boosts postfixes the same method (its leading-hero rule, never the player); either order ends with a general who is not the player.
[HarmonyPatch(typeof(GeneralsAndCaptainsAssignmentLogic), "SetGeneralAgentOfTeam")]
internal class GeneralsAndCaptainsAssignmentLogicSetGeneralAgentOfTeamPatch
{
    private static void Postfix(Team team)
    {
        Agent? player = team?.GeneralAgent;
        if (team == null || player == null || !player.IsPlayerTroop || team.IsPlayerGeneral || !AssignPlayerRoleInTeamMissionControllerAfterStartPatch.IsCommonSoldier)
            return;

        // Vanilla's fallback when its named general is not found: the strongest hero who is not the player.
        Agent? general = null;
        MBReadOnlyList<Agent> agents = team.ActiveAgents;
        for (int i = 0; i < agents.Count; i++)
        {
            Agent agent = agents[i];
            if (agent.IsHero && !agent.IsPlayerTroop && (general == null || agent.CharacterPowerCached > general.CharacterPowerCached))
                general = agent;
        }

        // The flags vanilla gives its own pick (none in naval battles).
        if (Mission.Current?.IsNavalBattle != true)
        {
            player.SetCanLeadFormationsRemotely(false);
            general?.SetCanLeadFormationsRemotely(true);
        }
        team.GeneralAgent = general;
    }
}

// SaS-FEATURE: Below officer tier the player fights in his own troop formation, not in the general's group: that formation's captain leads him (captain perks, Battle Boosts captain boosts) | gate: IsEnlisted && !IsOfficer | Prefix + Postfix: vanilla OnDeploymentFinished moves every player who is not the general into the general's formation as a remote formation leader (a sergeant's place); the prefix notes his formation, the postfix moves him back
// Checked against 1.5.7. Mission.OnDeploymentFinished calls the behaviors in reverse order, so mod mission behaviors run before
// this move: a Harmony postfix is the only point right after it. Immersive Battlefields picks its captains later (deployment mode ends).
[HarmonyPatch(typeof(GeneralsAndCaptainsAssignmentLogic), nameof(GeneralsAndCaptainsAssignmentLogic.OnDeploymentFinished))]
internal class GeneralsAndCaptainsAssignmentLogicOnDeploymentFinishedPatch
{
    private static void Prefix(out Formation? __state)
    {
        __state = AssignPlayerRoleInTeamMissionControllerAfterStartPatch.IsCommonSoldier ? Mission.Current?.InitialPlayerAgent?.Formation : null;
    }

    private static void Postfix(Formation? __state)
    {
        Agent? player = Mission.Current?.InitialPlayerAgent;
        Team? team = player?.Team;
        if (__state == null || player == null || team == null || !player.IsActive() || __state.Team != team)
            return;

        // Only when vanilla moved him into the general's formation, and only back into a formation that still has troops of its own.
        Formation generals = team.GetFormation(FormationClass.NumberOfRegularFormations);
        if (player.Formation != generals || __state == generals || __state.CountOfUnits == 0)
            return;

        player.SetCanLeadFormationsRemotely(false);
        player.Formation = __state;
        team.TriggerOnFormationsChanged(__state);
        team.TriggerOnFormationsChanged(generals);
        __state.QuerySystem.Expire();
        generals.QuerySystem.Expire();
    }
}
