using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using ServeAsSoldier.Core;
using ServeAsSoldier.Diagnostics;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;
// ReSharper disable UnusedMember.Local
// ReSharper disable InconsistentNaming

namespace ServeAsSoldier.Patches;

// SaS-FEATURE: Naval battles and sea raids: the player's companions board the player's ship; the lord's troops fill what is left of its crew | gate: IsEnlisted (optional NavalDLC, TryApply) | Postfix: vanilla reserves only the player on his ship, then AssignTroops spreads everyone else over all ships by fill ratio
internal static class NavalAgentsLogicPatch
{
    private const string MissionShipTypeName = "NavalDLC.Missions.Objects.MissionShip";
    private const string LogicTypeName = "NavalDLC.Missions.MissionLogics.NavalAgentsLogic";
    
    private static MethodInfo _addReservedTroopToShip;
    private static MethodInfo _getTeamTroopOrigins;

    internal static void TryApply(Harmony harmony)
    {
        Type logicType = AccessTools.TypeByName(LogicTypeName);
        Type shipType = AccessTools.TypeByName(MissionShipTypeName);
        if (logicType == null || shipType == null)
        {
            SaSLogger.Debug("[NavalDLC] not installed, companion boarding patch skipped.");
            return;
        }

        _addReservedTroopToShip = AccessTools.Method(logicType, "AddReservedTroopToShip", [typeof(IAgentOriginBase), shipType]);
        _getTeamTroopOrigins = AccessTools.Method(logicType, "GetTeamTroopOrigins", [typeof(TeamSideEnum)]);
        if (_addReservedTroopToShip == null || _getTeamTroopOrigins == null)
        {
            SaSLogger.Warn("[NavalDLC] NavalAgentsLogic.AddReservedTroopToShip / GetTeamTroopOrigins not found, patch skipped.");
            return;
        }

        harmony.Patch(_addReservedTroopToShip, postfix: new HarmonyMethod(typeof(NavalAgentsLogicPatch), nameof(Postfix)));
        SaSLogger.Debug("[NavalDLC] companion boarding patch applied.");
    }

    // __args: [0] troop origin, [1] ship. Companion calls re-enter here and return at the player check.
    private static void Postfix(object __instance, object[] __args)
    {
        if (!EnlistRules.IsEnlisted || __instance == null || __args == null || __args.Length < 2)
            return;
        object ship = __args[1];
        if (ship == null || __args[0] is not IAgentOriginBase { Troop.IsPlayerCharacter: true })
            return;

        // The player is always on the PlayerTeam side (vanilla AllocateAndDeployInitialTroopsOfPlayerTeam).
        if (_getTeamTroopOrigins.Invoke(__instance, [TeamSideEnum.PlayerTeam]) is not IEnumerable<IAgentOriginBase> origins)
            return;

        // Copy first: reserving must not run while the team's origin collection is enumerated.
        List<IAgentOriginBase> companions = [];
        foreach (IAgentOriginBase origin in origins)
            if (IsMainPartyCompanion(origin))
                companions.Add(origin);

        for (int i = 0; i < companions.Count; i++)
            _addReservedTroopToShip.Invoke(__instance, [companions[i], ship]);

        if (companions.Count > 0)
            SaSLogger.Debug($"[Naval] {companions.Count} companion(s) reserved on the player's ship.");
    }

    private static bool IsMainPartyCompanion(IAgentOriginBase origin) =>
        origin?.Troop is CharacterObject { IsPlayerCharacter: false, HeroObject: { } hero } && hero.PartyBelongedTo == MobileParty.MainParty;
}