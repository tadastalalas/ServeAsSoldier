using System;
using System.Reflection;
using HarmonyLib;
using ServeAsSoldier.Diagnostics;
using TaleWorlds.MountAndBlade;
// ReSharper disable UnusedMember.Local
// ReSharper disable InconsistentNaming

namespace ServeAsSoldier.Patches;

// SaS-FEATURE: Naval battles below officer tier: the player cannot take any ship's helm (no ship control, no capturing enemy ships) and his ship sails under AI | gate: IsEnlisted && !IsOfficer (optional NavalDLC, TryApply) | Postfix: vanilla re-enables enemy pilot spots every tick and never disables friendly ones; vanilla UpdateController leaves the player's ship uncontrolled while his formation is player-controlled
internal static class ShipControllerMachinePatch
{
    internal static void TryApply(Harmony harmony)
    {
        // Short name: AccessTools.TypeByName falls back to the type name; replace with the full name from dnSpy.
        Type machineType = AccessTools.TypeByName("ShipControllerMachine");
        if (machineType == null)
        {
            SaSLogger.Debug("[NavalDLC] not installed, ship helm patch skipped.");
            return;
        }

        MethodBase target = AccessTools.Method(machineType, "OnTick", [typeof(float)]);
        if (target == null)
        {
            SaSLogger.Warn("[NavalDLC] ShipControllerMachine.OnTick not found, patch skipped.");
            return;
        }

        harmony.Patch(target, postfix: new HarmonyMethod(typeof(ShipControllerMachinePatch), nameof(Postfix)));
        SaSLogger.Debug("[NavalDLC] ship helm patch applied.");
    }

    // Hot path: every frame per ship.
    private static void Postfix(UsableMachine __instance)
    {
        if (!AssignPlayerRoleInTeamMissionControllerAfterStartPatch.IsCommonSoldier)
            return;
        Formation playerFormation = Agent.Main?.Formation;
        if (playerFormation != null && !playerFormation.IsAIControlled && Mission.Current is { IsDeploymentFinished: true })
            playerFormation.SetControlledByAI(true, false);
        StandingPoint pilotPoint = __instance?.PilotStandingPoint;
        if (pilotPoint == null)
            return;
        pilotPoint.IsDisabledForPlayers = true;
        Agent user = pilotPoint.UserAgent;
        if (user != null && user.IsMainAgent)
            user.StopUsingGameObject(true, Agent.StopUsingGameObjectFlags.AutoAttachAfterStoppingUsingGameObject);
    }
}