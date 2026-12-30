using System;
using System.Reflection;
using HarmonyLib;
using ServeAsSoldier.Core;
using ServeAsSoldier.Diagnostics;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Naval;
using TaleWorlds.Library;
// ReSharper disable UnusedMember.Local

namespace ServeAsSoldier.Patches;

// SaS-FEATURE: Naval battle crash fix — enlisted player with no ships is placed on one of the lord's ships | gate: IsEnlisted (optional NavalDLC, TryApply) | Prefix: vanilla MinBy throws on an empty ship list, so it must be skipped only in that case
internal static class NavalDLCShipDeploymentModelPatch
{
	internal static void TryApply(Harmony harmony)
	{
		Type modelType = AccessTools.TypeByName("NavalDLC.GameComponents.NavalDLCShipDeploymentModel");
		if (modelType == null)
		{
			SaSLogger.Debug("[NavalDLC] not installed, ship deployment patch skipped.");
			return;
		}

		MethodBase target = AccessTools.Method(modelType, "GetSuitablePlayerShip");
		if (target == null)
		{
			SaSLogger.Warn("[NavalDLC] NavalDLCShipDeploymentModel.GetSuitablePlayerShip not found, patch skipped.");
			return;
		}

		harmony.Patch(target, prefix: new HarmonyMethod(typeof(NavalDLCShipDeploymentModelPatch), nameof(Prefix)));
		SaSLogger.Debug("[NavalDLC] ship deployment patch applied.");
	}

	// Parameter names must match vanilla exactly (Harmony binds by name).
	private static bool Prefix(MapEventParty playerMapEventParty, MBList<MapEventParty> playerTeamMapEventParties, ref Ship __result)
	{
		if (!EnlistRules.IsEnlisted || playerMapEventParty == null || playerTeamMapEventParties == null)
			return true;

		// Vanilla handles both of these without throwing.
		if (playerMapEventParty.Ships.Count > 0 || TeamHasShips(playerTeamMapEventParties))
			return true;

		MBReadOnlyList<Ship> lordShips = EnlistRules.LordParty?.Party.Ships;
		if (lordShips == null || lordShips.Count == 0)
			return true;

		int teamTroopCount = 0;
		for (int i = 0; i < playerTeamMapEventParties.Count; i++)
			teamTroopCount += playerTeamMapEventParties[i].Party.NumberOfHealthyMembers;

		// Mirror vanilla's allied-ships branch: weakest crewable ship, else smallest skeleton crew.
		Ship weakestCrewable = null;
		Ship smallestCrew = null;
		for (int i = 0; i < lordShips.Count; i++)
		{
			Ship ship = lordShips[i];
			if (ship.SkeletalCrewCapacity <= teamTroopCount && (weakestCrewable == null || ship.GetCombatFactor() < weakestCrewable.GetCombatFactor()))
				weakestCrewable = ship;
			if (smallestCrew == null || ship.SkeletalCrewCapacity < smallestCrew.SkeletalCrewCapacity)
				smallestCrew = ship;
		}

		__result = weakestCrewable ?? smallestCrew;
		return false;
	}

	private static bool TeamHasShips(MBList<MapEventParty> parties)
	{
		for (int i = 0; i < parties.Count; i++)
			if (parties[i].Ships.Count > 0)
				return true;
		return false;
	}
}