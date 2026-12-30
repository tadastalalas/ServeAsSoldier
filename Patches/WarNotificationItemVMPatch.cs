using HarmonyLib;
using ServeAsSoldier.Core;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.MapNotificationTypes;
using TaleWorlds.CampaignSystem.ViewModelCollection.Map.MapNotificationTypes;
// ReSharper disable UnusedType.Global
// ReSharper disable UnusedMember.Local

namespace ServeAsSoldier.Patches;

// SaS-FEATURE: War popup names the serving kingdom instead of the player clan when SaS syncs diplomacy | gate: IsEnlisted && player faction in notification | Postfix: DescriptionText is set in base(data)/RefreshValues, ctor Postfix is the first point it exists
[HarmonyPatch(typeof(WarNotificationItemVM), MethodType.Constructor, typeof(WarMapNotification))]
internal class WarNotificationItemVMPatch
{
	private static void Postfix(WarNotificationItemVM __instance, WarMapNotification data)
	{
		if (__instance == null || data == null) return;
		IFaction enemy = EnlistedDiplomacyNotification.OtherFaction(data.FirstFaction, data.SecondFaction);
		if (enemy == null) return;
		__instance.DescriptionText = EnlistedDiplomacyNotification.Format(
			Texts.Ids.HasDeclaredWarOn, "ENEMY_KINGDOM", enemy);
	}
}