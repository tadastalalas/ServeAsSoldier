using HarmonyLib;
using Helpers;
using ServeAsSoldier.Core;
using ServeAsSoldier.Diagnostics;
// ReSharper disable UnusedType.Global
// ReSharper disable UnusedMember.Local

namespace ServeAsSoldier.Patches;

// SaS-FEATURE: "Attack!" in the lord's battle is not greyed out by the enemy's "not attackable" timer | gate: IsEnlisted (EnlistRules.IsInLordBattle) | Prefix: vanilla returns early for army members; needed only when SaS joins the lord's side without an army (lord detached from another lord's army), harmless otherwise
[HarmonyPatch(typeof(MenuHelper), nameof(MenuHelper.CheckEnemyAttackableHonorably))]
internal class MenuHelperPatch
{
    private static bool Prefix() => !EnlistRules.IsInLordBattle;
}

// SaS-FEATURE: Diagnostic — with TimeTraceLog, logs the state before and after "Send troops" (vanilla exits the encounter menu, then opens the simulation) | gate: setting:TimeTraceLog | Prefix: log only, before vanilla runs
[HarmonyPatch(typeof(MenuHelper), nameof(MenuHelper.EncounterOrderAttackConsequence))]
internal class MenuHelperEncounterOrderAttackConsequencePatch
{
    private static void Prefix() => SaSTimeTrace.Log("Send troops pressed: before");

    private static void Postfix() => SaSTimeTrace.Log("Send troops: after (simulation started)");
}