using System;
using System.Collections.Generic;
using ServeAsSoldier.Compat;
using ServeAsSoldier.Diagnostics;
using ServeAsSoldier.Patches;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.Conversation.Persuasion;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.Core;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade;

namespace ServeAsSoldier.Core;

// SaS-FEATURE: enlist / leave service — mid-term leave by conversation with the lord (refused before Balance.LeaveMinServiceDays; below OfficerTier only by buying out the rest of the term; officers at a relation cost; once per term a plea (persuasion talk) to leave without either, a blunder bars asking for Balance.LeavePleaLockDays; free at once after Balance.LeaveUnpaidDays days in a row without pay; hidden once the term is served; kit handed in, baggage returned), troops folded into the lord's party below officer rank (the lord says so; an officer keeps his own), inventory stored as baggage, own gear moved to the inventory, joining rank from the past service with the lord, the kingdom's reputation band or a transfer after an interrupted service (JoiningTier), with the XP earned within that rank before (JoiningXp; Resume.cs: an interrupted term with the same lord goes on), kit of the joining tier issued, main party hidden, diplomacy synced; retirement offer at the end of each term (re-enlist for a bonus and a new term at standard pay or after one pay bargain talk — gear untouched, retire keeping the kit with extra reputation, or be asked again later; both give the term's reputation); every ending goes through LeaveLordPartyAction with its ServiceEnd | gate: always
public partial class EnlistmentBehavior
{
    // ---------- enlist (lord dialog / reform-party talk / sas.enlist) ----------

    // Enlists with the given lord at the joining rank (JoiningTier: past service with him, else kingdom reputation); the kit issued is that rank's.
    // raisePercent: negotiated raise for the term (0 = standard pay). rank > 0: that rank instead (public API TryEnlist, already within 1..MaxTier).
    internal void JoinPartyAction(Hero? lord, int raisePercent = 0, int rank = 0)
    {
        if (lord == null)
            return;
        // Lord talked to in a scene (keep, tavern): end the mission and join once back on the map. Leaving the settlement under a live mission
        // breaks end-of-mission code that reads Settlement.CurrentSettlement (Fourberie FourbMissionController.OnEndMissionInternal → NullReferenceException).
        if (Mission.Current is { } mission)
        {
            mission.EndMission();
            SubModule.ExecuteActionOnMap(() => JoinPartyAction(lord, raisePercent, rank));
            return;
        }
        // On the map the lord conversation is a PlayerEncounter; finish it before the party is hidden/moved, otherwise the engine dereferences the invisible party's visual and crashes without a report.
        if (PlayerEncounter.Current != null)
            PlayerEncounter.Finish(true);

        int tier = rank > 0 ? rank : JoiningTier(lord);
        int xp = JoiningXp(lord, tier);
        // Read before the record is cleared below: an interrupted term with this lord goes on, or another lord of its kingdom took the player in by it (Resume.cs).
        bool resume = IsResumeOpen(lord);
        Hero? transferredFrom = !resume && !LeftAsDeserter(lord) && TransferTier(lord) == tier ? EnlistmentState.InterruptedLord : null;
        // Clean slate: Tier 1, no duty, empty storage, every per-service flag off.
        EnlistmentState.Reset();
        EnlistmentState.Lord = lord;
        EnlistmentState.ServedKingdom = lord.Clan?.Kingdom;
        EnlistmentState.EnlistTime = CampaignTime.Now;
        StartTerm(SubModule.Balance.RetireTermDays);
        EnlistmentState.Duty = Duty.GruntWork;
        EnlistmentState.Tier = tier;
        EnlistmentState.Xp = xp;
        EnlistmentState.WageRaisePercent = raisePercent;
        // Taken back after a desertion or defection (Return.cs).
        EnlistmentState.Probation = LeftAsDeserter(lord);
        if (resume)
            ResumeInterruptedTerm(lord, raisePercent);
        // Used or not, the interrupted service is over with any new service.
        EnlistmentState.ClearInterruptedService();
        // Deferred one tick: DeclareWarAction notifies map-UI receivers that do not exist yet inside a dialog consequence.
        SubModule.ExecuteActionOnNextTick(UpdateDiplomacy);
        // Next tick as well: cancelling fires map-notification events.
        SubModule.ExecuteActionOnNextTick(VassalAndMercenaryOfferCampaignBehaviorPatch.CancelPendingOffers);
        HidePlayerParty();
        // An officer keeps his own troops; below officer rank they fall in with the lord's (he says so in the welcome line, TroopsTakenOnEnlist).
        if (!IsOfficerRank(tier))
            DisbandParty();
        StoreOwnGearAndIssueKit(lord, tier);
        ExitAllMenus();
        ShowJoiningTier(lord, tier, transferredFrom);
        if (resume)
            ShowResumedTerm(lord);
    }

    // The player's own troops (not heroes) go to the lord's party on enlisting at this rank.
    internal static bool TroopsTakenOnEnlist(int tier) => !IsOfficerRank(tier) && HasOwnTroops();

    internal static bool HasOwnTroops() => MobileParty.MainParty.MemberRoster.TotalRegulars > 0;

    // Welcome / bargain reply: the lord's line + "your men fall in with mine" when he takes the player's troops.
    private static TextObject WithTroopsTaken(TextObject line, int tier) => TroopsTakenOnEnlist(tier) ? TwoSentences(line, Texts.EnlistTroopsTaken) : line;

    // Inventory → StoredItems (baggage; the player is told), companions' kits → CompanionStoredGear, worn gear → inventory with its slots noted in OwnGear,
    // then the service kit of a troop of the joining tier (KitTroop). The culture has no troop with a battle set: the player keeps wearing his own gear.
    private static void StoreOwnGearAndIssueKit(Hero lord, int tier)
    {
        ItemRoster inventory = MobileParty.MainParty.ItemRoster;
        bool hadItems = inventory.Count > 0;
        TransferAllItems(inventory, EnlistmentState.StoredItems);
        if (hadItems)
            MBInformationManager.AddQuickInformation(Texts.YourBelongingsGoToThe, 0, lord.CharacterObject, null, "");
        StorePartyCompanionsGear();
        Equipment worn = Hero.MainHero.BattleEquipment;
        EnlistmentState.OwnGear = new Equipment(worn);
        // Another mod may pick the troop instead (public API KitTroopFilter).
        if (SaSApiHooks.FilterKitTroop(lord, tier, KitTroop(lord, tier)) is not { } troop)
        {
            SaSLogger.Warn($"Enlist: {lord.Culture?.Name} has no troop with a battle set; no service kit issued.");
            return;
        }
        MoveWornGearToInventory(worn);
        IssueKit(Hero.MainHero, troop.FirstBattleEquipment);
        SaSLogger.Debug($"Enlist: tier {tier}, service kit of {troop.Name} (tier {troop.Tier}).");
    }

    // Joining above tier 1: by the rank last held with him (kept, or one below after a desertion or defection), by the service under transferredFrom
    // (interrupted service, Resume.cs) or by the kingdom's reputation.
    private static void ShowJoiningTier(Hero lord, int tier, Hero? transferredFrom)
    {
        if (tier == 1)
            return;
        TextObject text;
        if (EnlistmentState.PastServiceTiers.TryGetValue(lord, out int pastTier) && tier <= pastTier)
        {
            text = new TextObject(tier < pastTier ? Texts.Ids.EnlistedBelowPastRank : Texts.Ids.EnlistedAtPastRank);
            text.SetTextVariable("LORD", lord.Name.ToString());
        }
        else if (transferredFrom != null)
        {
            text = new TextObject(Texts.Ids.EnlistedByTransfer);
            text.SetTextVariable("OLD_LORD", transferredFrom.Name.ToString());
        }
        else
        {
            text = new TextObject(Texts.Ids.HasEnlistedAtTierDue);
            text.SetTextVariable("FACTION", lord.MapFaction.Name.ToString());
        }
        text.SetTextVariable("HERO", Hero.MainHero.Name.ToString());
        text.SetTextVariable("TIER", tier.ToString());
        MBInformationManager.AddQuickInformation(text, 0, Hero.MainHero.CharacterObject, null, "");
    }

    // Every non-hero troop goes to the lord's party; heroes (companions, family) stay with the player.
    internal static void DisbandParty()
    {
        TroopRoster roster = MobileParty.MainParty.MemberRoster;
        if (roster.TotalManCount <= 1 || EnlistRules.LordParty is not { } lordParty)
            return;
        List<TroopRosterElement> troops = [];
        foreach (TroopRosterElement element in roster.GetTroopRoster())
        {
            if (!element.Character.IsHero)
                troops.Add(element);
        }
        for (int i = 0; i < troops.Count; i++)
        {
            lordParty.MemberRoster.AddToCounts(troops[i].Character, troops[i].Number, false, 0, 0, true, -1);
            roster.AddToCounts(troops[i].Character, -troops[i].Number, false, 0, 0, true, -1);
        }
    }

    internal static void HidePlayerParty() => MobileParty.MainParty.IsVisible = false;
    private static void ShowPlayerParty() => MobileParty.MainParty.IsVisible = true;

    // ---------- leave ----------

    // Ends the service. end: what happens to the gear (ServiceEnd) — the kit handed in or kept, the baggage returned or lost. The inventory is never emptied.
    // endReason: SaSApiPublisher.End* id told to other mods ("" = not a service ending, e.g. clean-up while not enlisted).
    internal static void LeaveLordPartyAction(ServiceEnd end, string endReason)
    {
        if (EnlistRules.IsEnlisted && endReason.Length > 0)
            SaSApiPublisher.NoteServiceEnding(endReason);
        SubModule.Enlistment?.StopOutOnMap();
        // Before Lord is cleared: the relation carry is paid out; the lord remembers how it ended, the rank left at and the XP earned within it (Return.cs,
        // JoiningTier / JoiningXp); an ending without the player's choice keeps the term and rank for a return or a transfer (Resume.cs).
        if (EnlistRules.Lord is { } lord)
        {
            FlushRelationCarry(true);
            if (PastServiceEndFor(endReason) is { } pastEnd)
                RecordPastService(lord, pastEnd, EnlistmentState.Tier, TierXpEarned(), CampaignDay);
            RecordInterruptedService(lord, endReason);
        }
        MobileParty main = MobileParty.MainParty;
        main.IsActive = true;
        if (main.CurrentSettlement != null)
            LeaveSettlementAction.ApplyForParty(main);
        // Before Lord is cleared: PlayerArmyWaitBehaviorPatch keeps the "army dispersed" menu away.
        DisbandTempArmy(true);
        // The lord's own army, joined for his battle: ReleaseArmies only runs while he lives, so a service ended by his death left the player
        // in it with vanilla's army menu. Vanilla's own "Leave Army" does just this.
        if (main.Army is { } army && army.LeaderParty != main)
            main.Army = null;
        UndoDiplomacy();
        // Lord cleared before anything that touches the party: the IsVisible setter and the encounter/loot patches are gated on IsEnlisted.
        EnlistmentState.Lord = null;
        ShowPlayerParty();
        if (end == ServiceEnd.KitReturned)
        {
            ReturnCompanionKits();
            ReturnKit();
        }
        if (PlayerEncounter.Current != null)
            PlayerEncounter.Finish(true);
        if (end == ServiceEnd.BaggageLost)
            LoseBaggage();
        else
            TransferAllItems(EnlistmentState.StoredItems, main.ItemRoster);
        EnlistmentState.Reset();
        // Shipless at sea: raft the party with NavalDLC's own condition (RaftStateCampaignBehavior.ShouldActivateRaftStateForMobileParty only runs on battle end, army leave or ship loss).
        // Not a captured player: NavalDLC takes a captive's party off the raft (OnHeroPrisonerTaken) and rafts it itself when he is released at sea.
        if (!Hero.MainHero.IsPrisoner && main.IsCurrentlyAtSea && !main.IsInRaftState && !main.HasNavalNavigationCapability)
            RaftStateChangeAction.ActivateRaftStateForParty(main);
    }

    // Ending chosen in a conversation or inquiry (or by another mod, public API TryEndService): the hub menu is dropped first, so a menu the ending opens (NavalDLC's raft menu at sea) stays open.
    internal static void LeaveService(ServiceEnd end, string endReason)
    {
        ExitAllMenus();
        LeaveLordPartyAction(end, endReason);
    }
    
    // ---------- ask for leave (party_wait "Ask commander for leave") ----------

    // Buy-out named by the lord in this conversation.
    private static int _leaveBuyout;

    private static int ServedDays => (int)EnlistmentState.EnlistTime.ElapsedDaysUntilNow;
    private static int TermDaysLeft => Math.Max(1, (int)Math.Ceiling(EnlistmentState.TermEndTime.RemainingDaysFromNow));
    private static bool IsLeaveTooEarly => ServedDays < SubModule.Balance.LeaveMinServiceDays;

    // Mid-term discharge is the lord's call: refused before Balance.LeaveMinServiceDays; below OfficerTier only by buying out the rest of the term; officers at a relation cost. Kit handed in, baggage returned either way.
    // Unpaid for Balance.LeaveUnpaidDays days in a row (EnlistRules.IsUnpaidLeaveOpen): free, whatever the days served or the rank.
    // Each offer leads to AskLeaveTermsToken (Enlist.cs lines): accept, decline, or (not when it is free) plead once per term for better terms (persuasion talk).
    private static DialogFlow CreateAskLeaveDialog()
    {
        TextObject intro = new(Texts.Ids.YouWishedToSpeakWith);
        TextObject tooEarly = new(Texts.Ids.YouOnlyJustTookMy);
        TextObject buyout = new(Texts.Ids.YouSworeToServeUntil);
        TextObject officer = new(Texts.Ids.ICanIllSpareAn);
        return DialogFlow.CreateDialogFlow("start", LordDialogPriority)
            .NpcLine(intro)
            .Condition(() => LordConversationOnCondition(intro, SaSConversation.AskLeave))
            .Consequence(ClearConversation)
            .PlayerLine(Texts.MyLordIAskTo, null)
            // The closing CloseDialog() below re-points the flow's last line to close_window (DialogFlow.GotoDialogState writes the last added line),
            // so the reply that closes anyway goes last; those that lead to the terms must not be the last line.
            .BeginNpcOptions()
                .NpcOption(Texts.AskLeaveUnpaid, () => EnlistRules.IsUnpaidLeaveOpen)
                .GotoDialogState(AskLeaveTermsToken)
                .NpcOption(buyout, () => AskLeaveBuyoutOnCondition(buyout))
                .GotoDialogState(AskLeaveTermsToken)
                .NpcOption(officer, () => AskLeaveOfficerOnCondition(officer))
                .GotoDialogState(AskLeaveTermsToken)
                .NpcOption(tooEarly, () => AskLeaveTooEarlyOnCondition(tooEarly))
                .CloseDialog()
            .EndNpcOptions()
            .CloseDialog();
    }

    private const string AskLeaveTermsToken = "sas_ask_leave_terms";

    // The lord's terms (buy-out / officer's leave / free when unpaid) and the plea's exits.
    private void AddDischargeLines(CampaignGameStarter starter)
    {
        starter.AddPlayerLine("sas_ask_leave_pay", AskLeaveTermsToken, "close_window", Texts.Ids.AskLeavePay, sas_ask_leave_soldier_on_condition, BuyOutOfService, 100, CanPayLeaveBuyout);
        starter.AddPlayerLine("sas_ask_leave_go", AskLeaveTermsToken, "close_window", Texts.Ids.AskLeaveGo, sas_ask_leave_officer_on_condition, ReleaseOfficer);
        starter.AddPlayerLine("sas_ask_leave_unpaid_go", AskLeaveTermsToken, "close_window", Texts.Ids.AskLeaveGo, sas_ask_leave_unpaid_on_condition, ReleaseUnpaid);
        starter.AddPlayerLine("sas_ask_leave_unpaid_stay", AskLeaveTermsToken, "close_window", Texts.Ids.AskLeaveStay, sas_ask_leave_unpaid_on_condition, null);
        starter.AddPlayerLine("sas_ask_leave_plea", AskLeaveTermsToken, PersuasionRoundToken, Texts.Ids.AskLeavePlea, sas_ask_leave_plea_on_condition, sas_ask_leave_plea_on_consequence, 100, sas_ask_leave_plea_on_clickable_condition);
        starter.AddPlayerLine("sas_ask_leave_serve", AskLeaveTermsToken, "close_window", Texts.Ids.AskLeaveServe, sas_ask_leave_soldier_on_condition, null);
        starter.AddPlayerLine("sas_ask_leave_stay", AskLeaveTermsToken, "close_window", Texts.Ids.AskLeaveStay, sas_ask_leave_officer_on_condition, null);
        starter.AddDialogLine("sas_discharge_plea_won", PersuasionRoundToken, "close_window", Texts.Ids.RawDischargeReply, sas_discharge_plea_won_on_condition, sas_discharge_plea_won_on_consequence);
        starter.AddDialogLine("sas_discharge_plea_lost", PersuasionRoundToken, AskLeaveTermsToken, Texts.Ids.DischargePleaLost, sas_discharge_plea_lost_on_condition, sas_discharge_plea_lost_on_consequence);
        starter.AddDialogLine("sas_discharge_plea_blunder", PersuasionRoundToken, "close_window", Texts.Ids.DischargePleaBlunder, sas_discharge_plea_blunder_on_condition, sas_discharge_plea_blunder_on_consequence);
    }

    private static bool sas_ask_leave_soldier_on_condition() => EnlistRules.IsEnlisted && !EnlistRules.IsOfficer && !EnlistRules.IsUnpaidLeaveOpen;
    private static bool sas_ask_leave_officer_on_condition() => EnlistRules.IsOfficer && !EnlistRules.IsUnpaidLeaveOpen;
    private static bool sas_ask_leave_unpaid_on_condition() => EnlistRules.IsUnpaidLeaveOpen;

    // Once per term (EnlistmentState.LeavePleaUsed); hidden after it was used.
    private static bool sas_ask_leave_plea_on_condition() => EnlistRules.IsEnlisted && !EnlistmentState.LeavePleaUsed && !EnlistRules.IsUnpaidLeaveOpen;

    private static bool sas_ask_leave_plea_on_clickable_condition(out TextObject? explanation)
    {
        Balance b = SubModule.Balance;
        explanation = EnlistRules.IsOfficer
            ? new TextObject(Texts.Ids.DischargePleaHintRelation)
            : new TextObject(Texts.Ids.DischargePleaHintPayment);
        explanation.SetTextVariable("RELATION", b.LeaveOfficerRelationPenalty);
        explanation.SetTextVariable("BLUNDER", b.LeavePleaBlunderRelation);
        explanation.SetTextVariable("DAYS", b.LeavePleaLockDays);
        return true;
    }

    private static void sas_ask_leave_plea_on_consequence()
    {
        if (EnlistRules.Lord is not { } lord)
            return;
        Balance b = SubModule.Balance;
        EnlistmentState.LeavePleaUsed = true;
        StartPersuasionTalk(PersuasionTopic.DischargePlea, lord, DischargeRounds(lord), b.LeavePleaGoal, b.LeavePleaDifficulty);
    }

    private static bool sas_discharge_plea_won_on_condition()
    {
        if (!IsPersuasionStage(PersuasionTopic.DischargePlea, PersuasionStage.Won))
            return false;
        TextObject reply = EnlistRules.IsOfficer
            ? Texts.VeryWellGoWithMy
            : Texts.VeryWellYouHaveServed;
        MBTextManager.SetTextVariable("SAS_DISCHARGE_REPLY", reply, false);
        return true;
    }

    private static bool sas_discharge_plea_lost_on_condition() => IsPersuasionStage(PersuasionTopic.DischargePlea, PersuasionStage.Lost);

    private static bool sas_discharge_plea_blunder_on_condition()
    {
        MBTextManager.SetTextVariable("DAYS", SubModule.Balance.LeavePleaLockDays);
        return IsPersuasionStage(PersuasionTopic.DischargePlea, PersuasionStage.Blunder);
    }

    // Released on the plea: no buy-out, no officer's relation loss.
    private static void sas_discharge_plea_won_on_consequence()
    {
        FinishPersuasionTalk(true);
        LeaveService(ServiceEnd.KitReturned, SaSApiPublisher.EndReleased);
    }

    private static void sas_discharge_plea_lost_on_consequence() => FinishPersuasionTalk(false);

    private static void sas_discharge_plea_blunder_on_consequence()
    {
        Balance b = SubModule.Balance;
        if (EnlistRules.Lord is { } lord)
            ChangeRelationAction.ApplyPlayerRelation(lord, b.LeavePleaBlunderRelation, true, true);
        EnlistmentState.LeaveAskBlockedUntil = CampaignTime.DaysFromNow(b.LeavePleaLockDays);
        FinishPersuasionTalk(false);
    }

    // Rounds: the oath, the cost, the future. Each argument moves with one of the lord's traits.
    private static List<PersuasionTask> DischargeRounds(Hero lord)
    {
        int valor = lord.GetTraitLevel(DefaultTraits.Valor);
        int generosity = lord.GetTraitLevel(DefaultTraits.Generosity);
        int calculating = lord.GetTraitLevel(DefaultTraits.Calculating);
        int honor = lord.GetTraitLevel(DefaultTraits.Honor);
        bool officer = EnlistRules.IsOfficer;

        TextObject oath = new(officer ? Texts.Ids.AnOfficerWhoLeavesIn : Texts.Ids.YouSignedOnForMore);
        oath.SetTextVariable("DAYS", TermDaysLeft);
        PersuasionTask oathRound = PersuasionRound(0, oath, Texts.AnOathIsAnOath,
            PersuasionArgument(DefaultSkills.Charm, DefaultTraits.Honor, honor, Texts.Ids.IHaveKeptMyWord),
            PersuasionArgument(DefaultSkills.Roguery, DefaultTraits.Calculating, -1 - calculating, Texts.Ids.WordCameFromHomeMy, true),
            PersuasionArgument(DefaultSkills.Leadership, DefaultTraits.Generosity, calculating, Texts.Ids.MyPlaceWillBeFilled));

        TextObject cost = new(officer ? Texts.Ids.ISpentYearsMakingAn : Texts.Ids.YourKeepAndYourTraining);
        cost.SetTextVariable("AMOUNT", _leaveBuyout);
        cost.SetTextVariable("COIN", CoinIcon);
        PersuasionTask costRound = PersuasionRound(1, cost, Texts.BoastsDoNotSettleAccounts,
            PersuasionArgument(DefaultSkills.Trade, DefaultTraits.Calculating, calculating, Texts.Ids.CountThePlunderIBrought),
            PersuasionArgument(DefaultSkills.Charm, DefaultTraits.Generosity, generosity, Texts.Ids.AGenerousLordIsRemembered),
            PersuasionArgument(DefaultSkills.Tactics, DefaultTraits.Valor, valor, Texts.Ids.EveryBattleIFoughtFor));

        PersuasionTask futureRound = PersuasionRound(2, Texts.AndIfINeedYour, Texts.PromisesAreCheap,
            PersuasionArgument(DefaultSkills.Charm, DefaultTraits.Honor, honor - 1, Texts.Ids.ThenSendWordAndI, true),
            PersuasionArgument(DefaultSkills.Leadership, DefaultTraits.Valor, valor, Texts.Ids.ThenYouWillFindMe),
            PersuasionArgument(DefaultSkills.Charm, DefaultTraits.Generosity, generosity, Texts.Ids.IWillSpeakWellOf));

        return [oathRound, costRound, futureRound];
    }

    private static bool AskLeaveTooEarlyOnCondition(TextObject line)
    {
        line.SetTextVariable("TERM", SubModule.Balance.RetireTermDays);
        return IsLeaveTooEarly && !EnlistRules.IsUnpaidLeaveOpen;
    }

    private static bool AskLeaveBuyoutOnCondition(TextObject line)
    {
        if (IsLeaveTooEarly || EnlistRules.IsOfficer || EnlistRules.IsUnpaidLeaveOpen)
            return false;
        _leaveBuyout = TermDaysLeft * UpdateDailyWage() * SubModule.Balance.LeaveBuyoutWagePercent / 100;
        line.SetTextVariable("DAYS", TermDaysLeft);
        line.SetTextVariable("AMOUNT", _leaveBuyout);
        line.SetTextVariable("COIN", CoinIcon);
        return true;
    }

    private static bool AskLeaveOfficerOnCondition(TextObject line)
    {
        line.SetTextVariable("DAYS", TermDaysLeft);
        return !IsLeaveTooEarly && EnlistRules.IsOfficer && !EnlistRules.IsUnpaidLeaveOpen;
    }

    // The lord broke his side of the bargain: no buy-out, no relation loss.
    private static void ReleaseUnpaid() => LeaveService(ServiceEnd.KitReturned, SaSApiPublisher.EndReleased);

    private static bool CanPayLeaveBuyout(out TextObject explanation)
    {
        bool canPay = Hero.MainHero.Gold >= _leaveBuyout;
        explanation = new TextObject(canPay ? Texts.Ids.NoTranslation : Texts.Ids.YouDoNotHave);
        explanation.SetTextVariable("AMOUNT", _leaveBuyout);
        explanation.SetTextVariable("COIN", CoinIcon);
        return canPay;
    }

    private static void BuyOutOfService()
    {
        if (EnlistRules.Lord is not { } lord)
            return;
        GiveGoldAction.ApplyBetweenCharacters(Hero.MainHero, lord, _leaveBuyout, false);
        LeaveService(ServiceEnd.KitReturned, SaSApiPublisher.EndReleased);
    }

    private static void ReleaseOfficer()
    {
        if (EnlistRules.Lord is not { } lord)
            return;
        ChangeRelationAction.ApplyPlayerRelation(lord, SubModule.Balance.LeaveOfficerRelationPenalty, true, true);
        LeaveService(ServiceEnd.KitReturned, SaSApiPublisher.EndReleased);
    }

    // Offered when the term (Balance.RetireTermDays) ends: re-enlist for a gold bonus and a new term (standard pay, or one persuasion talk for a raise), retire keeping the kit, or be asked again later.
    private DialogFlow CreateRetirementDialog()
    {
        TextObject intro = new(Texts.Ids.YourTermOfDaysIs);
        intro.SetTextVariable("TERM", SubModule.Balance.RetireTermDays);
        intro.SetTextVariable("COIN", CoinIcon);
        intro.SetTextVariable("AMOUNT", RetirementBonus());
        return DialogFlow.CreateDialogFlow("start", LordDialogPriority)
            .NpcLine(intro)
            .Condition(() => RetirementOnCondition(intro))
            .Consequence(ClearConversation)
            .BeginPlayerOptions()
                .PlayerOption(Texts.IWillReEnlist)
                .Consequence(Reenlist)
                .CloseDialog()
                .PlayerOption(Texts.IWillSignOnAgain)
                .ClickableCondition(BargainHint)
                .Consequence(StartReenlistBargain)
                .GotoDialogState(PersuasionRoundToken)
                .PlayerOption(Texts.ReenlistRetire)
                .Consequence(Retire)
                .CloseDialog()
                .PlayerOption(Texts.LordEnlistLater)
                .Consequence(AskAgainLater)
                .NpcLine(Texts.DoNotTakeTooLong)
                .CloseDialog()
            .EndPlayerOptions()
            .CloseDialog();
    }

    // Exits of the re-enlist talk (Persuasion.cs stages): won = new term at the raise, lost / blunder = standard pay or retire.
    private void AddReenlistBargainLines(CampaignGameStarter starter)
    {
        starter.AddDialogLine("sas_reenlist_bargain_won", PersuasionRoundToken, "close_window", Texts.Ids.RawBargainReply, sas_reenlist_bargain_won_on_condition, sas_reenlist_bargain_won_on_consequence);
        starter.AddDialogLine("sas_reenlist_bargain_lost", PersuasionRoundToken, ReenlistAfterRefusalToken, Texts.Ids.RawBargainReply, sas_reenlist_bargain_lost_on_condition, sas_reenlist_bargain_lost_on_consequence);
        starter.AddDialogLine("sas_reenlist_bargain_blunder", PersuasionRoundToken, ReenlistAfterRefusalToken, BargainBlunderText, sas_reenlist_bargain_blunder_on_condition, sas_reenlist_bargain_blunder_on_consequence);
        starter.AddPlayerLine("sas_reenlist_standard_pay", ReenlistAfterRefusalToken, "close_window", Texts.Ids.LordEnlistStandardPay, null, Reenlist);
        starter.AddPlayerLine("sas_reenlist_retire", ReenlistAfterRefusalToken, "close_window", Texts.Ids.ReenlistRetire, null, Retire);
    }

    // Opening gate; also sets the re-enlist bargain up at the current tier.
    private bool RetirementOnCondition(TextObject intro)
    {
        if (!LordConversationOnCondition(intro, SaSConversation.Retirement) || EnlistRules.Lord is null)
            return false;
        PrepareBargain(EnlistmentState.Tier);
        return true;
    }

    private void StartReenlistBargain()
    {
        if (EnlistRules.Lord is { } lord)
            StartBargainTalk(lord, PersuasionTopic.Reenlist);
    }

    private bool sas_reenlist_bargain_won_on_condition()
    {
        if (!IsPersuasionStage(PersuasionTopic.Reenlist, PersuasionStage.Won))
            return false;
        _bargainRaisePercent = CurrentBargainRaise();
        MBTextManager.SetTextVariable("SAS_BARGAIN_REPLY", BargainReply(true, _bargainTier, _bargainRaisePercent), false);
        return true;
    }

    private bool sas_reenlist_bargain_lost_on_condition()
    {
        if (!IsPersuasionStage(PersuasionTopic.Reenlist, PersuasionStage.Lost))
            return false;
        MBTextManager.SetTextVariable("SAS_BARGAIN_REPLY", BargainReply(false, _bargainTier, 0), false);
        return true;
    }

    private static bool sas_reenlist_bargain_blunder_on_condition() => IsPersuasionStage(PersuasionTopic.Reenlist, PersuasionStage.Blunder);

    private void sas_reenlist_bargain_won_on_consequence()
    {
        FinishPersuasionTalk(true);
        ReenlistWithRaise();
    }

    private static void sas_reenlist_bargain_lost_on_consequence() => LoseBargain(SubModule.Balance.BargainFailRelation);
    private static void sas_reenlist_bargain_blunder_on_consequence() => LoseBargain(SubModule.Balance.BargainBlunderRelation);

    private void ReenlistWithRaise()
    {
        Reenlist();
        EnlistmentState.WageRaisePercent = _bargainRaisePercent;
    }

    private int RetirementBonus() => SubModule.Balance.RetireBonusWageDays * UpdateDailyWage();

    // Bonus gold from the lord's clan (nothing if it cannot pay), relation and the term's reputation; a new term starts (probation ends with the first one).
    private void Reenlist()
    {
        if (EnlistRules.Lord is not { } lord)
            return;
        ChangeRelationAction.ApplyPlayerRelation(lord, SubModule.Balance.RetireRelationGain, true, true);
        GainTermReputation(lord);
        TryPay(LordPayer, RetirementBonus());
        StartTerm(SubModule.Balance.RetireTermDays);
        EnlistmentState.RetirementAskTime = default;
        EnlistmentState.WageRaisePercent = 0;
        EnlistmentState.LeavePleaUsed = false;
        EnlistmentState.Probation = false;
    }
    
    // "Let me think on it": asked again after Balance.RetireAskAgainDays. The term stays served (TermEndTime unchanged), so ask for leave / abandon stay hidden meanwhile.
    private static void AskAgainLater()
    {
        EnlistmentState.RetirementAskTime = CampaignTime.DaysFromNow(SubModule.Balance.RetireAskAgainDays);
        // The negotiated raise ends with the term.
        EnlistmentState.WageRaisePercent = 0;
    }

    private static void StartTerm(int days) => EnlistmentState.TermEndTime = CampaignTime.DaysFromNow(days);

    // Term served (re-enlist or retire): Balance.TermLordReputation with the lord, Balance.TermKingdomReputation with the kingdom from KingdomReputationMinTier.
    private static void GainTermReputation(Hero lord)
    {
        Balance b = SubModule.Balance;
        GainLordReputation(lord, b.TermLordReputation);
        GainKingdomReputation(lord.MapFaction, KingdomGainAtRank(b.TermKingdomReputation));
    }

    // Leaves keeping the kit: the term's reputation + Balance.RetireLordReputation / RetireKingdomReputation and relation. Reputation and rank stay
    // remembered (JoiningTier: the rank left at with him, the kingdom's band with his realm's other lords).
    private static void Retire()
    {
        if (EnlistRules.Lord is not { } lord)
            return;
        Balance b = SubModule.Balance;
        GainTermReputation(lord);
        GainLordReputation(lord, b.RetireLordReputation);
        GainKingdomReputation(lord.MapFaction, b.RetireKingdomReputation);
        ChangeRelationAction.ApplyPlayerRelation(lord, b.RetireRelationGain, true, true);
        LeaveService(ServiceEnd.KitKept, SaSApiPublisher.EndRetired);
    }
}