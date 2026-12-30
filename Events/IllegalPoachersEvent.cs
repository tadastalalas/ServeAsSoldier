using System;
using Helpers;
using ServeAsSoldier.Compat;
using ServeAsSoldier.Core;
using ServeAsSoldier.Diagnostics;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Conversation;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.GameMenus;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Localization;
using TaleWorlds.ObjectSystem;

namespace ServeAsSoldier.Events;

// SaS-FEATURE: Random event — poachers the lord had warned off are back in a village of his faction that his party enters (IllegalPoachersChance %; no army): the lord rallies his men, then a battle in the village center beside the lord's party against poachers (his healthy troops / EventPoachersPartyDivisor, at most EventPoachersMaxCount), no retreat unless setting:AllowEventBattleSkip; the poachers' party is removed afterwards; a win adds EventRewardWageDays × wage to the kill pay (+ In Best Light: relation with a random village notable) and EventWonLordReputation lord reputation (+ kingdom share), fight left while able → EventRetreatLordReputation | gate: IsEnlisted + IsEventAllowed + setting:IllegalPoachersEnabled
internal class IllegalPoachersEvent : CampaignBehaviorBase
{
    private const string PoachersMenu = "illegal_poachers";
    private const string PoachersPartyId = "poachers_party";
    private const string PoacherTroopId = "poacher";
    private const string VillageCenterId = "village_center";
    // Villages have a single scene level.
    private const int VillageSceneLevel = 1;

    // Not saved: the event runs from the conversation through the battle mission without a save point.
    private Settlement? _eventSettlement;
    private CharacterObject? _poacherTroop;
    private MobileParty? _poacherParty;
    
    // Set when the battle mission is requested, cleared when it starts (OnMissionStarted).
    private bool _missionPending;

    public override void RegisterEvents()
    {
        CampaignEvents.OnSessionLaunchedEvent.AddNonSerializedListener(this, AddMenus);
        CampaignEvents.GameMenuOpened.AddNonSerializedListener(this, OnGameMenuOpened);
        CampaignEvents.OnMissionStartedEvent.AddNonSerializedListener(this, OnMissionStarted);
        if (BanditAmbushEvent.AddNearbyPartyMethod == null)
        {
            SaSLogger.Warn("MapEventSide.AddNearbyPartyToPlayerMapEvent(MobileParty) not found, illegal poachers disabled.");
            return;
        }
        CampaignEvents.SettlementEntered.AddNonSerializedListener(this, OnSettlementEntered);
    }

    public override void SyncData(IDataStore dataStore) { }

    // ---------- trigger (village entered) ----------

        private void OnSettlementEntered(MobileParty party, Settlement settlement, Hero hero)
    {
        if (EnlistRules.Lord is not { PartyBelongedTo: { } lordParty } lord || hero != lord
            || StartError(lord, lordParty, settlement) != null || MBRandom.RandomInt(100) >= SubModule.Settings.IllegalPoachersChance)
            return;
        if (Prepare(settlement) is { } error)
        {
            SaSLogger.Warn($"Illegal poachers: {error} Event skipped.");
            return;
        }
        Start(lord);
    }

    // Everything but the chance roll (shared with sas.event): the setting; a peaceful village of the lord's own faction; his party on its own (no army) with enough healthy men for at least one poacher; the player is fit and an event may start (EnlistRules.IsEventAllowed).
    internal static string? StartError(Hero lord, MobileParty lordParty, Settlement settlement)
    {
        if (!SubModule.Settings.IllegalPoachersEnabled)
            return "IllegalPoachersEnabled is off in Settings.xml.";
        if (BanditAmbushEvent.AddNearbyPartyMethod == null)
            return "MapEventSide.AddNearbyPartyToPlayerMapEvent not found, event off (see the SaS log).";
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
        if (lordParty.Army != null)
            return "The lord's party is in an army.";
        if (PoacherCount(lordParty) <= 0)
            return "The lord's party has too few healthy men for one poacher (EventPoachersPartyDivisor).";
        return null;
    }

    // Looks up the vanilla poacher troop (an overhaul mod may have removed it); nothing changes in the world.
    internal string? Prepare(Settlement village)
    {
        _poacherTroop = MBObjectManager.Instance.GetObject<CharacterObject>(PoacherTroopId);
        if (_poacherTroop == null)
            return $"Troop '{PoacherTroopId}' not found.";
        _eventSettlement = village;
        return null;
    }

    // The lord rallies his men against the poachers.
    internal void Start(Hero lord)
    {
        EnlistmentState.OngoingEvent = true;
        EnlistmentState.Conversation = SaSConversation.IllegalPoachers;
        EnlistmentBehavior.OpenLordConversation(lord, CreateDialog());
    }

    private static int PoacherCount(MobileParty lordParty) =>
        Math.Min(lordParty.MemberRoster.TotalHealthyCount / SubModule.Balance.EventPoachersPartyDivisor, SubModule.Balance.EventPoachersMaxCount);

    private DialogFlow CreateDialog()
    {
        TextObject intro = Texts.MenReadyYourWeaponsI;
        return DialogFlow.CreateDialogFlow("start", EnlistmentBehavior.LordDialogPriority)
            .NpcLine(intro)
            .Condition(() => EnlistmentBehavior.LordConversationOnCondition(intro, SaSConversation.IllegalPoachers))
            .Consequence(EnlistmentBehavior.ClearConversation)
            .PlayerLine(Texts.TimeToTeachThoseBastards, null)
            // The battle starts once the conversation has closed and the map is free (SubModule.ExecuteActionOnMap).
            .Consequence(() => SubModule.ExecuteActionOnMap(StartBattle))
            .CloseDialog();
    }

    // ---------- battle ----------

    // The poachers attack the player's party in the village center; the lord's party joins on the player's side; retreat is blocked (BasicMissionHandlerPatch).
    private void StartBattle()
    {
        if (EnlistRules.LordParty is not { } lordParty || _eventSettlement is not { } village || _poacherTroop is not { } poacher
            || BanditAmbushEvent.AddNearbyPartyMethod is not { } addNearbyParty)
        {
            EnlistmentState.OngoingEvent = false;
            return;
        }
        MobileParty poachers = CreatePoacherParty(lordParty, village, poacher);
        _poacherParty = poachers;
        MobileParty.MainParty.IsActive = true;
        PlayerEncounter.RestartPlayerEncounter(PartyBase.MainParty, poachers.Party, false);
        PlayerEncounter.StartBattle();
        PlayerEncounter.Update();
        EnlistmentState.NoRetreat = true;
        addNearbyParty.Invoke(PlayerEncounter.Battle.DefenderSide, [lordParty]);
        _missionPending = true;
        CampaignMission.OpenBattleMission(village.LocationComplex.GetLocationWithId(VillageCenterId).GetSceneName(VillageSceneLevel), false);
        // Placeholder under the mission; OnGameMenuOpened settles the battle when it re-opens on the map.
        GameMenu.ActivateGameMenu(PoachersMenu);
    }

    // Poachers of the nearest hideout's bandit clan (any bandit clan without one), placed in the event village with their AI off.
    private static MobileParty CreatePoacherParty(MobileParty lordParty, Settlement eventVillage, CharacterObject poacher)
    {
        MobileParty poachers = MobileParty.CreateParty(PoachersPartyId, null);
        Hideout? hideout = BanditAmbushEvent.NearestHideout(lordParty);
        poachers.InitializeMobilePartyAtPosition(new TroopRoster(poachers.Party), new TroopRoster(poachers.Party), new CampaignVec2(eventVillage.Position.ToVec2(), true));
        poachers.Party.SetCustomName(Texts.PoachersParty);
        poachers.MemberRoster.AddToCounts(poacher, PoacherCount(lordParty), false, 0, 0, true, -1);
        poachers.Ai.DisableAi();
        poachers.ActualClan = BanditAmbushEvent.BanditClan(hideout);
        // Entered once, set up: EnterSettlementAction.ApplyForParty fires the settlement-entered events on every call.
        EnterSettlementAction.ApplyForParty(poachers, eventVillage);
        return poachers;
    }

    // ---------- aftermath ----------

    private static void AddMenus(CampaignGameStarter starter) =>
        starter.AddWaitGameMenu(PoachersMenu, "", sas_illegal_poachers_on_init, sas_illegal_poachers_on_condition, null, sas_illegal_poachers_on_tick, GameMenu.MenuAndOptionType.WaitMenuHideProgressAndHoursOption, GameMenu.MenuOverlayType.None, 0f, GameMenu.MenuFlags.None, null);

    // Placeholder menu: no text, no options; left as soon as it opens on the map.
    private static void sas_illegal_poachers_on_init(MenuCallbackArgs args) { }
    private static bool sas_illegal_poachers_on_condition(MenuCallbackArgs args) => true;
    private static void sas_illegal_poachers_on_tick(MenuCallbackArgs args, CampaignTime dt) { }

    // A mod (e.g. Procedural Scenes) may hold OpenBattleMission back for a tick or more; until the mission really starts, the placeholder menu opens on the map and must not settle the battle.
    // The map ticks meanwhile, and EnlistmentBehavior.ShadowLordParty hides the main party and lifts the retreat block again: both set back as StartBattle left them.
    private void OnMissionStarted(IMission mission)
    {
        if (!_missionPending)
            return;
        _missionPending = false;
        MobileParty.MainParty.IsActive = true;
        EnlistmentState.NoRetreat = true;
    }

    // The battle mission has ended and its placeholder menu re-opened on the map: remove the poachers, settle the encounter, back to party_wait.
    private void OnGameMenuOpened(MenuCallbackArgs args)
    {
        if (args.MenuContext.GameMenu.StringId != PoachersMenu || PlayerEncounter.Battle == null || _missionPending
            || Campaign.Current.GameMenuManager.NextLocation != null || GameStateManager.Current.ActiveState is not MapState)
            return;
        EnlistmentState.OngoingEvent = false;
        bool won = PlayerEncounter.Battle.WinningSide == PartyBase.MainParty.Side;
        EnlistmentBehavior.SettleEventBattleReputation(won, true);
        using (ScriptedBattleScope.Enter())
            PlayerEncounter.Finish(true);
        if (won)
        {
            EnlistmentBehavior.AddEventBattleBonus();
            if (_eventSettlement?.Notables is { Count: > 0 } notables)
                EnlistmentBehavior.InBestLightRelation(notables[MBRandom.RandomInt(notables.Count)]);
        }
        SaSApiPublisher.QueueCampEvent(SaSApiPublisher.EventIllegalPoachers, won ? SaSApiPublisher.OutcomeSuccess : SaSApiPublisher.OutcomeFailure,
            won ? Texts.Ids.ApiPoachersWon : Texts.Ids.ApiPoachersLost, _eventSettlement);
        // Destroyed only now, as in the gang events: MapEventEnded listeners read both sides while the battle is finalized. Finalizing may already have removed a defeated party.
        if (_poacherParty is { IsActive: true } poachers)
            DestroyPartyAction.Apply(PartyBase.MainParty, poachers);
        _poacherParty = null;
        GameMenu.ActivateGameMenu(EnlistmentBehavior.PartyWaitMenu);
    }
}