using System.Collections.Generic;
using HarmonyLib;
using ServeAsSoldier.Behaviors;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.ViewModelCollection;
using TaleWorlds.Core.ViewModelCollection.Information;
// ReSharper disable UnusedType.Global
// ReSharper disable UnusedMember.Local
// ReSharper disable InconsistentNaming

namespace ServeAsSoldier.Patches;

// SaS-FEATURE: Character-screen perk tooltip lists the extra SaS effect of 12 vanilla perks | gate: always | Postfix: vanilla builds the tooltip from PrimaryDescription / SecondaryDescription, never from the Description ServeAsSoldierPerks extends
[HarmonyPatch(typeof(CampaignUIHelper), nameof(CampaignUIHelper.GetPerkEffectText), typeof(PerkObject), typeof(bool))]
internal class CampaignUIHelperPatch
{
    // Vanilla ends with "active" (selected perks only) and the required level; the SaS line and a blank row go in before them, like its role blocks.
    private static void Postfix(PerkObject perk, bool isActive, List<TooltipProperty> __result)
    {
        if (perk == null || __result == null || ServeAsSoldierPerks.TooltipEffect(perk) is not { } effect)
            return;
        int index = __result.Count - (isActive ? 2 : 1);
        if (index < 1)
            return;
        __result.Insert(index, new TooltipProperty("", effect, 0, false, TooltipProperty.TooltipPropertyFlags.None));
        __result.Insert(index + 1, new TooltipProperty("", "", 0, false, TooltipProperty.TooltipPropertyFlags.None));
    }
}