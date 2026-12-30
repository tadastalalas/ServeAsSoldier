using HarmonyLib;
using ServeAsSoldier.Core;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;
// ReSharper disable UnusedType.Global
// ReSharper disable UnusedMember.Local

namespace ServeAsSoldier.Patches;

// SaS-FEATURE: The enlisted player spawns dismounted in siege battles (his gear horse; vanilla already dismounts the other troops) | gate: IsEnlisted | Prefix: must change the spawnWithHorse argument before vanilla builds the agent
[HarmonyPatch(typeof(Mission), nameof(Mission.SpawnTroop))]
internal class MissionPatch
{
    private static void Prefix(Mission __instance, IAgentOriginBase troopOrigin, ref bool spawnWithHorse)
    {
        if (EnlistRules.IsEnlisted && __instance is { IsSiegeBattle: true } && troopOrigin?.Troop == Game.Current.PlayerTroop)
            spawnWithHorse = false;
    }
}