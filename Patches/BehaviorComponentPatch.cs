using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using ServeAsSoldier.Core;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;
using TaleWorlds.Engine;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade;
// ReSharper disable UnusedType.Global
// ReSharper disable UnusedMember.Local

namespace ServeAsSoldier.Patches;

// SaS-FEATURE: Lord calls out the orders of the enlisted soldier's formation class in the team his troops fight in (toast with his portrait, horn, war cry, class + order voices); fallen lord: that formation's captain, else the general; none for allied teams outside his army | gate: IsEnlisted && !IsOfficer | Postfix: runs after vanilla's own sergeant notice and only adds the SaS callout
[HarmonyPatch(typeof(BehaviorComponent), "InformSergeantPlayer")]
internal class BehaviorComponentInformSergeantPlayerPatch
{
	private const int CalloutDisplayMs = 4000;
	private const float OrderVoiceDelaySeconds = 0.9f;
	
	private static readonly HashSet<Type> AttackBehaviors =
	[
		typeof(BehaviorHorseArcherSkirmish), typeof(BehaviorAssaultWalls), typeof(BehaviorCharge),
		typeof(BehaviorSkirmish), typeof(BehaviorTacticalCharge)
	];

	private static readonly HashSet<Type> ChargeVoiceBehaviors =
	[
		typeof(BehaviorHorseArcherSkirmish), typeof(BehaviorAssaultWalls), typeof(BehaviorCharge),
		typeof(BehaviorSkirmish), typeof(BehaviorTacticalCharge), typeof(BehaviorDestroySiegeWeapons),
		typeof(BehaviorEliminateEnemyInsideCastle), typeof(BehaviorFlank), typeof(BehaviorMountedSkirmish),
		typeof(BehaviorScreenedSkirmish), typeof(BehaviorSparseSkirmish)
	];

	private static readonly HashSet<Type> FireVoiceBehaviors =
	[
		typeof(BehaviorFireFromInfantryCover), typeof(BehaviorShootFromSiegeTower), typeof(BehaviorShootFromCastleWalls)
	];

	private static readonly HashSet<Type> DefendVoiceBehaviors =
	[
		typeof(BehaviorDefend), typeof(BehaviorDefendCastleKeyPosition), typeof(BehaviorDefendKeyPosition)
	];

	private static void Postfix(BehaviorComponent __instance)
	{
		// Campaign check included: EnlistmentState is static and outlives the campaign (custom battles).
		if (!AssignPlayerRoleInTeamMissionControllerAfterStartPatch.IsCommonSoldier)
			return;

		Formation? formation = __instance.Formation;
		Team? team = formation?.Team;
		Mission? mission = Mission.Current;
		if (formation == null || team == null || mission == null)
			return;
		if (!(team.IsPlayerTeam || team.IsPlayerAlly) || !CommandForPlayerFormation(formation.PhysicalClass))
			return;

		Type type = __instance.GetType();
		if (type == typeof(BehaviorGeneral) || type == typeof(BehaviorProtectGeneral))
			return;

		// Only the team the lord's troops fight in: allied parties outside his army form a team of their own.
		Agent? lordAgent = FindLordAgent(mission);
		if (team != LordTroopsTeam(mission, lordAgent))
			return;

		Agent? commander = GetCommanderAgent(formation, lordAgent);
		if (commander?.Character == null)
			return;

		TextObject behaviorString = __instance.GetBehaviorString();
		if (behaviorString == null)
			return;

		string prefix = type == typeof(BehaviorHorseArcherSkirmish) ? "" : FormatClass(formation.PhysicalClass) + " ";
		MBInformationManager.AddQuickInformation(new TextObject(prefix + behaviorString.ToString().ToLower()), CalloutDisplayMs, commander.Character, null, "");

		if (AttackBehaviors.Contains(type))
		{
			//reduced from 3 sounds to avoid a series of horn blows if the AI gave orders in rapid succession
			SoundEvent.PlaySound2D(SoundEvent.GetEventIdFromString("event:/ui/mission/horns/attack"));
			WarCry();
		}
		else
		{
			SoundEvent.PlaySound2D(SoundEvent.GetEventIdFromString("event:/ui/mission/horns/move"));
		}

		SkinVoiceManager.SkinVoiceType? classVoice = formation.PhysicalClass switch
		{
			FormationClass.Infantry => SkinVoiceManager.VoiceType.Infantry,
			FormationClass.Ranged => SkinVoiceManager.VoiceType.Archers,
			FormationClass.Cavalry => SkinVoiceManager.VoiceType.Cavalry,
			FormationClass.HorseArcher => SkinVoiceManager.VoiceType.HorseArchers,
			_ => null
		};
		if (classVoice.HasValue)
			commander.MakeVoice(classVoice.Value, SkinVoiceManager.CombatVoiceNetworkPredictionType.NoPrediction);

		if (commander.State != AgentState.Active)
			return;

		// Engine calls must stay on the main thread: the order voice is queued on the application tick, not on a thread-pool timer.
		float dueTime = mission.CurrentTime + OrderVoiceDelaySeconds;
		SkinVoiceManager.SkinVoiceType orderVoice = OrderVoice(type);
		SubModule.ExecuteActionOnNextTick(() => PlayOrderVoiceWhenDue(mission, commander, orderVoice, dueTime));
	}
	
	// Re-queued every tick until due; dropped once the mission changed or the commander is no longer active.
	private static void PlayOrderVoiceWhenDue(Mission mission, Agent commander, SkinVoiceManager.SkinVoiceType voice, float dueTime)
	{
		if (Mission.Current != mission || commander.State != AgentState.Active)
			return;
		if (mission.CurrentTime < dueTime)
			SubModule.ExecuteActionOnNextTick(() => PlayOrderVoiceWhenDue(mission, commander, voice, dueTime));
		else
			commander.MakeVoice(voice, SkinVoiceManager.CombatVoiceNetworkPredictionType.NoPrediction);
	}

	private static SkinVoiceManager.SkinVoiceType OrderVoice(Type type) =>
		ChargeVoiceBehaviors.Contains(type) ? SkinVoiceManager.VoiceType.Charge
		: type == typeof(BehaviorStop) ? SkinVoiceManager.VoiceType.Stop
		: FireVoiceBehaviors.Contains(type) ? SkinVoiceManager.VoiceType.FireAtWill
		: DefendVoiceBehaviors.Contains(type) ? SkinVoiceManager.VoiceType.MpDefend
		: type == typeof(BehaviorRetreat) ? SkinVoiceManager.VoiceType.Retreat
		: SkinVoiceManager.VoiceType.Move;

	private static void WarCry()
	{
		Mission mission = Mission.Current;
		//.MainAgent is null if the player dies
		Team playerTeam = mission?.MainAgent?.Team;
		if (playerTeam == null)
			return;

		MBReadOnlyList<Agent> agents = playerTeam.IsAttacker ? mission.AttackerTeam.ActiveAgents : mission.DefenderTeam.ActiveAgents;
		for (int i = 0; i < agents.Count; i++)
		{
			Agent agent = agents[i];
			if (agent.State == AgentState.Active)
				agent.MakeVoice(SkinVoiceManager.VoiceType.Yell, SkinVoiceManager.CombatVoiceNetworkPredictionType.NoPrediction);
		}
	}

	// The lord's agent, fallen or not: AllAgents keeps a fallen agent, with his team, until it is deleted. Never Agent.Main.
	private static Agent? FindLordAgent(Mission mission)
	{
		Hero? lord = EnlistRules.Lord;
		if (lord == null)
			return null;

		MBReadOnlyList<Agent> all = mission.AllAgents;
		for (int i = 0; i < all.Count; i++)
		{
			Agent agent = all[i];
			if (agent.IsHero && agent != Agent.Main && agent.Character?.StringId == lord.StringId)
				return agent;
		}
		return null;
	}

	// Team the lord's troops fight in: his agent's, else that of any agent of the party the player fights with (EnlistRules.BattleHostParty:
	// the lord's party, or the cavalry detachment on a sortie). Vanilla puts a party that is not in the player's army on the allied team
	// (Mission.GetAgentTeam), so this is not always the player's team. No agent of it left (bodies get deleted in long battles): the
	// team vanilla's own rule gives that party. No such party in this battle (the player's own fight): the player's team.
	private static Team? LordTroopsTeam(Mission mission, Agent? lordAgent)
	{
		if (lordAgent?.Team != null)
			return lordAgent.Team;

		PartyBase? hostParty = EnlistRules.BattleHostParty;
		if (hostParty == null)
			return mission.PlayerTeam;

		MBReadOnlyList<Agent> all = mission.AllAgents;
		for (int i = 0; i < all.Count; i++)
		{
			Agent agent = all[i];
			if (agent.Team != null && ReferenceEquals(agent.Origin?.BattleCombatant, hostParty))
				return agent.Team;
		}
		return mission.PlayerAllyTeam == null || PartyBase.IsPartyUnderPlayerCommand(hostParty) || IsInSameArmyAsPlayer(hostParty.MobileParty)
			? mission.PlayerTeam
			: mission.PlayerAllyTeam;
	}

	// PartyGroupAgentOrigin.IsInSameArmyAsPlayer (1.5.7).
	private static bool IsInSameArmyAsPlayer(MobileParty? party)
	{
		Army? army = party?.Army;
		MobileParty main = MobileParty.MainParty;
		if (party == null || army == null || army != main.Army || (army.LeaderParty != party && party.AttachedTo != army.LeaderParty))
			return false;
		return army.LeaderParty == main || main.AttachedTo == army.LeaderParty;
	}

	// The lord while he is up; fallen: that formation's captain, the team's general, a hero of the team, its highest-level troop.
	// Never Agent.Main: the enlisted player must not be shown as the one shouting orders.
	private static Agent? GetCommanderAgent(Formation formation, Agent? lordAgent)
	{
		if (IsActiveOther(lordAgent))
			return lordAgent;
		if (IsActiveOther(formation.Captain))
			return formation.Captain;
		Team team = formation.Team;
		if (IsActiveOther(team.GeneralAgent))
			return team.GeneralAgent;

		Agent? strongest = null;
		MBReadOnlyList<Agent> agents = team.ActiveAgents;
		for (int i = 0; i < agents.Count; i++)
		{
			Agent agent = agents[i];
			if (agent == Agent.Main || agent.Character == null)
				continue;
			if (agent.IsHero)
				return agent;
			if (strongest == null || agent.Character.Level > strongest.Character.Level)
				strongest = agent;
		}
		return strongest;
	}

	private static bool IsActiveOther(Agent? agent) => agent != null && agent != Agent.Main && agent.State == AgentState.Active;

	private static bool CommandForPlayerFormation(FormationClass formation)
	{
		CharacterObject player = Hero.MainHero?.CharacterObject;
		if (player == null)
			return false;
		bool ranged = player.IsRanged;
		bool mounted = player.IsMounted;
		return formation switch
		{
			FormationClass.Infantry => !ranged && !mounted,
			FormationClass.Ranged => ranged && !mounted,
			FormationClass.Cavalry => !ranged && mounted,
			FormationClass.HorseArcher => ranged && mounted,
			_ => false
		};
	}

	private static string FormatClass(FormationClass primaryClass) => primaryClass switch
	{
		FormationClass.Infantry => Texts.ClassInfantry.ToString(),
		FormationClass.Ranged => Texts.ClassArchers.ToString(),
		FormationClass.Cavalry => Texts.ClassCavalry.ToString(),
		FormationClass.HorseArcher => Texts.ClassHorseArchers.ToString(),
		FormationClass.NumberOfDefaultFormations => Texts.ClassSkirmishers.ToString(),
		FormationClass.HeavyInfantry => Texts.ClassHeavyInfantry.ToString(),
		FormationClass.LightCavalry => Texts.ClassLightCavalry.ToString(),
		FormationClass.HeavyCavalry => Texts.ClassHeavyCavalry.ToString(),
		_ => ""
	};
}

// SaS-FEATURE: No "Men! <raw behavior type name>!" toast attributed to the enlisted soldier when the AI changes his formation's behavior | gate: IsEnlisted && !IsOfficer | Prefix: the toast is emitted inside the method and cannot be cancelled afterwards; vanilla is skipped only when it would fire, and the rest of its body (InformSergeantPlayer + inform timer + AI activation) is replicated
[HarmonyPatch(typeof(BehaviorComponent), "OnBehaviorActivated")]
internal class BehaviorComponentOnBehaviorActivatedPatch
{
	private static readonly MethodInfo InformSergeantPlayer = AccessTools.Method(typeof(BehaviorComponent), "InformSergeantPlayer");
	private static readonly MethodInfo OnBehaviorActivatedAux = AccessTools.Method(typeof(BehaviorComponent), "OnBehaviorActivatedAux");
	private static readonly FieldInfo LastPlayerInformTime = AccessTools.Field(typeof(BehaviorComponent), "_lastPlayerInformTime");

	private static bool Prefix(BehaviorComponent __instance)
	{
		if (!EnlistRules.IsEnlisted || EnlistRules.IsOfficer)
			return true;

		Formation formation = __instance?.Formation;
		Mission mission = Mission.Current;
		if (formation?.Team == null || mission == null || InformSergeantPlayer == null || OnBehaviorActivatedAux == null || LastPlayerInformTime == null)
			return true;

		// Bypass only when the vanilla player-attributed toast would actually fire.
		if (formation.Team.IsPlayerGeneral || formation.Team.IsPlayerSergeant || !formation.IsPlayerTroopInFormation || mission.MainAgent == null)
			return true;

		// Replicate vanilla body minus the toast.
		if (!GameNetwork.IsMultiplayer)
		{
			InformSergeantPlayer.Invoke(__instance, null); // still triggers BehaviorComponentInformSergeantPlayerPatch.Postfix
			LastPlayerInformTime.SetValue(__instance, mission.CurrentTime);
		}
		if (formation.IsAIControlled)
			OnBehaviorActivatedAux.Invoke(__instance, null);
		return false;
	}
}