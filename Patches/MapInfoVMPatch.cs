using System;
using System.Collections.Generic;
using HarmonyLib;
using ServeAsSoldier.Core;
using ServeAsSoldier.Diagnostics;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.ViewModelCollection;
using TaleWorlds.CampaignSystem.ViewModelCollection.Map.MapBar;
using TaleWorlds.Core;
using TaleWorlds.Core.ViewModelCollection.Information;
// ReSharper disable UnusedType.Global
// ReSharper disable UnusedMember.Local
// ReSharper disable InconsistentNaming
namespace ServeAsSoldier.Patches;

// SaS-FEATURE: The map bar shows the lord's food and the speed of the party the player travels in | gate: IsEnlisted | Postfix: overwrites the food and speed items after vanilla filled them from the main party
// Morale and view distance follow on their own (MobilePartyLordStatsPatch). Checked against 1.5.7; NavalMapInfoVM calls base, so the naval bar is covered too.
[HarmonyPatch(typeof(MapInfoVM), "UpdatePlayerInfo")]
internal class MapInfoVMUpdatePlayerInfoPatch
{
    private static readonly AccessTools.FieldRef<MapInfoVM, MapInfoItemVM> FoodInfo = AccessTools.FieldRefAccess<MapInfoVM, MapInfoItemVM>("_foodInfo");
    private static readonly AccessTools.FieldRef<MapInfoVM, MapInfoItemVM> SpeedInfo = AccessTools.FieldRefAccess<MapInfoVM, MapInfoItemVM>("_speedInfo");

    private static void Postfix(MapInfoVM __instance, bool updateForced)
    {
        if (!EnlistRules.IsEnlisted)
            return;
        try
        {
            if (EnlistRules.LordParty is { } lord)
            {
                MapInfoItemVM food = FoodInfo(__instance);
                food.HasWarning = lord.GetNumDaysForFoodToLast() < 1;
                food.IntValue = (int)(lord.Food > 0f ? lord.Food : 0f);
                food.Value = food.IntValue.ToString();
            }
            if (EnlistRules.HostParty is { } host)
            {
                MobileParty mover = host.Army?.LeaderParty ?? host;
                float speed = mover.IsActive && mover.CurrentNavigationFace.IsValid() ? mover.Speed : 0f;
                MapInfoItemVM speedInfo = SpeedInfo(__instance);
                if (speedInfo.FloatValue != speed || updateForced)
                {
                    speedInfo.FloatValue = speed;
                    speedInfo.Value = CampaignUIHelper.FloatToString(speed);
                }
            }
        }
        catch (Exception ex)
        {
            SaSLogger.Error("MapInfoVMUpdatePlayerInfoPatch failed.", ex);
        }
    }
}

// SaS-FEATURE: The map bar shows the lord's food | gate: IsEnlisted | Prefix: the food tooltip explains the lord's food (his stores, his daily use incl. the player's men)
[HarmonyPatch(typeof(CampaignUIHelper), nameof(CampaignUIHelper.GetPartyFoodTooltip))]
internal class CampaignUIHelperGetPartyFoodTooltipPatch
{
    private static void Prefix(ref MobileParty mainParty)
    {
        if (EnlistRules.IsEnlisted && mainParty == MobileParty.MainParty && EnlistRules.LordParty is { } lord)
            mainParty = lord;
    }
}

// SaS-FEATURE: The map bar shows the speed of the party the player travels in | gate: IsEnlisted | Prefix: the speed tooltip explains the host party's (or its army's) speed
[HarmonyPatch(typeof(CampaignUIHelper), nameof(CampaignUIHelper.GetPartySpeedTooltip))]
internal class CampaignUIHelperGetPartySpeedTooltipPatch
{
    private static bool Prefix(bool considerArmySpeed, ref List<TooltipProperty> __result)
    {
        if (!EnlistRules.IsEnlisted || EnlistRules.HostParty is not { } host || Hero.MainHero.IsPrisoner)
            return true;
        Game.Current.EventManager.TriggerEvent(new PlayerInspectedPartySpeedEvent());
        MobileParty party = considerArmySpeed ? host.Army?.LeaderParty ?? host : host;
        ExplainedNumber speed = party.SpeedExplained;
        __result = CampaignUIHelper.GetTooltipForAccumulatingPropertyWithResult(Texts.VanillaPartySpeed.ToString(), speed.ResultNumber, ref speed);
        return false;
    }
}
