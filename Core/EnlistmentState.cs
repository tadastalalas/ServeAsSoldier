using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;

namespace ServeAsSoldier.Core;

// Storage only. Gates go through EnlistRules. Every per-service field must be cleared in Reset(), every persistent one also in ResetCampaign().
internal static class EnlistmentState
{
	internal static Hero? Lord;
	internal static CampaignTime EnlistTime;
	// End of the current term: the retirement offer comes on the first daily tick after it (EnlistRules.IsTermServed).
	internal static CampaignTime TermEndTime;
	// "Let me think on it" on the retirement offer: the offer waits until this time; the term stays served meanwhile (EnlistRules.IsRetirementOfferDue). Saved.
	internal static CampaignTime RetirementAskTime;
	// Last siege assault won by the lord's side; EnlistRules.IsEventAllowed holds random events for Balance.EventSiegeQuietHours after it.
	internal static CampaignTime SiegeWonTime;
	// Last "Train with the troops" start; the option waits Balance.ArenaTrainingCooldownDays after it. Saved.
	internal static CampaignTime LastTrainingTime;
	internal static int Tier;
	internal static int Xp;
	internal static int DailyWage;
	// Negotiated raise for the current term, percent of the tier's base wage (EnlistmentBehavior.WageRaise); 0 = standard pay. Saved.
	internal static int WageRaisePercent;
	// Days in a row without the soldier's wage (EnlistmentBehavior.SettleWageDay); EnlistRules.IsUnpaidLeaveOpen. Saved.
	internal static int UnpaidDays;
	// Kill pay (EnlistmentBehavior.Wages.cs): this battle's kills / gold, then the won amount waiting to be handed over. Saved.
	internal static int BattleKills;
	internal static int BattleKillGold;
	internal static int KillPayKills;
	internal static int KillPayGold;
	// Battle reputation (EnlistmentBehavior.Reputation.cs), counted by SoldierMission in the lord's battle, granted once in OnBattleEnded: the player's own
	// counting kills, the lord reputation they earned so far (every second one, tier bonus), enemy lords he killed, his companions' and troops' counting kills,
	// and whether he took the field. Saved.
	internal static int BattleRepKills;
	internal static int BattleOwnKillRep;
	internal static int BattleHeroKills;
	internal static int BattleTeamKills;
	internal static bool BattleFought;
	// Lord reputation gained with the served lord, not yet turned into vanilla relation (every Balance.RelationCarryStep = +RelationCarryGain). Saved.
	internal static int RelationCarry;
	// Desertions the lord caught and pardoned this service (EnlistmentBehavior.Desertion.cs); the next catch is never pardoned. Saved.
	internal static int DesertionsCaught;
	// Ask for leave: the discharge plea was used this term (cleared when a new term starts: Reset, Reenlist; not by "Let me think on it"); the lord refuses to hear the request until LeaveAskBlockedUntil after a blundered plea. Saved.
	internal static bool LeavePleaUsed;
	internal static CampaignTime LeaveAskBlockedUntil;
	// Taken back by a lord the player deserted or betrayed (EnlistmentBehavior.Return.cs): caught deserting, jail without a plea. For the first term only
	// (cleared by Reset, Reenlist, and a defection: the new lord took no one back). Saved.
	internal static bool Probation;
	// Service XP to pass for the next tier (index = current tier). Filled from the settings on every read: with MCM the player can change them in the middle of a game.
	// The last tier has no next one. One shared array, never keep or change it.
	internal static int[] NextLevelXp
	{
		get
		{
			_nextLevelXp[1] = ModSettings.Level1XP;
			_nextLevelXp[2] = ModSettings.Level2XP;
			_nextLevelXp[3] = ModSettings.Level3XP;
			_nextLevelXp[4] = ModSettings.Level4XP;
			_nextLevelXp[5] = ModSettings.Level5XP;
			_nextLevelXp[6] = ModSettings.Level6XP;
			return _nextLevelXp;
		}
	}

	private static readonly int[] _nextLevelXp = [0, 0, 0, 0, 0, 0, 0, int.MaxValue];
	internal static Duty Duty;
	internal static string Conversation = SaSConversation.None;
	// Regular bringing the current promotion and his conversation pose (CharacterHelperPatch). Not saved; cleared when the conversation ends.
	internal static CharacterObject? PromotionSpeaker;
	internal static string? PromotionSpeakerPose;

	internal static bool OngoingEvent;
	// Player knocked out in the running event's fight (SoldierMission); EnlistmentBehavior.Tick applies Balance.EventKnockoutHealthRatio once the event is over. Not saved.
	internal static bool EventKnockedOut;
	internal static bool ScriptedBattle;
	internal static bool NoRetreat;
	internal static bool DisableProps;
	internal static bool XpDisabled;
	internal static bool WaitingInReserve;
	// Army SaS made for the lord's battle (EnlistmentBehavior.CreateTempArmy); disbanded once he is out of battle. Saved.
	internal static Army? TempArmy;
	// The lord's kingdom, noted on enlisting and every tick while following him: his clan may already be out of it when the service ends
	// (InterruptedKingdom, EnlistmentBehavior.Resume.cs). Not saved: the first tick after loading notes it again.
	internal static Kingdom? ServedKingdom;

	internal static Settlement? TrackedSettlement;
	internal static Settlement? UntrackedSettlement;
	// Settlement the player is visiting (party_wait "Visit …"); null = in camp. Saved.
	internal static Settlement? VisitedSettlement;
	// Town the town-entry time rule already ran (or was skipped) for (EnlistmentBehavior.OnLordEnteredTown); null = lord not in a town.
	// Not saved: the first tick of a session or service only records the lord's town (TownEntrySeeded), so loading a save in town is no entry.
	internal static Settlement? TownEntryHandled;
	internal static bool TownEntrySeeded;
	// party_wait's time mode when the player left it in a town (submenu such as "Talk to…", settlement visit; EnlistmentBehavior.NoteCampTime);
	// put back when party_wait reopens in that town, so a paused camp stays paused and a running one keeps its speed. Not saved.
	internal static CampaignTimeControlMode? CampTimeMode;
	internal static Settlement? CampTimeTown;

	// Baggage: the inventory the player enlisted with, kept by the baggage train; returned or lost by the way the service ends (ServiceEnd). Saved.
	internal static ItemRoster StoredItems = new();
	// The battle gear the player wore when he enlisted, slot by slot (the items themselves went to his inventory): what goes back on when the kit
	// is handed in (EnlistmentBehavior.ReturnKit). Null = not enlisted, or a service started before 1.4.8.1 not converted yet. Saved.
	internal static Equipment? OwnGear;
	// Services started before 1.4.8.1 only: the own gear as a plain item list, no slots. After loading it keeps the weapons (EnlistmentBehavior.ConvertLegacyOwnGear). Saved.
	internal static ItemRoster StoredGear = new();
	// Per companion: what each battle slot takes back from the inventory when the kit is handed in (snapshot at enlistment, then the own item a weaponsmith hand-out
	// replaced and sent to the inventory). Saved.
	internal static Dictionary<CharacterObject, Equipment> CompanionStoredGear = [];

	// Persist across services (not cleared by Reset; ResetCampaign restores these defaults).
	// Reputation 0..Balance.ReputationMax (EnlistmentBehavior.Reputation.cs): with a kingdom (the lord's MapFaction) and with each lord. Saved.
	internal static Dictionary<IFaction, int> FactionReputation = [];
	internal static Dictionary<Hero, int> LordReputation = [];
	// Campaign day a lord last refused to raise a party again (reform-party talk lost); he will not hear it for Balance.ReformRefusedDays. Saved.
	internal static Dictionary<Hero, int> ReformRefusedDays = [];
	internal static List<IFaction> KingVassalOffered = [];
	// Lords whose first-enlistment bargain is used up (attempted or declined). Saved.
	internal static List<Hero> BargainedLords = [];
	// Last service with each lord (EnlistmentBehavior.Return.cs), written together on every ending: how it ended (PastServiceEnd as int), the campaign day
	// it ended, the tier left at, and how many services with him have ended. Plain Dictionary<Hero, int>: the save needs no new type. Saved.
	internal static Dictionary<Hero, int> PastServiceEnds = [];
	internal static Dictionary<Hero, int> PastServiceEndDays = [];
	internal static Dictionary<Hero, int> PastServiceTiers = [];
	internal static Dictionary<Hero, int> PastServiceCounts = [];
	// With PastServiceTiers: the service XP earned within the rank left at (above EnlistmentBehavior.TierStartXp of it); joining him again at that rank
	// gives back Balance.ReturnXpKeptPercent of it (EnlistmentBehavior.JoiningXp). Saved.
	internal static Dictionary<Hero, int> PastServiceXp = [];
	// Last service ended without the player's choice (EnlistmentBehavior.Resume.cs): one record, null lord = none. Resumable (lord captured, player captured,
	// lord without a party): the same term goes on with that lord; every one (also the lord's death or leaving the kingdom): another lord of the kingdom takes
	// the player in at the rank left at minus Balance.TransferRankLoss. Written in LeaveLordPartyAction, cleared by the next enlistment and when both windows
	// (Balance.ResumeServiceDays) are over. Saved.
	internal static Hero? InterruptedLord;
	internal static Kingdom? InterruptedKingdom;
	internal static bool InterruptedResumable;
	internal static int InterruptedTier;
	// XP earned within InterruptedTier (as PastServiceXp).
	internal static int InterruptedXp;
	// When it ended: on a resume the days since then are added to the term's dates (not served, not paid).
	internal static CampaignTime InterruptedTime;
	// The term as it stood (EnlistTime, TermEndTime, RetirementAskTime, WageRaisePercent, LeavePleaUsed, LeaveAskBlockedUntil, Probation, DesertionsCaught).
	internal static CampaignTime InterruptedEnlistTime;
	internal static CampaignTime InterruptedTermEndTime;
	internal static CampaignTime InterruptedRetirementAskTime;
	internal static int InterruptedWageRaisePercent;
	internal static bool InterruptedLeavePleaUsed;
	internal static CampaignTime InterruptedLeaveAskBlockedUntil;
	internal static bool InterruptedProbation;
	internal static int InterruptedDesertionsCaught;
	// Hours counted by EnlistmentBehavior.HourlyTick while not enlisted: the player free (transfer window), the player free and the lord able to take him
	// back (resume window).
	internal static int InterruptedFreeHours;
	internal static int InterruptedLordFreeHours;
	// Last own-party arena training ("Train your troops", Behaviors\OwnTroopsTrainingBehavior); the option waits Balance.ArenaTrainingCooldownDays after it. Saved.
	internal static CampaignTime OwnTrainingTime;
	// Days served when the last vassalage offer came: its gold reward still holds after the player leaves to see the king. Saved.
	internal static int VassalRewardDays;
	internal static bool PauseTimeEnteringSettlement = true;

	// Called at the start of JoinPartyAction (clean slate) and at the end of LeaveLordPartyAction.
	internal static void Reset()
	{
		Lord = null;
		EnlistTime = default;
		TermEndTime = default;
		RetirementAskTime = default;
		SiegeWonTime = default;
		LastTrainingTime = default;
		Tier = 1;
		PromotionSpeaker = null;
		PromotionSpeakerPose = null;
		Xp = 0;
		DailyWage = 0;
		WageRaisePercent = 0;
		UnpaidDays = 0;
		BattleKills = BattleKillGold = KillPayKills = KillPayGold = 0;
		BattleRepKills = BattleOwnKillRep = BattleHeroKills = BattleTeamKills = RelationCarry = 0;
		BattleFought = false;
		BattleGains.Clear();
		DesertionsCaught = 0;
		LeavePleaUsed = false;
		LeaveAskBlockedUntil = default;
		Probation = false;
		Duty = Duty.None;
		Conversation = SaSConversation.None;
		OngoingEvent = EventKnockedOut = ScriptedBattle = NoRetreat = DisableProps = XpDisabled = WaitingInReserve = false;
		TempArmy = null;
		ServedKingdom = null;
		TrackedSettlement = UntrackedSettlement = VisitedSettlement = TownEntryHandled = CampTimeTown = null;
		TownEntrySeeded = false;
		CampTimeMode = null;
		StoredItems.Clear();
		OwnGear = null;
		StoredGear.Clear();
		CompanionStoredGear.Clear();
	}
	
	
	// Start of every campaign (SubModule.OnGameStart): the statics outlive the previous campaign of this session.
	internal static void ResetCampaign()
	{
		Reset();
		FactionReputation = [];
		LordReputation = [];
		ReformRefusedDays = [];
		KingVassalOffered = [];
		BargainedLords = [];
		PastServiceEnds = [];
		PastServiceEndDays = [];
		PastServiceTiers = [];
		PastServiceCounts = [];
		PastServiceXp = [];
		ClearInterruptedService();
		OwnTrainingTime = default;
		VassalRewardDays = 0;
		PauseTimeEnteringSettlement = true;
	}

	// No interrupted service (EnlistmentBehavior.Resume.cs): the next enlistment, both windows over, a new record, ResetCampaign.
	internal static void ClearInterruptedService()
	{
		InterruptedLord = null;
		InterruptedKingdom = null;
		InterruptedResumable = false;
		InterruptedTier = InterruptedXp = 0;
		InterruptedTime = InterruptedEnlistTime = InterruptedTermEndTime = InterruptedRetirementAskTime = InterruptedLeaveAskBlockedUntil = default;
		InterruptedWageRaisePercent = InterruptedDesertionsCaught = 0;
		InterruptedLeavePleaUsed = InterruptedProbation = false;
		InterruptedFreeHours = InterruptedLordFreeHours = 0;
	}
}