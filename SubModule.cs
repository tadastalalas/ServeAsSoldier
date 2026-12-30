using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Xml.Serialization;
using HarmonyLib;
using ServeAsSoldier.Behaviors;
using ServeAsSoldier.Compat;
using ServeAsSoldier.Core;
using ServeAsSoldier.Data;
using ServeAsSoldier.Diagnostics;
using ServeAsSoldier.Events;
using ServeAsSoldier.Missions;
using ServeAsSoldier.Models;
using ServeAsSoldier.Patches;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;

namespace ServeAsSoldier;

public class SubModule : MBSubModuleBase
{
    public static Settings Settings { get; private set; }
    public static Balance Balance { get; private set; }
    public static List<Recruit> AdditionalTroops { get; private set; }
    public static EnlistmentBehavior Enlistment { get; private set; }

    // Double-buffered so actions queued while running are executed next tick, not in the same loop.
    private static List<Action> _pendingActions = [];
    private static List<Action> _runningActions = [];
    // ExecuteActionOnMap: held until IsMapFree, then run in queue order.
    private static List<Action> _pendingMapActions = [];
    private static List<Action> _runningMapActions = [];
    private static bool _harmonyApplied;

    public static void ExecuteActionOnNextTick(Action action)
    {
        if (action != null)
            _pendingActions.Add(action);
    }

    // As ExecuteActionOnNextTick, but held until IsMapFree: for work that opens a mission or a conversation right after a conversation or a mission.
    // An in-scene conversation mod (Artem's Nostalgic Conversations) runs a map talk as a mission that ends a few frames after the talk, and so does every SaS talk
    // at sea (EnlistmentBehavior.OpenConversation); a mission pushed on top of it
    // clears Mission.Current when it ends (Mission.OnMissionStateFinalize), and the talk mission then resumes and crashes (MissionScreen.BeforeMissionTick → Mission.Current.OnRenderingStarted).
    // Without such a mod the map is free on the next tick, so this runs exactly when ExecuteActionOnNextTick would.
    internal static void ExecuteActionOnMap(Action action)
    {
        if (action != null)
            _pendingMapActions.Add(action);
    }

    // Campaign map on top, no mission alive, no conversation running.
    internal static bool IsMapFree =>
        Mission.Current == null && GameStateManager.Current?.ActiveState is MapState && Campaign.Current?.ConversationManager?.IsConversationInProgress == false;

    protected override void OnSubModuleLoad()
    {
        base.OnSubModuleLoad();
        LoadSettings();
        LoadBalance();
        LoadRecruits();
    }

    protected override void OnGameStart(Game game, IGameStarter gameStarterObject)
    {
        base.OnGameStart(game, gameStarterObject);
        if (game.GameType is not Campaign || gameStarterObject is not CampaignGameStarter starter)
            return;
        
        // Statics outlive the previous campaign of this session; a loaded save restores its synced fields later in SyncData.
        EnlistmentState.ResetCampaign();
        SaSApiPublisher.Stop();

        Enlistment = new EnlistmentBehavior();
        starter.AddBehavior(Enlistment);
        starter.AddBehavior(new SaSConversationsBehavior());
        starter.AddBehavior(new ServeAsSoldierPerks());
        starter.AddBehavior(new StartingOptions());
        starter.AddBehavior(new TownRobberEvent());
        starter.AddBehavior(new AbandonedOrphanEvent());
        starter.AddBehavior(new ExtortionByDesertersEvent());
        starter.AddBehavior(new IllegalPoachersEvent());
        starter.AddBehavior(new BanditAmbushEvent());
        starter.AddBehavior(new RivalGangEvent());
        starter.AddBehavior(new TrainTroopsEvent());
        starter.AddBehavior(new ConsoleOrdersBehavior());
        starter.AddBehavior(new OwnTroopsTrainingBehavior());
        // Wrappers over the active models (Default or War Sails): concrete types, so AddModel<T> sets BaseModel.
        starter.AddModel(new SaSPartyHealingModel());
        starter.AddModel(new SaSClanFinanceModel());
        starter.AddModel(new SaSEncounterModel());
        starter.AddModel(new SaSPartyWageModel());
        starter.AddModel(new SaSSettlementAccessModel());
    }

    public override void OnGameInitializationFinished(Game game)
    {
        base.OnGameInitializationFinished(game);
        LoadSettings();
        LoadBalance();
        LoadRecruits();
        if (game.GameType is Campaign)
        {
            EnlistmentBehavior.LoadXpTable();
            // Loaded (or new) state is final here: the public API publishes from now on.
            SaSApiPublisher.Start();
            // Campaign.OnInitialize builds Campaign.Current.Models before this call: logs a SaS model another mod dropped.
            SaSModelCheck.Run();
        }
        ApplyHarmonyPatches();
    }

    public override void OnMissionBehaviorInitialize(Mission mission)
    {
        base.OnMissionBehaviorInitialize(mission);
        mission.AddMissionBehavior(new SoldierMission());
    }

    // Queued work belongs to the game that queued it: a map action would wait through the main menu and run in the next loaded game, a next-tick action would run without a campaign.
    public override void OnGameEnd(Game game)
    {
        base.OnGameEnd(game);
        _pendingActions.Clear();
        _pendingMapActions.Clear();
        PerkMessages.Clear();
        ArmyOverlaySync.Reset();
        SaSApiPublisher.Stop();
    }

    protected override void OnApplicationTick(float dt)
    {
        base.OnApplicationTick(dt);
        RunPendingActions();
        RunMapActions();
        ArmyOverlaySync.Tick();
        SaSApiPublisher.Tick();
    }

    private static void RunPendingActions()
    {
        if (_pendingActions.Count == 0)
            return;

        (_runningActions, _pendingActions) = (_pendingActions, _runningActions);
        for (int i = 0; i < _runningActions.Count; i++)
            _runningActions[i]();
        _runningActions.Clear();
    }

    // Checked before each action: one that opens a mission or a conversation takes the map, and the rest wait, ahead of anything queued meanwhile.
    private static void RunMapActions()
    {
        if (_pendingMapActions.Count == 0 || !IsMapFree)
            return;

        (_runningMapActions, _pendingMapActions) = (_pendingMapActions, _runningMapActions);
        int next = 0;
        while (next < _runningMapActions.Count && IsMapFree)
            _runningMapActions[next++]();
        if (next < _runningMapActions.Count)
            _pendingMapActions.InsertRange(0, _runningMapActions.GetRange(next, _runningMapActions.Count - next));
        _runningMapActions.Clear();
    }
    
    private static void ApplyHarmonyPatches()
    {
        if (_harmonyApplied)
            return;
        _harmonyApplied = true;

        string dll = Assembly.GetExecutingAssembly().Location;
        SaSLogger.Debug($"ServeAsSoldier loaded from {dll} built {File.GetLastWriteTime(dll):yyyy-MM-dd HH:mm:ss}");

        Harmony harmony = new(ModInfo.HarmonyId);
        // Assembly passed explicitly: the no-argument PatchAll() takes it from the call stack.
        harmony.PatchAll(typeof(SubModule).Assembly);
        FourberieCompat.TryApply(harmony);
        BetterTimeCompat.TryApply(harmony);
        ReinforcementSystemCompat.TryApply(harmony);
        ArtemsConversationCompat.TryApply(harmony);
        NavalDLCShipDeploymentModelPatch.TryApply(harmony);
        RaftStateCampaignBehaviorPatch.TryApply(harmony);
        ShipControllerMachinePatch.TryApply(harmony);
        MissionShipPatch.TryApply(harmony);
        NavalAgentsLogicPatch.TryApply(harmony);
        NavalMapInfoVMPatch.TryApply(harmony);
        BellumCivileCompat.TryInit();
    }

    private static void LoadSettings() => Settings = Deserialize<Settings>(ModInfo.SettingsFileName);
    
    private static void LoadBalance() => Balance = Deserialize<Balance>(ModInfo.BalanceFileName);

    private static void LoadRecruits() => AdditionalTroops = Deserialize<List<Recruit>>(ModInfo.RecruitsFileName);

    private static T Deserialize<T>(string relativePath) where T : class
    {
        string path = Path.Combine(ModInfo.ModuleRoot, relativePath);
        using FileStream stream = File.OpenRead(path);
        return new XmlSerializer(typeof(T)).Deserialize(stream) as T;
    }
}