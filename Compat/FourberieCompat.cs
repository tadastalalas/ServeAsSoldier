using System;
using System.Reflection;
using HarmonyLib;
using ServeAsSoldier.Core;
using ServeAsSoldier.Diagnostics;
using TaleWorlds.CampaignSystem.MapEvents;

namespace ServeAsSoldier.Compat;

// SaS-FEATURE: Fourberie crash fix — Fourberie's MapEventEnded handler is skipped while SaS finalizes a scripted event battle (rival gang, town robber, poachers, bandit ambush) | gate: EnlistmentState.ScriptedBattle (optional Fourberie, TryApply) | Prefix: the handler NREs on the parties/encounters SaS creates, so it must not run in that window
internal static class FourberieCompat
{
    private const string BehaviorTypeName = "Fourberie.FourberieBehavior";
    private const string MapEventEndedMethodName = "FMapEventEnded";

    internal static void TryApply(Harmony harmony)
    {
        Type? behaviorType = AccessTools.TypeByName(BehaviorTypeName);
        if (behaviorType == null)
        {
            SaSLogger.Debug("[Fourberie] not installed, compat patch skipped.");
            return;
        }

        MethodInfo? target = AccessTools.Method(behaviorType, MapEventEndedMethodName, [typeof(MapEvent)]);
        if (target == null)
        {
            SaSLogger.Warn($"[Fourberie] {BehaviorTypeName}.{MapEventEndedMethodName}(MapEvent) not found, compat patch skipped.");
            return;
        }

        harmony.Patch(target, prefix: new HarmonyMethod(typeof(FourberieCompat), nameof(Prefix)));
        SaSLogger.Debug("[Fourberie] compat patch applied.");
    }

    // True only inside ScriptedBattleScope; Fourberie runs unchanged otherwise.
    // Parameterless on purpose: Harmony binds arguments by name, and the MapEvent argument is not needed.
    private static bool Prefix() => !EnlistmentState.ScriptedBattle;
}