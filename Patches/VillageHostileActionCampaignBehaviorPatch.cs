using HarmonyLib;
using ServeAsSoldier.Core;
using ServeAsSoldier.Diagnostics;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.GameMenus;
// ReSharper disable UnusedType.Global
// ReSharper disable UnusedMember.Local

namespace ServeAsSoldier.Patches;

// SaS-FEATURE: No vanilla raid-result menu ("The army leader called off the raid on the village." and the other results) while enlisted; the camp menu opens instead | gate: IsEnlisted | Prefix: SaS takes the player out of the lord's raid after its battle while the lord keeps raiding, which vanilla reads as an army member leaving; the init is skipped and switches to party_wait (vanilla's Continue would open army_wait)
// Private method by name, checked against 1.5.7.
[HarmonyPatch(typeof(VillageHostileActionCampaignBehavior), "village_raid_ended_leaded_by_someone_else_on_init")]
internal class VillageHostileActionCampaignBehaviorPatch
{
    private static bool Prefix()
    {
        if (!EnlistRules.IsEnlisted)
            return true;
        SaSLogger.Debug("Raid result menu skipped while enlisted; party_wait opened instead.");
        GameMenu.SwitchToMenu(EnlistmentBehavior.PartyWaitMenu);
        return false;
    }
}