using HarmonyLib;
using ServeAsSoldier.Core;
using ServeAsSoldier.Diagnostics;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameMenus;

// ReSharper disable UnusedType.Global
// ReSharper disable UnusedMember.Local

namespace ServeAsSoldier.Patches;

// SaS-FEATURE: party_wait in a town keeps its own time mode across a submenu ("Talk to…", Back / Return to camp) or a settlement visit — a paused camp stays paused, a running one keeps its speed; with TimeTraceLog each call is logged | gate: IsEnlisted | Postfix: vanilla's ActivateGameMenu starts fast-forward for wait menus; EnlistmentBehavior.RestoreCampTime puts back the mode GameMenuSwitchToMenuPatch / GameMenuExitToLastPatch noted when the player left party_wait
[HarmonyPatch(typeof(GameMenu), nameof(GameMenu.ActivateGameMenu))]
internal class GameMenuPatch
{
    private static void Prefix(string menuId) => SaSTimeTrace.Log($"ActivateGameMenu({menuId})", true);

    private static void Postfix(string menuId)
    {
        if (menuId == EnlistmentBehavior.PartyWaitMenu)
            EnlistmentBehavior.RestoreCampTime();
    }
}

// SaS-FEATURE: Notes party_wait's time mode when the player switches from it to a submenu in a town, and puts it back when a menu switches to party_wait; with TimeTraceLog every switch is logged | gate: IsEnlisted | Prefix: reads the menu and mode before vanilla's switch sets Stop; Postfix: after vanilla's wait start
[HarmonyPatch(typeof(GameMenu), nameof(GameMenu.SwitchToMenu), typeof(string))]
internal class GameMenuSwitchToMenuPatch
{
    private static void Prefix(string menuId)
    {
        SaSTimeTrace.Log($"SwitchToMenu({menuId})", true);
        EnlistmentBehavior.NoteCampTime(menuId);
    }

    private static void Postfix(string menuId)
    {
        if (menuId == EnlistmentBehavior.PartyWaitMenu)
            EnlistmentBehavior.RestoreCampTime();
    }
}

// SaS-FEATURE: party_wait in a town keeps its time mode across "Train with the troops" and "Participate in tournament" — back from the arena a paused camp stays paused; with TimeTraceLog logs every wait start (vanilla's only UnstoppableFastForward source) with stack trace | gate: IsEnlisted | Postfix: the map's resume restarts party_wait's wait (fast-forward) without ActivateGameMenu; EnlistmentBehavior.RestoreCampTime puts back the kept mode
[HarmonyPatch(typeof(GameMenu), nameof(GameMenu.StartWait))]
internal class GameMenuStartWaitPatch
{
    private static void Postfix(GameMenu __instance)
    {
        SaSTimeTrace.Log($"StartWait({__instance?.StringId})", true);
        if (__instance?.StringId == EnlistmentBehavior.PartyWaitMenu)
            EnlistmentBehavior.RestoreCampTime();
    }
}

// SaS-FEATURE: Notes party_wait's time mode when the player leaves it in a town by a menu exit (settlement visit, battle); with TimeTraceLog every exit (Send troops uses it) is logged before and after | gate: IsEnlisted | Prefix: reads the menu and mode before vanilla's exit sets Stop
[HarmonyPatch(typeof(GameMenu), nameof(GameMenu.ExitToLast))]
internal class GameMenuExitToLastPatch
{
    private static void Prefix()
    {
        SaSTimeTrace.Log("ExitToLast: before", true);
        EnlistmentBehavior.NoteCampTime(null);
    }

    private static void Postfix() => SaSTimeTrace.Log("ExitToLast: after");
}