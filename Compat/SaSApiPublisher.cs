using System;
using System.Collections.Generic;
using ServeAsSoldier.Core;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Localization;

namespace ServeAsSoldier.Compat;

// Feeds SaSPublicApi: builds the snapshot, detects state changes each application tick (lord, rank, duty, reserve, term, host party) and dispatches them with the queued
// camp-event outcomes once no conversation is running, so listeners see the finished state. Ids are the public contract (docs\PublicApi.md): never rename.
internal static class SaSApiPublisher
{
    // ---------- ids (public contract) ----------

    internal const string EventEnlisted = "enlisted";
    internal const string EventServiceEnded = "service_ended";
    internal const string EventLordChanged = "lord_changed";
    internal const string EventPromoted = "promoted";
    internal const string EventDemoted = "demoted";
    internal const string EventDutyChanged = "duty_changed";
    internal const string EventBanditAmbush = "bandit_ambush";
    internal const string EventIllegalPoachers = "illegal_poachers";
    internal const string EventDeserterExtortion = "deserter_extortion";
    internal const string EventRivalGang = "rival_gang";
    internal const string EventTownRobbery = "town_robbery";
    internal const string EventTrainRecruits = "train_recruits";
    internal const string EventAbandonedOrphan = "abandoned_orphan";

    internal const string OutcomeSuccess = "success";
    internal const string OutcomeFailure = "failure";
    internal const string OutcomeDeclined = "declined";
    internal const string OutcomeAccepted = "accepted";
    internal const string OutcomeDefected = "defected";

    // Service-ending reasons (outcome of service_ended).
    internal const string EndRetired = "retired";
    internal const string EndDeserted = "deserted";
    internal const string EndJailedForDesertion = "jailed_for_desertion";
    internal const string EndReleased = "released";
    internal const string EndVassalage = "vassalage";
    internal const string EndLeftForVassalage = "left_for_vassalage";
    internal const string EndLordDied = "lord_died";
    internal const string EndLordCaptured = "lord_captured";
    internal const string EndPlayerCaptured = "player_captured";
    internal const string EndLordLeftKingdom = "lord_left_kingdom";
    internal const string EndLordLostParty = "lord_lost_party";
    internal const string EndOther = "ended";

    private static readonly string[] _rankIds = ["private", "soldier", "corporal", "sergeant", "veteran", "captain", "champion"];

    // ---------- state ----------

    private readonly struct QueuedEvent(string eventId, string outcomeId, string summary, IReadOnlyList<Hero> heroes)
    {
        internal readonly string EventId = eventId;
        internal readonly string OutcomeId = outcomeId;
        internal readonly string Summary = summary;
        internal readonly IReadOnlyList<Hero> Heroes = heroes;
    }

    // Between OnGameInitializationFinished and OnGameEnd / the next OnGameStart.
    private static bool _ready;
    // Last published state.
    private static Hero? _lord;
    private static int _tier;
    private static Duty _duty;
    private static bool _inReserve;
    private static bool _termServed;
    private static bool _insideHostParty;
    private static CampaignTime _enlistedSince;
    // Why the service / the lord changed, noted by the code that changed it; read on the next dispatch.
    private static string? _pendingEndReason;
    private static string? _pendingLordChangeReason;
    private static bool _stateChangedPending;
    // Double-buffered: listeners may cause new events, raised on a later tick.
    private static List<QueuedEvent> _queued = [];
    private static List<QueuedEvent> _dispatching = [];

    internal static bool IsCampaignReady => _ready && Campaign.Current != null;

    // ---------- lifecycle (SubModule) ----------

    // OnGameStart / OnGameEnd: no campaign state to publish until OnGameInitializationFinished.
    internal static void Stop()
    {
        _ready = false;
        _lord = null;
        _pendingEndReason = _pendingLordChangeReason = null;
        _stateChangedPending = false;
        _queued.Clear();
    }

    // OnGameInitializationFinished: the loaded (or new) state is the baseline, raised once as StateChanged so listeners rebuild.
    internal static void Start()
    {
        Stop();
        CaptureBaseline();
        _ready = true;
        _stateChangedPending = true;
    }

    // ---------- notes from the code that changes the state ----------

    // EnlistmentBehavior.LeaveLordPartyAction: why the service is ending.
    internal static void NoteServiceEnding(string reason) => _pendingEndReason = reason;

    // The lord changes without the service ending (defecting in battle).
    internal static void NoteLordChange(string reason) => _pendingLordChangeReason = reason;

    // ---------- camp events ----------

    // Summary sentence with {PLAYER}, {LORD} and {SETTLEMENT} set; the caller sets any other variable.
    internal static TextObject Summary(string textId, Settlement? settlement = null)
    {
        TextObject text = new(textId);
        text.SetTextVariable("PLAYER", Hero.MainHero.Name);
        if (EnlistRules.Lord is { } lord)
            text.SetTextVariable("LORD", lord.Name);
        if (settlement != null)
            text.SetTextVariable("SETTLEMENT", settlement.Name);
        return text;
    }

    // Heroes: the current lord first, then the given ones (nulls and repeats skipped).
    internal static void QueueEvent(string eventId, string outcomeId, TextObject summary, params Hero?[] involved)
    {
        if (!_ready)
            return;
        List<Hero> heroes = [];
        AddHero(heroes, EnlistRules.Lord);
        for (int i = 0; i < involved.Length; i++)
            AddHero(heroes, involved[i]);
        _queued.Add(new QueuedEvent(eventId, outcomeId, summary.ToString(), heroes));
    }

    private static void AddHero(List<Hero> heroes, Hero? hero)
    {
        if (hero != null && !heroes.Contains(hero))
            heroes.Add(hero);
    }

    // Camp-event outcome: summary textId with {PLAYER}, {LORD}, {SETTLEMENT} and, when given, {HERO} / {RIVAL}; heroes = lord, hero, rival.
    internal static void QueueCampEvent(string eventId, string outcomeId, string textId, Settlement? settlement, Hero? hero = null, Hero? rival = null)
    {
        if (!_ready)
            return;
        TextObject summary = Summary(textId, settlement);
        if (hero != null)
            summary.SetTextVariable("HERO", hero.Name);
        if (rival != null)
            summary.SetTextVariable("RIVAL", rival.Name);
        QueueEvent(eventId, outcomeId, summary, hero, rival);
    }

    // ---------- dispatch (SubModule.OnApplicationTick; every frame: no LINQ, no allocation unless something changed) ----------

    internal static void Tick()
    {
        if (!_ready || Campaign.Current is not { } campaign || campaign.ConversationManager?.IsConversationInProgress == true)
            return;
        DetectChanges();
        _pendingEndReason = _pendingLordChangeReason = null;
        if (_queued.Count > 0)
        {
            (_dispatching, _queued) = (_queued, _dispatching);
            for (int i = 0; i < _dispatching.Count; i++)
            {
                QueuedEvent e = _dispatching[i];
                SaSPublicApi.RaiseServiceEvent(e.EventId, e.OutcomeId, e.Summary, e.Heroes);
            }
            _dispatching.Clear();
        }
        if (_stateChangedPending)
        {
            _stateChangedPending = false;
            SaSPublicApi.RaiseStateChanged();
        }
    }

    private static void DetectChanges()
    {
        Hero? lord = EnlistRules.Lord;
        int tier = EnlistmentState.Tier;
        Duty duty = EnlistmentState.Duty;
        if (lord == _lord && tier == _tier && duty == _duty && EnlistmentState.WaitingInReserve == _inReserve
            && EnlistRules.IsTermServed == _termServed && IsInsideHostParty == _insideHostParty)
            return;

        if (lord != _lord)
        {
            if (_lord != null && lord != null && _pendingEndReason == null && _pendingLordChangeReason != null)
                QueueLordChanged(_lord, lord, _pendingLordChangeReason);
            else
            {
                if (_lord != null)
                    QueueServiceEnded(_lord, _tier, _enlistedSince, _pendingEndReason ?? EndOther);
                if (lord != null)
                    QueueCareerEvent(EventEnlisted, "", Texts.Ids.ApiEnlisted, lord, tier);
            }
        }
        else if (lord != null)
        {
            if (tier != _tier)
                QueueCareerEvent(tier > _tier ? EventPromoted : EventDemoted, "", tier > _tier ? Texts.Ids.ApiPromoted : Texts.Ids.ApiDemoted, lord, tier);
            if (duty != _duty)
                QueueCareerEvent(EventDutyChanged, DutyId(duty), Texts.Ids.ApiDutyChanged, lord, tier);
        }
        CaptureBaseline();
        _stateChangedPending = true;
    }

    private static bool IsInsideHostParty => EnlistRules.IsEnlisted && !EnlistRules.IsOutOnMap;

    private static void CaptureBaseline()
    {
        _lord = EnlistRules.Lord;
        _tier = EnlistmentState.Tier;
        _duty = EnlistmentState.Duty;
        _inReserve = EnlistmentState.WaitingInReserve;
        _termServed = EnlistRules.IsTermServed;
        _insideHostParty = IsInsideHostParty;
        _enlistedSince = EnlistmentState.EnlistTime;
    }

    private static TextObject CareerSummary(string textId, Hero lord)
    {
        TextObject text = new(textId);
        text.SetTextVariable("PLAYER", Hero.MainHero.Name);
        text.SetTextVariable("LORD", lord.Name);
        return text;
    }

    // enlisted / promoted / demoted (outcome ""), duty_changed (outcome = the new duty id).
    private static void QueueCareerEvent(string eventId, string outcomeId, string textId, Hero lord, int tier)
    {
        TextObject text = CareerSummary(textId, lord);
        text.SetTextVariable("RANK", EnlistmentBehavior.RankName(tier));
        _queued.Add(new QueuedEvent(eventId, outcomeId, text.ToString(), [lord]));
    }

    private static void QueueLordChanged(Hero oldLord, Hero newLord, string reason)
    {
        TextObject text = CareerSummary(Texts.Ids.ApiDefected, newLord);
        text.SetTextVariable("OLD_LORD", oldLord.Name);
        _queued.Add(new QueuedEvent(EventLordChanged, reason, text.ToString(), [newLord, oldLord]));
    }

    private static void QueueServiceEnded(Hero lord, int tier, CampaignTime since, string reason)
    {
        TextObject text = CareerSummary(EndingTextId(reason), lord);
        text.SetTextVariable("RANK", EnlistmentBehavior.RankName(tier));
        text.SetTextVariable("DAYS", since == CampaignTime.Zero ? 0 : (int)since.ElapsedDaysUntilNow);
        if (lord.MapFaction is { } faction)
            text.SetTextVariable("FACTION", faction.Name);
        _queued.Add(new QueuedEvent(EventServiceEnded, reason, text.ToString(), [lord]));
    }

    private static string EndingTextId(string reason) => reason switch
    {
        EndRetired => Texts.Ids.ApiEndRetired,
        EndDeserted => Texts.Ids.ApiEndDeserted,
        EndJailedForDesertion => Texts.Ids.ApiEndJailedForDesertion,
        EndReleased => Texts.Ids.ApiEndReleased,
        EndVassalage => Texts.Ids.ApiEndVassalage,
        EndLeftForVassalage => Texts.Ids.ApiEndLeftForVassalage,
        EndLordDied => Texts.Ids.ApiEndLordDied,
        EndLordCaptured => Texts.Ids.ApiEndLordCaptured,
        EndPlayerCaptured => Texts.Ids.ApiEndPlayerCaptured,
        EndLordLeftKingdom => Texts.Ids.ApiEndLordLeftKingdom,
        _ => Texts.Ids.ApiEndOther,
    };

    // ---------- snapshot ----------

    internal static SaSServiceSnapshot? CreateSnapshot()
    {
        if (EnlistRules.Lord is not { } lord)
            return null;
        int tier = EnlistmentState.Tier;
        int maxTier = EnlistRules.MaxTier;
        int[] xpTable = EnlistmentState.NextLevelXp;
        CampaignTime termEnd = EnlistmentState.TermEndTime;
        return new SaSServiceSnapshot
        {
            Lord = lord,
            HostParty = lord.PartyBelongedTo,
            Faction = lord.MapFaction,
            IsPlayerInsideHostParty = IsInsideHostParty,
            EnlistedSince = EnlistmentState.EnlistTime,
            DaysServed = (int)EnlistmentState.EnlistTime.ElapsedDaysUntilNow,
            Rank = tier,
            MaxRank = maxTier,
            OfficerRank = EnlistRules.OfficerTier,
            IsOfficer = EnlistRules.IsOfficer,
            RankId = RankId(tier),
            RankName = EnlistmentBehavior.RankName(tier),
            Xp = EnlistmentState.Xp,
            XpForNextRank = tier < maxTier && tier >= 0 && tier < xpTable.Length ? xpTable[tier] : 0,
            RankStartXp = tier >= 1 && tier <= xpTable.Length ? EnlistmentBehavior.TierStartXp(tier) : 0,
            DailyWage = EnlistmentState.DailyWage + EnlistmentBehavior.WageRaise(),
            DutyId = DutyId(EnlistmentState.Duty),
            DutyDescription = EnlistmentBehavior.DutyText(EnlistmentState.Duty),
            IsInReserve = EnlistmentState.WaitingInReserve,
            IsEventRunning = EnlistRules.IsEventRunning,
            IsTermServed = EnlistRules.IsTermServed,
            TermDaysLeft = termEnd == CampaignTime.Zero || termEnd.IsPast ? 0 : (int)Math.Ceiling(termEnd.RemainingDaysFromNow),
        };
    }

    private static string RankId(int tier) => _rankIds[tier < 1 ? 0 : tier > _rankIds.Length ? _rankIds.Length - 1 : tier - 1];

    internal static string DutyId(Duty duty) => duty switch
    {
        Duty.GruntWork => "grunt_work",
        Duty.GuardDuty => "guard_duty",
        Duty.Cook => "cook",
        Duty.Surgeon => "surgeon",
        Duty.Engineer => "engineer",
        Duty.Quartermaster => "quartermaster",
        Duty.Scout => "scout",
        Duty.Sergeant => "sergeant",
        Duty.Strategist => "strategist",
        Duty.Artisan => "artisan",
        Duty.SpecialProvisioner => "special_provisioner",
        Duty.Diplomat => "diplomat",
        Duty.Suttler => "suttler",
        Duty.FirstMate => "first_mate",
        Duty.Navigator => "navigator",
        _ => "none",
    };
}
