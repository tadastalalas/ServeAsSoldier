using System;
using System.Collections.Generic;
using System.Text;
using Helpers;
using SandBox;
using SandBox.Missions.MissionLogics;
using SandBox.Missions.MissionLogics.Arena;
using ServeAsSoldier.Compat;
using ServeAsSoldier.Missions;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.ComponentInterfaces;
using TaleWorlds.CampaignSystem.Conversation;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.GameMenus;
using TaleWorlds.CampaignSystem.Map;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.TournamentGames;
using TaleWorlds.Core;
using TaleWorlds.Engine;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade;
using TaleWorlds.MountAndBlade.Source.Missions;
using TaleWorlds.MountAndBlade.Source.Missions.Handlers;

namespace ServeAsSoldier.Core;

// SaS-FEATURE: party_wait hub menu (lord's objective with its target settlement tracked on the map, service status (rank line with the tier icon), town-entry pause toggle, talk-to list, weaponsmith / training (once a day) / tournament (game join check: daytime, not wounded, Arena Overhaul Redux rules), both greyed out while the town is under siege / cavalry sorties / prisoners / assignment / leave / desertion, "Service record" submenu (rank, next rank, term, privileges, reputation)), visit the lord's town / castle / village (from Balance.VisitSettlementMinTier), encounter reserve & defect options, "Abandon Party" (flee the battle and desert, Desertion.cs FleeBattle) in the lord's battle menus (encounter, join_encounter, raiding_village, continue_siege_after_attack, battle_wait), "Return to camp" on vanilla settlement menus (replaces Leave on town / castle / village), days in service | gate: IsEnlisted
public partial class EnlistmentBehavior
{
    // ---------- registration (OnSessionLaunched → AddMenus) ----------

    private const string EncounterMenu = "encounter";
    private const string JoinEncounterMenu = "join_encounter";
    private const string RaidingVillageMenu = "raiding_village";
    private const string ContinueSiegeMenu = "continue_siege_after_attack";
    private const string TalkToMenu = "party_wait_talk_to_other_members";
    private const string ServiceRecordMenu = "sas_service_record";
    // Vanilla settlement menus that get "Return to camp" while enlisted; on town / castle / village it replaces vanilla's Leave (PlayerTownVisitCampaignBehaviorPatch).
    private static readonly string[] _returnToCampMenus = ["town", "castle", "village", "village_wait_menus", "village_looted", "castle_dungeon", "town_wait_menus", "town_arena", "town_enemy_town_keep", "town_keep_bribe", "town_keep_dungeon", "town_keep"];
    private static readonly TextObject _pauseLabel = Texts.PauseEnteringTown;
    private static readonly TextObject _yes = Texts.Yes;
    private static readonly TextObject _no = Texts.No;

    // party_wait status text is rebuilt on init and every menu tick: labels and buffer are reused.
    private static readonly TextObject _partyObjectiveLabel = Texts.PartyObjective;
    private static readonly TextObject _armyObjectiveLabel = Texts.ArmyObjective;
    private static readonly TextObject _enlistTimeLabel = Texts.EnlistmentTime;
    private static readonly TextObject _daysInServiceLabel = Texts.DaysInService;
    private static readonly TextObject _rankLabel = Texts.Rank;
    private static readonly TextObject _formationLabel = Texts.Formation;
    private static readonly TextObject _xpLabel = Texts.Experience;
    private static readonly TextObject _dutyLabel = Texts.Duty;
    private static readonly TextObject _formationHorseArcher = Texts.FormationHorseArcher;
    private static readonly TextObject _formationCavalry = Texts.FormationCavalry;
    private static readonly TextObject _formationRanged = Texts.FormationRanged;
    private static readonly TextObject _formationInfantry = Texts.FormationInfantry;
    private static readonly StringBuilder _statusText = new();

    private void AddMenus(CampaignGameStarter starter)
    {
        AddEncounterOptions(starter);
        AddPartyWaitMenu(starter);
        AddTalkToMenu(starter);
        AddBattleWaitMenu(starter);
        AddBaitRunMenu(starter);
        AddSortieMenu(starter);
        AddServiceRecordMenu(starter);
    }

    // ---------- vanilla "encounter" menu: sit the battle out, or switch sides ----------

    private static void AddEncounterOptions(CampaignGameStarter starter)
    {
        starter.AddGameMenuOption(EncounterMenu, "join_encounter_wait", Texts.Ids.JoinEncounterWait, sas_join_encounter_wait_on_condition, sas_join_encounter_wait_on_consequence, true);
        starter.AddGameMenuOption(EncounterMenu, "encounter_defect", Texts.Ids.EncounterDefect, sas_encounter_defect_on_condition, sas_encounter_defect_on_consequence, true);
    }

    // "Abandon Party" in place of vanilla's "Abandon army" / "Leave Army" (hidden by GameMenuOptionPatch).
    // OnAfterSessionLaunched, after vanilla's and other mods' options, so it is the bottom option.
    private static void AddBattleAbandonOptions(CampaignGameStarter starter)
    {
        starter.AddGameMenuOption(EncounterMenu, "sas_encounter_abandon", Texts.Ids.PartyWaitLeave, sas_encounter_abandon_on_condition, sas_battle_abandon_on_consequence, true);
        starter.AddGameMenuOption(JoinEncounterMenu, "sas_join_encounter_abandon", Texts.Ids.PartyWaitLeave, sas_join_encounter_abandon_on_condition, sas_battle_abandon_on_consequence, true);
        starter.AddGameMenuOption(RaidingVillageMenu, "sas_raiding_village_abandon", Texts.Ids.PartyWaitLeave, sas_encounter_abandon_on_condition, sas_battle_abandon_on_consequence, true);
        starter.AddGameMenuOption(ContinueSiegeMenu, "sas_continue_siege_abandon", Texts.Ids.PartyWaitLeave, sas_continue_siege_abandon_on_condition, sas_battle_abandon_on_consequence, true);
    }

    // ---------- battle menus "Abandon Party": flee the battle and desert (Desertion.cs FleeBattle) ----------

    private static bool sas_encounter_abandon_on_condition(MenuCallbackArgs args) => BattleAbandonCondition(args, EnlistRules.IsInLordBattle);

    private static bool sas_join_encounter_abandon_on_condition(MenuCallbackArgs args) =>
        BattleAbandonCondition(args, PlayerEncounter.EncounteredParty != null && EnlistRules.LordParty?.MapEvent is { } battle && PlayerEncounter.EncounteredBattle == battle);

    private static bool sas_continue_siege_abandon_on_condition(MenuCallbackArgs args) => BattleAbandonCondition(args, true);

    private static bool sas_battle_wait_abandon_on_condition(MenuCallbackArgs args) => BattleAbandonCondition(args, true);

    // Hidden once the term is served (the retirement offer is the way out), during a random event and while out on the map.
    private static bool BattleAbandonCondition(MenuCallbackArgs args, bool inLordBattle)
    {
        args.optionLeaveType = GameMenuOption.LeaveType.Escape;
        if (!inLordBattle || EnlistRules.Lord is not { } lord || EnlistRules.IsTermServed || EnlistRules.IsEventRunning || EnlistRules.IsOutOnMap)
            return false;
        if (IsDesertionAtSea)
            Disable(args, Texts.Ids.ThereIsNowhereToRun);
        else if (IsInSallyOut)
            Disable(args, Texts.TheGatesAreShut);
        else
            args.Tooltip = LordFactionText(Texts.Ids.FleeBattleTooltip, lord);
        return true;
    }

    private static void sas_battle_abandon_on_consequence(MenuCallbackArgs args)
    {
        if (EnlistRules.Lord is not { } lord)
            return;
        InformationManager.ShowInquiry(new InquiryData(
            Texts.PartyWaitLeave.ToString(), LordFactionText(Texts.Ids.FleeBattleConfirm, lord).ToString(),
            true, true, _yes.ToString(), _no.ToString(),
            FleeBattle, null,
            "", 0f, null, null, null), false, false);
    }

    private static TextObject LordFactionText(string id, Hero lord)
    {
        TextObject text = new(id);
        text.SetTextVariable("LORD", lord.Name);
        text.SetTextVariable("FACTION", lord.MapFaction.Name);
        return text;
    }

    // The lord's side needs no minimum: an enlisted soldier may always sit his lord's battle out.
    private static bool sas_join_encounter_wait_on_condition(MenuCallbackArgs args)
    {
        args.optionLeaveType = GameMenuOption.LeaveType.LeaveTroopsAndFlee;
        return EnlistRules.IsInLordBattle;
    }

    // Out of the army first: PlayerEncounter.LeaveBattle ends the whole battle when every party on the player's side is in his army
    // (the lord's army besieging); out of it he only leaves his side and the battle simulates on without him.
    private static void sas_join_encounter_wait_on_consequence(MenuCallbackArgs args)
    {
        LeaveArmyForReserve();
        PlayerEncounter.Finish(true);
        EnlistmentState.WaitingInReserve = true;
        GameMenu.ActivateGameMenu(BattleWaitMenu);
    }

    // Detaching also clears the siege camp; it clears the battle side only for an active party (ours is hidden), so LeaveBattle (via Finish) does that.
    private static void LeaveArmyForReserve()
    {
        MobileParty main = MobileParty.MainParty;
        main.Army = null;
        main.AttachedTo = null;
        main.BesiegerCamp = null;
    }

    private static bool sas_encounter_defect_on_condition(MenuCallbackArgs args)
    {
        if (EnlistRules.LordParty is not { MapEvent: not null } lordParty)
            return false;
        args.optionLeaveType = GameMenuOption.LeaveType.BribeAndEscape;
        Hero? enemyLord = EnemyLeader(lordParty);
        if (enemyLord is { Occupation: Occupation.Lord, Clan: { IsMinorFaction: false, Kingdom: not null } })
        {
            bool hated = enemyLord.GetRelation(Hero.MainHero) <= SubModule.Balance.DefectMinEnemyRelation;
            args.IsEnabled = !hated;
            args.Tooltip = hated
                ? Texts.TheEnemyLordHatesYou
                : Texts.ThisWillHarmYourRelations;
        }
        else
        {
            args.IsEnabled = false;
            args.Tooltip = Texts.CanOnlyServeLordsPart;
        }
        // Usually true: JoinLordBattle puts the lord in an army (a temporary one if he has none) so the player can be attached.
        return lordParty.Army != null;
    }

    private static void sas_encounter_defect_on_consequence(MenuCallbackArgs args)
    {
        if (EnlistRules.Lord is not { PartyBelongedTo: { } lordParty } lord || EnemyLeader(lordParty) is not { } enemyLord)
            return;
        PlayerEncounter.Finish(true);
        ChangeRelationAction.ApplyPlayerRelation(lord, SubModule.Balance.DefectRelationPenalty, true, true);
        // The betrayed lord's reputation is lost; his kingdom drops the player one band (to the floor of the band below).
        SetLordReputation(lord, 0);
        ReputationBand band = KingdomBand(lord.MapFaction);
        SetKingdomReputation(lord.MapFaction, band == ReputationBand.Unknown ? 0 : BandFloor(band - 1));
        SaSApiPublisher.NoteLordChange(SaSApiPublisher.OutcomeDefected);
        // The betrayed lord remembers it (Return.cs); the new lord took no one back on probation.
        RecordPastService(lord, PastServiceEnd.Defected, EnlistmentState.Tier, TierXpEarned(), CampaignDay);
        EnlistmentState.Probation = false;
        // The old lord's debt, not the new one's.
        EnlistmentState.UnpaidDays = 0;
        EnlistmentState.Lord = enemyLord;
        EnlistmentState.ServedKingdom = enemyLord.Clan?.Kingdom;
    }

    private static Hero? EnemyLeader(MobileParty lordParty) =>
        lordParty.Party.MapEventSide.OtherSide.LeaderParty.MobileParty?.LeaderHero;
    
        // ---------- party_wait status text (init + every menu tick) ----------

    // Both wait menus (party_wait, battle_wait) are always available.
    private static bool WaitMenuOnCondition(MenuCallbackArgs args) => true;

    private static void sas_party_wait_on_init(MenuCallbackArgs args) => UpdatePartyMenu(args);

    // Being in party_wait means the reserve was left.
    private static void sas_party_wait_on_tick(MenuCallbackArgs args, CampaignTime dt)
    {
        EnlistmentState.WaitingInReserve = false;
        UpdatePartyMenu(args);
    }

    // Title {PARTY_LEADER} + status lines {PARTY_TEXT}. Dead or party-less lord: every menu closed; Tick ends the service with Lord still set, so UndoDiplomacy runs.
    private static void UpdatePartyMenu(MenuCallbackArgs args)
    {
        if (EnlistRules.Lord is not { IsDead: false, PartyBelongedTo: { } lordParty } lord)
        {
            ExitAllMenus();
            return;
        }
        SetLordCultureBackground(args);
        TextObject menuText = args.MenuContext.GameMenu.GetText();
        menuText.SetTextVariable("PARTY_LEADER", lord.EncyclopediaLinkWithName);
        menuText.SetTextVariable("PARTY_TEXT", StatusText(lordParty));
    }

    // Lord's culture encounter background (party_wait, battle_wait).
    private static void SetLordCultureBackground(MenuCallbackArgs args)
    {
        if (EnlistRules.Lord?.MapFaction?.Culture?.EncounterBackgroundMesh is { } mesh)
            args.MenuContext.SetBackgroundMeshName(mesh);
    }

    // One "Label : value" line each; a lord attached to an army shows the army leader's objective.
    private static string StatusText(MobileParty lordParty)
    {
        bool followsArmy = lordParty is { Army: not null, AttachedTo: not null };
        MobileParty objectiveParty = followsArmy ? lordParty.Army.LeaderParty : lordParty;
        TrackTargetSettlement(objectiveParty);
        _statusText.Clear();
        AppendStatusLine(followsArmy ? _armyObjectiveLabel : _partyObjectiveLabel, ObjectiveText(objectiveParty).ToString());
        AppendStatusLine(_enlistTimeLabel, EnlistmentState.EnlistTime.ToString());
        AppendStatusLine(_daysInServiceLabel, ((int)EnlistmentState.EnlistTime.ElapsedDaysUntilNow).ToString());
        AppendStatusLine(_rankLabel, RankTitle(EnlistmentState.Tier, true));
        AppendStatusLine(_formationLabel, FormationText().ToString());
        AppendStatusLine(_xpLabel, EnlistRules.IsMaxTier ? EnlistmentState.Xp.ToString() : EnlistmentState.Xp + " / " + EnlistmentState.NextLevelXp[EnlistmentState.Tier]);
        // XP reached, only the lord's trust holds the officer rank back: without this line "15779 / 14780" looks like a bug.
        if (IsOnlyTrustMissing())
            _statusText.Append(NextRankLine(EnlistmentState.Tier + 1, true)).Append('\n');
        AppendStatusLine(_dutyLabel, GetDutyDescription(EnlistmentState.Duty));
        return _statusText.ToString();
    }

    private static void AppendStatusLine(TextObject label, string value) =>
        _statusText.Append(label.ToString()).Append(" : ").Append(value).Append('\n');

    // Read by SettlementNameplateVMPatch: the objective's target is tracked, the previous one untracked.
    private static void TrackTargetSettlement(MobileParty party)
    {
        if (EnlistmentState.TrackedSettlement != party.TargetSettlement)
            EnlistmentState.UntrackedSettlement = EnlistmentState.TrackedSettlement;
        EnlistmentState.TrackedSettlement = party.TargetSettlement;
    }

    // First matching behaviour wins; order kept from 1.3.15.
    private static TextObject ObjectiveText(MobileParty party)
    {
        AiBehavior goal = party.DefaultBehavior;
        AiBehavior shortTerm = party.ShortTermBehavior;
        MobileParty? shortTermParty = party.ShortTermTargetParty;
        if (goal == AiBehavior.Hold)
            return Texts.Holding;
        if (shortTerm == AiBehavior.EngageParty && shortTermParty != null)
            return PartyText(Texts.Ids.Engaging, shortTermParty, shortTermParty.LeaderHero);
        // Named after the long-term target, linked to the short-term target's leader (as before).
        if (goal == AiBehavior.GoAroundParty && shortTerm == AiBehavior.GoToPoint)
            return PartyText(Texts.Ids.Chasing, party.TargetParty, shortTermParty?.LeaderHero);
        if (shortTerm == AiBehavior.FleeToPoint && shortTermParty != null)
            return RunningFromText(shortTermParty);
        if (shortTerm == AiBehavior.FleeToGate && shortTermParty != null)
            return PartyText(Texts.Ids.RunningFromToSettlement, shortTermParty, shortTermParty.LeaderHero);
        if (goal == AiBehavior.DefendSettlement)
            return SettlementText(Texts.Ids.Defending, party.TargetSettlement);
        if (goal == AiBehavior.RaidSettlement)
            return SettlementText(Texts.Ids.Raiding, party.TargetSettlement);
        if (goal == AiBehavior.BesiegeSettlement)
            return SettlementText(Texts.Ids.Besieging, party.TargetSettlement);
        // Vanilla MobileParty.GetBehaviorText: an escort (army member marching to its leader) moves by GoToPoint with the leader as
        // ShortTermTargetParty, which GoToPointText would read as a pursuer; it falls through to "Following" below.
        if (shortTerm == AiBehavior.GoToPoint && goal != AiBehavior.EscortParty)
            return GoToPointText(party);
        if (shortTerm == AiBehavior.GoToSettlement)
            return GoToSettlementText(party);
        if (shortTerm == AiBehavior.AssaultSettlement)
            return SettlementText(Texts.Ids.Attacking, party.ShortTermTargetSettlement);
        if (goal == AiBehavior.EscortParty)
            return PartyText(Texts.Ids.Following, shortTermParty ?? party.TargetParty, shortTermParty?.LeaderHero ?? party.TargetParty?.LeaderHero);
        return Texts.UnknownBehavior;
    }

    private static TextObject GoToPointText(MobileParty party)
    {
        if (party.ShortTermTargetParty is { } fleeingFrom)
            return RunningFromText(fleeingFrom);
        bool patrolling = party.DefaultBehavior == AiBehavior.PatrolAroundPoint;
        if (party.TargetSettlement is { } target)
            return patrolling ? SettlementText(Texts.Ids.PatrollingAround, target) : Texts.Travelling;
        return patrolling ? Texts.Patrolling : Texts.GatheringArmy;
    }

    // FLT0000091 / FLT0000092 name the settlement through {TARGET_PARTY}. As vanilla: "Running to" only with an enemy short-term target
    // (an escort following its army leader into a town gets this detour too).
    private static TextObject GoToSettlementText(MobileParty party)
    {
        if (party.ShortTermTargetSettlement is { } detour && detour != party.TargetSettlement)
            return party.ShortTermTargetParty is { } threat && threat.MapFaction.IsAtWarWith(party.MapFaction)
                ? TargetText(Texts.Ids.RunningTo, "TARGET_PARTY", detour.EncyclopediaLinkWithName)
                : TargetText(Texts.Ids.TravellingTo, "TARGET_PARTY", detour.EncyclopediaLinkWithName);
        if (party.DefaultBehavior == AiBehavior.GoToSettlement && party.TargetSettlement is { } target)
            return TargetText(Texts.Ids.TravellingTo, "TARGET_PARTY", target.EncyclopediaLinkWithName);
        if (party.ShortTermTargetParty is { } fleeingFrom)
            return RunningFromText(fleeingFrom);
        return Texts.TravellingToASettlement;
    }

    private static TextObject RunningFromText(MobileParty party) =>
        PartyText(Texts.Ids.RunningFrom, party, party.LeaderHero);

    // {TARGET_PARTY} = party's name; the whole line links to linkHero's encyclopedia page when there is one.
    private static TextObject PartyText(string text, MobileParty party, Hero? linkHero)
    {
        TextObject result = TargetText(text, "TARGET_PARTY", party.Name);
        return linkHero != null ? HyperlinkTexts.GetHeroHyperlinkText(linkHero.EncyclopediaLink, result) : result;
    }

    private static TextObject SettlementText(string text, Settlement settlement) =>
        TargetText(text, "TARGET_SETTLEMENT", settlement.EncyclopediaLinkWithName);

    private static TextObject TargetText(string text, string tag, TextObject target)
    {
        TextObject result = new(text);
        result.SetTextVariable(tag, target);
        return result;
    }

    private static TextObject FormationText()
    {
        CharacterObject player = Hero.MainHero.CharacterObject;
        if (player.IsMounted)
            return player.IsRanged ? _formationHorseArcher : _formationCavalry;
        return player.IsRanged ? _formationRanged : _formationInfantry;
    }

    // ---------- party_wait (option order here = order shown) ----------

    private void AddPartyWaitMenu(CampaignGameStarter starter)
    {
	    starter.AddWaitGameMenu(PartyWaitMenu, Texts.Ids.PartyLeader, sas_party_wait_on_init, WaitMenuOnCondition, null, sas_party_wait_on_tick, GameMenu.MenuAndOptionType.WaitMenuHideProgressAndHoursOption, GameMenu.MenuOverlayType.None, 0f, GameMenu.MenuFlags.None, null);
                starter.AddGameMenuOption(PartyWaitMenu, "party_wait_time_pause", Texts.Ids.RawPauseLabelValue, sas_party_wait_time_pause_on_condition, sas_party_wait_time_pause_on_consequence);
        // Camp, daily use
        starter.AddGameMenuOption(PartyWaitMenu, "party_wait_ask_assignment", Texts.Ids.PartyWaitAskAssignment, sas_party_wait_ask_assignment_on_condition, sas_party_wait_ask_assignment_on_consequence, true);
        starter.AddGameMenuOption(PartyWaitMenu, "party_wait_talk_to", Texts.Ids.PartyWaitTalkTo, sas_party_wait_talk_to_on_condition, sas_party_wait_talk_to_on_consequence);
        starter.AddGameMenuOption(PartyWaitMenu, "party_wait_change_equipment", Texts.Ids.PartyWaitChangeEquipment, sas_party_wait_change_equipment_on_condition, sas_party_wait_change_equipment_on_consequence, true);
        // Lord in a settlement
        starter.AddGameMenuOption(PartyWaitMenu, "party_wait_visit_settlement", Texts.Ids.PartyWaitVisitSettlement, sas_party_wait_visit_settlement_on_condition, sas_party_wait_visit_settlement_on_consequence);
        starter.AddGameMenuOption(PartyWaitMenu, "party_wait_train", Texts.Ids.PartyWaitTrain, sas_party_wait_train_on_condition, sas_party_wait_train_on_consequence);
        starter.AddGameMenuOption(PartyWaitMenu, "party_wait_tournament", Texts.Ids.PartyWaitTournament, sas_party_wait_tournament_on_condition, sas_party_wait_tournament_on_consequence);
        // Sorties and spoils
        starter.AddGameMenuOption(PartyWaitMenu, "party_wait_bandit_attack", Texts.Ids.PartyWaitBanditAttack, sas_party_wait_bandit_attack_on_condition, sas_party_wait_bandit_attack_on_consequence, true);
        starter.AddGameMenuOption(PartyWaitMenu, "party_wait_villager_attack", Texts.Ids.PartyWaitVillagerAttack, sas_party_wait_villager_attack_on_condition, sas_party_wait_villager_attack_on_consequence, true);
        starter.AddGameMenuOption(PartyWaitMenu, "party_wait_caravan_attack", Texts.Ids.PartyWaitCaravanAttack, sas_party_wait_caravan_attack_on_condition, sas_party_wait_caravan_attack_on_consequence, true);
        starter.AddGameMenuOption(PartyWaitMenu, "party_wait_give_prisoners", Texts.Ids.PartyWaitGivePrisoners, sas_party_wait_give_prisoners_on_condition, sas_party_wait_give_prisoners_on_consequence, true);
        // Info
        starter.AddGameMenuOption(PartyWaitMenu, "party_wait_service_record", Texts.Ids.PartyWaitServiceRecord, sas_party_wait_service_record_on_condition, sas_party_wait_service_record_on_consequence);
        // Leaving
        starter.AddGameMenuOption(PartyWaitMenu, "party_wait_ask_leave", Texts.Ids.PartyWaitAskLeave, sas_party_wait_ask_leave_on_condition, sas_party_wait_ask_leave_on_consequence, true);
        starter.AddGameMenuOption(PartyWaitMenu, "party_wait_leave", Texts.Ids.PartyWaitLeave, sas_party_wait_leave_on_condition, sas_party_wait_leave_on_consequence, true);
    }

    internal static bool AlwaysShown(MenuCallbackArgs args, GameMenuOption.LeaveType leaveType)
    {
        args.optionLeaveType = leaveType;
        return true;
    }

    private static void Disable(MenuCallbackArgs args, string reason) => Disable(args, new TextObject(reason));

    private static void Disable(MenuCallbackArgs args, TextObject reason)
    {
        args.IsEnabled = false;
        args.Tooltip = reason;
    }
    
    // Hover: rank, next rank and term; click opens the Service record.
    private static bool sas_party_wait_service_record_on_condition(MenuCallbackArgs args)
    {
        args.optionLeaveType = GameMenuOption.LeaveType.Submenu;
        args.Tooltip = new TextObject(Texts.Ids.NoTranslation + RankTitle(EnlistmentState.Tier, false) + "\n" + NextRankText() + "\n" + TermText());
        return true;
    }

    private static void sas_party_wait_service_record_on_consequence(MenuCallbackArgs args) => GameMenu.SwitchToMenu(ServiceRecordMenu);

    internal static void ReturnToPartyWait(MenuCallbackArgs args) => GameMenu.ActivateGameMenu(PartyWaitMenu);

    private static bool BackOnCondition(MenuCallbackArgs args) => AlwaysShown(args, GameMenuOption.LeaveType.Leave);

    // Label rebuilt in the condition, so Refresh() after the toggle shows the new value.
    private static bool sas_party_wait_time_pause_on_condition(MenuCallbackArgs args)
    {
        MBTextManager.SetTextVariable("SAS_PAUSE_LABEL", _pauseLabel, false);
        MBTextManager.SetTextVariable("SAS_PAUSE_VALUE", EnlistmentState.PauseTimeEnteringSettlement ? _yes : _no, false);
        args.optionLeaveType = GameMenuOption.LeaveType.Wait;
        return true;
    }

    private static void sas_party_wait_time_pause_on_consequence(MenuCallbackArgs args)
    {
        EnlistmentState.PauseTimeEnteringSettlement = !EnlistmentState.PauseTimeEnteringSettlement;
        args.MenuContext.Refresh();
    }

    private static bool sas_party_wait_change_equipment_on_condition(MenuCallbackArgs args) => AlwaysShown(args, GameMenuOption.LeaveType.DefendAction);
    private static void sas_party_wait_change_equipment_on_consequence(MenuCallbackArgs args) => OpenWeaponsmithConversation();

    private static bool sas_party_wait_train_on_condition(MenuCallbackArgs args)
    {
        args.optionLeaveType = GameMenuOption.LeaveType.HostileAction;
        if (EnlistRules.Lord is not { CurrentSettlement.IsTown: true } lord)
            return false;
        // RefreshVisitOption rebuilds the menu when a siege begins or ends (VisitableSettlement changes with it).
        if (EnlistRules.IsLordBesieged)
            Disable(args, Texts.NotWhileUnderSiege);
        else if (lord.PartyBelongedTo?.MemberRoster.TotalHealthyCount < SubModule.Balance.ArenaTrainingMinHealthyTroops)
            Disable(args, Texts.Ids.NotEnoughMenOrUninjured);
        else if (EnlistmentState.LastTrainingTime != CampaignTime.Zero && EnlistmentState.LastTrainingTime.ElapsedDaysUntilNow < SubModule.Balance.ArenaTrainingCooldownDays)
            Disable(args, Texts.Ids.TheMenHaveTrainedToday);
        else if (Hero.MainHero.HitPoints < CustomArenaBattleMissionController.HealthFloor(Hero.MainHero))
            Disable(args, Texts.Ids.YouAreTooBadlyHurt);
        return true;
    }
    
    // The training type and the opponents' order are picked here, before the arena loads, so the mission opens straight on the player's fighter.
    // Not a leave option: vanilla's leave path ends the wait (Stop) before this runs, so the camp's mode is read here first; StartTraining keeps
    // it and RestoreCampTime puts it back when vanilla restarts the wait (fast-forward) after the arena.
    private static void sas_party_wait_train_on_consequence(MenuCallbackArgs args)
    {
        CampaignTimeControlMode campMode = Campaign.Current.TimeControlMode;
        args.MenuContext.GameMenu.EndWait();
        if (EnlistRules.LordParty is { } lordParty)
            CustomArenaBattleMissionController.ShowTrainingInquiry(lordParty.MemberRoster, false, (trainingType, spawnOrder) => StartTraining(trainingType, spawnOrder, campMode));
    }

    private static void StartTraining(CustomArenaBattleMissionController.TrainingType trainingType, CustomArenaBattleMissionController.SpawnOrder spawnOrder, CampaignTimeControlMode campMode)
    {
        if (EnlistRules.Lord is not { CurrentSettlement: { IsTown: true } town, PartyBelongedTo: { } lordParty } lord)
            return;
        KeepCampTime(campMode, town);
        // A town event's alley fight can leave its encounter behind; the arena then crashed in GetAlley (seen with EoE). Finish it first.
        if (PlayerEncounter.Current != null)
            PlayerEncounter.Finish(true);
        EnterSettlementAction.ApplyForParty(MobileParty.MainParty, town);
        MobileParty.MainParty.IsActive = true;
        EnlistmentState.XpDisabled = true;
        EnlistmentState.DisableProps = true;
        EnlistmentState.LastTrainingTime = CampaignTime.Now;
        CustomArenaBattleMissionController.OpenMission(town, lord, lordParty.MemberRoster, trainingType, spawnOrder);
    }

    // Greyed with the reason when the game's join check refuses (Arena Overhaul Redux: grand tournament not open yet, kingdom tournament for
    // sworn lords only; vanilla: wounded; at night SaS's daytime reason instead of vanilla's hidden option). Live: RefreshTournamentOption.
    private static bool sas_party_wait_tournament_on_condition(MenuCallbackArgs args)
    {
        args.optionLeaveType = GameMenuOption.LeaveType.Mission;
        _tournamentOptionShown = TournamentOptionState(out TextObject? reason);
        _tournamentOptionReason = reason?.ToString();
        _tournamentOptionHour = CurrentHour;
        if (_tournamentOptionShown == TournamentOption.Disabled)
            Disable(args, reason!);
        return _tournamentOptionShown != TournamentOption.Hidden;
    }

    private enum TournamentOption { Hidden, Enabled, Disabled }

    // What the tournament option showed when party_wait last ran its condition (display cache only, not saved).
    private static TournamentOption _tournamentOptionShown;
    private static string? _tournamentOptionReason;
    private static int _tournamentOptionHour = -1;

    private static int CurrentHour => (int)CampaignTime.Now.ToHours;

    // The lord's town with a tournament, asked through the game's settlement access check, the one vanilla's town menu uses and other
    // mods wrap (Arena Overhaul Redux). Night: vanilla hides the option without a reason; SaS greys it out with its own.
    private static TournamentOption TournamentOptionState(out TextObject? reason)
    {
        reason = null;
        if (EnlistRules.Lord?.CurrentSettlement is not { IsTown: true, Town.HasTournament: true } town)
            return TournamentOption.Hidden;
        // Vanilla's town menu is out of reach during a siege, so its join check does not look at one.
        if (town.IsUnderSiege)
        {
            reason = Texts.NotWhileUnderSiege;
            return TournamentOption.Disabled;
        }
        if (Campaign.Current.Models.SettlementAccessModel.CanMainHeroDoSettlementAction(town, SettlementAccessModel.SettlementAction.JoinTournament, out bool disable, out TextObject? text))
            return TournamentOption.Enabled;
        if (disable && text != null)
        {
            reason = text;
            return TournamentOption.Disabled;
        }
        if (!Campaign.Current.IsDay)
        {
            reason = Texts.TournamentDaytimeOnly;
            return TournamentOption.Disabled;
        }
        return TournamentOption.Hidden;
    }

    // Every frame from FollowLord while party_wait is open, checked once per game hour (day / night, healing, Arena Overhaul Redux opening
    // days all change on the hour): the option's shown state or reason changed → rebuild party_wait so the condition runs again.
    private static void RefreshTournamentOption()
    {
        int hour = CurrentHour;
        if (hour == _tournamentOptionHour || Campaign.Current.ConversationManager.IsConversationInProgress)
            return;
        _tournamentOptionHour = hour;
        TournamentOption state = TournamentOptionState(out TextObject? reason);
        if (state != _tournamentOptionShown || reason?.ToString() != _tournamentOptionReason)
            Campaign.Current.CurrentMenuContext?.Refresh();
    }

    // Not a leave option: the camp's mode is read before the wait ends (as for training) and kept; back from the arena the map restarts
    // party_wait's wait (fast-forward) once and RestoreCampTime turns it back. No ActivateGameMenu here: its SwitchToMenu starts the wait
    // twice (menu view refresh, then its own StartWait), the first used up the kept mode and the tournament came back fast-forwarding.
    private static void sas_party_wait_tournament_on_consequence(MenuCallbackArgs args)
    {
        CampaignTimeControlMode campMode = Campaign.Current.TimeControlMode;
        args.MenuContext.GameMenu.EndWait();
        if (EnlistRules.Lord?.CurrentSettlement is not { IsTown: true } town)
            return;
        KeepCampTime(campMode, town);
        EnterSettlementAction.ApplyForParty(MobileParty.MainParty, town);
        MobileParty.MainParty.IsActive = true;
        EnlistmentState.XpDisabled = true;
        EnlistmentState.DisableProps = true;
        TournamentGame tournament = Campaign.Current.TournamentManager.GetTournamentGame(town.Town);
        SandBoxMission.OpenTournamentFightMission(town.LocationComplex.GetScene("arena", town.Town.GetWallLevel()), tournament, town, town.Culture, true);
        Campaign.Current.TournamentManager.OnPlayerJoinTournament(tournament.GetType(), town);
    }
    
    // Settlement the shown "Visit" option was built for; RefreshVisitOption rebuilds party_wait when the lord's differs (castle / village
    // entries and exits get no party_wait reopen, unlike towns). Display cache only, not saved.
    private static Settlement? _visitOptionSettlement;

    // Lord's town, castle or village; greyed below Balance.VisitSettlementMinTier.
    private static bool sas_party_wait_visit_settlement_on_condition(MenuCallbackArgs args)
    {
        args.optionLeaveType = GameMenuOption.LeaveType.VisitTown;
        _visitOptionSettlement = EnlistRules.VisitableSettlement;
        if (_visitOptionSettlement is not { } settlement)
            return false;
        MBTextManager.SetTextVariable("SAS_SETTLEMENT", settlement.Name, false);
        if (!EnlistRules.CanVisitSettlements)
        {
            TextObject tooltip = new(Texts.Ids.LeaveCampTierTooLow);
            tooltip.SetTextVariable("TIER", SubModule.Balance.VisitSettlementMinTier);
            args.IsEnabled = false;
            args.Tooltip = tooltip;
        }
        return true;
    }

    // Out of this menu callback first: the encounter opens vanilla's menu on a clean map.
    private static void sas_party_wait_visit_settlement_on_consequence(MenuCallbackArgs args) => SubModule.ExecuteActionOnNextTick(StartSettlementVisit);

    // Every frame from FollowLord while party_wait is open: the lord entered or left a castle / village (or its siege / battle state changed).
    private static void RefreshVisitOption()
    {
        if (EnlistRules.VisitableSettlement == _visitOptionSettlement || Campaign.Current.ConversationManager.IsConversationInProgress)
            return;
        _visitOptionSettlement = EnlistRules.VisitableSettlement;
        Campaign.Current.CurrentMenuContext?.Refresh();
    }

    // Same call as a map click on the settlement: vanilla picks the menu (town_outside / castle_outside / village_outside → town / castle / village) and handles Leave.
    // castle_outside goes on by itself only with SaSSettlementAccessModel, which reads VisitedSettlement: set it before the encounter.
    private static void StartSettlementVisit()
    {
        if (!EnlistRules.CanVisitSettlements || EnlistRules.VisitableSettlement is not { } settlement)
            return;
        ExitAllMenus();
        if (PlayerEncounter.Current != null)
            PlayerEncounter.Finish(true);
        EnlistmentState.VisitedSettlement = settlement;
        // A visiting party is active in vanilla; ShadowLordParty deactivates it after the visit.
        MobileParty.MainParty.IsActive = true;
        EncounterManager.StartSettlementEncounter(MobileParty.MainParty, settlement);
    }

    // Back to camp, in LeaveLordPartyAction's order; FollowLord reopens party_wait.
    internal static void EndSettlementVisit()
    {
        if (!EnlistRules.IsVisitingSettlement)
            return;
        EnlistmentState.VisitedSettlement = null;
        MobileParty main = MobileParty.MainParty;
        if (main.CurrentSettlement != null)
        {
            HidePlayerParty();
            LeaveSettlementAction.ApplyForParty(main);
        }
        if (PlayerEncounter.Current != null)
            PlayerEncounter.Finish(true);
    }

    private static bool sas_party_wait_talk_to_on_condition(MenuCallbackArgs args) => AlwaysShown(args, GameMenuOption.LeaveType.Conversation);
    private static void sas_party_wait_talk_to_on_consequence(MenuCallbackArgs args) => GameMenu.SwitchToMenu(TalkToMenu);

    // A served term has the honourable exit (retirement offer), as for abandon. Greyed for Balance.LeavePleaLockDays after a blundered discharge plea,
    // but not while the lord owes the player his wages (EnlistRules.IsUnpaidLeaveOpen).
    private static bool sas_party_wait_ask_leave_on_condition(MenuCallbackArgs args)
    {
        _askLeaveOptionDays = FreeLeaveDays;
        if (!AlwaysShown(args, GameMenuOption.LeaveType.LeaveTroopsAndFlee) || EnlistRules.IsTermServed)
            return false;
        if (EnlistRules.Lord is not { } lord)
            return true;
        if (EnlistRules.IsUnpaidLeaveOpen)
        {
            TextObject unpaid = new(Texts.Ids.UnpaidLeaveHint);
            unpaid.SetTextVariable("LORD", lord.Name);
            unpaid.SetTextVariable("DAYS", EnlistmentState.UnpaidDays);
            args.Tooltip = unpaid;
        }
        else if (EnlistmentState.LeaveAskBlockedUntil.IsFuture)
        {
            TextObject reason = new(Texts.Ids.WillNotHearAnotherRequest);
            reason.SetTextVariable("LORD", lord.Name);
            reason.SetTextVariable("DAYS", Math.Max(1, (int)Math.Ceiling(EnlistmentState.LeaveAskBlockedUntil.RemainingDaysFromNow)));
            Disable(args, reason);
        }
        return true;
    }

    // Days without pay named in the option's tooltip; 0 = the free leave is not open.
    private static int FreeLeaveDays => EnlistRules.IsUnpaidLeaveOpen ? EnlistmentState.UnpaidDays : 0;
    // FreeLeaveDays the shown option was built for.
    private static int _askLeaveOptionDays;

    // Every frame from FollowLord while party_wait is open: vanilla builds options and tooltips only with the menu, and the unpaid days pass while it is open.
    private static void RefreshAskLeaveOption()
    {
        if (FreeLeaveDays == _askLeaveOptionDays || Campaign.Current.ConversationManager.IsConversationInProgress)
            return;
        _askLeaveOptionDays = FreeLeaveDays;
        Campaign.Current.CurrentMenuContext?.Refresh();
    }

    private static void sas_party_wait_ask_leave_on_consequence(MenuCallbackArgs args)
    {
        if (EnlistRules.Lord is not { } lord)
            return;
        EnlistmentState.Conversation = SaSConversation.AskLeave;
        OpenLordConversation(lord, CreateAskLeaveDialog());
    }

    private static bool sas_party_wait_ask_assignment_on_condition(MenuCallbackArgs args) => AlwaysShown(args, GameMenuOption.LeaveType.Continue);

    private void sas_party_wait_ask_assignment_on_consequence(MenuCallbackArgs args)
    {
        if (EnlistRules.Lord is not { } lord)
            return;
        EnlistmentState.Conversation = SaSConversation.AskDuty;
        OpenMapConversation(DutySpeaker(lord), CreateAskAssignmentDialog());
    }

    // Shown only with an enemy lord to hand over.
    private static bool sas_party_wait_give_prisoners_on_condition(MenuCallbackArgs args)
    {
        args.optionLeaveType = GameMenuOption.LeaveType.BribeAndEscape;
        return HasValuablePrisoners();
    }

    private static void sas_party_wait_give_prisoners_on_consequence(MenuCallbackArgs args)
    {
        if (EnlistRules.Lord is not { } lord)
            return;
        EnlistmentState.Conversation = SaSConversation.GivePrisoners;
        OpenLordConversation(lord, CreateGivePrisonersDialog());
    }

    private static bool HasValuablePrisoners()
    {
        if (EnlistRules.Lord is not { } lord)
            return false;
        foreach (CharacterObject prisoner in PartyBase.MainParty.PrisonerHeroes)
        {
            if (prisoner.HeroObject is { IsLord: true, Clan: not null } hero && hero.Clan.MapFaction.IsAtWarWith(lord.MapFaction))
                return true;
        }
        return false;
    }

    // ---------- cavalry sorties ----------

    // Bandit bait run: Core\EnlistmentBehavior.BaitRun.cs; villager / caravan sorties: Core\EnlistmentBehavior.Cavalry.cs.

    // Last failing check wins the tooltip, as before.
    private static void RequireFitRider(MenuCallbackArgs args)
    {
        if (!Hero.MainHero.CharacterObject.IsMounted)
            Disable(args, Texts.Ids.YouNeedToBeMounted);
        if (Hero.MainHero.IsWounded)
            Disable(args, Texts.Ids.YouAreWounded);
    }

    private static void ReportEscaped(string text)
    {
        InformationManager.DisplayMessage(new InformationMessage(new TextObject(text).ToString()));
        GameMenu.ActivateGameMenu(PartyWaitMenu);
    }

    // Parties within the hidden main party's seeing range (it sits under the lord), filtered by the caller.
    private static List<MobileParty> NearbyParties(Func<MobileParty, bool> match)
    {
        List<MobileParty> result = [];
        LocatableSearchData<MobileParty> search = MobileParty.StartFindingLocatablesAroundPosition(MobileParty.MainParty.Position.ToVec2(), MobileParty.MainParty.SeeingRange);
        for (MobileParty? party = MobileParty.FindNextLocatable(ref search); party != null; party = MobileParty.FindNextLocatable(ref search))
        {
            if (match(party))
                result.Add(party);
        }
        return result;
    }

    // Bandit flag or bandit faction (Bandit Militias Redux militias belong to a bandit clan). On the map and free to move: a bait run (BaitRun.cs) is called off at once for bandits in a battle or settlement.
    private static List<MobileParty> NearbyBandits() =>
        NearbyParties(p => (p.IsBandit || p.IsBanditBossParty || p.MapFaction is { IsBanditFaction: true }) && p.TargetParty != EnlistRules.LordParty
                           && p.MapEvent == null && p.CurrentSettlement == null && !p.IsCurrentlyAtSea);

    // Enemy villagers / caravans on the map and free to move: a cavalry sortie (Cavalry.cs) rides back once its target is in a battle, settlement or at sea.
    private static List<MobileParty> NearbyVillagers() =>
        NearbyParties(p => p.IsVillager && p.MapFaction.IsAtWarWith(Hero.MainHero.MapFaction) && p.CurrentSettlement == null && p.MapEvent == null && !p.IsCurrentlyAtSea);

    private static List<MobileParty> NearbyCaravans() =>
        NearbyParties(p => p.IsCaravan && p.MapFaction.IsAtWarWith(Hero.MainHero.MapFaction) && p.CurrentSettlement == null && p.MapEvent == null && !p.IsCurrentlyAtSea);

    // Closest to the main party (it sits under the lord), or null.
    private static MobileParty? NearestParty(List<MobileParty> parties)
    {
        MobileParty? nearest = null;
        float best = float.MaxValue;
        for (int i = 0; i < parties.Count; i++)
        {
            float distance = MobileParty.MainParty.Position.Distance(parties[i].Position);
            if (distance < best)
            {
                best = distance;
                nearest = parties[i];
            }
        }
        return nearest;
    }

    // ---------- abandon ----------

    private static bool sas_party_wait_leave_on_condition(MenuCallbackArgs args)
    {
        args.optionLeaveType = GameMenuOption.LeaveType.Escape;
        // A served term has the honourable exit (retirement offer); desertion is hidden until it is answered.
        if (EnlistRules.Lord is not { } lord || EnlistRules.IsTermServed)
            return false;
        if (IsDesertionAtSea)
            Disable(args, Texts.Ids.ThereIsNowhereToRun);
        else
            args.Tooltip = DesertTooltip(lord);
        return true;
    }

    private static void sas_party_wait_leave_on_consequence(MenuCallbackArgs args)
    {
        if (EnlistRules.Lord is not { } lord)
            return;
        TextObject body = new(Texts.Ids.YouMeanToSlipOut);
        body.SetTextVariable("LORD", lord.Name);
        InformationManager.ShowInquiry(new InquiryData(
            Texts.PartyWaitLeave.ToString(), body.ToString(),
            true, true, _yes.ToString(), _no.ToString(),
            AbandonParty, null,
            "", 0f, null, null, null), false, false);
    }

    // ---------- talk-to submenu ----------

        private static void AddTalkToMenu(CampaignGameStarter starter)
    {
        starter.AddGameMenu(TalkToMenu, Texts.Ids.PartyWaitTalkToOtherMembers, sas_party_wait_talk_to_other_members_on_init, GameMenu.MenuOverlayType.None, GameMenu.MenuFlags.None, null);
        starter.AddGameMenuOption(TalkToMenu, "party_wait_talk_to_other_members_item", Texts.Ids.RawCharName, sas_party_wait_talk_to_other_members_item_on_condition, sas_party_wait_talk_to_other_members_item_on_consequence, false, -1, true);
        starter.AddGameMenuOption(TalkToMenu, "party_wait_talk_to_other_members_back", GameTexts.FindText("str_back").ToString(), BackOnCondition, ReturnToPartyWait, true);
    }

    // Heroes of the lord's party (of every party in his army when he has one). Town wanderers are not listed: they sit in the tavern (settlement visit).
    private static void sas_party_wait_talk_to_other_members_on_init(MenuCallbackArgs args)
    {
        List<Hero> heroes = [];
        if (EnlistRules.LordParty is { } lordParty)
        {
            if (lordParty.Army is { } army)
            {
                foreach (MobileParty party in army.Parties)
                    AddRosterHeroes(party.MemberRoster, heroes);
            }
            else
            {
                AddRosterHeroes(lordParty.MemberRoster, heroes);
            }
        }
        args.MenuContext.SetRepeatObjectList(heroes);
    }

    private static void AddRosterHeroes(TroopRoster roster, List<Hero> heroes)
    {
        List<TroopRosterElement> troops = roster.GetTroopRoster();
        for (int i = 0; i < troops.Count; i++)
        {
            if (troops[i].Character.IsHero)
                heroes.Add(troops[i].Character.HeroObject);
        }
    }

    private static bool sas_party_wait_talk_to_other_members_item_on_condition(MenuCallbackArgs args)
    {
        args.optionLeaveType = GameMenuOption.LeaveType.Conversation;
        Hero? hero = args.MenuContext.GetCurrentRepeatableObject() as Hero;
        MBTextManager.SetTextVariable("CHAR_NAME", hero != null ? TalkToName(hero) : null, false);
        if (hero != null)
            MenuHelper.SetIssueAndQuestDataForHero(args, hero);
        return true;
    }

    // "Name (Clan)"; clan-less heroes show the name only.
    private static TextObject TalkToName(Hero hero) =>
        new(hero.Clan != null ? $"{hero.Name} ({hero.Clan.Name})" : hero.Name.ToString());

    private static void sas_party_wait_talk_to_other_members_item_on_consequence(MenuCallbackArgs args)
    {
        if (args.MenuContext.GetSelectedObject() is not Hero hero)
            return;
        Campaign.Current.CurrentConversationContext = ConversationContext.PartyEncounter;
        OpenConversation(hero.CharacterObject);
    }

    // ---------- battle_wait (reserve) ----------

    private static void AddBattleWaitMenu(CampaignGameStarter starter)
    {
	    starter.AddWaitGameMenu(BattleWaitMenu, Texts.Ids.YouAreWaitingInReserve, sas_battle_wait_on_init, WaitMenuOnCondition, null, null, GameMenu.MenuAndOptionType.WaitMenuHideProgressAndHoursOption, GameMenu.MenuOverlayType.None, 0f, GameMenu.MenuFlags.None, null);
	    starter.AddGameMenuOption(BattleWaitMenu, "battle_wait_back", Texts.Ids.BattleWaitBack, sas_battle_wait_back_on_condition, sas_battle_wait_back_on_consequence, true);
	    starter.AddGameMenuOption(BattleWaitMenu, "sas_battle_wait_abandon", Texts.Ids.PartyWaitLeave, sas_battle_wait_abandon_on_condition, sas_battle_abandon_on_consequence, true);
    }

    private static void sas_battle_wait_on_init(MenuCallbackArgs args) => SetLordCultureBackground(args);

    private static bool sas_battle_wait_back_on_condition(MenuCallbackArgs args) => AlwaysShown(args, GameMenuOption.LeaveType.HostileAction);

    private static void sas_battle_wait_back_on_consequence(MenuCallbackArgs args)
    {
        EnlistmentState.WaitingInReserve = false;
        ExitAllMenus();
        GameMenu.ActivateGameMenu(PartyWaitMenu);
    }

    // ---------- service record (rank, term, privileges, reputation) ----------

    private static readonly TextObject _highestRankText = Texts.HighestRankReached;
    private static readonly TextObject _termServedText = Texts.TermOfServiceCompleted;
    private static readonly TextObject _reputationHeader = Texts.Reputation;
    private static readonly TextObject _otherKingdomsHeader = Texts.OtherKingdoms;
    private static readonly TextObject _reenlistNote = Texts.IfYouEnlistAgainYour;

    private static void AddServiceRecordMenu(CampaignGameStarter starter)
    {
        starter.AddGameMenu(ServiceRecordMenu, Texts.Ids.RawServiceRecord, sas_service_record_on_init, GameMenu.MenuOverlayType.None, GameMenu.MenuFlags.None, null);
        starter.AddGameMenuOption(ServiceRecordMenu, "sas_service_record_back", Texts.Ids.ServiceRecordBack, BackOnCondition, ReturnToPartyWait, true);
    }

    private static void sas_service_record_on_init(MenuCallbackArgs args) =>
        args.MenuContext.GameMenu.GetText().SetTextVariable("SAS_SERVICE_RECORD", ServiceRecordText());

    // Menu text is rich text (<b>, <img>); the hover tooltip gets plain lines only.
    private static string ServiceRecordText()
    {
        StringBuilder text = new();
        text.Append(Bold(_rankLabel)).Append('\n')
            .Append(RankTitle(EnlistmentState.Tier, true)).Append('\n')
            .Append(NextRankText()).Append('\n')
            .Append(TermText()).Append("\n\n");
        AppendRankPrivileges(text);
        AppendReputation(text);
        return text.ToString().TrimEnd('\n');
    }

    // The daily rank-up (Ticks.cs) promotes once Xp passes NextLevelXp[Tier]; into OfficerTier also the lord's trust (IsOfficerGateClosed); another mod's
    // PromotionVeto (public API) adds its reason. Also the battle results window (SPScoreboardVMPatch).
    internal static string NextRankText()
    {
        if (EnlistRules.IsMaxTier)
            return _highestRankText.ToString();
        int nextTier = EnlistmentState.Tier + 1;
        TextObject line = NextRankLine(nextTier, IsOfficerGateClosed(nextTier));
        if (SaSApiHooks.PromotionVetoReason(nextTier) is { } held)
            line = TwoSentences(line, held);
        return line.ToString();
    }

    // Same XP check as the daily rank-up (Ticks.cs).
    private static bool IsOnlyTrustMissing() =>
        !EnlistRules.IsMaxTier && EnlistmentState.Xp > EnlistmentState.NextLevelXp[EnlistmentState.Tier] && IsOfficerGateClosed(EnlistmentState.Tier + 1);

    // Without PromotionVeto: the camp menu asks for this line on every tick, and other mods' handlers must not run that often.
    private static TextObject NextRankLine(int nextTier, bool trustNeeded)
    {
        TextObject line = new(trustNeeded ? Texts.Ids.NextRankXPAndTrust : Texts.Ids.NextRankXPToGo);
        line.SetTextVariable("RANK", RankTitle(nextTier, false));
        line.SetTextVariable("XP", Math.Max(0, EnlistmentState.NextLevelXp[EnlistmentState.Tier] - EnlistmentState.Xp + 1));
        if (trustNeeded && EnlistRules.Lord is { } lord)
        {
            line.SetTextVariable("LORD", lord.Name);
            line.SetTextVariable("BAND", BandName(ReputationBand.Trusted));
        }
        return line;
    }

    private static string TermText()
    {
        if (EnlistRules.IsTermServed)
            return _termServedText.ToString();
        TextObject line = new(Texts.Ids.TermOfServiceDaysLeft);
        line.SetTextVariable("DAYS", TermDaysLeft);
        return line.ToString();
    }

    // Lord and his kingdom with their bands (+ the vassalage requirements until offered, not with VassalageOfferEnabled off), re-enlist note, then other kingdoms above 0.
    private static void AppendReputation(StringBuilder text)
    {
        text.Append(Bold(_reputationHeader)).Append('\n');
        if (EnlistRules.Lord is not { } lord)
            return;
        IFaction faction = lord.MapFaction;
        AppendReputationLine(text, lord.Name, GetLordReputation(lord));
        AppendReputationLine(text, faction.Name, GetKingdomReputation(faction));
        if (SubModule.Settings.VassalageOfferEnabled && faction is Kingdom && EnlistmentState.KingVassalOffered?.Contains(faction) != true)
        {
            TextObject vassal = new(Texts.Ids.AtReputationWithItsRuler);
            vassal.SetTextVariable("KINGDOM", faction.Name);
            vassal.SetTextVariable("LORD", lord.Name);
            vassal.SetTextVariable("VALUED", BandName(ReputationBand.Valued));
            vassal.SetTextVariable("FAVOURED", BandName(ReputationBand.Favoured));
            text.Append(vassal.ToString()).Append('\n');
        }
        text.Append(_reenlistNote.ToString()).Append("\n\n");
        bool headerShown = false;
        foreach (Kingdom kingdom in Campaign.Current.Kingdoms)
        {
            int reputation = GetKingdomReputation(kingdom);
            if (kingdom == faction || reputation <= 0)
                continue;
            if (!headerShown)
            {
                text.Append(Bold(_otherKingdomsHeader)).Append('\n');
                headerShown = true;
            }
            AppendReputationLine(text, kingdom.Name, reputation);
        }
    }

    private static void AppendReputationLine(StringBuilder text, TextObject name, int reputation)
    {
        TextObject line = new(Texts.Ids.ReputationLine);
        line.SetTextVariable("NAME", name);
        line.SetTextVariable("AMOUNT", reputation);
        line.SetTextVariable("MAX", SubModule.Balance.ReputationMax);
        line.SetTextVariable("BAND", BandName(BandOf(reputation)));
        text.Append(line.ToString()).Append('\n');
    }

    private static string Bold(TextObject header) => "<b>" + header + "</b>";

    // ---------- "return to army camp" on vanilla settlement menus (OnAfterSessionLaunched, so it is the last option) ----------

    private static void AddReturnToCampOptions(CampaignGameStarter starter)
    {
        for (int i = 0; i < _returnToCampMenus.Length; i++)
            starter.AddGameMenuOption(_returnToCampMenus[i], "party_wait_return_" + _returnToCampMenus[i], Texts.Ids.ReturnToCamp, sas_party_wait_return_on_condition, sas_party_wait_return_on_consequence, true);
    }

    private static bool sas_party_wait_return_on_condition(MenuCallbackArgs args)
    {
        args.optionLeaveType = GameMenuOption.LeaveType.Leave;
        return EnlistRules.IsEnlisted;
    }
    
    private static void sas_party_wait_return_on_consequence(MenuCallbackArgs args)
    {
        EndSettlementVisit();
        ReturnToPartyWait(args);
    }
}