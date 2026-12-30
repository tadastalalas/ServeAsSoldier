using System.Collections.Generic;
using HarmonyLib;
using Helpers;
using ServeAsSoldier.Core;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;
// ReSharper disable UnusedType.Global
// ReSharper disable UnusedMember.Local
// ReSharper disable InconsistentNaming

namespace ServeAsSoldier.Patches;

// SaS-FEATURE: Naval battles: the enlisted player shares the lord's team (no separate ally team), so NavalDLC deploys him on one of the lord's ships | gate: IsEnlisted (naval MapEvent or sea raid) | Postfix: vanilla puts a lone lord on the ally team, whose ships the player team cannot take (empty Infantry ship slot → NRE in NavalAgentsLogic.AddReservedTroopToShip)
// Two overloads: an instance one (out allyCombatant) calls this static one, which is picked by its arguments.
[HarmonyPatch(typeof(MissionCombatantsLogic), nameof(MissionCombatantsLogic.SupportsAllyTeamOnPlayerSide),
    new[] { typeof(IEnumerable<IBattleCombatant>), typeof(IBattleCombatant), typeof(bool), typeof(bool), typeof(IBattleCombatant) },
    new[] { ArgumentType.Normal, ArgumentType.Normal, ArgumentType.Normal, ArgumentType.Normal, ArgumentType.Out })]
internal class MissionCombatantsLogicPatch
{
    private static void Postfix(ref bool __result)
    {
        if (__result && Campaign.Current != null && EnlistRules.IsEnlisted && MobileParty.MainParty.MapEvent is { } battle
            && (battle.IsNavalMapEvent || MapEventHelper.IsNavalRaid(battle)))
            __result = false;
    }
}