using System;
using System.Reflection;
using HarmonyLib;
using ServeAsSoldier.Core;
using ServeAsSoldier.Diagnostics;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.Core;

namespace ServeAsSoldier.Compat;

// SaS-FEATURE: BetterTime fix — time stays stopped in the "Send troops" battle simulation (BetterTime restarted its saved fast-forward, the AI could end the battle under the scoreboard) | gate: IsEnlisted (optional BetterTime, TryApply) | Prefix: BetterTime's OnApplicationTick writes Campaign.TimeControlMode whenever no menu is open, which "Send troops" causes, so it must not run while the simulation is open
internal static class BetterTimeCompat
{
    private const string MainTypeName = "BetterTime.Main";
    private const string TickMethodName = "OnApplicationTick";

    internal static void TryApply(Harmony harmony)
    {
        Type? mainType = AccessTools.TypeByName(MainTypeName);
        if (mainType == null)
        {
            SaSLogger.Debug("[BetterTime] not installed, compat patch skipped.");
            return;
        }

        MethodInfo? target = AccessTools.Method(mainType, TickMethodName, [typeof(float)]);
        if (target == null)
        {
            SaSLogger.Warn($"[BetterTime] {MainTypeName}.{TickMethodName}(float) not found, compat patch skipped.");
            return;
        }

        harmony.Patch(target, prefix: new HarmonyMethod(typeof(BetterTimeCompat), nameof(Prefix)));
        SaSLogger.Debug("[BetterTime] compat patch applied.");
    }

    // Per frame: false only while enlisted and the battle simulation scoreboard is open; BetterTime runs unchanged otherwise.
    // Parameterless on purpose: Harmony binds arguments by name, and dt is not needed.
    private static bool Prefix() =>
        !EnlistRules.IsEnlisted || GameStateManager.Current?.ActiveState is not MapState { IsSimulationActive: true };
}