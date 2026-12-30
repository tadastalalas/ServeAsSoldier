using System.Reflection;
using HarmonyLib;
using Helpers;
using ServeAsSoldier.Compat;
using ServeAsSoldier.Core;
using ServeAsSoldier.Diagnostics;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.GameMenus;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.CampaignSystem.Map;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Party.PartyComponents;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Engine;
using TaleWorlds.Localization;
using TaleWorlds.ObjectSystem;

namespace ServeAsSoldier.Events;

// SaS-FEATURE: Random event — bandits of the nearest hideout's clan ambush the lord's party on the march (1-in-BanditAmbushChance per hour; on land, out of battles, settlements and armies): horn alarm, a soldier's warning, then the bandits attack the lord's party and the player fights in his ranks (his formation; order of battle from officer tier), no retreat unless setting:AllowEventBattleSkip; won → EventWonLordReputation lord reputation (+ kingdom share), fight left while able → EventRetreatLordReputation | gate: IsEnlisted + IsEventAllowed + setting:BanditAmbushEnabled
internal class BanditAmbushEvent : CampaignBehaviorBase
{
    private const string AmbushMenu = "bandit_ambush";
    private const string AmbushPartyId = "bandit_ambush_party";
    private const string RansackerId = "mounted_ransacker";
    private const string PillagerId = "mounted_pillager";
    private const string LooterId = "looter";
    private const string AlarmHornSound = "event:/ui/mission/horns/attack";
    private const int AlarmHornCount = 3;
    private const float SpawnRadius = 1f;
    private const float MinSpawnRadius = 0.5f;

    // Non-public vanilla method that pulls a party into the player's MapEvent; looked up with its signature so a game change disables the events instead of throwing. Used by IllegalPoachersEvent (the ambush joins the lord's side instead).
    // 1.5.7: internal, MobileParty parameter; it also records the party and fires OnNearbyPartyAddedToPlayerMapEvent, so there is no public equivalent.
    internal static readonly MethodInfo? AddNearbyPartyMethod = AccessTools.Method(typeof(MapEventSide), "AddNearbyPartyToPlayerMapEvent", [typeof(MobileParty)]);

    // Hideout of the pending ambush: set when it triggers, read when the battle starts.
    private Hideout? _hideout;
    
    // Set when the battle mission is requested, cleared when it starts (OnMissionStarted).
    private bool _missionPending;

    public override void RegisterEvents()
    {
        CampaignEvents.OnSessionLaunchedEvent.AddNonSerializedListener(this, AddMenus);
        CampaignEvents.GameMenuOpened.AddNonSerializedListener(this, OnGameMenuOpened);
        CampaignEvents.OnMissionStartedEvent.AddNonSerializedListener(this, OnMissionStarted);
        CampaignEvents.HourlyTickEvent.AddNonSerializedListener(this, HourlyTick);
    }

    public override void SyncData(IDataStore dataStore) { }

    // ---------- trigger (hourly) ----------

        private void HourlyTick()
    {
        if (EnlistRules.LordParty is not { } lordParty || StartError(lordParty) != null
            || MBRandom.RandomInt(SubModule.Settings.BanditAmbushChance) != 0)
            return;
        if (Prepare() == null)
            Start(lordParty);
    }

    // Everything but the chance roll (shared with sas.event; constant reasons, nothing allocated on the hourly path): the setting; on the march — out of armies, settlements and off the sea — with enough healthy men; the player is fit and an event may start (EnlistRules.IsEventAllowed).
    internal static string? StartError(MobileParty lordParty)
    {
        if (!SubModule.Settings.BanditAmbushEnabled)
            return "BanditAmbushEnabled is off in Settings.xml.";
        if (!EnlistRules.IsEventAllowed)
            return EnlistRules.EventOnHoldReason;
        if (Hero.MainHero.IsWounded)
            return "You are wounded.";
        if (lordParty.Army != null)
            return "The lord's party is in an army.";
        if (lordParty.CurrentSettlement != null)
            return "The lord's party is in a settlement.";
        if (lordParty.IsCurrentlyAtSea)
            return "The lord's party is at sea.";
        if (lordParty.MemberRoster.TotalHealthyCount <= SubModule.Balance.EventAmbushMinHealthyTroops)
            return "The lord's party has too few healthy men (EventAmbushMinHealthyTroops).";
        return null;
    }

    // The bandits come from the nearest hideout; none only on a map without hideouts. Nothing changes in the world.
    internal string? Prepare()
    {
        _hideout = EnlistRules.LordParty is { } lordParty ? NearestHideout(lordParty) : null;
        return _hideout == null ? "No hideout on the map." : null;
    }

    // Nearest hideout to the lord's party by land (searched from the lord: the hidden main party is no valid start); else the nearest in a straight line.
    // Shared with IllegalPoachersEvent and the sas.battle / sas.bring commands.
    internal static Hideout? NearestHideout(MobileParty lordParty)
    {
        if (SettlementHelper.FindNearestHideoutToMobileParty(lordParty, MobileParty.NavigationType.Default, null) is { } byLand)
            return byLand;
        Hideout? nearest = null;
        float best = float.MaxValue;
        for (int i = 0; i < Settlement.All.Count; i++)
        {
            Settlement settlement = Settlement.All[i];
            if (!settlement.IsHideout || settlement.Hideout is not { } hideout)
                continue;
            float distance = settlement.Position.ToVec2().DistanceSquared(lordParty.Position.ToVec2());
            if (distance < best)
            {
                best = distance;
                nearest = hideout;
            }
        }
        return nearest;
    }

    // Horn alarm; a random soldier of the lord's party raises it.
    internal void Start(MobileParty lordParty)
    {
        EnlistmentState.OngoingEvent = true;
        EnlistmentState.Conversation = SaSConversation.BanditAmbush;
        SoundAlarm();
        EnlistmentBehavior.OpenMapConversation(lordParty.MemberRoster.GetTroopRoster().GetRandomElement().Character, CreateDialog());
    }

    private static void SoundAlarm()
    {
        int horn = SoundEvent.GetEventIdFromString(AlarmHornSound);
        for (int i = 0; i < AlarmHornCount; i++)
            SoundEvent.PlaySound2D(horn);
    }

    private DialogFlow CreateDialog() =>
        DialogFlow.CreateDialogFlow("start", EnlistmentBehavior.LordDialogPriority)
            .NpcLine(Texts.SoundTheAlarmWeAre)
            .Condition(() => EnlistmentState.Conversation == SaSConversation.BanditAmbush)
            .Consequence(EnlistmentBehavior.ClearConversation)
            .PlayerLine(Texts.WhereDidTheyComeFrom, null)
            // The battle starts once the conversation has closed and the map is free (SubModule.ExecuteActionOnMap).
            .Consequence(() => SubModule.ExecuteActionOnMap(StartBattle))
            .CloseDialog();

    // ---------- battle ----------

    // The bandits attack the lord's party and the player joins his side as in any of his battles, so vanilla deploys him as one of the lord's men
    // (his formation; order of battle from officer tier) instead of as the side's leader. Retreat is blocked (BasicMissionHandlerPatch).
    private void StartBattle()
    {
        if (EnlistRules.LordParty is not { } lordParty || _hideout == null)
        {
            EnlistmentState.OngoingEvent = false;
            return;
        }
        MobileParty bandits = CreateAmbushParty(lordParty, _hideout);
        StartBattleAction.Apply(bandits.Party, lordParty.Party);
        // Join failed: the lord fights on and EnlistmentBehavior.Tick brings the player in as in any of his battles.
        if (!EnlistmentBehavior.TryJoinLordArmyAndSide(lordParty))
        {
            EnlistmentState.OngoingEvent = false;
            return;
        }
        EnlistmentState.NoRetreat = true;
        CampaignVec2 position = MobileParty.MainParty.Position;
        MapPatchData mapPatch = Campaign.Current.MapSceneWrapper.GetMapPatchAtPosition(in position);
        _missionPending = true;
        CampaignMission.OpenBattleMission(Campaign.Current.Models.SceneModel.GetBattleSceneForMapPatch(mapPatch, PlayerEncounter.IsNavalEncounter()), false);
        // Placeholder under the mission; OnGameMenuOpened settles the battle when it re-opens on the map.
        GameMenu.ActivateGameMenu(AmbushMenu);
    }

    // Mounted ransackers, mounted pillagers and looters sized by the lord's healthy troops (Balance.EventAmbush*Factor) × scale (the ambush: 1; sas.battle / sas.bring), spawned around the lord.
    internal static MobileParty CreateAmbushParty(MobileParty lordParty, Hideout hideout, float scale = 1f)
    {
        MobileParty bandits = BanditPartyComponent.CreateBanditParty(AmbushPartyId, BanditClan(hideout), hideout, false, null, hideout.Settlement.Position);
        bandits.InitializeMobilePartyAroundPosition(new TroopRoster(bandits.Party), new TroopRoster(bandits.Party), lordParty.Position, SpawnRadius, MinSpawnRadius);
        bandits.Party.SetCustomName(Texts.BanditAmbushParty);
        int healthy = lordParty.MemberRoster.TotalHealthyCount;
        AddBandits(bandits, RansackerId, healthy * SubModule.Balance.EventAmbushRansackerFactor * scale);
        AddBandits(bandits, PillagerId, healthy * SubModule.Balance.EventAmbushPillagerFactor * scale);
        AddBandits(bandits, LooterId, healthy * SubModule.Balance.EventAmbushLooterFactor * scale);
        return bandits;
    }

    // The bandit faction of the hideout's culture, else (or without a hideout) any bandit clan. Also used by ExtortionByDesertersEvent.
    internal static Clan BanditClan(Hideout? hideout)
    {
        if (hideout?.Settlement.Culture is { } culture)
        {
            foreach (Clan clan in Clan.BanditFactions)
            {
                if (clan.Culture == culture)
                    return clan;
            }
        }
        return Clan.All.GetRandomElementWithPredicate(candidate => candidate.IsBanditFaction);
    }

    private static void AddBandits(MobileParty bandits, string troopId, float count)
    {
        if (MBObjectManager.Instance.GetObject<CharacterObject>(troopId) is not { } troop)
        {
            SaSLogger.Warn($"Bandit ambush: troop '{troopId}' not found, skipped.");
            return;
        }
        bandits.MemberRoster.AddToCounts(troop, (int)count, false, 0, 0, true, -1);
    }

    // ---------- aftermath ----------

    private static void AddMenus(CampaignGameStarter starter) =>
        starter.AddWaitGameMenu(AmbushMenu, "", sas_bandit_ambush_on_init, sas_bandit_ambush_on_condition, null, sas_bandit_ambush_on_tick, GameMenu.MenuAndOptionType.WaitMenuHideProgressAndHoursOption, GameMenu.MenuOverlayType.None, 0f, GameMenu.MenuFlags.None, null);

    // Placeholder menu: no text, no options; left as soon as it opens on the map.
    private static void sas_bandit_ambush_on_init(MenuCallbackArgs args) { }
    private static bool sas_bandit_ambush_on_condition(MenuCallbackArgs args) => true;
    private static void sas_bandit_ambush_on_tick(MenuCallbackArgs args, CampaignTime dt) { }

    // A mod (e.g. Procedural Scenes) may hold OpenBattleMission back for a tick or more; until the mission really starts, the placeholder menu opens on the map and must not settle the battle.
    // TODO-SaS: while the mission is held back, ShadowLordParty clears MainParty.IsActive and NoRetreat; set both back here as IllegalPoachersEvent.OnMissionStarted does.
    private void OnMissionStarted(IMission mission) => _missionPending = false;

    // The battle mission has ended and its placeholder menu re-opened on the map: settle the encounter, back to party_wait.
    private void OnGameMenuOpened(MenuCallbackArgs args)
    {
        if (args.MenuContext.GameMenu.StringId != AmbushMenu || PlayerEncounter.Battle == null || _missionPending
            || Campaign.Current.GameMenuManager.NextLocation != null || GameStateManager.Current.ActiveState is not MapState)
            return;
        EnlistmentState.OngoingEvent = false;
        bool won = PlayerEncounter.Battle.WinningSide == PartyBase.MainParty.Side;
        EnlistmentBehavior.SettleEventBattleReputation(won, true);
        using (ScriptedBattleScope.Enter())
            PlayerEncounter.Finish(true);
        SaSApiPublisher.QueueCampEvent(SaSApiPublisher.EventBanditAmbush, won ? SaSApiPublisher.OutcomeSuccess : SaSApiPublisher.OutcomeFailure,
            won ? Texts.Ids.ApiBanditAmbushWon : Texts.Ids.ApiBanditAmbushLost, null);
        GameMenu.ActivateGameMenu(EnlistmentBehavior.PartyWaitMenu);
    }
}