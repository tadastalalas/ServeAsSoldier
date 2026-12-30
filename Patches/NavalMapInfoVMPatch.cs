using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using ServeAsSoldier.Core;
using ServeAsSoldier.Diagnostics;
using TaleWorlds.CampaignSystem.Naval;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.ViewModelCollection.Map.MapBar;
using TaleWorlds.Core;
using TaleWorlds.Core.ViewModelCollection.Information;
using TaleWorlds.Library;
// ReSharper disable UnusedMember.Local
// ReSharper disable InconsistentNaming
namespace ServeAsSoldier.Patches;

// SaS-FEATURE: The naval map bar shows the lord's fleet condition | gate: IsEnlisted (optional NavalDLC, TryApply) | Postfix + Prefix: ship health item and its tooltip read the lord's ships instead of the main party's
// NavalMapInfoVM checked against 1.5.7.
internal static class NavalMapInfoVMPatch
{
    // Vanilla NavalMapInfoVM warning threshold (fleet condition below 20%), mirrored.
    private const float LowFleetConditionPercent = 20f;

    private static FieldInfo? _shipHealthInfo;
    private static FieldInfo? _invalidShipHealthText;
    private static FieldInfo? _shipHealthPercentageComparer;

    internal static void TryApply(Harmony harmony)
    {
        Type vmType = AccessTools.TypeByName("NavalDLC.ViewModelCollection.Map.MapBar.NavalMapInfoVM");
        if (vmType == null)
        {
            SaSLogger.Debug("[NavalDLC] not installed, naval map bar patch skipped.");
            return;
        }
        _shipHealthInfo = AccessTools.Field(vmType, "_shipHealthInfo");
        _invalidShipHealthText = AccessTools.Field(vmType, "_invalidShipHealthText");
        _shipHealthPercentageComparer = AccessTools.Field(vmType, "_shipHealthPercentageComparer");
        MethodBase update = AccessTools.Method(vmType, "UpdatePlayerInfo");
        MethodBase tooltip = AccessTools.Method(vmType, "GetShipTooltip");
        if (_shipHealthInfo == null || _invalidShipHealthText == null || update == null || tooltip == null)
        {
            SaSLogger.Warn("[NavalDLC] NavalMapInfoVM members not found, naval map bar patch skipped.");
            return;
        }
        harmony.Patch(update, postfix: new HarmonyMethod(typeof(NavalMapInfoVMPatch), nameof(UpdatePlayerInfoPostfix)));
        harmony.Patch(tooltip, prefix: new HarmonyMethod(typeof(NavalMapInfoVMPatch), nameof(GetShipTooltipPrefix)));
        SaSLogger.Debug("[NavalDLC] naval map bar patch applied.");
    }

    private static MBReadOnlyList<Ship>? LordShips => EnlistRules.IsEnlisted ? EnlistRules.LordParty?.Ships : null;

    // Mirror of NavalDLC NavalUIHelper.GetHealthPercent (NavalDLC is optional, not referenced).
    private static float HealthPercent(Ship ship) =>
        ship.MaxHitPoints == 0f ? 0f : ship.HitPoints / ship.MaxHitPoints * 100f;

    private static float AverageHealthPercent(MBReadOnlyList<Ship> ships)
    {
        float sum = 0f;
        for (int i = 0; i < ships.Count; i++)
            sum += HealthPercent(ships[i]);
        return sum / ships.Count;
    }

    private static string PercentText(float percent) =>
        GameTexts.FindText("str_NUMBER_percent").SetTextVariable("NUMBER", MathF.Ceiling(percent).ToString()).ToString();

    private static void UpdatePlayerInfoPostfix(MapInfoVM __instance)
    {
        if (!EnlistRules.IsEnlisted)
            return;
        try
        {
            if (_shipHealthInfo!.GetValue(__instance) is not MapInfoItemVM item)
                return;
            MBReadOnlyList<Ship>? ships = LordShips;
            if (ships == null || ships.Count == 0)
            {
                item.HasWarning = false;
                item.Value = (string)_invalidShipHealthText!.GetValue(__instance);
                return;
            }
            float average = AverageHealthPercent(ships);
            item.HasWarning = average < LowFleetConditionPercent;
            item.Value = PercentText(average);
        }
        catch (Exception ex)
        {
            SaSLogger.Error("NavalMapInfoVMPatch.UpdatePlayerInfoPostfix failed.", ex);
        }
    }

    private static bool GetShipTooltipPrefix(MapInfoVM __instance, ref List<TooltipProperty> __result)
    {
        if (!EnlistRules.IsEnlisted)
            return true;
        MBReadOnlyList<Ship>? ships = LordShips;
        if (ships == null || ships.Count == 0)
        {
            __result = new List<TooltipProperty> { new("", Texts.VanillaNoShips.ToString(), 0) };
            return false;
        }
        List<TooltipProperty> list = new()
        {
            new TooltipProperty(Texts.VanillaFleetCondition.ToString(), PercentText(AverageHealthPercent(ships)), 0, false, TooltipProperty.TooltipPropertyFlags.Title)
        };
        List<Ship> sorted = new(ships);
        if (_shipHealthPercentageComparer?.GetValue(__instance) is IComparer<Ship> comparer)
            sorted.Sort(comparer);
        for (int i = 0; i < sorted.Count; i++)
            list.Add(new TooltipProperty(sorted[i].Name.ToString(), PercentText(HealthPercent(sorted[i])), 0));
        __result = list;
        return false;
    }
}
