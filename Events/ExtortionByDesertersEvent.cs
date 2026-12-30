using System.Collections.Generic;
using Helpers;
using ServeAsSoldier.Compat;
using ServeAsSoldier.Core;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Conversation;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Party.PartyComponents;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Localization;

namespace ServeAsSoldier.Events;

// SaS-FEATURE: Random event — deserters extort a village of the lord's faction that his party enters (ExtortionByDesertersChance %; no army, PartySizeRatio > EventExtortionMinPartySizeRatio): his party holds there as an ambush while a deserter party of the village culture's troops (EventExtortionStrengthMin–Max × his strength) marches on it from the bound castle/town (removed if it gets no closer for EventExtortionStuckHours, or after EventExtortionMaxHours); once they are beaten EventWonLordReputation lord reputation (+ kingdom share) and a village notable thanks the player (relation with the lord and the player, + In Best Light relation, EventRewardWageDays × wage from the notable's purse) | gate: IsEnlisted + IsEventAllowed + setting:ExtortionByDesertersEnabled
internal class ExtortionByDesertersEvent : CampaignBehaviorBase
{
    private const string DeserterPartyId = "deserters_party";
    private const float SpawnRadius = 1f;
    private const float MinSpawnRadius = 0f;

    // Saved (the deserters march for hours): village of the current or last event, the deserters (null = no event running), the lord's party held in the village, when the ambush was laid.
    private Settlement? _eventSettlement;
    private MobileParty? _deserterParty;
    private MobileParty? _heldLordParty;
    private CampaignTime _ambushStart;
    // Saved: closest the deserters have come to the lord's party (0 = not measured yet) and hours since they last got closer.
    private float _closestDistance;
    private int _stuckHours;

    // Not saved: picked right before the thanks conversation opens.
    private Hero? _notable;

    public override void RegisterEvents()
    {
        CampaignEvents.SettlementEntered.AddNonSerializedListener(this, OnSettlementEntered);
        CampaignEvents.HourlyTickEvent.AddNonSerializedListener(this, HourlyTick);
        CampaignEvents.OnPartyRemovedEvent.AddNonSerializedListener(this, OnPartyRemoved);
    }

    // keys: sas_extortion_deserter_party sas_extortion_event_settlement sas_extortion_held_lord_party sas_extortion_ambush_start sas_extortion_closest_distance sas_extortion_stuck_hours
    public override void SyncData(IDataStore dataStore)
    {
        dataStore.SyncData("sas_extortion_deserter_party", ref _deserterParty);
        dataStore.SyncData("sas_extortion_event_settlement", ref _eventSettlement);
        dataStore.SyncData("sas_extortion_held_lord_party", ref _heldLordParty);
        dataStore.SyncData("sas_extortion_ambush_start", ref _ambushStart);
        dataStore.SyncData("sas_extortion_closest_distance", ref _closestDistance);
        dataStore.SyncData("sas_extortion_stuck_hours", ref _stuckHours);
    }

    // ---------- trigger (village entered) ----------

        private void OnSettlementEntered(MobileParty party, Settlement settlement, Hero hero)
    {
        if (EnlistRules.Lord is not { PartyBelongedTo: { } lordParty } lord || hero != lord
            || StartError(lord, lordParty, settlement) != null || MBRandom.RandomInt(100) >= SubModule.Settings.ExtortionByDesertersChance)
            return;
        Start(lord, settlement);
    }

    // Everything but the chance roll (shared with sas.event): the setting; a peaceful village of the lord's own faction with notables; his party on its own (no army) and near full strength; the player is fit and an event may start (EnlistRules.IsEventAllowed).
    internal static string? StartError(Hero lord, MobileParty lordParty, Settlement settlement)
    {
        if (!SubModule.Settings.ExtortionByDesertersEnabled)
            return "ExtortionByDesertersEnabled is off in Settings.xml.";
        if (!EnlistRules.IsEventAllowed)
            return EnlistRules.EventOnHoldReason;
        if (Hero.MainHero.IsWounded)
            return "You are wounded.";
        if (!settlement.IsVillage)
            return "The lord's party is not in a village.";
        if (settlement.Village.VillageState != Village.VillageStates.Normal)
            return "The village is not in its normal state (e.g. raided).";
        if (settlement.MapFaction != lord.MapFaction)
            return "The village is not of the lord's faction.";
        if (settlement.Notables.Count == 0)
            return "The village has no notables.";
        if (lordParty.Army != null)
            return "The lord's party is in an army.";
        if (lordParty.PartySizeRatio <= SubModule.Balance.EventExtortionMinPartySizeRatio)
            return "The lord's party is not near full strength (EventExtortionMinPartySizeRatio).";
        return null;
    }

    // The lord asks the player to lay the ambush.
    internal void Start(Hero lord, Settlement village)
    {
        _eventSettlement = village;
        EnlistmentState.OngoingEvent = true;
        EnlistmentState.Conversation = SaSConversation.ExtortionByDesertersStart;
        EnlistmentBehavior.OpenLordConversation(lord, CreateStartDialog());
    }

    private DialogFlow CreateStartDialog()
    {
        TextObject intro = Texts.MenWeWillBeStaying;
        return DialogFlow.CreateDialogFlow("start", EnlistmentBehavior.LordDialogPriority)
            .NpcLine(intro)
            .Condition(() => EnlistmentBehavior.LordConversationOnCondition(intro, SaSConversation.ExtortionByDesertersStart))
            .Consequence(LayAmbush)
            .CloseDialog();
    }

    // The lord's party holds in the village with its AI off; the deserters set out for it.
    private void LayAmbush()
    {
        EnlistmentBehavior.ClearConversation();
        if (EnlistRules.LordParty is not { } lordParty || _eventSettlement == null)
        {
            EnlistmentState.OngoingEvent = false;
            return;
        }
        lordParty.SetMoveModeHold();
        lordParty.Ai.SetDoNotMakeNewDecisions(true);
        _heldLordParty = lordParty;
        _ambushStart = CampaignTime.Now;
        _closestDistance = 0f;
        _stuckHours = 0;
        _deserterParty = CreateDeserterParty(lordParty, _eventSettlement);
    }

    // Troops of the village culture's trees, added one by one up to EventExtortionStrengthMin–Max × the lord's party strength; they start at the gate of the village's bound castle/town, are ignored by other parties and make no decisions of their own.
    private static MobileParty CreateDeserterParty(MobileParty lordParty, Settlement village)
    {
        Hideout? hideout = SettlementHelper.FindNearestHideoutToSettlement(village, MobileParty.NavigationType.Default, null);
        CampaignVec2 gate = village.Village.Bound.GatePosition;
        MobileParty deserters = BanditPartyComponent.CreateBanditParty(DeserterPartyId, BanditAmbushEvent.BanditClan(hideout), hideout, false, null, gate);
        deserters.Party.SetCustomName(Texts.DesertersParty);
        List<CharacterObject> troops = EnlistmentBehavior.GetTroopsList(village.Culture);
        deserters.InitializeMobilePartyAroundPosition(new TroopRoster(deserters.Party), new TroopRoster(deserters.Party), gate, SpawnRadius, MinSpawnRadius);
        deserters.IsVisible = true;
        float targetStrength = MBRandom.RandomFloatRanged(SubModule.Balance.EventExtortionStrengthMin, SubModule.Balance.EventExtortionStrengthMax) * lordParty.Party.EstimatedStrength;
        while (deserters.Party.EstimatedStrength < targetStrength)
            deserters.MemberRoster.AddToCounts(troops.GetRandomElement(), 1, false, 0, 0, true, -1);
        // Food for the march: one grain per troop stack.
        deserters.ItemRoster.AddToCounts(DefaultItems.Grain, deserters.MemberRoster.Count);
        deserters.IgnoreByOtherPartiesTill(CampaignTime.Never);
        deserters.SetMoveEngageParty(lordParty, MobileParty.NavigationType.Default);
        deserters.Ai.SetDoNotMakeNewDecisions(true);
        return deserters;
    }

    // ---------- chase (hourly) ----------

    // The deserters make no decisions of their own: re-aim them at the lord's party every hour. Removed (the lord's party moves on) once they have got no closer for EventExtortionStuckHours (e.g. no land path) or after EventExtortionMaxHours; slow marches (winter, snow) keep going.
    private void HourlyTick()
    {
        if (_deserterParty is not { } deserters || EnlistRules.LordParty is not { } lordParty)
            return;
        float distance = deserters.Position.Distance(lordParty.Position);
        if (_closestDistance <= 0f || distance < _closestDistance - SubModule.Balance.EventExtortionProgressDistance)
        {
            _closestDistance = distance;
            _stuckHours = 0;
        }
        else
            _stuckHours++;
        if (_stuckHours < SubModule.Balance.EventExtortionStuckHours && _ambushStart.ElapsedHoursUntilNow < SubModule.Balance.EventExtortionMaxHours)
        {
            deserters.SetMoveEngageParty(lordParty, MobileParty.NavigationType.Default);
            return;
        }
        if (_heldLordParty != null)
            ReleaseParty(_heldLordParty);
        // Ended first, so their removal cannot count as a victory.
        EndEvent();
        DestroyPartyAction.Apply(null, deserters);
    }

    // ---------- outcome (party removed) ----------

    // Every party removed on the map comes through here; acts only while deserters are out.
    private void OnPartyRemoved(PartyBase party)
    {
        if (_deserterParty is not { } deserters)
            return;
        if (EnlistRules.LordParty is not { } lordParty)
        {
            // Service over or the lord lost his party: the deserters become an ordinary bandit party and the held party moves on.
            ReleaseParty(deserters);
            if (_heldLordParty != null)
                ReleaseParty(_heldLordParty);
            EndEvent();
        }
        else if (party == deserters.Party)
        {
            ReleaseParty(lordParty);
            EndEvent();
            EnlistmentBehavior.SettleEventBattleReputation(true, false);
            SaSApiPublisher.QueueCampEvent(SaSApiPublisher.EventDeserterExtortion, SaSApiPublisher.OutcomeSuccess, Texts.Ids.ApiExtortionWon, _eventSettlement);
            ThankForProtection();
        }
        else if (party == lordParty.Party)
        {
            // Ended first, so the deserters' own removal cannot count as a victory.
            EndEvent();
            SaSApiPublisher.QueueCampEvent(SaSApiPublisher.EventDeserterExtortion, SaSApiPublisher.OutcomeFailure, Texts.Ids.ApiExtortionLost, _eventSettlement);
            DestroyPartyAction.Apply(PartyBase.MainParty, deserters);
        }
    }

    // Own AI decisions back on; other parties may engage it again.
    private static void ReleaseParty(MobileParty party)
    {
        party.IgnoreByOtherPartiesTill(CampaignTime.Now);
        party.Ai.SetDoNotMakeNewDecisions(false);
    }

    private void EndEvent()
    {
        _deserterParty = null;
        _heldLordParty = null;
        EnlistmentState.OngoingEvent = false;
    }

    // A notable of the village thanks the player; skipped if none is left.
    private void ThankForProtection()
    {
        if (_eventSettlement?.Notables is not { Count: > 0 } notables)
            return;
        Hero notable = notables.GetRandomElement();
        _notable = notable;
        EnlistmentState.Conversation = SaSConversation.ExtortionByDesertersEnd;
        EnlistmentBehavior.OpenMapConversation(notable.CharacterObject, CreateThanksDialog());
    }

    private DialogFlow CreateThanksDialog() =>
        DialogFlow.CreateDialogFlow("start", EnlistmentBehavior.LordDialogPriority)
            .NpcLine(Texts.ThankYouSoMuchFor)
            .Condition(() => EnlistmentState.Conversation == SaSConversation.ExtortionByDesertersEnd)
            .Consequence(RewardProtection)
            .CloseDialog();

    // Relation of the notable with the lord and with the player (+ the player's In Best Light); EventRewardWageDays × wage from the notable's purse.
    private void RewardProtection()
    {
        EnlistmentBehavior.ClearConversation();
        if (_notable == null || EnlistRules.Lord is not { } lord)
            return;
        ChangeRelationAction.ApplyRelationChangeBetweenHeroes(_notable, lord, SubModule.Balance.EventExtortionNotableLordRelation, true);
        ChangeRelationAction.ApplyPlayerRelation(_notable, SubModule.Balance.EventExtortionPlayerRelation, true, true);
        EnlistmentBehavior.InBestLightRelation(_notable);
        EnlistmentBehavior.TryPay(_notable, EnlistmentBehavior.EventReward());
    }
}