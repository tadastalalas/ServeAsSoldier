using System.Collections.Generic;
using ServeAsSoldier.Diagnostics;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.GameMenus;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace ServeAsSoldier.Core;

// SaS-FEATURE: Cavalry sorties (party_wait "Attack enemy villagers" / "Attack the enemy caravan"): the lord's mounted regulars form a temporary allied detachment that rides out visibly with the (hidden) player to the nearest target; within Balance.CavalrySortieEngageDistance he attacks it and the riders join his battle; then both ride back and the riders rejoin the lord's party with their prisoners and goods; wait menu with "Call off the sortie"; mounted-strength estimate for the options; Know-How pays a share of a defeated target's goods and gold | gate: IsEnlisted, CanRaidVillagers / CanRaidCaravans
public partial class EnlistmentBehavior
{
    private const string CavalryDetachmentId = "cavalry detachment";
    private const string SortieMenu = "sas_sortie";
    private const float DetachmentSpawnRadius = 1f;
    private const float DetachmentMinSpawnRadius = 0.5f;

    // Outbound: riding to the target; Attack: engage order given, until the encounter is over; Return: riding back to the lord.
    private enum SortiePhase { Outbound, Attack, Return }

    private static readonly TextObject _sortieOutboundText = new(Texts.Ids.YouRideOutWithOf);
    private static readonly TextObject _sortieReturnText = new(Texts.Ids.YouRideBackToParty);

    // Only the detachment is saved (sas_cavalry_detachment): a sortie loaded from a save ends on the first tick (_sortieStart is Zero then) and the riders rejoin the lord.
    private MobileParty? _cavalryDetachment;
    // Not saved: a detachment still in its battle when the service ended (DestroyCavalryDetachment); removed once that battle is over.
    private MobileParty? _orphanDetachment;
    private MobileParty? _sortieTarget;
    private bool _sortieVillagers;
    private SortiePhase _sortiePhase;
    // The player's own encounter (the attack, or anything met on the way) has started; once it is over the sortie rides back.
    private bool _sortieEngaged;
    private CampaignTime _sortieStart;
    private CampaignTime _sortieReturnStart;
    // Last point handed to SetMoveGoToPoint; re-issued by Steer (BaitRun.cs) only when it moved Balance.BaitRetargetDistance.
    private CampaignVec2 _sortieGoal;
    // What the villager / caravan target carried when the sortie started (Know-How share).
    private int _sortieLootValue;

    // Read by EnlistRules.IsOutOnMap: the main party rides on the map (hidden; only the detachment shows).
    internal static bool IsSortieRunning => SubModule.Enlistment is { _cavalryDetachment: not null };
    // Read by EnlistRules.HostParty: on a sortie the player is shown as one of the detachment's riders.
    internal static MobileParty? CavalryDetachment => SubModule.Enlistment?._cavalryDetachment;

    private bool IsSortieOverdue => _sortieStart.ElapsedHoursUntilNow >= SubModule.Balance.CavalrySortieMaxHours;

    private void AddSortieMenu(CampaignGameStarter starter)
    {
        starter.AddWaitGameMenu(SortieMenu, Texts.Ids.RawSortieText, sas_sortie_on_init, WaitMenuOnCondition, null, sas_sortie_on_tick, GameMenu.MenuAndOptionType.WaitMenuHideProgressAndHoursOption, GameMenu.MenuOverlayType.None, 0f, GameMenu.MenuFlags.None, null);
        starter.AddGameMenuOption(SortieMenu, "sas_sortie_call_off", Texts.Ids.SortieCallOff, sas_sortie_call_off_on_condition, sas_sortie_call_off_on_consequence, true);
    }

    // ---------- party_wait options ----------

    private static bool sas_party_wait_villager_attack_on_condition(MenuCallbackArgs args) =>
        SortieOptionOnCondition(args, true, GameMenuOption.LeaveType.HostileAction);

    private void sas_party_wait_villager_attack_on_consequence(MenuCallbackArgs args) => TryStartSortie(true);

    private static bool sas_party_wait_caravan_attack_on_condition(MenuCallbackArgs args) =>
        SortieOptionOnCondition(args, false, GameMenuOption.LeaveType.ForceToGiveGoods);

    private void sas_party_wait_caravan_attack_on_consequence(MenuCallbackArgs args) => TryStartSortie(false);

    // Always shown; the last failing check wins the tooltip, the rank reason last.
    private static bool SortieOptionOnCondition(MenuCallbackArgs args, bool villagers, GameMenuOption.LeaveType leaveType)
    {
        args.optionLeaveType = leaveType;
        if (EnlistRules.Lord is not { } lord || EnlistRules.LordParty is not { } lordParty)
            return false;
        Balance b = SubModule.Balance;
        int strength = PartyCavalryEstimatedStrength();
        int need = villagers ? b.CavalryVillagerMinStrength : b.CavalryCaravanMinStrength;
        if (NearestSortieTarget(villagers) is { } target)
            args.Tooltip = SortieTooltip(villagers, target, lord, lordParty, strength, need);
        else
            Disable(args, villagers ? Texts.Ids.NoVillagersNearbyToRaid : Texts.Ids.NoCaravansNearbyToRaid);
        if (lordParty.CurrentSettlement != null)
            Disable(args, LordText(Texts.Ids.NotPossibleWhilePartyIs, lordParty));
        if (MobileParty.MainParty.IsCurrentlyAtSea)
            Disable(args, Texts.Ids.NotPossibleAtSea);
        RequireFitRider(args);
        if (strength < need)
        {
            TextObject weak = LordText(Texts.Ids.CavalryIsNotStrongEnough, lordParty);
            weak.SetTextVariable("STRENGTH", strength);
            weak.SetTextVariable("NEED", need);
            Disable(args, weak);
        }
        if (!(villagers ? EnlistRules.CanRaidVillagers : EnlistRules.CanRaidCaravans))
        {
            TextObject rank = new(Texts.Ids.SortieTierTooLow);
            rank.SetTextVariable("TIER", villagers ? b.CavalryVillagerMinTier : b.CavalryCaravanMinTier);
            Disable(args, rank);
        }
        return true;
    }

    private static TextObject SortieTooltip(bool villagers, MobileParty target, Hero lord, MobileParty lordParty, int strength, int need)
    {
        TextObject tooltip = villagers
            ? new TextObject(Texts.Ids.RaidVillagersHint)
            : new TextObject(Texts.Ids.RaidCaravanHint);
        tooltip.SetTextVariable("RIDERS", HealthyRiderCount(lordParty));
        tooltip.SetTextVariable("LORD", lord.Name);
        tooltip.SetTextVariable("TARGET", target.Name);
        tooltip.SetTextVariable("MEN", target.MemberRoster.TotalHealthyCount);
        tooltip.SetTextVariable("STRENGTH", strength);
        tooltip.SetTextVariable("NEED", need);
        return tooltip;
    }

    private static MobileParty? NearestSortieTarget(bool villagers) => NearestParty(villagers ? NearbyVillagers() : NearbyCaravans());

    // On the map, free and still at war with the player (NearbyVillagers / NearbyCaravans, Menus.cs); otherwise a running sortie rides back.
    private static bool IsSortieTarget(MobileParty party) =>
        party is { IsActive: true, CurrentSettlement: null, MapEvent: null, IsCurrentlyAtSea: false } && party.MapFaction?.IsAtWarWith(Hero.MainHero.MapFaction) == true;

    private static TextObject LordText(string text, MobileParty lordParty)
    {
        TextObject result = new(text);
        result.SetTextVariable("LORD", lordParty.LeaderHero?.Name ?? lordParty.Name);
        return result;
    }

    private void TryStartSortie(bool villagers)
    {
        if (NearestSortieTarget(villagers) is not { } target || EnlistRules.LordParty is not { } lordParty)
        {
            ReportEscaped(villagers ? Texts.Ids.TheVillagersManagedToEscape : Texts.Ids.TheCaravanManagedToEscape);
            return;
        }
        StartSortie(target, lordParty, villagers);
    }

    // ---------- sortie ----------

    // The hidden main party sits on the lord: it rides (still hidden) to the target, the detachment glued to it shows (it has no leader, so it never moves on its own).
    // SetMoveGoToPoint, never an engage order, until Balance.CavalrySortieEngageDistance: no encounter on the way; both are ignored by other parties until the attack.
    private void StartSortie(MobileParty target, MobileParty lordParty, bool villagers)
    {
        MobileParty main = MobileParty.MainParty;
        MobileParty detachment = FormCavalryDetachment(lordParty, target);
        _sortieVillagers = villagers;
        // The main party stays hidden (MobilePartyIsVisiblePatch shows it only on a bait run): only the detachment glued to it shows.
        main.IsActive = true;
        detachment.Position = main.Position;
        // Time-limited, so a save made mid-sortie cannot leave them ignored for good.
        IgnoreSortieParties(main, detachment, CampaignTime.HoursFromNow(SubModule.Balance.CavalrySortieMaxHours));
        _sortieGoal = target.Position;
        main.SetMoveGoToPoint(target.Position, MobileParty.NavigationType.All);
        ExitAllMenus();
        GameMenu.ActivateGameMenu(SortieMenu);
        // Normal speed so the ride can be watched; ActivateGameMenu would fast-forward the wait menu.
        Campaign.Current.TimeControlMode = CampaignTimeControlMode.StoppablePlay;
    }

    private static void IgnoreSortieParties(MobileParty main, MobileParty detachment, CampaignTime until)
    {
        main.IgnoreByOtherPartiesTill(until);
        if (detachment.IsActive)
            detachment.IgnoreByOtherPartiesTill(until);
    }

    // Lord's clan = lord's side; joins the player's battles; makes no AI decisions (it has no leader).
    private MobileParty FormCavalryDetachment(MobileParty lordParty, MobileParty target)
    {
        MobileParty detachment = MobileParty.CreateParty(CavalryDetachmentId, null);
        _cavalryDetachment = detachment;
        _sortieTarget = target;
        _sortiePhase = SortiePhase.Outbound;
        _sortieEngaged = false;
        _sortieStart = CampaignTime.Now;
        _sortieLootValue = CarriedValue(target);
        // Spawned beside the lord; StartSortie glues it to the main party.
        detachment.InitializeMobilePartyAroundPosition(new TroopRoster(detachment.Party), new TroopRoster(detachment.Party), lordParty.Position, DetachmentSpawnRadius, DetachmentMinSpawnRadius);
        detachment.ActualClan = lordParty.ActualClan;
        detachment.Party.SetCustomName(Texts.CavalryDetachment);
        detachment.ShouldJoinPlayerBattles = true;
        detachment.SetMoveModeHold();
        detachment.Ai.SetDoNotMakeNewDecisions(true);

        foreach (TroopRosterElement element in lordParty.MemberRoster.GetTroopRoster())
        {
            CharacterObject troop = element.Character;
            if (!troop.IsMounted || troop.IsHero)
                continue;
            // Whole stack with its wounded and XP; element is a copy taken before the lord's roster changes.
            lordParty.MemberRoster.AddToCounts(troop, -element.Number, false, -element.WoundedNumber, -element.Xp, true, -1);
            detachment.MemberRoster.AddToCounts(troop, element.Number, false, element.WoundedNumber, element.Xp, true, -1);
        }
        return detachment;
    }

    // Every frame from FollowLord (Ticks.cs); true while the sortie runs, so FollowLord leaves the main party where it rides.
    private bool TickCavalrySortie(MobileParty lordParty)
    {
        if (_cavalryDetachment is not { } detachment)
            return false;
        MobileParty main = MobileParty.MainParty;
        // The player's encounter (the attack, or a party met on the way): vanilla owns the menus and the main party until it is over.
        if (main.MapEvent != null || PlayerEncounter.Current != null)
        {
            if (_sortiePhase != SortiePhase.Return)
                _sortieEngaged = true;
            return true;
        }
        // Never inside a battle: destroying the detachment in its MapEvent handed a null party to the AI and crashed.
        if (detachment.MapEvent != null)
            return true;
        // Loaded from a save (_sortieStart is not saved): the riders rejoin the lord at once.
        if (_sortieStart == CampaignTime.Zero)
        {
            if (lordParty.MapEvent != null)
                return true;
            FinishSortie(detachment, lordParty);
            return false;
        }
        // Beaten or taken apart in a battle: nobody left to bring back.
        if (!detachment.IsActive)
        {
            StopCavalrySortie();
            return false;
        }

        switch (_sortiePhase)
        {
            case SortiePhase.Outbound:
                TickSortieOutbound(lordParty);
                break;
            case SortiePhase.Attack:
                TickSortieAttack(lordParty);
                break;
            default:
                if (TickSortieReturn(detachment, lordParty))
                    return false;
                break;
        }
        detachment.Position = main.Position;
        EnsureSortieMenu();
        return true;
    }

    private void TickSortieOutbound(MobileParty lordParty)
    {
        // An encounter on the way is over: ride back.
        if (_sortieEngaged)
            BeginSortieReturn(lordParty, null);
        else if (lordParty.MapEvent != null)
            BeginSortieReturn(lordParty, Texts.Ids.PartyIsInABattle);
        else if (_sortieTarget is not { } target || !IsSortieTarget(target) || IsSortieOverdue)
            BeginSortieReturn(lordParty, EscapedText);
        else if (MobileParty.MainParty.Position.Distance(target.Position) > SubModule.Balance.CavalrySortieEngageDistance)
            Steer(MobileParty.MainParty, ref _sortieGoal, target.Position);
        else
            BeginSortieAttack(target);
    }

    // Engage order: the main party's contact with the target opens vanilla's encounter (as a click on the map would); the detachment beside it joins the battle.
    private void BeginSortieAttack(MobileParty target)
    {
        _sortiePhase = SortiePhase.Attack;
        MobileParty main = MobileParty.MainParty;
        IgnoreSortieParties(main, _cavalryDetachment!, CampaignTime.Now);
        main.SetMoveEngageParty(target, MobileParty.NavigationType.All);
    }

    private void TickSortieAttack(MobileParty lordParty)
    {
        // Encounter over (won, lost or left): ride back.
        if (_sortieEngaged)
            BeginSortieReturn(lordParty, null);
        else if (lordParty.MapEvent != null)
            BeginSortieReturn(lordParty, Texts.Ids.PartyIsInABattle);
        else if (_sortieTarget is not { } target || !IsSortieTarget(target) || IsSortieOverdue)
            BeginSortieReturn(lordParty, EscapedText);
    }

    private string EscapedText => _sortieVillagers ? Texts.Ids.TheVillagersManagedToEscape : Texts.Ids.TheCaravanManagedToEscape;

    // True once the riders rejoined the lord (the sortie is over).
    private bool TickSortieReturn(MobileParty detachment, MobileParty lordParty)
    {
        MobileParty main = MobileParty.MainParty;
        bool arrived = main.Position.Distance(lordParty.Position) <= SubModule.Balance.CavalrySortieArriveDistance
                       || _sortieReturnStart.ElapsedHoursUntilNow >= SubModule.Balance.CavalrySortieMaxHours;
        // Merged only outside his battles: the riders would not take part in it.
        if (arrived && lordParty.MapEvent == null)
        {
            FinishSortie(detachment, lordParty);
            InformationManager.DisplayMessage(new InformationMessage(LordText(Texts.Ids.TheHorsemenRejoinedParty, lordParty).ToString()));
            return true;
        }
        Steer(main, ref _sortieGoal, lordParty.Position);
        return false;
    }

    // message null: no message (after the sortie's own battle).
    private void BeginSortieReturn(MobileParty lordParty, string? message)
    {
        _sortiePhase = SortiePhase.Return;
        _sortieReturnStart = CampaignTime.Now;
        MobileParty main = MobileParty.MainParty;
        IgnoreSortieParties(main, _cavalryDetachment!, CampaignTime.HoursFromNow(SubModule.Balance.CavalrySortieMaxHours));
        _sortieGoal = lordParty.Position;
        main.SetMoveGoToPoint(lordParty.Position, MobileParty.NavigationType.All);
        if (message != null)
            InformationManager.DisplayMessage(new InformationMessage(LordText(message, lordParty).ToString()));
        Campaign.Current.CurrentMenuContext?.Refresh();
    }

    // After the sortie's battle vanilla closes its menus: the sortie menu comes back, at normal speed.
    // A click on a sortie menu option ends its wait (time stops, the player cannot resume it): the wait restarts, at normal speed.
    private static void EnsureSortieMenu()
    {
        if (Campaign.Current.ConversationManager.IsConversationInProgress)
            return;
        if (Campaign.Current.CurrentMenuContext?.GameMenu is { StringId: SortieMenu } menu)
        {
            if (menu.IsWaitActive)
                return;
            menu.StartWait();
            Campaign.Current.TimeControlMode = CampaignTimeControlMode.StoppablePlay;
            SaSTimeTrace.Log("Sortie menu: wait was off, restarted.");
            return;
        }
        ExitAllMenus();
        GameMenu.ActivateGameMenu(SortieMenu);
        Campaign.Current.TimeControlMode = CampaignTimeControlMode.StoppablePlay;
    }

    private void FinishSortie(MobileParty detachment, MobileParty lordParty)
    {
        ReturnCavalryDetachment(detachment, lordParty);
        StopCavalrySortie();
    }

    // Riders with their wounded and XP, their prisoners and the goods they took go back to the lord.
    private static void ReturnCavalryDetachment(MobileParty detachment, MobileParty lordParty)
    {
        List<TroopRosterElement> riders = detachment.MemberRoster.GetTroopRoster();
        for (int i = 0; i < riders.Count; i++)
            lordParty.MemberRoster.AddToCounts(riders[i].Character, riders[i].Number, false, riders[i].WoundedNumber, riders[i].Xp, true, -1);

        List<TroopRosterElement> prisoners = detachment.PrisonRoster.GetTroopRoster();
        for (int i = 0; i < prisoners.Count; i++)
        {
            TroopRosterElement prisoner = prisoners[i];
            if (prisoner.Character.IsHero)
            {
                SaSLogger.Warn($"Cavalry detachment held hero prisoner {prisoner.Character.Name}; left to vanilla when the detachment is removed.");
                continue;
            }
            detachment.PrisonRoster.AddToCounts(prisoner.Character, -prisoner.Number, false, -prisoner.WoundedNumber, -prisoner.Xp, true, -1);
            lordParty.PrisonRoster.AddToCounts(prisoner.Character, prisoner.Number, false, prisoner.WoundedNumber, prisoner.Xp, true, -1);
        }

        TransferAllItems(detachment.ItemRoster, lordParty.ItemRoster);
    }

    // Removes the detachment (riders not returned) and clears the sortie; the main party stops and is no longer ignored. Also called by StopOutOnMap (Ticks.cs).
    private void StopCavalrySortie()
    {
        DestroyCavalryDetachment();
        _sortieTarget = null;
        _sortiePhase = SortiePhase.Outbound;
        _sortieEngaged = false;
        _sortieStart = CampaignTime.Zero;
        _sortieReturnStart = CampaignTime.Zero;
        _sortieLootValue = 0;
        MobileParty main = MobileParty.MainParty;
        if (main.MapEvent == null)
            main.SetMoveModeHold();
        main.IgnoreByOtherPartiesTill(CampaignTime.Now);
    }

    // Never inside its battle: destroying the detachment in its MapEvent handed a null party to the AI and crashed. Then it is kept apart and Tick removes it once that battle is over.
    private void DestroyCavalryDetachment()
    {
        if (_cavalryDetachment is not { } detachment)
            return;
        _cavalryDetachment = null;
        if (detachment.MapEvent != null)
        {
            _orphanDetachment = detachment;
            return;
        }
        // Vanilla already removed a beaten detachment.
        if (detachment.IsActive)
            DestroyPartyAction.Apply(null, detachment);
    }

    // Every frame from Tick: the detachment left in its battle when the service ended.
    private void TickOrphanDetachment()
    {
        if (_orphanDetachment is not { } detachment || detachment.MapEvent != null)
            return;
        _orphanDetachment = null;
        if (detachment.IsActive)
            DestroyPartyAction.Apply(null, detachment);
    }

    // MapEventEnded (OnBattleEnded, Ticks.cs): Know-How share once the sortie's battle (the player's or the detachment's) is won.
    private void PaySortieKnowHow(MapEvent mapEvent)
    {
        if (_cavalryDetachment is not { } detachment || (detachment.MapEvent != mapEvent && MobileParty.MainParty.MapEvent != mapEvent))
            return;
        GrantKnowHowShare(mapEvent, detachment);
    }

    // ---------- sas_sortie menu ----------

    private void sas_sortie_on_init(MenuCallbackArgs args) => UpdateSortieMenu(args);

    private void sas_sortie_on_tick(MenuCallbackArgs args, CampaignTime dt) => UpdateSortieMenu(args);

    private void UpdateSortieMenu(MenuCallbackArgs args)
    {
        SetLordCultureBackground(args);
        if (_cavalryDetachment is not { } detachment || EnlistRules.Lord is not { } lord)
            return;
        TextObject text = _sortiePhase == SortiePhase.Return ? _sortieReturnText : _sortieOutboundText;
        text.SetTextVariable("RIDERS", detachment.MemberRoster.TotalHealthyCount);
        text.SetTextVariable("LORD", lord.Name);
        if (_sortieTarget != null)
            text.SetTextVariable("TARGET", _sortieTarget.Name);
        args.MenuContext.GameMenu.GetText().SetTextVariable("SAS_SORTIE_TEXT", text);
    }

    private bool sas_sortie_call_off_on_condition(MenuCallbackArgs args)
    {
        args.optionLeaveType = GameMenuOption.LeaveType.Leave;
        return _sortiePhase != SortiePhase.Return;
    }

    private void sas_sortie_call_off_on_consequence(MenuCallbackArgs args)
    {
        if (_sortiePhase == SortiePhase.Return || EnlistRules.LordParty is not { } lordParty || _cavalryDetachment == null)
            return;
        BeginSortieReturn(lordParty, Texts.Ids.YouCalledOffTheSortie);
    }

    private static int HealthyRiderCount(MobileParty lordParty)
    {
        int riders = 0;
        List<TroopRosterElement> troops = lordParty.MemberRoster.GetTroopRoster();
        for (int i = 0; i < troops.Count; i++)
        {
            if (troops[i].Character.IsMounted && !troops[i].Character.IsHero)
                riders += troops[i].Number - troops[i].WoundedNumber;
        }
        return riders;
    }
    
    // Know-How (player): won sortie against villagers / a caravan → PerkKnowHowLootSharePercent of the value they carried; paid once by the lord's clan (his side took the loot).
    private void GrantKnowHowShare(MapEvent mapEvent, MobileParty detachment)
    {
        int gold = KnowHowShare(mapEvent, detachment);
        _sortieLootValue = 0;
        if (gold > 0 && TryPay(LordPayer, gold))
            PerkMessages.ShowGold(Hero.MainHero, DefaultPerks.Roguery.KnowHow, gold);
    }

    // Battle results window: the Know-How share PaySortieKnowHow will pay at the end of this battle; carried = the value the raided party carried.
    internal int KnowHowSharePreview(MapEvent mapEvent, out int carried)
    {
        carried = _sortieLootValue;
        if (_cavalryDetachment is not { } detachment || (detachment.MapEvent != mapEvent && MobileParty.MainParty.MapEvent != mapEvent))
            return 0;
        return KnowHowShare(mapEvent, detachment);
    }

    private int KnowHowShare(MapEvent mapEvent, MobileParty detachment)
    {
        if (_sortieLootValue <= 0 || mapEvent.WinningSide != detachment.Party.Side || !Hero.MainHero.GetPerkValue(DefaultPerks.Roguery.KnowHow))
            return 0;
        return _sortieLootValue * SubModule.Balance.PerkKnowHowLootSharePercent / 100;
    }

    // Goods value plus trade gold.
    private static int CarriedValue(MobileParty party)
    {
        int value = party.PartyTradeGold;
        ItemRoster items = party.ItemRoster;
        for (int i = 0; i < items.Count; i++)
        {
            ItemRosterElement element = items.GetElementCopyAtIndex(i);
            value += element.EquipmentElement.ItemValue * element.Amount;
        }
        return value;
    }

    // Sortie gate (Menus.cs: Balance.CavalryVillagerMinStrength / CavalryCaravanMinStrength), also shown by sas.status. Counts the healthy riders
    // FormCavalryDetachment sends (mounted regulars, no heroes); horse archers and elites (CavalryEliteMinTier) weigh one more each.
    internal static int PartyCavalryEstimatedStrength()
    {
        if (EnlistRules.LordParty is not { } lordParty)
            return 0;
        int strength = 0;
        List<TroopRosterElement> troops = lordParty.MemberRoster.GetTroopRoster();
        for (int i = 0; i < troops.Count; i++)
        {
            CharacterObject troop = troops[i].Character;
            if (!troop.IsMounted || troop.IsHero)
                continue;
            int weight = 1;
            if (troop.IsRanged)
                weight++;
            if (troop.Tier >= SubModule.Balance.CavalryEliteMinTier)
                weight++;
            strength += weight * (troops[i].Number - troops[i].WoundedNumber);
        }
        return strength;
    }
}