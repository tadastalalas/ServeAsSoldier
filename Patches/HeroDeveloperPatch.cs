using HarmonyLib;
using ServeAsSoldier.Core;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;
// ReSharper disable UnusedType.Global
// ReSharper disable UnusedMember.Local

namespace ServeAsSoldier.Patches;

// All three patches target HeroDeveloper.AddSkillXp (hot path: every XP grant for every hero).
// Chain while enlisted on a duty: lord rawXp × XpLordFactor (NpcMultiplier) → mirrored to player (DutyMirror) → × XpEnlistedFactor
// (EnlistedFactor; in missions DutyMirror applies it) ⇒ player nets XpLordFactor × XpEnlistedFactor of the lord's base XP (defaults 1 × 1 = vanilla).

// SaS-FEATURE: NPC skill XP factors while enlisted — lords, other clans' wanderers, player-clan wanderers (Balance.Xp*Factor, default 1 = vanilla) | gate: IsEnlisted | Prefix: rawXp must be scaled before vanilla consumes it
[HarmonyPatch(typeof(HeroDeveloper), nameof(HeroDeveloper.AddSkillXp))]
internal class HeroDeveloperAddSkillXpNpcMultiplierPatch
{
	private static void Prefix(HeroDeveloper __instance, ref float rawXp)
	{
		if (!EnlistRules.IsEnlisted)
			return;
		Hero hero = __instance?.Hero;
		if (hero == null || hero == Hero.MainHero)
			return;

		if (hero is { IsWanderer: true, CompanionOf: not null, IsLord: false })
			rawXp *= hero.CompanionOf == Clan.PlayerClan ? SubModule.Balance.XpPlayerClanWandererFactor : SubModule.Balance.XpForeignWandererFactor;
		else if (hero.IsLord)
			rawXp *= SubModule.Balance.XpLordFactor;
	}
}

// SaS-FEATURE: Player skill XP × Balance.XpEnlistedFactor (default 1 = vanilla) on the campaign map while enlisted; mission XP (battles, arena, tournaments) unscaled | gate: IsEnlisted | Prefix: rawXp must be scaled before vanilla consumes it
[HarmonyPatch(typeof(HeroDeveloper), nameof(HeroDeveloper.AddSkillXp))]
internal class HeroDeveloperAddSkillXpEnlistedFactorPatch
{
	private static void Prefix(HeroDeveloper __instance, ref float rawXp)
	{
		if (!EnlistRules.IsEnlisted || Mission.Current != null || __instance?.Hero != Hero.MainHero)
			return;
		rawXp *= SubModule.Balance.XpEnlistedFactor;
	}
}

// SaS-FEATURE: Duty XP mirroring — when the lord gains XP in the skill matching the player's duty (Strategist→Tactics, Engineer→Engineering, Quartermaster→Steward, Scout→Scouting, Surgeon→Medicine) the player gains the same rawXp | gate: IsEnlisted && duty | Postfix: needs the final rawXp after prefixes
[HarmonyPatch(typeof(HeroDeveloper), nameof(HeroDeveloper.AddSkillXp))]
internal class HeroDeveloperAddSkillXpDutyMirrorPatch
{
	private static void Postfix(HeroDeveloper __instance, SkillObject skill, float rawXp)
	{
		Hero lord = EnlistRules.Lord;
		if (lord == null || skill == null || __instance?.Hero != lord || lord.PartyBelongedTo == null)
			return;

		SkillObject dutySkill = EnlistmentState.Duty switch
		{
			Duty.Strategist => DefaultSkills.Tactics,
			Duty.Engineer => DefaultSkills.Engineering,
			Duty.Quartermaster => DefaultSkills.Steward,
			Duty.Scout => DefaultSkills.Scouting,
			Duty.Surgeon => DefaultSkills.Medicine,
			_ => null
		};
		// EnlistedFactor skips missions, so the mirror applies it there to keep the ×1 net.
		if (dutySkill == skill)
			Hero.MainHero.AddSkillXp(skill, Mission.Current != null ? rawXp * SubModule.Balance.XpEnlistedFactor : rawXp);
	}
}