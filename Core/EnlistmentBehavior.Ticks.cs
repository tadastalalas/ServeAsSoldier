using System;
using System.Collections.Generic;
using System.Diagnostics;
using ServeAsSoldier.Compat;
using ServeAsSoldier.Diagnostics;
using ServeAsSoldier.Events;
using ServeAsSoldier.Patches;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.Conversation;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.GameMenus;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace ServeAsSoldier.Core;

// SaS-FEATURE: Hidden main party follows the lord and is pulled into his battles as a member of his army (temporary army if he has none, disbanded after the battle; not his raids on villages no party defends; inside a besieged settlement he stays there and the main party fights from inside with him); hourly heal, role-duty check (seat taken / lord better → grunt work) and the lord's settlement stay (SettlementStay.cs: smithing stamina, body weight); daily XP, rank-ups, vassalage/retirement offers, wage; random events held after a won siege assault; player knocked out in an event fight → health set to Balance.EventKnockoutHealthRatio after it; settlement visit left alone until it ends; service ended when the lord is dead, captured, party-less or out of his kingdom, or the player is captured (kit kept, baggage lost; menus closed first so NavalDLC's raft menu stays open at sea; the term and rank kept for a return or a transfer, Resume.cs; its windows run hourly while not enlisted); not enlisted: a main party rafted at sea with no menu gets its raft menu back after Balance.RaftRescueSeconds | gate: IsEnlisted (raft rescue, interrupted-service windows: always)
public partial class EnlistmentBehavior
{
    // ---------- per frame ----------

    private void Tick(float dt)
    {
        SaSTimeTrace.CheckSimulation();
        if (EnlistRules.Lord is { IsAlive: true } lord)
        {
            MobileParty? lordParty = lord.PartyBelongedTo;
            if (lordParty != null && !lord.IsPrisoner && !Hero.MainHero.IsPrisoner && lord.Clan is { Kingdom: { } kingdom })
            {
                // Noted for an interrupted service (Resume.cs): his clan may be out of it when the service ends.
                EnlistmentState.ServedKingdom = kingdom;
                FollowLord(lordParty);
            }
            else
                EndService(Hero.MainHero.IsPrisoner ? SaSApiPublisher.EndPlayerCaptured
                    : lord.IsPrisoner ? SaSApiPublisher.EndLordCaptured
                    : lord.Clan is not { Kingdom: not null } ? SaSApiPublisher.EndLordLeftKingdom
                    : SaSApiPublisher.EndLordLostParty);
        }
        else if (EnlistRules.IsEnlisted)
        {
            // Lord dead, whatever the state of our party.
            EndService(SaSApiPublisher.EndLordDied);
        }
        else if (!MobileParty.MainParty.IsActive && !Hero.MainHero.IsPrisoner)
        {
            // State lost while our party is still hidden: give the player his party back as it is (gear untouched, baggage returned).
            LeaveService(ServiceEnd.KitKept, "");
        }
        else
            TickRaftRescue();

        // Captured while enlisted: LeaveLordPartyAction re-activated our empty party; keep AI parties off it while it stays active.
        if (Hero.MainHero.IsPrisoner && MobileParty.MainParty is { IsActive: true } main)
            main.IgnoreByOtherPartiesTill(CampaignTime.DaysFromNow(1f));

        // Service ended while the cavalry detachment was in its battle (it cannot be removed inside it): removed once that battle is over.
        TickOrphanDetachment();

        if (EnlistmentState.EventKnockedOut && !EnlistRules.IsEventRunning)
            ApplyEventKnockoutHealth();
    }

    // Knocked out in an event fight: health set to Balance.EventKnockoutHealthRatio of max, whatever the mission left
    // (alley / gang fights never write the player's health back; field battles leave it wounded).
    private static void ApplyEventKnockoutHealth()
    {
        EnlistmentState.EventKnockedOut = false;
        Hero player = Hero.MainHero;
        if (!player.IsAlive)
            return;
        player.HitPoints = Math.Max(1, (int)Math.Ceiling(player.MaxHitPoints * SubModule.Balance.EventKnockoutHealthRatio));
        SaSLogger.Debug($"Event knockout: player health set to {player.HitPoints}/{player.MaxHitPoints}.");
    }

    private void FollowLord(MobileParty lordParty)
    {
        EnsureMainPartyIntegrity();
        TrackLordTown(lordParty);
        // Cavalry sortie (Cavalry.cs): the main party rides on the map with the lord's horsemen.
        if (TickCavalrySortie(lordParty))
            return;

        // Bait run (BaitRun.cs): the main party rides on the map, away from the lord.
        if (TickBaitRun(lordParty))
            return;
        
        // Settlement visit running: vanilla's encounter owns the menus and the main party.
        if (TickSettlementVisit(lordParty))
            return;

        // After a won raid battle the main party stays in the raid; once the lord leaves it, the player kept raiding (and looting) alone.
        if (MobileParty.MainParty.MapEvent is { IsRaid: true } raid && raid != lordParty.MapEvent)
            LeaveRaid();
        
        bool inBattle = lordParty.MapEvent != null;
        if (!inBattle)
        {
            // The lord's battle is over, so the reserve ends too; otherwise the next block re-opened battle_wait every frame.
            EnlistmentState.WaitingInReserve = false;
            ReleaseArmies(lordParty);
            // Never force party_wait during a MapEvent: it destroys the encounter / battle_wait menu on save/load.
            string? menuId = Campaign.Current.CurrentMenuContext?.GameMenu?.StringId;
            if (menuId is not PartyWaitMenu && !AbandonedOrphanEvent.IsEventMenu(menuId))
            {
                SaSTimeTrace.Log($"FollowLord: lord out of battle, menu {menuId ?? "none"} -> party_wait");
                ExitAllMenus();
                GameMenu.ActivateGameMenu(PartyWaitMenu);
            }
            else
            {
                CloseLeftoverEncounter(menuId);
                TickKillPay();
                if (menuId is PartyWaitMenu)
                {
                    RefreshVisitOption();
                    RefreshTournamentOption();
                }
            }
            ApplyMissedTownEntry(lordParty);
        }

        ShadowLordParty(lordParty);

        if (inBattle && MobileParty.MainParty.MapEvent == null && !EnlistmentState.WaitingInReserve && IsJoinableBattle(lordParty))
            JoinLordBattle(lordParty);
        else if (inBattle && EnlistmentState.WaitingInReserve && Campaign.Current.CurrentMenuContext?.GameMenu?.StringId != BattleWaitMenu)
        {
            ExitAllMenus();
            GameMenu.ActivateGameMenu(BattleWaitMenu);
        }
    }
    
    // Safety net: an encounter left open in party_wait with no battle, event or conversation (e.g. a scripted battle that only flagged
    // LeaveEncounter, or the siege encounter after "settlement taken") blocked the sas.* commands and settlement visits.
    // Finish closes party_wait and pauses time: re-open party_wait at once and keep the speed time had.
    private static void CloseLeftoverEncounter(string? menuId)
    {
        if (menuId is not PartyWaitMenu || PlayerEncounter.Current == null || EnlistmentState.OngoingEvent
            || MobileParty.MainParty.MapEvent != null || Campaign.Current.ConversationManager.IsConversationInProgress)
            return;
        SaSLogger.Warn("A player encounter was still open in party_wait with no battle, event or conversation; closed.");
        CampaignTimeControlMode speed = Campaign.Current.TimeControlMode;
        PlayerEncounter.Finish(true);
        if (Campaign.Current.CurrentMenuContext?.GameMenu?.StringId != PartyWaitMenu)
        {
            ExitAllMenus();
            GameMenu.ActivateGameMenu(PartyWaitMenu);
        }
        Campaign.Current.TimeControlMode = speed;
    }
    
    // Settlement visit (Menus.cs StartSettlementVisit): vanilla owns the menus and the main party until the player has left
    // (no encounter, not inside) or the lord moved on, went into battle or the settlement came under siege.
    private static bool TickSettlementVisit(MobileParty lordParty)
    {
        if (EnlistmentState.VisitedSettlement is not { } settlement)
            return false;
        bool playerThere = PlayerEncounter.Current != null || MobileParty.MainParty.CurrentSettlement == settlement;
        if (playerThere && lordParty.CurrentSettlement == settlement && lordParty.MapEvent == null && !settlement.IsUnderSiege)
            return true;
        EndSettlementVisit();
        return false;
    }

    // Vanilla can drop the hidden party's hero/leader or flag it disbanding; keep it valid every frame.
    private static void EnsureMainPartyIntegrity()
    {
        MobileParty main = MobileParty.MainParty;
        if (main.MemberRoster != null && !main.MemberRoster.Contains(Hero.MainHero.CharacterObject))
            main.MemberRoster.AddToCounts(Hero.MainHero.CharacterObject, 1, false, 0, 0, true, -1);
        if (main.LeaderHero == null)
            main.ChangePartyLeader(Hero.MainHero);
        if (main.IsDisbanding)
            main.IsDisbanding = false;
        // The lord feeds the main party (FoodConsumptionBehaviorPartyConsumeFoodPatch): it never starves while enlisted.
        if (main.Party.RemainingFoodPercentage < 0)
            main.Party.RemainingFoodPercentage = 0;
        // Safety net: PlayerEncounterDoWaitPatch and RaftStateCampaignBehaviorPatch stop vanilla rafting the shipless main party; the warning shows any other source.
        // Shipless at sea is normal while enlisted; a rafted main party gets "Attack!" greyed out (MenuHelper.EncounterAttackCondition).
        if (main.IsInRaftState)
        {
            SaSLogger.Warn("Main party was in raft state while enlisted; raft state cleared.");
            RaftStateChangeAction.DeactivateRaftStateForParty(main);
            Campaign.Current.CurrentMenuContext?.Refresh();
        }
    }

    // Out of battle: drop our link to the lord's army (joined for his battle); the temporary one is disbanded.
    private static void ReleaseArmies(MobileParty lordParty)
    {
        if (MobileParty.MainParty.Army != null)
            MobileParty.MainParty.Army = null;
        DisbandTempArmy(false);
    }

    // Kept while its leader still fights (e.g. the previous lord after a defection) unless the service ends; one vanilla already dispersed is only forgotten.
    internal static void DisbandTempArmy(bool evenInBattle)
    {
        if (EnlistmentState.TempArmy is not { } army)
            return;
        if (army.LeaderParty is { } leader && leader.Army == army)
        {
            if (leader.MapEvent != null && !evenInBattle)
                return;
            DisbandArmyAction.ApplyByUnknownReason(army);
        }
        SaSTimeTrace.Log($"Temp army of {army.LeaderParty?.Name} released.");
        EnlistmentState.TempArmy = null;
    }

    // Glue the hidden, inactive main party to the lord and clear per-mission flags once back on the map.
    private static void ShadowLordParty(MobileParty lordParty)
    {
        MobileParty main = MobileParty.MainParty;
        // Beside the lord in a battle fought from inside a settlement (EnterLordSettlement) it stays inside until that battle is over:
        // PlayerSiege.BesiegedSettlement reads MainParty.CurrentSettlement, and PlayerSiege.StartSiegeMission uses it unchecked.
        if (main.CurrentSettlement is { } settlement && !(EnlistRules.IsInLordBattle && settlement == lordParty.CurrentSettlement))
        {
            HidePlayerParty();
            LeaveSettlementAction.ApplyForParty(main);
        }
        main.Position = lordParty.Position;
        // Position alone left the sea flag of the last naval battle on: the shipless main party counted as at sea on land. The setter is a no-op when unchanged.
        main.IsCurrentlyAtSea = lordParty.IsCurrentlyAtSea;
        HidePlayerParty();
        main.IsActive = false;
        PartyBase.MainParty.SetAsCameraFollowParty();
        EnlistmentState.XpDisabled = false;
        EnlistmentState.NoRetreat = false;
        EnlistmentState.DisableProps = false;
    }

        // The lord fights and we are not in his MapEvent yet: join his army (attached member or its leader); the encounter pulls us in as an army member,
    // so vanilla gives the member menus (no Leave, no raid or naval landing of our own). No army: a temporary one (CreateTempArmy).
    // Detached member of someone else's army: join his side directly.
    private void JoinLordBattle(MobileParty lordParty)
    {
        Kingdom? kingdom = lordParty.ActualClan?.Kingdom;
        if (kingdom == null)
        {
            EndService(SaSApiPublisher.EndLordLeftKingdom);
            InformationManager.DisplayMessage(new InformationMessage(Texts.EnlistmentCancelledDueToLord.ToString(), Colors.Red));
            return;
        }

        SaSTimeTrace.Log("JoinLordBattle: start");
        ExitAllMenus();
        MobileParty main = MobileParty.MainParty;
        if (lordParty.Army == null)
            CreateTempArmy(kingdom, lordParty);
        if (lordParty.Army is { } army && (lordParty.AttachedTo != null || lordParty == army.LeaderParty))
        {
            EnterLordSettlement(army.LeaderParty);
            army.AddPartyToMergedParties(main);
            main.Army = army;
            main.IsActive = true;
            main.SetMoveEngageParty(lordParty, MobileParty.NavigationType.All);
            SaSTimeTrace.Log("JoinLordBattle: joined the lord's army.");
            return;
        }
        main.IsActive = true;
        JoinLordSide(lordParty);
    }

    // The lord fights from inside a settlement (besieged, sally-out): the hidden main party must be inside before it gets a battle side. A defender
    // added to a siege assault from outside turns it into a field battle (SiegeOutside), and a won one then does not hand the settlement over.
    // Attaching sets the side first and the settlement after it. The property only: no settlement-entered event for a hidden party.
    private static void EnterLordSettlement(MobileParty host)
    {
        if (host.CurrentSettlement is { } settlement)
            MobileParty.MainParty.CurrentSettlement = settlement;
    }

    // Its army look on the lord's nameplate is hidden by PartyNameplateVMPatch.
    private static void CreateTempArmy(Kingdom kingdom, MobileParty lordParty)
    {
        if (lordParty.LeaderHero is not { HomeSettlement: { } home } leader)
        {
            SaSLogger.Warn("CreateTempArmy: lord's party has no leader with a home settlement; joining his side directly.");
            return;
        }
        kingdom.CreateArmy(leader, home, Army.ArmyTypes.Patrolling);
        EnlistmentState.TempArmy = lordParty.Army;
        // Kingdom.CreateArmy sends its leader to a gathering point; inside a settlement that order takes him out of it on the same frame, in the
        // middle of the battle (MobileParty.CheckExitingSettlementParallel). Holding keeps him in; disbanding the army leaves him holding too.
        if (lordParty.CurrentSettlement != null)
            lordParty.SetMoveModeHold();
        if (EnlistmentState.TempArmy == null)
            SaSLogger.Warn("CreateTempArmy: Kingdom.CreateArmy made no army; joining the lord's side directly.");
    }

    // Vanilla "Help <side>" path: with no army, StartPartyEncounter opens join_encounter / join_siege_event on the lord's MapEvent
    // (SetupFields: encountered party = the lord), JoinBattle puts our party on his side. If that encounter did not come up, sit the battle out.
    private static void JoinLordSide(MobileParty lordParty)
    {
        if (!TryJoinLordSide(lordParty))
        {
            SaSTimeTrace.Log("JoinLordSide failed: waiting in reserve.");
            EnlistmentState.WaitingInReserve = true;
            return;
        }
        GameMenu.SwitchToMenu(EncounterMenu);
    }

    // Puts the main party on the lord's side of his MapEvent; false (encounter closed, warning logged) if the encounter did not come up. Shared with BanditAmbushEvent.
    internal static bool TryJoinLordSide(MobileParty lordParty)
    {
        if (PlayerEncounter.Current != null)
            PlayerEncounter.Finish(true);
        EncounterManager.StartPartyEncounter(PartyBase.MainParty, lordParty.Party);
        MapEvent battle = lordParty.MapEvent;
        // An army member can already be pulled into its leader's battle by the encounter itself.
        if (MobileParty.MainParty.MapEvent == battle)
            return true;
        if (PlayerEncounter.Current == null || PlayerEncounter.EncounteredBattle != battle)
        {
            SaSLogger.Warn("JoinLordSide: no player encounter on the lord's battle after StartPartyEncounter.");
            if (PlayerEncounter.Current != null)
                PlayerEncounter.Finish(true);
            return false;
        }
        EnterLordSettlement(lordParty);
        PlayerEncounter.JoinBattle(lordParty.Party.Side);
        return true;
    }

    // Scripted battle of the lord (BanditAmbushEvent): join his army (a temporary one, disbanded after the battle by ReleaseArmies) and then his side at once.
    // MapEvent.IsPlayerSergeant needs an army led by someone else; without it vanilla makes the player the general with no formation.
    // Army link only until the side is joined: attached to the lord, StartPartyEncounter(main, lord) finds no encountered party and PlayerEncounter.SetupFields throws.
    // Attached afterwards, as in the lord's other battles (JoinLordBattle): the lord's troops count as the player's army (IsInSameArmyAsPlayer needs
    // MainParty.AttachedTo == leader), so they share his team. Linked only, any ally team took them and vanilla deployed the player's team alone behind it.
    // Attaching sets MapEventSide to the lord's, which the party is already on: the battle does not change.
    // False: not joined, army link dropped; Tick brings him in as in any of the lord's battles.
    internal static bool TryJoinLordArmyAndSide(MobileParty lordParty)
    {
        if (lordParty.ActualClan?.Kingdom is not { } kingdom)
            return false;
        if (lordParty.Army == null)
            CreateTempArmy(kingdom, lordParty);
        if (lordParty.Army is not { } army || army.LeaderParty != lordParty)
            return false;
        MobileParty main = MobileParty.MainParty;
        main.Army = army;
        main.IsActive = true;
        if (TryJoinLordSide(lordParty))
        {
            army.AddPartyToMergedParties(main);
            return true;
        }
        main.Army = null;
        return false;
    }
    
    // A raid on a village no party defends is no fight: joining it dragged the player into the raid encounter (NRE in DeploymentMissionController.SetupTeams).
    private static bool IsJoinableBattle(MobileParty lordParty)
    {
        MapEvent mapEvent = lordParty.MapEvent;
        if (!mapEvent.IsRaid)
            return true;
        BattleSideEnum enemySide = lordParty.Party.Side == BattleSideEnum.Attacker ? BattleSideEnum.Defender : BattleSideEnum.Attacker;
        MapEventSide enemies = mapEvent.GetMapEventSide(enemySide);
        for (int i = 0; i < enemies.Parties.Count; i++)
        {
            if (enemies.Parties[i].Party.MobileParty != null)
                return true;
        }
        return false;
    }
    
    // Vanilla's own exit from a running MapEvent (PlayerEncounter.DoWait, naval disengage): leave the side, then close the encounter.
    private static void LeaveRaid()
    {
        SaSLogger.Warn("Main party was still in a raid the lord had left; removed from it.");
        PartyBase.MainParty.MapEventSide = null;
        if (PlayerEncounter.Current != null)
            PlayerEncounter.Finish(true);
    }

    // Service over without a discharge: lord dead, captured, party-less or out of his kingdom; player captured. endReason: SaSApiPublisher.End* id. Kit kept, baggage lost.
    // Menus are closed before the service ends, so NavalDLC's raft menu (opened when it ends at sea) stays open; a captured player keeps vanilla's captivity menus.
    private void EndService(string endReason)
    {
        if (Hero.MainHero.IsPrisoner)
            LeaveLordPartyAction(ServiceEnd.BaggageLost, endReason);
        else
            LeaveService(ServiceEnd.BaggageLost, endReason);
    }

    // Real time the main party has sat rafted at sea with no menu open, and whether the raft was already set up again for it (TickRaftRescue).
    private readonly Stopwatch _raftStranded = new();
    private bool _raftRescueTried;

    // Not enlisted. NavalDLC brings a rafted main party ashore from its own menus (player_raft_state → player_raft_state_wait → player_raft_state_end), so on the
    // free map a main party rafted at sea always has one of them open. Without one it stays out there: 1.4.8.0 closed that menu when the lord died at sea.
    // After Balance.RaftRescueSeconds in that state (real time, paused or not) the raft is set up again, which makes NavalDLC open its menu again. Tried once per stranding.
    private void TickRaftRescue()
    {
        MobileParty main = MobileParty.MainParty;
        if (!main.IsInRaftState || !main.IsCurrentlyAtSea || !main.IsActive || Hero.MainHero.IsPrisoner
            || Campaign.Current.CurrentMenuContext != null || !SubModule.IsMapFree)
        {
            _raftStranded.Reset();
            _raftRescueTried = false;
            return;
        }
        if (_raftRescueTried)
            return;
        if (!_raftStranded.IsRunning)
            _raftStranded.Start();
        if (_raftStranded.Elapsed.TotalSeconds < SubModule.Balance.RaftRescueSeconds)
            return;
        _raftRescueTried = true;
        SaSLogger.Warn("Main party was rafted at sea with no raft menu open; raft state set up again.");
        RaftStateChangeAction.DeactivateRaftStateForParty(main);
        RaftStateChangeAction.ActivateRaftStateForParty(main);
    }

    // Every leave (LeaveLordPartyAction), also from a talk opened while out on the map (DailyTick retirement / vassalage offers): the riders are not returned (service over).
    internal void StopOutOnMap()
    {
        StopBaitRun();
        StopCavalrySortie();
    }

    private static void ExitAllMenus()
    {
        while (Campaign.Current.CurrentMenuContext != null)
            GameMenu.ExitToLast();
    }

    // ---------- hourly ----------

    private void HourlyTick()
    {
        // Not enlisted: the windows of an interrupted service (Resume.cs).
        TickInterruptedService();
        if (EnlistRules.Lord is not { } lord)
            return;

        // Relation from reputation earned inside a mission (Reputation.cs).
        FlushRelationCarry(false);
        if (lord.IsAlive)
        {
            Heal(lord);
            CheckRoleDuty(lord);
            TickSettlementStay();
        }
        else
        {
            EnlistmentState.TrackedSettlement = null;
            EnlistmentState.UntrackedSettlement = null;
        }
    }
    
    // Role duty lost when a party member takes the seat (any mod), the lord's skill is not lower, or the role is gone: back to grunt work.
    private static void CheckRoleDuty(Hero lord)
    {
        PartyRole role = EnlistedPartyRole.ToPartyRole(EnlistmentState.Duty);
        if (role == PartyRole.None || lord.PartyBelongedTo is not { } party)
            return;
        if (EnlistedPartyRole.BlockReason(party, role) is not { } reason)
            return;
        EnlistmentState.Duty = Duty.GruntWork;
        TextObject text = new TextObject(Texts.Ids.YouAreBackToGrunt);
        text.SetTextVariable("REASON", reason);
        MBInformationManager.AddQuickInformation(text, 0, lord.CharacterObject, null, "");
    }

    private void Heal(Hero lord)
    {
        MobileParty main = MobileParty.MainParty;
        int settlementFactor = lord.CurrentSettlement != null ? SubModule.Balance.HealSettlementFactor : 1;
        List<TroopRosterElement> roster = main.MemberRoster.GetTroopRoster();
        for (int i = 0; i < roster.Count; i++)
        {
            CharacterObject character = roster[i].Character;
            if (character.IsHero)
                character.HeroObject.Heal(settlementFactor * HealAmount(), true);
        }

        // Regulars only exist here when prisoners were recruited after enlisting; heal one wounded man by chance.
        if (main.MemberRoster.TotalWoundedRegulars <= 0 || MBRandom.RandomInt(100) >= SubModule.Balance.HealWoundedTroopChancePercent)
            return;
        List<TroopRosterElement> wounded = [];
        for (int i = 0; i < roster.Count; i++)
        {
            if (!roster[i].Character.IsHero && roster[i].WoundedNumber > 0)
                wounded.Add(roster[i]);
        }
        if (wounded.Count == 0)
            return;
        TroopRosterElement troop = wounded.GetRandomElement();
        main.MemberRoster.WoundTroop(troop.Character, -1, default(UniqueTroopDescriptor));
        SkillLevelingManager.OnRegularTroopHealedWhileWaiting(main, 1, troop.Character.Tier);
    }

    private static int HealAmount() =>
        1 + Hero.MainHero.GetSkillValue(DefaultSkills.Medicine) / SubModule.Balance.HealMedicinePerPoint
          + (MBRandom.RandomInt(100) < SubModule.Balance.HealBonusChancePercent ? 1 : 0);

    // ---------- daily ----------

    // Also run by sas.daily / sas.promote (Diagnostics\SaSConsoleCommands.Progress.cs).
    internal void DailyTick()
    {
        if (EnlistRules.Lord is not { IsAlive: true } lord)
            return;

        IFaction faction = lord.MapFaction;
        AddServiceXp(SubModule.Settings.DailyXP, SaSApiHooks.XpDaily);
        GrantDailyDutyXp();
        GrantDailyPerkRewards(lord);

        int fromTier = EnlistmentState.Tier;
        bool leveledUp = false;
        // The officer ranks also need the lord's trust (Reputation.cs IsOfficerGateClosed), and another mod may hold a promotion (public API PromotionVeto): the XP waits until then.
        while (EnlistmentState.Tier < EnlistRules.MaxTier && EnlistmentState.Xp > EnlistmentState.NextLevelXp[EnlistmentState.Tier]
            && !IsOfficerGateClosed(EnlistmentState.Tier + 1) && SaSApiHooks.PromotionVetoReason(EnlistmentState.Tier + 1) == null)
        {
            EnlistmentState.Tier++;
            leveledUp = true;
        }

        EnlistmentState.KingVassalOffered ??= [];
        // Service saved before terms existed: the first term starts today.
        if (EnlistmentState.TermEndTime == CampaignTime.Zero)
            StartTerm(SubModule.Balance.RetireTermDays);

        // Promotion first; vassalage / retirement only on a day without a rank-up.
        if (leveledUp)
            OfferPromotion(lord, fromTier);
        else if (SubModule.Settings.VassalageOfferEnabled && !EnlistmentState.KingVassalOffered.Contains(faction) && IsVassalReputationMet(lord))
            OfferVassalage(lord, faction);
        else if (EnlistRules.IsRetirementOfferDue)
            OfferRetirement(lord);

        // After the rank-up so today's pay uses the new tier.
        if (!LordCanPay())
        {
            TextObject unpaid = new(Texts.Ids.ClanCannotPayYourWages);
            unpaid.SetTextVariable("LORD", lord.Name);
            MBInformationManager.AddQuickInformation(unpaid, 0, lord.CharacterObject, null, "");
        }
    }

    private void OfferPromotion(Hero lord, int fromTier)
    {
        _promotedFromTier = fromTier;
        // Made an officer: the kingdom takes note.
        if (fromTier < EnlistRules.OfficerTier && EnlistRules.IsOfficer)
            GainKingdomReputation(lord.MapFaction, SubModule.Balance.OfficerPromotionKingdomReputation);
        EnlistmentState.Conversation = SaSConversation.Promotion;
        TextObject text = new(Texts.Ids.HasBeenPromotedToTier);
        text.SetTextVariable("HERO", Hero.MainHero.Name.ToString());
        text.SetTextVariable("TIER", EnlistmentState.Tier.ToString());
        MBInformationManager.AddQuickInformation(text, 0, Hero.MainHero.CharacterObject, null, "");
        CharacterObject? soldier = PromotionSoldier(lord);
        EnlistmentState.PromotionSpeaker = soldier;
        if (soldier != null)
            Campaign.Current.ConversationManager.ConversationEndOneShot += ClearPromotionSpeaker;
        OpenMapConversation(soldier ?? lord.CharacterObject, CreatePromotionDialog(soldier != null));
    }

    private void OfferVassalage(Hero lord, IFaction faction)
    {
        bool isKing = lord.IsFactionLeader;
        EnlistmentState.Conversation = isKing ? SaSConversation.Vassalage2 : SaSConversation.Vassalage;
        EnlistmentState.VassalRewardDays = ServedDays;
        OpenLordConversation(lord, isKing ? CreateVassalageKingDialog() : CreateVassalageRelayDialog());
        EnlistmentState.KingVassalOffered.Add(faction);
    }

    private void OfferRetirement(Hero lord)
    {
        EnlistmentState.Conversation = SaSConversation.Retirement;
        OpenLordConversation(lord, CreateRetirementDialog());
    }

    internal static void OpenLordConversation(Hero lord, DialogFlow dialog) => OpenMapConversation(lord.CharacterObject, dialog);

    // Lines of the flow opened here. AddDialogFlow never de-duplicates, so the previous SaS flow is removed first.
    private static readonly object MapConversationLines = new();

    // Partner can be any character, e.g. a soldier of the lord's party (BanditAmbushEvent).
    internal static void OpenMapConversation(CharacterObject partner, DialogFlow dialog)
    {
        Campaign.Current.ConversationManager.RemoveRelatedLines(MapConversationLines);
        Campaign.Current.ConversationManager.AddDialogFlow(dialog, MapConversationLines);
        OpenConversation(partner);
    }

    // Every SaS talk opens here. On land: the map talk. At sea: the in-scene talk vanilla opens there itself (army "Talk to", encounters, parley):
    // the map talk has no sea backdrop (DefaultMapConversationDataProvider: land atmospheres only), and an in-scene conversation mod that takes over
    // map talks (Artem's Nostalgic Conversations) spawns both on its land layout in the sea scene, under water. It does not patch this path.
    // The partner's party stays null as in the map talk: the same ConversationParty for the dialog lines, and ConversationMissionLogic sets the
    // player and the partner on one deck ("custom_camera_same_ship"), the lord's ship the player sails on. MainParty.IsCurrentlyAtSea follows the lord's (ShadowLordParty).
    // A hero partner's pose on that deck: Patches\CharacterHelperPatch.cs (vanilla's naval idle is the rope to another ship).
    internal static void OpenConversation(CharacterObject partner, bool civilianGear = false)
    {
        ConversationCharacterData player = new(CharacterObject.PlayerCharacter, PartyBase.MainParty);
        ConversationCharacterData other = new(partner, isCivilianEquipmentRequiredForLeader: civilianGear);
        if (MobileParty.MainParty.IsCurrentlyAtSea)
        {
            SaSLogger.Debug($"Conversation with {partner.Name} opened on the ship (at sea).");
            CampaignMission.OpenConversationMission(player, other);
        }
        else
        {
            // The backdrop (keep, streets, open terrain) follows the partner's place: TalkPlace.cs.
            if (!civilianGear && TalkPlace.IsInPeacefulKeep(partner))
                other = new ConversationCharacterData(partner, isCivilianEquipmentRequiredForLeader: true);
            CampaignMapConversation.OpenConversation(player, other);
        }
    }

    // ---------- battle end ----------

    // MapEventEnded fires before the sides are cleared (MapEvent.FinalizeEventAux, 1.5.7): the lord's party still points at the ending MapEvent.
    private void OnBattleEnded(MapEvent mapEvent)
    {
        SaSTimeTrace.Log($"MapEventEnded {SaSTimeTrace.Describe(mapEvent)}");
        PaySortieKnowHow(mapEvent);
        // The army join (JoinLordBattle) leaves the main party engaging the lord; still active after the battle, it met him like a map click and opened his greeting.
        if (EnlistRules.Lord?.PartyBelongedTo is { } engaged && MobileParty.MainParty.TargetParty == engaged)
            MobileParty.MainParty.SetMoveModeHold();
        
        // Kill pay (Wages.cs) and the battle's reputation (Reputation.cs): settled for every end of the lord's battle, before the checks below can return.
        if (EnlistRules.LordParty is { } paidParty && paidParty.MapEvent == mapEvent)
        {
            bool decided = mapEvent.BattleState != BattleState.None;
            bool lordWon = decided && mapEvent.WinningSide == paidParty.Party.Side;
            SettleKillPay(lordWon);
            if (EnlistRules.Lord is { } servedLord)
                GrantBattleReputation(servedLord, mapEvent, decided, lordWon);
        }
        
        // No service XP or renown for the battle as a whole: only the player's side's own hits and kills earn them (Missions\SoldierMission.cs).
        // SaS event fights are never the lord's MapEvent; XpDisabled is already cleared when their mission ends.
        if (mapEvent.BattleState == BattleState.None
            || EnlistRules.LordParty is not { } lordParty || lordParty.MapEvent != mapEvent)
            return;

        BattleSideEnum lordSide = lordParty.Party.Side;
        bool won = mapEvent.WinningSide == lordSide;
        
        // His side took a town or castle: no random event right after it, e.g. as his party moves into it (EnlistRules.IsEventAllowed).
        if (won && lordSide == BattleSideEnum.Attacker && mapEvent.IsSiegeAssault)
            EnlistmentState.SiegeWonTime = CampaignTime.Now;
    }
}