using HarmonyLib;
using ServeAsSoldier.Core;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
// ReSharper disable UnusedType.Global
// ReSharper disable UnusedMember.Local

namespace ServeAsSoldier.Patches;

// SaS-FEATURE: Main party stays hidden on the map while enlisted, except during a bait run (a cavalry sortie shows only its detachment) | gate: IsEnlisted && !IsBaitRunning | Prefix: setter must be blocked before vanilla writes the value
[HarmonyPatch(typeof(MobileParty), nameof(MobileParty.IsVisible), MethodType.Setter)]
internal class MobilePartyIsVisiblePatch
{
	private static bool Prefix(MobileParty __instance, bool value) =>
		!(value && EnlistRules.IsEnlisted && __instance == MobileParty.MainParty && !EnlistRules.IsBaitRunning);
}

// SaS-FEATURE: Player works as the lord's party Scout while on that duty and no other member holds the seat (his skill, perks, XP) | gate: IsEnlisted && Duty.Scout | Postfix: replaces only vanilla's fallback to the lord
[HarmonyPatch(typeof(MobileParty), nameof(MobileParty.EffectiveScout), MethodType.Getter)]
internal class MobilePartyEffectiveScoutPatch
{
	private static void Postfix(MobileParty __instance, ref Hero __result) =>
		EnlistedPartyRole.Override(__instance, Duty.Scout, ref __result);
}

// SaS-FEATURE: Player works as the lord's party Quartermaster while on that duty and no other member holds the seat | gate: IsEnlisted && Duty.Quartermaster | Postfix: replaces only vanilla's fallback to the lord
[HarmonyPatch(typeof(MobileParty), nameof(MobileParty.EffectiveQuartermaster), MethodType.Getter)]
internal class MobilePartyEffectiveQuartermasterPatch
{
	private static void Postfix(MobileParty __instance, ref Hero __result) =>
		EnlistedPartyRole.Override(__instance, Duty.Quartermaster, ref __result);
}

// SaS-FEATURE: Player works as the lord's party Engineer while on that duty and no other member holds the seat | gate: IsEnlisted && Duty.Engineer | Postfix: replaces only vanilla's fallback to the lord
[HarmonyPatch(typeof(MobileParty), nameof(MobileParty.EffectiveEngineer), MethodType.Getter)]
internal class MobilePartyEffectiveEngineerPatch
{
	private static void Postfix(MobileParty __instance, ref Hero __result) =>
		EnlistedPartyRole.Override(__instance, Duty.Engineer, ref __result);
}

// SaS-FEATURE: Player works as the lord's party Surgeon while on that duty and no other member holds the seat | gate: IsEnlisted && Duty.Surgeon | Postfix: replaces only vanilla's fallback to the lord
[HarmonyPatch(typeof(MobileParty), nameof(MobileParty.EffectiveSurgeon), MethodType.Getter)]
internal class MobilePartyEffectiveSurgeonPatch
{
	private static void Postfix(MobileParty __instance, ref Hero __result) =>
		EnlistedPartyRole.Override(__instance, Duty.Surgeon, ref __result);
}

// SaS-FEATURE: Player works as the lord's party First Mate (War Sails) while on that duty and no other member holds the seat | gate: IsEnlisted && Duty.FirstMate | Postfix: replaces only vanilla's fallback to the lord
[HarmonyPatch(typeof(MobileParty), nameof(MobileParty.EffectiveFirstMate), MethodType.Getter)]
internal class MobilePartyEffectiveFirstMatePatch
{
	private static void Postfix(MobileParty __instance, ref Hero __result) =>
		EnlistedPartyRole.Override(__instance, Duty.FirstMate, ref __result);
}

// SaS-FEATURE: Player works as the lord's party Navigator (War Sails) while on that duty and no other member holds the seat | gate: IsEnlisted && Duty.Navigator | Postfix: replaces only vanilla's fallback to the lord
[HarmonyPatch(typeof(MobileParty), nameof(MobileParty.EffectiveNavigator), MethodType.Getter)]
internal class MobilePartyEffectiveNavigatorPatch
{
	private static void Postfix(MobileParty __instance, ref Hero __result) =>
		EnlistedPartyRole.Override(__instance, Duty.Navigator, ref __result);
}