using System.Collections.Generic;
using ServeAsSoldier.Core;
using ServeAsSoldier.Diagnostics;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.Siege;

namespace ServeAsSoldier.Behaviors;

// SaS-FEATURE: Test-console orders with paused AI: sas.goto / sas.raid send the lord's party to (or to raid) a target by land, released on arrival, after a battle or the raid, when the service ends or after OrderTimeoutHours, never while an SaS event runs; sas.battle bandits attack his party, released when that battle ends, the service ends or after AttackTimeoutHours; sas.siege puts the lord's party into a castle or town besieged by enemy lords, both sides released when the siege or the service ends or after OrderTimeoutHours | gate: IsEnlisted
internal class ConsoleOrdersBehavior : CampaignBehaviorBase
{
    // An unreachable target or a lost order must not freeze a party for good.
    internal const float OrderTimeoutHours = 240f;
    internal const float AttackTimeoutHours = 24f;

    // Saved: orders span hours or days. No held party = no order; done = over, the release waits for a running SaS event.
    private MobileParty? _heldParty;
    private Settlement? _target;
    private bool _isRaid;
    private bool _done;
    private CampaignTime _orderTime;
    // sas.battle bandits on their way to the lord's party (null = none).
    private MobileParty? _attackers;
    private CampaignTime _attackTime;
    // sas.siege: the lord's party held inside the besieged place (null = none) and the enemy lords' parties around it.
    private MobileParty? _siegeLordParty;
    private Settlement? _siegePlace;
    private List<MobileParty> _besiegers = [];
    private CampaignTime _siegeTime;

    public override void RegisterEvents()
    {
        CampaignEvents.HourlyTickEvent.AddNonSerializedListener(this, HourlyTick);
        CampaignEvents.SettlementEntered.AddNonSerializedListener(this, OnSettlementEntered);
        CampaignEvents.MapEventEnded.AddNonSerializedListener(this, OnMapEventEnded);
        CampaignEvents.OnPartyRemovedEvent.AddNonSerializedListener(this, OnPartyRemoved);
        CampaignEvents.OnSiegeEventEndedEvent.AddNonSerializedListener(this, OnSiegeEventEnded);
    }

    // keys: sas_console_orders_held_party sas_console_orders_target sas_console_orders_is_raid sas_console_orders_done sas_console_orders_time
    //       sas_console_orders_attackers sas_console_orders_attack_time
    //       sas_console_orders_siege_lord_party sas_console_orders_siege_place sas_console_orders_siege_besiegers sas_console_orders_siege_time
    public override void SyncData(IDataStore dataStore)
    {
        dataStore.SyncData("sas_console_orders_held_party", ref _heldParty);
        dataStore.SyncData("sas_console_orders_target", ref _target);
        dataStore.SyncData("sas_console_orders_is_raid", ref _isRaid);
        dataStore.SyncData("sas_console_orders_done", ref _done);
        dataStore.SyncData("sas_console_orders_time", ref _orderTime);
        dataStore.SyncData("sas_console_orders_attackers", ref _attackers);
        dataStore.SyncData("sas_console_orders_attack_time", ref _attackTime);
        dataStore.SyncData("sas_console_orders_siege_lord_party", ref _siegeLordParty);
        dataStore.SyncData("sas_console_orders_siege_place", ref _siegePlace);
        dataStore.SyncData("sas_console_orders_siege_besiegers", ref _besiegers);
        dataStore.SyncData("sas_console_orders_siege_time", ref _siegeTime);
        _besiegers ??= [];
    }

    internal bool HasOrder => _heldParty != null;
    internal bool HasAttackers => _attackers != null;
    internal bool HasSiege => _siegeLordParty != null;

    // For sas.status and the console messages; null = no order.
    internal string? Describe() =>
        _heldParty == null ? null : $"{(_isRaid ? "raid" : "go to")} {_target?.Name} ({_target?.StringId}), issued {_orderTime.ElapsedHoursUntilNow:0} h ago{(_done ? ", over (the release waits for the SaS event)" : "")}";

    internal string? DescribeAttack() =>
        _attackers == null ? null : $"{_attackers.MemberRoster.TotalManCount} bandits, sent {_attackTime.ElapsedHoursUntilNow:0} h ago";

    internal string? DescribeSiege() =>
        _siegeLordParty == null ? null : $"{_siegePlace?.Name} ({_siegePlace?.StringId}), {_besiegers.Count} enemy lord(s), started {_siegeTime.ElapsedHoursUntilNow:0} h ago";

    // The party leaves its settlement if it is in one, then goes to / raids the target by land with its AI paused.
    internal void Order(MobileParty lordParty, Settlement target, bool raid)
    {
        if (lordParty.CurrentSettlement != null)
            LeaveSettlementAction.ApplyForParty(lordParty);
        if (raid)
            lordParty.SetMoveRaidSettlement(target, MobileParty.NavigationType.Default, false);
        else
            lordParty.SetMoveGoToSettlement(target, MobileParty.NavigationType.Default, false);
        lordParty.Ai.SetDoNotMakeNewDecisions(true);
        _heldParty = lordParty;
        _target = target;
        _isRaid = raid;
        _done = false;
        _orderTime = CampaignTime.Now;
        SaSLogger.Debug($"Console order: {Describe()}");
    }

    internal void Cancel() => Finish("cancelled");

    // sas.battle: the bandits engage the lord's party with their AI paused until that battle is over.
    internal void Attack(MobileParty bandits, MobileParty lordParty)
    {
        bandits.SetMoveEngageParty(lordParty, MobileParty.NavigationType.Default);
        bandits.Ai.SetDoNotMakeNewDecisions(true);
        _attackers = bandits;
        _attackTime = CampaignTime.Now;
        SaSLogger.Debug($"Console attack: {DescribeAttack()}");
    }

    // sas.siege: the siege first, then the lord goes in, so the entry already counts as one into a besieged place (no town events). A held siege party
    // keeps besieging and assaults by itself once vanilla finds the odds good; the lord holds, or he would ride out.
    internal void StartSiege(MobileParty lordParty, Settlement place, List<MobileParty> besiegers)
    {
        if (lordParty.CurrentSettlement != null && lordParty.CurrentSettlement != place)
            LeaveSettlementAction.ApplyForParty(lordParty);
        _siegeLordParty = lordParty;
        _siegePlace = place;
        _besiegers = besiegers;
        _siegeTime = CampaignTime.Now;
        foreach (MobileParty besieger in besiegers)
        {
            besieger.SetMoveBesiegeSettlement(place, MobileParty.NavigationType.Default);
            besieger.Ai.SetDoNotMakeNewDecisions(true);
            if (place.SiegeEvent is { } siege)
                besieger.BesiegerCamp = siege.BesiegerCamp;
            else
                Campaign.Current.SiegeEventManager.StartSiegeEvent(place, besieger);
        }
        if (lordParty.CurrentSettlement != place)
            EnterSettlementAction.ApplyForParty(lordParty, place);
        lordParty.SetMoveModeHold();
        lordParty.Ai.SetDoNotMakeNewDecisions(true);
        SaSLogger.Debug($"Console siege: {DescribeSiege()}");
    }

    // The besiegers leave as after a lifted siege; OnSiegeEventEnded releases both sides.
    internal void StopSiege()
    {
        _siegePlace?.SiegeEvent?.BesiegerCamp.RemoveAllSiegeParties();
        ReleaseSiege("stopped");
    }

    // ---------- release ----------

    private void HourlyTick()
    {
        if (_attackers != null && (!EnlistRules.IsEnlisted || _attackTime.ElapsedHoursUntilNow > AttackTimeoutHours))
            ReleaseAttackers("the service ended or timed out");
        if (_siegeLordParty != null)
            CheckSiege(_siegeLordParty);
        if (_heldParty == null)
            return;
        if (EnlistRules.LordParty != _heldParty)
            Finish("the service ended");
        else if (_orderTime.ElapsedHoursUntilNow > OrderTimeoutHours)
            Finish("timed out");
        else if (_done)
            Finish("over");
    }

    private void CheckSiege(MobileParty lordParty)
    {
        if (EnlistRules.LordParty != lordParty)
            ReleaseSiege("the service ended");
        else if (_siegeTime.ElapsedHoursUntilNow > OrderTimeoutHours)
            ReleaseSiege("timed out");
        else if (lordParty.MapEvent == null && (_siegePlace?.SiegeEvent == null || lordParty.CurrentSettlement != _siegePlace))
            ReleaseSiege("the lord is out of the siege");
    }

    private void OnSiegeEventEnded(SiegeEvent siege)
    {
        if (_siegeLordParty != null && siege.BesiegedSettlement == _siegePlace)
            ReleaseSiege("siege over");
    }

    private void OnSettlementEntered(MobileParty party, Settlement settlement, Hero hero)
    {
        if (_heldParty != null && !_isRaid && party == _heldParty && settlement == _target)
            Finish("arrived");
    }

    // A battle on the way, the ordered raid, or the sas.battle fight.
    private void OnMapEventEnded(MapEvent mapEvent)
    {
        if (_heldParty == null && _attackers == null)
            return;
        foreach (PartyBase involved in mapEvent.InvolvedParties)
        {
            if (_attackers != null && involved == _attackers.Party)
                ReleaseAttackers("battle over");
            else if (_heldParty != null && involved == _heldParty.Party)
                Finish(_isRaid ? "raid or battle over" : "battle on the way");
        }
    }

    // Destroyed: no AI to give back.
    private void OnPartyRemoved(PartyBase party)
    {
        if (_attackers != null && party == _attackers.Party)
        {
            _attackers = null;
            _attackTime = default;
        }
        if (_siegeLordParty != null)
        {
            if (party == _siegeLordParty.Party)
                ReleaseSiege("the lord's party is gone");
            else if (party.MobileParty is { } mobileParty)
                _besiegers.Remove(mobileParty);
        }
        if (_heldParty != null && party == _heldParty.Party)
        {
            SaSLogger.Debug($"Console order dropped (party removed): {Describe()}");
            Clear();
        }
    }

    private void ReleaseAttackers(string reason)
    {
        if (_attackers == null)
            return;
        _attackers.Ai.SetDoNotMakeNewDecisions(false);
        SaSLogger.Debug($"Console attackers released ({reason}): {DescribeAttack()}");
        _attackers = null;
        _attackTime = default;
    }

    private void ReleaseSiege(string reason)
    {
        if (_siegeLordParty == null)
            return;
        SaSLogger.Debug($"Console siege released ({reason}): {DescribeSiege()}");
        _siegeLordParty.Ai.SetDoNotMakeNewDecisions(false);
        foreach (MobileParty besieger in _besiegers)
            besieger.Ai.SetDoNotMakeNewDecisions(false);
        _siegeLordParty = null;
        _siegePlace = null;
        _besiegers = [];
        _siegeTime = default;
    }

    // The order is over: the AI comes back now, or on a later hour while an SaS event runs (it may hold the party itself, e.g. the deserters).
    private void Finish(string reason)
    {
        _done = true;
        if (_heldParty == null || EnlistmentState.OngoingEvent)
            return;
        _heldParty.Ai.SetDoNotMakeNewDecisions(false);
        SaSLogger.Debug($"Console order released ({reason}): {Describe()}");
        Clear();
    }

    private void Clear()
    {
        _heldParty = null;
        _target = null;
        _isRaid = false;
        _done = false;
        _orderTime = default;
    }
}