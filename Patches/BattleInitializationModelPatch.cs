using HarmonyLib;
using ServeAsSoldier.Core;
using TaleWorlds.MountAndBlade.ComponentInterfaces;
// ReSharper disable UnusedType.Global
// ReSharper disable UnusedMember.Local

namespace ServeAsSoldier.Patches;

// SaS-FEATURE: No Order-of-Battle deployment for the enlisted player below officer tier (cannot pick a formation to captain; AI general deploys, battle starts at once) | gate: IsEnlisted && !IsOfficer | Postfix: base public query is the choke point for every model subclass (vanilla grants OoB to a sergeant); DeploymentMissionController.SetupTeams calls FinishDeployment() right away when it is false
[HarmonyPatch(typeof(BattleInitializationModel), nameof(BattleInitializationModel.CanPlayerSideDeployWithOrderOfBattle))]
internal class BattleInitializationModelPatch
{
    private static void Postfix(ref bool __result)
    {
        if (!__result || !EnlistRules.IsEnlisted || EnlistRules.IsOfficer) return;
        __result = false;
    }
}