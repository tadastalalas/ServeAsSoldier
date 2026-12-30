using System;
using System.Reflection;
using HarmonyLib;
using ServeAsSoldier.Core;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.Settlements.Locations;
using TaleWorlds.Library;
// ReSharper disable UnusedType.Global
// ReSharper disable UnusedMember.Local

namespace ServeAsSoldier.Patches;

// SaS-FEATURE: No duplicate/ghost NPCs in settlements while enlisted (player party is a hidden ghost inside the lord's party); tavern wanderers still placed | gate: IsEnlisted + !IsVisitingSettlement | Prefix: must skip vanilla's RefreshLocationOfHeroesForPlayersCurrentSettlement (places companions, player-clan lords, party leaders); only wanderers are re-placed via the private per-hero refresh
[HarmonyPatch(typeof(HeroAgentSpawnCampaignBehavior), nameof(HeroAgentSpawnCampaignBehavior.OnSettlementEntered))]
internal class HeroAgentSpawnCampaignBehaviorOnSettlementEnteredPatch
{
	private static readonly MethodInfo RefreshMethod =
		AccessTools.Method(typeof(HeroAgentSpawnCampaignBehavior), "RefreshLocationOfHeroForSettlement", [typeof(Hero), typeof(Settlement)]);

	private static readonly Action<HeroAgentSpawnCampaignBehavior, Hero, Settlement> RefreshLocationOfHeroForSettlement =
		RefreshMethod == null ? null : AccessTools.MethodDelegate<Action<HeroAgentSpawnCampaignBehavior, Hero, Settlement>>(RefreshMethod);

	// Party leaders (the enlisted lord included) stay unplaced unless the player is visiting (then vanilla places everyone): otherwise the player only enters for the arena and tournament missions.
	private static bool Prefix(HeroAgentSpawnCampaignBehavior __instance, Settlement settlement)
	{
		if (!EnlistRules.IsEnlisted || EnlistRules.IsVisitingSettlement) return true;
		if (__instance != null && settlement != null) PlaceWanderers(__instance, settlement);
		return false;
	}

	// Tavern wanderers only, and only while the player is inside this settlement's location complex.
	internal static void PlaceWanderers(HeroAgentSpawnCampaignBehavior behavior, Settlement settlement)
	{
		if (!settlement.IsTown || RefreshLocationOfHeroForSettlement == null) return;
		if (LocationComplex.Current == null || PlayerEncounter.LocationEncounter == null || settlement.LocationComplex != LocationComplex.Current) return;

		MBReadOnlyList<Hero> heroes = settlement.HeroesWithoutParty;
		for (int i = 0; i < heroes.Count; i++)
		{
			Hero h = heroes[i];
			if (h.IsWanderer) RefreshLocationOfHeroForSettlement(behavior, h, settlement);
		}
	}
}

// SaS-FEATURE: Same NPC rule after loading a save in a settlement while enlisted (vanilla OnGameLoadFinished runs the full refresh) | gate: IsEnlisted + !IsVisitingSettlement | Prefix: must skip vanilla's RefreshLocationOfHeroesForPlayersCurrentSettlement; wanderers placed as on entry
// Private method by name, checked against 1.5.7.
[HarmonyPatch(typeof(HeroAgentSpawnCampaignBehavior), "OnGameLoadFinished")]
internal class HeroAgentSpawnCampaignBehaviorOnGameLoadFinishedPatch
{
	private static bool Prefix(HeroAgentSpawnCampaignBehavior __instance)
	{
		if (!EnlistRules.IsEnlisted || EnlistRules.IsVisitingSettlement) return true;
		if (__instance != null && Settlement.CurrentSettlement is { IsUnderSiege: false } settlement)
			HeroAgentSpawnCampaignBehaviorOnSettlementEnteredPatch.PlaceWanderers(__instance, settlement);
		return false;
	}
}