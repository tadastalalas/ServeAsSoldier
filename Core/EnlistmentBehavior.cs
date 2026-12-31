using ServeAsSoldier.Diagnostics;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameMenus;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;

namespace ServeAsSoldier.Core;

// SaS-FEATURE: Enlistment core (event wiring, save sync); opens party_wait and pauses/restores time when the lord's party enters/leaves a town (ends the player's visit there) | gate: IsEnlisted
public partial class EnlistmentBehavior : CampaignBehaviorBase
{
    internal const string PartyWaitMenu = "party_wait";
    internal const string BattleWaitMenu = "battle_wait";

    public override void RegisterEvents()
    {
        LoadXpTable();
        // Troop trees hold this campaign's CharacterObjects.
        _troopTrees.Clear();
        CampaignEvents.OnSessionLaunchedEvent.AddNonSerializedListener(this, OnSessionLaunched);
        // After every mod's OnSessionLaunched: "Return to camp" and the battle menus' "Abandon Party" are added last, so they end up as the bottom option.
        CampaignEvents.OnAfterSessionLaunchedEvent.AddNonSerializedListener(this, AddReturnToCampOptions);
        CampaignEvents.OnAfterSessionLaunchedEvent.AddNonSerializedListener(this, AddBattleAbandonOptions);
        CampaignEvents.TickEvent.AddNonSerializedListener(this, Tick);
        CampaignEvents.HourlyTickEvent.AddNonSerializedListener(this, HourlyTick);
        CampaignEvents.DailyTickEvent.AddNonSerializedListener(this, DailyTick);
        CampaignEvents.SettlementEntered.AddNonSerializedListener(this, OnSettlementEntered);
        CampaignEvents.OnSettlementLeftEvent.AddNonSerializedListener(this, OnSettlementLeft);
        CampaignEvents.MapEventEnded.AddNonSerializedListener(this, OnBattleEnded);
        // War/peace listeners re-sync diplomacy on change instead of calling UpdateDiplomacy() every Tick.
        CampaignEvents.WarDeclared.AddNonSerializedListener(this, OnWarDeclared);
        CampaignEvents.MakePeace.AddNonSerializedListener(this, OnMakePeace);
    }

    // Also run by SubModule.OnGameInitializationFinished after it reloads Settings.xml.
    internal static void LoadXpTable()
    {
        if (SubModule.Settings is not { } s)
            return;
        int[] table = [0, s.Level1XP, s.Level2XP, s.Level3XP, s.Level4XP, s.Level5XP, s.Level6XP, s.Level7XP];
        table.CopyTo(EnlistmentState.NextLevelXp, 0);
    }

    private void OnSettlementEntered(MobileParty party, Settlement settlement, Hero hero)
    {
        if (settlement is not { IsTown: true } || !EnlistRules.IsEnlisted || EnlistRules.LordParty != party)
            return;
        // Out on the map (bait run, sortie): its own menu stays open until the player is back; this entry is not handled later either.
        if (EnlistRules.IsOutOnMap)
        {
            EnlistmentState.TownEntryHandled = settlement;
            return;
        }
        OnLordEnteredTown(settlement);
    }

    // Every town entry of the lord's party: his own (SettlementEntered) or one with no event (ApplyMissedTownEntry). Pause (party_wait toggle)
    // or keep the speed: x2 stays x2, x1 stays x1, in the Unstoppable form vanilla keeps in a wait menu (plain Play would stick at 1x).
    private static void OnLordEnteredTown(Settlement town)
    {
        EnlistmentState.TownEntryHandled = town;
        EnlistmentState.TownEntrySeeded = true;
        EnlistmentState.CampTimeMode = null;
        EnlistmentState.CampTimeTown = null;
        CampaignTimeControlMode speed = Campaign.Current.TimeControlMode;
        GameMenu.ActivateGameMenu(PartyWaitMenu);
        Campaign.Current.TimeControlMode = EnlistmentState.PauseTimeEnteringSettlement ? CampaignTimeControlMode.Stop : KeptSpeed(speed);
        SaSTimeTrace.Log($"Lord entered {town.Name}: time {speed} -> {Campaign.Current.TimeControlMode}.");
    }

    private static CampaignTimeControlMode KeptSpeed(CampaignTimeControlMode speed) =>
        speed is CampaignTimeControlMode.UnstoppableFastForward or CampaignTimeControlMode.StoppableFastForward
            ? CampaignTimeControlMode.UnstoppableFastForward
            : CampaignTimeControlMode.UnstoppablePlay;

    // Per tick (FollowLord, before its early returns): notes the lord's town. An entry while the player is out on the map, visiting or in an
    // SaS event is skipped, as SettlementEntered skips it; the first tick of a session or service only records the town (no entry on load).
    private static void TrackLordTown(MobileParty lordParty)
    {
        Settlement? town = lordParty.CurrentSettlement is { IsTown: true } current ? current : null;
        if (!EnlistmentState.TownEntrySeeded || town == null
                                               || EnlistRules.IsOutOnMap || EnlistmentState.VisitedSettlement != null || EnlistmentState.OngoingEvent)
        {
            EnlistmentState.TownEntrySeeded = true;
            EnlistmentState.TownEntryHandled = town;
        }
    }

    // Town entries vanilla sends no SettlementEntered for: the lord attached to an army (MobileParty.CurrentSettlement moves attached parties
    // in without EnterSettlementAction) and a won siege (KingdomManager skips EnterSettlementAction for the player's army, which SaS joins).
    // Run by FollowLord once the lord is out of battle and party_wait is open.
    private static void ApplyMissedTownEntry(MobileParty lordParty)
    {
        if (lordParty.CurrentSettlement is not { IsTown: true } town || town == EnlistmentState.TownEntryHandled
                                                                   || Campaign.Current.CurrentMenuContext?.GameMenu?.StringId != PartyWaitMenu
                                                                   || Campaign.Current.ConversationManager.IsConversationInProgress)
            return;
        OnLordEnteredTown(town);
    }

    // GameMenuPatch: the player leaves party_wait in a town (GameMenu.SwitchToMenu to a submenu, ExitToLast for a visit or battle).
    // Its time mode is kept here: the submenu (always Stop in vanilla's SwitchToMenu) must not decide the camp's speed afterwards.
    internal static void NoteCampTime(string? nextMenuId)
    {
        if (nextMenuId == PartyWaitMenu || !EnlistRules.IsEnlisted || Campaign.Current is not { } campaign
            || campaign.CurrentMenuContext?.GameMenu?.StringId != PartyWaitMenu || EnlistRules.LordParty?.CurrentSettlement is not { IsTown: true } town)
            return;
        EnlistmentState.CampTimeMode = campaign.TimeControlMode;
        EnlistmentState.CampTimeTown = town;
    }

    // A party_wait option that ends the wait itself (Train with the troops, Participate in tournament): the mode it read before EndWait, kept like NoteCampTime's.
    internal static void KeepCampTime(CampaignTimeControlMode mode, Settlement town)
    {
        EnlistmentState.CampTimeMode = mode;
        EnlistmentState.CampTimeTown = town;
    }

    // GameMenuPatch / GameMenuStartWaitPatch: party_wait (re)opened or its wait restarted (back from a mission). Back in the same town: the kept mode (a paused camp stays paused, a running one keeps
    // its speed); anywhere else it is dropped and vanilla's wait start (fast-forward) stands.
    internal static void RestoreCampTime()
    {
        if (EnlistmentState.CampTimeMode is not { } mode)
            return;
        Settlement? town = EnlistmentState.CampTimeTown;
        EnlistmentState.CampTimeMode = null;
        EnlistmentState.CampTimeTown = null;
        if (EnlistRules.IsEnlisted && town != null && EnlistRules.LordParty?.CurrentSettlement == town && Campaign.Current is { } campaign)
            campaign.TimeControlMode = mode;
    }

    private void OnSettlementLeft(MobileParty party, Settlement settlement)
    {
        if (!IsLordPartyAtTown(party, settlement))
            return;
        // Keep the speed the lord left with: ActivateGameMenu would switch the wait menu to fast-forward.
        CampaignTimeControlMode speed = Campaign.Current.TimeControlMode;
        // The lord moves on: a running visit ends with him.
        EndSettlementVisit();
        GameMenu.ActivateGameMenu(PartyWaitMenu);
        Campaign.Current.TimeControlMode = speed;
    }

    // Not during a bait run or cavalry sortie: its own menu stays open until the player is back.
    private static bool IsLordPartyAtTown(MobileParty party, Settlement settlement) =>
        settlement is { IsTown: true } && EnlistRules.IsEnlisted && EnlistRules.LordParty == party && !EnlistRules.IsOutOnMap;

    public override void SyncData(IDataStore dataStore)
    {
        // Saved as active while enlisted, so the save does not leave the player's party hidden if loaded without SaS; after loading, FollowLord hides it again.
        if (dataStore.IsSaving && EnlistRules.IsEnlisted)
            MobileParty.MainParty.IsActive = true;
        // keys: sas_lord sas_duty sas_vassal_offers sas_tier sas_xp
        //       sas_pause_time_entering_settlement sas_faction_reputation_v2
        //       sas_lord_reputation_v2 sas_enlist_date sas_term_end sas_stored_items sas_own_gear sas_stored_gear sas_siege_won_time sas_ongoing_event
        //       sas_waiting_in_reserve sas_companion_stored_gear sas_visited_settlement
        //       sas_temp_army sas_battle_kills sas_battle_kill_gold sas_kill_pay_kills sas_kill_pay_gold sas_last_training_time sas_vassal_reward_days
        //       sas_wage_raise_percent sas_bargained_lords sas_desertions_caught sas_bait_target sas_cavalry_detachment
        //       sas_leave_plea_used sas_leave_ask_blocked_until sas_retirement_ask_time sas_own_training_time
        //       sas_past_service_ends sas_past_service_end_days sas_past_service_tiers sas_past_service_counts sas_probation
        //       sas_battle_rep_kills sas_battle_own_kill_rep sas_battle_hero_kills sas_battle_team_kills sas_battle_fought sas_relation_carry
        //       sas_reform_refused_days
        //       sas_past_service_xp sas_interrupted_lord sas_interrupted_kingdom sas_interrupted_resumable sas_interrupted_tier sas_interrupted_xp
        //       sas_interrupted_time sas_interrupted_enlist_time sas_interrupted_term_end sas_interrupted_retirement_ask_time sas_interrupted_wage_raise_percent
        //       sas_interrupted_leave_plea_used sas_interrupted_leave_ask_blocked_until sas_interrupted_probation sas_interrupted_desertions_caught
        //       sas_interrupted_free_hours sas_interrupted_lord_free_hours sas_unpaid_days
        //       read only (legacy, converted): sas_faction_reputation sas_lord_reputation
        dataStore.SyncData("sas_lord", ref EnlistmentState.Lord);
        dataStore.SyncData("sas_duty", ref EnlistmentState.Duty);
        dataStore.SyncData("sas_vassal_offers", ref EnlistmentState.KingVassalOffered);
        // sas_vassal_reward_wage (SaS 1.5.7.0 and older) is no longer read: the reward counts the days served instead.
        dataStore.SyncData("sas_vassal_reward_days", ref EnlistmentState.VassalRewardDays);
        dataStore.SyncData("sas_tier", ref EnlistmentState.Tier);
        dataStore.SyncData("sas_xp", ref EnlistmentState.Xp);
        dataStore.SyncData("sas_pause_time_entering_settlement", ref EnlistmentState.PauseTimeEnteringSettlement);
        SyncReputation(dataStore);
        dataStore.SyncData("sas_enlist_date", ref EnlistmentState.EnlistTime);
        dataStore.SyncData("sas_term_end", ref EnlistmentState.TermEndTime);
        dataStore.SyncData("sas_retirement_ask_time", ref EnlistmentState.RetirementAskTime);
        dataStore.SyncData("sas_stored_items", ref EnlistmentState.StoredItems);
        // Added in 1.4.8.1; null after loading a service started on 1.4.8.0 (ConvertLegacyOwnGear). sas_stored_gear: those services only.
        dataStore.SyncData("sas_own_gear", ref EnlistmentState.OwnGear);
        dataStore.SyncData("sas_stored_gear", ref EnlistmentState.StoredGear);
        dataStore.SyncData("sas_siege_won_time", ref EnlistmentState.SiegeWonTime);
        dataStore.SyncData("sas_ongoing_event", ref EnlistmentState.OngoingEvent);
        dataStore.SyncData("sas_waiting_in_reserve", ref EnlistmentState.WaitingInReserve);
        // sas_tournament_prizes (1.4.8.0) is no longer read: the game itself puts a prize into the inventory.
        dataStore.SyncData("sas_companion_stored_gear", ref EnlistmentState.CompanionStoredGear);
        dataStore.SyncData("sas_visited_settlement", ref EnlistmentState.VisitedSettlement);
        dataStore.SyncData("sas_temp_army", ref EnlistmentState.TempArmy);
        dataStore.SyncData("sas_battle_kills", ref EnlistmentState.BattleKills);
        dataStore.SyncData("sas_battle_kill_gold", ref EnlistmentState.BattleKillGold);
        dataStore.SyncData("sas_kill_pay_kills", ref EnlistmentState.KillPayKills);
        dataStore.SyncData("sas_kill_pay_gold", ref EnlistmentState.KillPayGold);
        dataStore.SyncData("sas_last_training_time", ref EnlistmentState.LastTrainingTime);
        dataStore.SyncData("sas_wage_raise_percent", ref EnlistmentState.WageRaisePercent);
        dataStore.SyncData("sas_bargained_lords", ref EnlistmentState.BargainedLords);
        dataStore.SyncData("sas_desertions_caught", ref EnlistmentState.DesertionsCaught);
        dataStore.SyncData("sas_leave_plea_used", ref EnlistmentState.LeavePleaUsed);
        dataStore.SyncData("sas_leave_ask_blocked_until", ref EnlistmentState.LeaveAskBlockedUntil);
        dataStore.SyncData("sas_own_training_time", ref EnlistmentState.OwnTrainingTime);
        // Added in 1.4.8.2; missing in older saves (null after loading: OnSessionLaunched makes them empty, probation false).
        dataStore.SyncData("sas_past_service_ends", ref EnlistmentState.PastServiceEnds);
        dataStore.SyncData("sas_past_service_end_days", ref EnlistmentState.PastServiceEndDays);
        dataStore.SyncData("sas_past_service_tiers", ref EnlistmentState.PastServiceTiers);
        dataStore.SyncData("sas_past_service_counts", ref EnlistmentState.PastServiceCounts);
        dataStore.SyncData("sas_probation", ref EnlistmentState.Probation);
        // Added in 1.5.7.7; missing in older saves (the fields keep their Reset() / ResetCampaign() defaults: 0, false, empty).
        dataStore.SyncData("sas_battle_rep_kills", ref EnlistmentState.BattleRepKills);
        dataStore.SyncData("sas_battle_own_kill_rep", ref EnlistmentState.BattleOwnKillRep);
        dataStore.SyncData("sas_battle_hero_kills", ref EnlistmentState.BattleHeroKills);
        dataStore.SyncData("sas_battle_team_kills", ref EnlistmentState.BattleTeamKills);
        dataStore.SyncData("sas_battle_fought", ref EnlistmentState.BattleFought);
        dataStore.SyncData("sas_relation_carry", ref EnlistmentState.RelationCarry);
        dataStore.SyncData("sas_reform_refused_days", ref EnlistmentState.ReformRefusedDays);
        // Added in 1.5.7.8; missing in older saves (the fields keep their ResetCampaign() defaults: empty, no interrupted service).
        dataStore.SyncData("sas_past_service_xp", ref EnlistmentState.PastServiceXp);
        dataStore.SyncData("sas_interrupted_lord", ref EnlistmentState.InterruptedLord);
        dataStore.SyncData("sas_interrupted_kingdom", ref EnlistmentState.InterruptedKingdom);
        dataStore.SyncData("sas_interrupted_resumable", ref EnlistmentState.InterruptedResumable);
        dataStore.SyncData("sas_interrupted_tier", ref EnlistmentState.InterruptedTier);
        dataStore.SyncData("sas_interrupted_xp", ref EnlistmentState.InterruptedXp);
        dataStore.SyncData("sas_interrupted_time", ref EnlistmentState.InterruptedTime);
        dataStore.SyncData("sas_interrupted_enlist_time", ref EnlistmentState.InterruptedEnlistTime);
        dataStore.SyncData("sas_interrupted_term_end", ref EnlistmentState.InterruptedTermEndTime);
        dataStore.SyncData("sas_interrupted_retirement_ask_time", ref EnlistmentState.InterruptedRetirementAskTime);
        dataStore.SyncData("sas_interrupted_wage_raise_percent", ref EnlistmentState.InterruptedWageRaisePercent);
        dataStore.SyncData("sas_interrupted_leave_plea_used", ref EnlistmentState.InterruptedLeavePleaUsed);
        dataStore.SyncData("sas_interrupted_leave_ask_blocked_until", ref EnlistmentState.InterruptedLeaveAskBlockedUntil);
        dataStore.SyncData("sas_interrupted_probation", ref EnlistmentState.InterruptedProbation);
        dataStore.SyncData("sas_interrupted_desertions_caught", ref EnlistmentState.InterruptedDesertionsCaught);
        dataStore.SyncData("sas_interrupted_free_hours", ref EnlistmentState.InterruptedFreeHours);
        dataStore.SyncData("sas_interrupted_lord_free_hours", ref EnlistmentState.InterruptedLordFreeHours);
        // Added in 1.5.8.1; missing in older saves (keeps its Reset() default 0).
        dataStore.SyncData("sas_unpaid_days", ref EnlistmentState.UnpaidDays);
        // Bait run target only, so a run saved mid-way frees the bandits' AI after loading (BaitRun.cs).
        dataStore.SyncData("sas_bait_target", ref _baitTarget);
        // Cavalry sortie detachment only, so riders saved mid-sortie rejoin the lord after loading (Cavalry.cs).
        dataStore.SyncData("sas_cavalry_detachment", ref _cavalryDetachment);
    }
}