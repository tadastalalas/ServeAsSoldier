using HarmonyLib;
using ServeAsSoldier.Core;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
// ReSharper disable UnusedType.Global
// ReSharper disable UnusedMember.Local

namespace ServeAsSoldier.Patches;

// SaS-FEATURE: No "army dispersed" menu while enlisted (player stays in party_wait with the lord) | gate: IsEnlisted | Prefix: vanilla switches game menu inside the method, so it must be skipped
[HarmonyPatch(typeof(PlayerArmyWaitBehavior), "OnArmyDispersed")]
internal class PlayerArmyWaitBehaviorPatch
{
    private static bool Prefix() => !EnlistRules.IsEnlisted;
}