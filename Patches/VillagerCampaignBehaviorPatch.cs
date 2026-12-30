using HarmonyLib;
using ServeAsSoldier.Core;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
// ReSharper disable UnusedType.Global
// ReSharper disable UnusedMember.Local

namespace ServeAsSoldier.Patches;

// SaS-FEATURE: Villager trade dialog option hidden while enlisted | gate: IsEnlisted | Postfix: vanilla condition only sets text variables used by the hidden line, result is simply overridden
[HarmonyPatch(typeof(VillagerCampaignBehavior), "village_farmer_buy_products_on_condition")]
internal class VillagerCampaignBehaviorPatch
{
    private static void Postfix(ref bool __result)
    {
        if (EnlistRules.IsEnlisted)
            __result = false;
    }
}