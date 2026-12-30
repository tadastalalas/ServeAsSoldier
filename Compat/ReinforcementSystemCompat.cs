using System;
using System.Reflection;
using HarmonyLib;
using ServeAsSoldier.Core;
using ServeAsSoldier.Diagnostics;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.MountAndBlade;

namespace ServeAsSoldier.Compat;

// SaS-FEATURE: Reinforcement System fix — its "Join in progress" is off in the enlisted player's battles, so the bandit ambush on a Procedural Scenes map no longer crashes | gate: IsEnlisted (optional Reinforcement System, TryApply) | Postfix: the ambush joins the player through PlayerEncounter.JoinBattle (IsJoinedBattle), so RS took it for a late arrival: it moved the other teams of his side up the spawn path and shifted formations sideways after vanilla planned the deployment zone (NRE in DefaultTeamDeploymentPlan.GetPathDeploymentBoundaryIntersection when the zone centre has no navmesh)
internal static class ReinforcementSystemCompat
{
    private const string JoinInProgressTypeName = "Reinforcement_System.RS_JoinInProgress";
    private const string EarlyStartMethodName = "EarlyStart";
    // Without it RS_JoinInProgress neither replans nor shifts teams (AfterStart) nor fast-forwards the start (OnAfterDeploymentFinished).
    private const string AllyTeamFieldName = "allyTeam";

    private static FieldInfo? _allyTeamField;

    internal static void TryApply(Harmony harmony)
    {
        Type? joinType = AccessTools.TypeByName(JoinInProgressTypeName);
        if (joinType == null)
        {
            SaSLogger.Debug("[Reinforcement System] not installed, compat patch skipped.");
            return;
        }

        MethodInfo? target = AccessTools.DeclaredMethod(joinType, EarlyStartMethodName, Type.EmptyTypes);
        FieldInfo? allyTeamField = AccessTools.DeclaredField(joinType, AllyTeamFieldName);
        if (target == null || allyTeamField?.FieldType != typeof(Team))
        {
            SaSLogger.Warn($"[Reinforcement System] {JoinInProgressTypeName}.{EarlyStartMethodName}() or its Team field '{AllyTeamFieldName}' not found, compat patch skipped.");
            return;
        }

        _allyTeamField = allyTeamField;
        harmony.Patch(target, postfix: new HarmonyMethod(typeof(ReinforcementSystemCompat), nameof(Postfix)));
        SaSLogger.Debug("[Reinforcement System] compat patch applied.");
    }

    // Once per battle mission, before RS_JoinInProgress.AfterStart.
    private static void Postfix(object __instance)
    {
        if (!EnlistRules.IsEnlisted || _allyTeamField?.GetValue(__instance) is not Team)
            return;
        _allyTeamField.SetValue(__instance, null);
        SaSLogger.Debug($"[Reinforcement System] Join in progress turned off for the enlisted player's battle "
            + $"(joined battle: {PlayerEncounter.Current?.IsJoinedBattle}, player sergeant: {Mission.Current?.PlayerTeam?.IsPlayerSergeant}).");
    }
}
