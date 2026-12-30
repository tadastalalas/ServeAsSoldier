using System;
using HarmonyLib;
using ServeAsSoldier.Core;
using ServeAsSoldier.Diagnostics;
using TaleWorlds.CampaignSystem;

// ReSharper disable UnusedType.Global
// ReSharper disable UnusedMember.Local

namespace ServeAsSoldier.Patches;

// SaS-FEATURE: Diagnostic — logs every pause while enlisted and every resume of paused time in a town (stack trace in the SaS log); with TimeTraceLog every time change and every change the time lock blocked | gate: IsEnlisted | Postfix: reads the mode after vanilla's setter ran; the Prefix only remembers the old mode
[HarmonyPatch(typeof(Campaign), nameof(Campaign.TimeControlMode), MethodType.Setter)]
internal class CampaignPatch
{
    // Standing diagnostic (kept on purpose): the stack trace names whatever pauses or resumes time.
    private static void Prefix(Campaign __instance, CampaignTimeControlMode value, out CampaignTimeControlMode __state)
    {
        __state = __instance?.TimeControlMode ?? CampaignTimeControlMode.Stop;
        if (value != __state && SaSTimeTrace.Enabled && SaSTimeTrace.IsLocked(__instance))
            SaSTimeTrace.Log($"Time {__state} -> {value} BLOCKED by the time lock.", true);
    }

    private static void Postfix(Campaign __instance, CampaignTimeControlMode __state)
    {
        if (!EnlistRules.IsEnlisted || __instance == null || __instance.TimeControlMode == __state)
            return;
        if (SaSTimeTrace.Enabled)
        {
            SaSTimeTrace.Log($"Time {__state} -> {__instance.TimeControlMode}", true);
            return;
        }
        bool paused = __instance.TimeControlMode == CampaignTimeControlMode.Stop;
        bool resumedInTown = __state == CampaignTimeControlMode.Stop && EnlistRules.LordParty?.CurrentSettlement is { IsTown: true };
        if (!paused && !resumedInTown)
            return;
        SaSLogger.Warn($"Time {__state} -> {__instance.TimeControlMode}; menu {__instance.CurrentMenuContext?.GameMenu?.StringId ?? "none"}, lord at {EnlistRules.LordParty?.CurrentSettlement?.Name?.ToString() ?? "map"}\n{Environment.StackTrace}");
    }
}

// SaS-FEATURE: Diagnostic — with TimeTraceLog, logs every time-lock change while enlisted (stack trace) | gate: setting:TimeTraceLog | Postfix: log only
[HarmonyPatch(typeof(Campaign), nameof(Campaign.SetTimeControlModeLock))]
internal class CampaignSetTimeControlModeLockPatch
{
    private static void Postfix(bool isLocked) => SaSTimeTrace.Log($"Time lock set to {isLocked}.", true);
}