using System;
using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.GameMenus;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace ServeAsSoldier.Core;

// SaS-FEATURE: Bait run (party_wait "Ride out as bait for bandits"): the player rides out on the map to the nearest bandit party, it chases him back to the lord's party and attacks it; the hover shows the injury chance (Tactics vs. distance); caught on the way = extra injury (Balance.BaitCaughtInjury*); Tactics XP once the bandits are led back | gate: IsEnlisted
public partial class EnlistmentBehavior
{
    private const string BaitRunMenu = "sas_bait_run";

    private enum BaitRunEnd { Arrived, Caught, CalledOff, Lost }

    private static readonly TextObject _baitRideOutText = new(Texts.Ids.YouRideOutAloneToward);
    private static readonly TextObject _baitLeadBackText = new(Texts.Ids.TheTookTheBaitYou);

    // Only the target is saved (sas_bait_target): a run loaded from a save is called off on the first tick (_baitStart is Zero then).
    private MobileParty? _baitTarget;
    private bool _baitLured;
    private CampaignTime _baitStart;
    // Lord ↔ bandits when the run started: the Tactics roll's distance.
    private float _baitDistance;
    // Last points handed to SetMoveGoToPoint; re-issued only when the target moved Balance.BaitRetargetDistance.
    private CampaignVec2 _baitMainGoal;
    private CampaignVec2 _baitBanditGoal;

    // Bandits sent at the lord at the end of a run (AI locked until the battle); not saved.
    private MobileParty? _baitAttacker;
    private CampaignTime _baitAttackStart;

    // Read by MobilePartyIsVisiblePatch / PartyNameplatesVMPatch (via EnlistRules.IsBaitRunning): the main party shows on the map only during a run.
    internal static bool IsBaitRunning => SubModule.Enlistment is { _baitTarget: not null };

    // Read by Compat\SaSPublicApi (Bandit Militias Redux): the run's bandits, then the attackers until their battle starts or Balance.BaitMaxHours pass.
    internal static bool IsBaitReserved(MobileParty? party) =>
        party != null && SubModule.Enlistment is { } behavior
        && (party == behavior._baitTarget
            || (party == behavior._baitAttacker && party.IsActive && party.MapEvent == null
                && behavior._baitAttackStart.ElapsedHoursUntilNow < SubModule.Balance.BaitMaxHours));

    private void AddBaitRunMenu(CampaignGameStarter starter)
    {
        starter.AddWaitGameMenu(BaitRunMenu, Texts.Ids.RawBaitText, sas_bait_run_on_init, WaitMenuOnCondition, null, sas_bait_run_on_tick, GameMenu.MenuAndOptionType.WaitMenuHideProgressAndHoursOption, GameMenu.MenuOverlayType.None, 0f, GameMenu.MenuFlags.None, null);
        starter.AddGameMenuOption(BaitRunMenu, "sas_bait_run_give_up", Texts.Ids.BaitRunGiveUp, sas_bait_run_give_up_on_condition, sas_bait_run_give_up_on_consequence, true);
    }

    // ---------- party_wait option ----------

    private static bool sas_party_wait_bandit_attack_on_condition(MenuCallbackArgs args)
    {
        args.optionLeaveType = GameMenuOption.LeaveType.HostileAction;
        if (NearestBandit() is { } bandit && EnlistRules.Lord is { } lord)
            args.Tooltip = BaitTooltip(bandit, lord);
        else
            Disable(args, Texts.Ids.NoBanditsNearby);
        if (EnlistRules.LordParty is { CurrentSettlement: not null } lordParty)
            Disable(args, LordText(Texts.Ids.NotPossibleWhilePartyIs, lordParty));
        if (MobileParty.MainParty.IsCurrentlyAtSea)
            Disable(args, Texts.Ids.NotPossibleAtSea);
        RequireFitRider(args);
        // Last, so the rank reason wins the tooltip.
        if (!EnlistRules.CanBaitBandits)
        {
            TextObject tooltip = new(Texts.Ids.BaitRunTierTooLow);
            tooltip.SetTextVariable("TIER", SubModule.Balance.BaitMinTier);
            args.IsEnabled = false;
            args.Tooltip = tooltip;
        }
        return true;
    }

    private void sas_party_wait_bandit_attack_on_consequence(MenuCallbackArgs args)
    {
        if (NearestBandit() is not { } bandit || EnlistRules.LordParty == null)
        {
            ReportEscaped(Texts.Ids.TheBanditsDidNotFall);
            return;
        }
        StartBaitRun(bandit);
    }

    private static TextObject BaitTooltip(MobileParty bandit, Hero lord)
    {
        TextObject tooltip = new(Texts.Ids.RideOutAloneToThe);
        tooltip.SetTextVariable("BANDITS", bandit.Name);
        tooltip.SetTextVariable("LORD", lord.Name);
        tooltip.SetTextVariable("CHANCE", ChaseInjuryChancePercent(MobileParty.MainParty.Position.Distance(bandit.Position)));
        return tooltip;
    }

    private static MobileParty? NearestBandit() => NearestParty(NearbyBandits());

    // ---------- run ----------

    // The hidden main party sits on the lord: it shows, rides to the bandits (they hold still, AI locked), then back with them in pursuit.
    // Both move with SetMoveGoToPoint, never an engage order, so no encounter starts on the way; "caught" is only our distance check.
    private void StartBaitRun(MobileParty bandit)
    {
        MobileParty main = MobileParty.MainParty;
        // Set first: MobilePartyIsVisiblePatch lets the main party show only while a run is on.
        _baitTarget = bandit;
        _baitLured = false;
        _baitStart = CampaignTime.Now;
        _baitDistance = main.Position.Distance(bandit.Position);
        bandit.Ai.SetDoNotMakeNewDecisions(true);
        bandit.SetMoveModeHold();
        _baitBanditGoal = bandit.Position;
        ShowPlayerParty();
        main.IsActive = true;
        // Time-limited, so a save made mid-run cannot leave the player ignored for good.
        main.IgnoreByOtherPartiesTill(CampaignTime.HoursFromNow(SubModule.Balance.BaitMaxHours));
        _baitMainGoal = bandit.Position;
        main.SetMoveGoToPoint(bandit.Position, MobileParty.NavigationType.All);
        ExitAllMenus();
        GameMenu.ActivateGameMenu(BaitRunMenu);
        // Normal speed so the ride can be watched; ActivateGameMenu would fast-forward the wait menu.
        Campaign.Current.TimeControlMode = CampaignTimeControlMode.StoppablePlay;
    }

    // Every frame from FollowLord (Ticks.cs); true while the run goes on, so FollowLord leaves the main party where it rides.
    private bool TickBaitRun(MobileParty lordParty)
    {
        if (_baitTarget is not { } bandit)
            return false;
        if (_baitStart == CampaignTime.Zero)
        {
            StopBaitRun();
            return false;
        }
        MobileParty main = MobileParty.MainParty;
        // An encounter of the main party after all: vanilla owns it until it is over.
        if (main.MapEvent != null || PlayerEncounter.Current != null)
            return true;
        if (!bandit.IsActive || bandit.MapEvent != null || bandit.CurrentSettlement != null || lordParty.MapEvent != null
            || _baitStart.ElapsedHoursUntilNow >= SubModule.Balance.BaitMaxHours)
        {
            EndBaitRun(lordParty, BaitRunEnd.Lost);
            return false;
        }

        // Another mod may free the bandits' AI mid-run: lock it again and re-issue the order.
        if (!bandit.Ai.DoNotMakeNewDecisions)
        {
            bandit.Ai.SetDoNotMakeNewDecisions(true);
            if (_baitLured)
            {
                _baitBanditGoal = main.Position;
                bandit.SetMoveGoToPoint(main.Position, MobileParty.NavigationType.All);
            }
            else
                bandit.SetMoveModeHold();
        }

        if (!_baitLured)
        {
            if (main.Position.Distance(bandit.Position) > SubModule.Balance.BaitLureDistance)
            {
                Steer(main, ref _baitMainGoal, bandit.Position);
                return true;
            }
            TakeBait(bandit, lordParty);
        }

        if (main.Position.Distance(bandit.Position) <= SubModule.Balance.BaitCatchDistance)
        {
            EndBaitRun(lordParty, BaitRunEnd.Caught);
            return false;
        }
        if (main.Position.Distance(lordParty.Position) <= SubModule.Balance.BaitArriveDistance)
        {
            EndBaitRun(lordParty, BaitRunEnd.Arrived);
            return false;
        }
        Steer(main, ref _baitMainGoal, lordParty.Position);
        Steer(bandit, ref _baitBanditGoal, main.Position);
        return true;
    }

    // SetMoveGoToPoint resets the movement: only when the point moved, not every frame.
    private static void Steer(MobileParty party, ref CampaignVec2 goal, CampaignVec2 point)
    {
        if (goal.Distance(point) < SubModule.Balance.BaitRetargetDistance)
            return;
        goal = point;
        party.SetMoveGoToPoint(point, MobileParty.NavigationType.All);
    }

    private void TakeBait(MobileParty bandit, MobileParty lordParty)
    {
        _baitLured = true;
        MobileParty main = MobileParty.MainParty;
        _baitMainGoal = lordParty.Position;
        main.SetMoveGoToPoint(lordParty.Position, MobileParty.NavigationType.All);
        _baitBanditGoal = main.Position;
        bandit.SetMoveGoToPoint(main.Position, MobileParty.NavigationType.All);
        TextObject text = new(Texts.Ids.TheTookTheBaitAnd);
        text.SetTextVariable("BANDITS", bandit.Name);
        InformationManager.DisplayMessage(new InformationMessage(text.ToString()));
    }

    // Arrived / Caught: the bandits attack the lord's party (AI locked until the battle), Tactics roll and XP. FollowLord hides the main party on the lord the same frame.
    private void EndBaitRun(MobileParty lordParty, BaitRunEnd end)
    {
        float distance = _baitDistance;
        bool lured = _baitLured;
        if (StopBaitRun() is not { } bandit)
            return;
        if (end is BaitRunEnd.Lost or BaitRunEnd.CalledOff)
        {
            TextObject text = end == BaitRunEnd.CalledOff ? new TextObject(Texts.Ids.YouGaveUpAndRode)
                : lured ? new TextObject(Texts.Ids.TheGaveUpTheChase)
                : Texts.TheBanditsDidNotFall;
            text.SetTextVariable("BANDITS", bandit.Name);
            text.SetTextVariable("LORD", lordParty.LeaderHero?.Name ?? lordParty.Name);
            InformationManager.DisplayMessage(new InformationMessage(text.ToString()));
            return;
        }

        bandit.Ai.SetDoNotMakeNewDecisions(true);
        bandit.SetMoveEngageParty(lordParty, MobileParty.NavigationType.All);
        _baitAttacker = bandit;
        _baitAttackStart = CampaignTime.Now;
        TextObject result;
        if (end == BaitRunEnd.Caught)
        {
            result = new TextObject(Texts.Ids.TheCaughtUpWithYou);
            result.SetTextVariable("HP", Injure(SubModule.Balance.BaitCaughtInjuryMin, SubModule.Balance.BaitCaughtInjuryRandom));
        }
        else
            result = new TextObject(Texts.Ids.YouLedTheStraightInto);
        result.SetTextVariable("BANDITS", bandit.Name);
        result.SetTextVariable("LORD", lordParty.LeaderHero?.Name ?? lordParty.Name);
        InformationManager.DisplayMessage(new InformationMessage(result.ToString()));

        if (ChaseScore(distance) < MBRandom.RandomInt(SubModule.Balance.ChaseRollMax))
        {
            Injure(SubModule.Balance.ChaseInjuryMin, SubModule.Balance.ChaseInjuryRandom);
            MBInformationManager.AddQuickInformation(Texts.YouTookSomeMinorInjuries, 0, Hero.MainHero.CharacterObject, null, "");
        }
        Hero.MainHero.AddSkillXp(DefaultSkills.Tactics, SubModule.Balance.ChaseTacticsXp);
    }

    // Drops the run and frees the bandits' AI; returns them, or null if no run was on. Also called by StopOutOnMap (Ticks.cs).
    private MobileParty? StopBaitRun()
    {
        _baitAttacker = null;
        if (_baitTarget is not { } bandit)
            return null;
        _baitTarget = null;
        _baitLured = false;
        _baitStart = CampaignTime.Zero;
        MobileParty main = MobileParty.MainParty;
        if (main.MapEvent == null)
            main.SetMoveModeHold();
        main.IgnoreByOtherPartiesTill(CampaignTime.Now);
        if (bandit.IsActive)
            bandit.Ai.SetDoNotMakeNewDecisions(false);
        return bandit;
    }

    // ---------- sas_bait_run menu ----------

    private void sas_bait_run_on_init(MenuCallbackArgs args) => UpdateBaitRunMenu(args);

    private void sas_bait_run_on_tick(MenuCallbackArgs args, CampaignTime dt) => UpdateBaitRunMenu(args);

    private void UpdateBaitRunMenu(MenuCallbackArgs args)
    {
        SetLordCultureBackground(args);
        if (_baitTarget is not { } bandit || EnlistRules.Lord is not { } lord)
            return;
        TextObject text = _baitLured ? _baitLeadBackText : _baitRideOutText;
        text.SetTextVariable("BANDITS", bandit.Name);
        text.SetTextVariable("LORD", lord.Name);
        args.MenuContext.GameMenu.GetText().SetTextVariable("SAS_BAIT_TEXT", text);
    }

    private static bool sas_bait_run_give_up_on_condition(MenuCallbackArgs args) => AlwaysShown(args, GameMenuOption.LeaveType.Leave);

    private void sas_bait_run_give_up_on_consequence(MenuCallbackArgs args)
    {
        if (EnlistRules.LordParty is { } lordParty)
            EndBaitRun(lordParty, BaitRunEnd.CalledOff);
        else
            StopBaitRun();
        ExitAllMenus();
        GameMenu.ActivateGameMenu(PartyWaitMenu);
    }

    // ---------- injury ----------

    // Tactics vs. distance: injured when Tactics - ChaseDistancePenalty * distance < roll(0 .. ChaseRollMax - 1).
    private static float ChaseScore(float distance) =>
        Hero.MainHero.GetSkillValue(DefaultSkills.Tactics) - SubModule.Balance.ChaseDistancePenalty * distance;

    private static int ChaseInjuryChancePercent(float distance)
    {
        int rollMax = SubModule.Balance.ChaseRollMax;
        if (rollMax <= 0)
            return 0;
        float score = ChaseScore(distance);
        int injuringRolls = score < 0f ? rollMax : Math.Max(0, rollMax - 1 - (int)Math.Floor(score));
        return injuringRolls * 100 / rollMax;
    }

    // Never below 1 HP. Returns the hit points lost.
    private static int Injure(int min, int random)
    {
        int hp = min + MBRandom.RandomInt(random);
        Hero.MainHero.HitPoints = Math.Max(1, Hero.MainHero.HitPoints - hp);
        return hp;
    }
}
