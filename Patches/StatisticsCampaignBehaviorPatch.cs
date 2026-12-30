using HarmonyLib;
using SandBox.CampaignBehaviors;
using ServeAsSoldier.Core;
// ReSharper disable UnusedType.Global
// ReSharper disable UnusedMember.Local

namespace ServeAsSoldier.Patches;

// SaS-FEATURE: "Largest army" statistic not credited to the player while enlisted (the army is the lord's) | gate: IsEnlisted | Prefix: the stat is written inside the method, so it must be skipped
[HarmonyPatch(typeof(StatisticsCampaignBehavior), "OnPartyAttachedAnotherParty")]
internal class StatisticsCampaignBehaviorPatch
{
    private static bool Prefix() => !EnlistRules.IsEnlisted;
}