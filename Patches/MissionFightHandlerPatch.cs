using HarmonyLib;
using SandBox.Missions.MissionLogics;
using ServeAsSoldier.Core;
using TaleWorlds.Library;
// ReSharper disable UnusedType.Global
// ReSharper disable UnusedMember.Local

namespace ServeAsSoldier.Patches;

// SaS-FEATURE: Enlisted player can always leave settlement fights (no "fight has not ended" lock) | gate: IsEnlisted | Prefix: vanilla sets canPlayerLeave=false and shows a toast inside the method, so it must be skipped
[HarmonyPatch(typeof(MissionFightHandler), nameof(MissionFightHandler.OnEndMissionRequest))]
internal class MissionFightHandlerPatch
{
    private static bool Prefix(ref bool canPlayerLeave, ref InquiryData __result)
    {
        if (!EnlistRules.IsEnlisted)
            return true;

        canPlayerLeave = true;
        __result = null;
        return false;
    }
}