using System.Collections.Generic;
using HarmonyLib;
using SandBox.Tournaments.MissionLogics;
using ServeAsSoldier.Core;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
// ReSharper disable UnusedType.Global
// ReSharper disable UnusedMember.Local
// ReSharper disable InconsistentNaming

namespace ServeAsSoldier.Patches;

// SaS-FEATURE: Tournament weapon sets resolve from the lord's settlement when the enlisted player has no PlayerEncounter (vanilla NREs on PlayerEncounter.EncounterSettlement) | gate: IsEnlisted && EncounterSettlement == null | Prefix: vanilla dereferences EncounterSettlement on its first line, so it must be skipped; otherwise vanilla runs untouched
[HarmonyPatch(typeof(TournamentFightMissionController), "GetTeamWeaponEquipmentList")]
internal class TournamentFightMissionControllerPatch
{
	private static bool Prefix(int teamSize, ref List<Equipment> __result,
		CharacterObject ____defaultWeaponTemplatesIdTeamSizeOne,
		CharacterObject ____defaultWeaponTemplatesIdTeamSizeTwo,
		CharacterObject ____defaultWeaponTemplatesIdTeamSizeFour)
	{
		if (!EnlistRules.IsEnlisted || PlayerEncounter.EncounterSettlement != null) return true;

		Settlement settlement = EnlistRules.Lord.CurrentSettlement ?? Settlement.CurrentSettlement;
		CultureObject culture = settlement?.Culture;
		if (culture == null) return true;

		MBReadOnlyList<CharacterObject> templates = teamSize switch
		{
			4 => culture.TournamentTeamTemplatesForFourParticipant,
			2 => culture.TournamentTeamTemplatesForTwoParticipant,
			_ => culture.TournamentTeamTemplatesForOneParticipant
		};
		CharacterObject template = templates is { Count: > 0 }
			? templates[MBRandom.RandomInt(templates.Count)]
			: teamSize switch
			{
				4 => ____defaultWeaponTemplatesIdTeamSizeFour,
				2 => ____defaultWeaponTemplatesIdTeamSizeTwo,
				_ => ____defaultWeaponTemplatesIdTeamSizeOne
			};
		if (template == null) return true;

		List<Equipment> list = [];
		foreach (Equipment source in template.BattleEquipments)
		{
			Equipment equipment = new();
			equipment.FillFrom(source, true);
			list.Add(equipment);
		}
		__result = list;
		return false;
	}
}