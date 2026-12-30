using HarmonyLib;
using ServeAsSoldier.Core;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.MapNotificationTypes;
using TaleWorlds.CampaignSystem.ViewModelCollection.Map.MapNotificationTypes;
// ReSharper disable UnusedType.Global
// ReSharper disable UnusedMember.Local

namespace ServeAsSoldier.Patches;

// SaS-FEATURE: Peace popup names the serving kingdom instead of the player clan when SaS syncs diplomacy | gate: IsEnlisted && player faction in notification | Postfix: DescriptionText is set in base(data)/RefreshValues, ctor Postfix is the first point it exists
[HarmonyPatch(typeof(PeaceNotificationItemVM), MethodType.Constructor, typeof(PeaceMapNotification))]
internal class PeaceNotificationItemVMPatch
{
    private static void Postfix(PeaceNotificationItemVM __instance, PeaceMapNotification data)
    {
        if (__instance == null || data == null) return;
        IFaction other = EnlistedDiplomacyNotification.OtherFaction(data.FirstFaction, data.SecondFaction);
        if (other == null) return;
        __instance.DescriptionText = EnlistedDiplomacyNotification.Format(
            Texts.Ids.HasMadePeaceWith, "OTHER_KINGDOM", other);
    }
}