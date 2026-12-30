using HarmonyLib;
using SandBox.CampaignBehaviors;
using ServeAsSoldier.Core;
// ReSharper disable UnusedType.Global
// ReSharper disable UnusedMember.Local

namespace ServeAsSoldier.Patches;

// SaS-FEATURE: No "<party> has left <army>." chat line while enlisted (SaS's temporary battle army, the lord's army) | gate: IsEnlisted | Prefix: the line is written inside this one listener; its only other work, the main party's food check, does not matter while the lord feeds the soldier
// Private method by name, checked against 1.5.7.
[HarmonyPatch(typeof(DefaultNotificationsCampaignBehavior), "OnPartyRemovedFromArmy")]
internal class DefaultNotificationsCampaignBehaviorPatch
{
    private static bool Prefix() => !EnlistRules.IsEnlisted;
}

// SaS-FEATURE: No "<party> has enlisted in <army>." chat line while enlisted (the player joining SaS's temporary battle army, parties joining the lord's army) | gate: IsEnlisted | Prefix: the line is this listener's only work
// Private method by name, checked against 1.5.7.
[HarmonyPatch(typeof(DefaultNotificationsCampaignBehavior), "OnPartyJoinedArmy")]
internal class DefaultNotificationsCampaignBehaviorJoinedArmyPatch
{
    private static bool Prefix() => !EnlistRules.IsEnlisted;
}