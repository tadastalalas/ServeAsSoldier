using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using ServeAsSoldier.Core;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.GameMenus;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;

namespace ServeAsSoldier.Diagnostics;

// Time-flow trace (Settings.TimeTraceLog, enlisted only): [TimeTrace] lines in the SaS log, each with a state snapshot.
// Kept as a standing diagnostic for time-flow bugs (pauses, speed changes, menus, battle simulation).
internal static class SaSTimeTrace
{
    private const string Tag = "[TimeTrace]";

    // Campaign.TimeControlModeLock (public getter in 1.5.7), read by name.
    private static readonly MethodInfo? LockGetter = AccessTools.PropertyGetter(typeof(Campaign), "TimeControlModeLock");

    private static bool _inSimulation;
    private static bool _runningInSimulation;

    internal static bool Enabled => SubModule.Settings?.TimeTraceLog == true && EnlistRules.IsEnlisted;

    internal static void Log(string what, bool withStack = false)
    {
        if (!Enabled)
            return;
        string stack = withStack ? Environment.NewLine + Environment.StackTrace : string.Empty;
        SaSLogger.Log($"{Tag} {what}{Environment.NewLine}    {State()}{stack}");
    }

    internal static bool IsLocked(Campaign? campaign) => campaign != null && LockGetter?.Invoke(campaign, null) is true;

    // Per frame (EnlistmentBehavior.Tick): one line when a battle simulation opens / closes and when time starts / stops running during it.
    internal static void CheckSimulation()
    {
        if (!Enabled)
        {
            _inSimulation = false;
            _runningInSimulation = false;
            return;
        }
        bool inSimulation = PlayerEncounter.Current?.BattleSimulation != null;
        bool running = inSimulation && Campaign.Current is { } campaign && campaign.TimeControlMode != CampaignTimeControlMode.Stop;
        if (inSimulation != _inSimulation)
        {
            _inSimulation = inSimulation;
            Log(inSimulation ? "Battle simulation opened." : "Battle simulation closed.");
        }
        if (running != _runningInSimulation)
        {
            _runningInSimulation = running;
            Log(running ? "!!! TIME RUNS DURING THE BATTLE SIMULATION !!!" : "Time no longer runs during the battle simulation.");
        }
    }

    internal static string Describe(MapEvent? mapEvent) =>
        mapEvent == null
            ? "none"
            : $"#{RuntimeHelpers.GetHashCode(mapEvent)} {mapEvent.EventType} {mapEvent.AttackerSide?.LeaderParty?.Name} vs {mapEvent.DefenderSide?.LeaderParty?.Name}, state {mapEvent.BattleState}";

    private static string State()
    {
        Campaign? campaign = Campaign.Current;
        GameMenu? menu = campaign?.CurrentMenuContext?.GameMenu;
        PlayerEncounter? encounter = PlayerEncounter.Current;
        MobileParty? main = MobileParty.MainParty;
        MobileParty? lordParty = EnlistRules.LordParty;
        bool sameBattle = main?.MapEvent != null && main.MapEvent == lordParty?.MapEvent;
        return $"time {campaign?.TimeControlMode}, lock {IsLocked(campaign)} | menu {menu?.StringId ?? "none"} (wait menu {menu?.IsWaitMenu}, wait active {menu?.IsWaitActive})"
               + $" | encounter {(encounter == null ? "none" : $"{encounter.EncounterState}, simulation {encounter.BattleSimulation != null}")}"
               + $" | main: active {main?.IsActive}, battle {Describe(main?.MapEvent)}, army of {main?.Army?.LeaderParty?.Name}, attached to {main?.AttachedTo?.Name}, target {main?.TargetParty?.Name}"
               + $" | lord: battle {Describe(lordParty?.MapEvent)}, same battle {sameBattle}, army of {lordParty?.Army?.LeaderParty?.Name}, attached to {lordParty?.AttachedTo?.Name}, in {lordParty?.CurrentSettlement?.Name}"
               + $" | temp army of {EnlistmentState.TempArmy?.LeaderParty?.Name}, reserve {EnlistmentState.WaitingInReserve}, event {EnlistmentState.OngoingEvent}, visit {EnlistmentState.VisitedSettlement?.Name}";
    }
}