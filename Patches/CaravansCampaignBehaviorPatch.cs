using HarmonyLib;
using ServeAsSoldier.Core;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
// ReSharper disable UnusedType.Global
// ReSharper disable UnusedMember.Local

namespace ServeAsSoldier.Patches;

// SaS-FEATURE: Caravan trade dialog option hidden while enlisted | gate: IsEnlisted | Postfix: vanilla condition is side-effect free, result is simply overridden
[HarmonyPatch(typeof(CaravansCampaignBehavior), "caravan_buy_products_on_condition")]
internal class CaravansCampaignBehaviorPatch
{
    private static void Postfix(ref bool __result)
    {
        if (EnlistRules.IsEnlisted)
            __result = false;
    }
}