using System;
using System.Reflection;
using HarmonyLib;
using ServeAsSoldier.Core;
using ServeAsSoldier.Diagnostics;
using TaleWorlds.CampaignSystem.GameMenus;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.Localization;

namespace ServeAsSoldier.Patches;

// SaS-FEATURE: Settlement menu options a soldier may not use are hidden: port "Wait here for some time" / "Set sail" / "Call fleet" / "Browse shipyard" / "Manage fleet" / "Repair ships" (Naval DLC), Fourberie, Education and Settlement Interactions (castle) entries; vanilla "Abandon army" / "Leave Army" (encounter, join_encounter, raiding_village, army_wait, army_wait_at_settlement, menu_siege_strategies, continue_siege_after_attack); "Leave" at sea (village, castle), castle "Disembark" and the village ferry | gate: IsEnlisted | Postfix: by menu + option id, so other mods' options (inline-lambda conditions) need no per-mod patch
// SaS-FEATURE: Tavern district recruiting greyed out below officer tier while enlisted ("Needs tier N."), like the town "Recruit troops": vanilla "Recruit mercenaries", Fourberie "Recruit minor faction troops" | gate: IsEnlisted && !IsOfficer | Postfix: by menu + option id after the option's own condition, so its text and access checks are kept
[HarmonyPatch(typeof(GameMenuOption), nameof(GameMenuOption.GetConditionsHold))]
internal class GameMenuOptionPatch
{
    // Matches the option id in every menu.
    private const string AnyMenu = "";

    // (menu id, option id)
    private static readonly (string Menu, string Option)[] _hiddenWhileEnlisted =
    [
        ("port_menu", "port_wait"),
        ("port_menu", "sail_option"),
        ("port_menu", "call_fleet"),
        ("port_menu", "inspect_fleet"),
        ("port_menu", "manage_fleet"),
        ("port_menu", "repair_ships"),
        ("town", "town_visitfourberie"),
        // Education: town, village and castle menus.
        (AnyMenu, "education_menu"),
        // Bannerlord Expanded - Settlement Interactions: "Host party for soldiers", "Train Clan Members".
        ("castle", "besi_castle_hostpartyforsoldiers"),
        ("castle", "besi_castle_traincompanions"),
        // Vanilla "Abandon army" / "Leave Army": a free way out of the lord's battle, raid, siege or army. "Abandon Party" (EnlistmentBehavior.Menus.cs) replaces them in the battle menus.
        ("encounter", "abandon_army"),
        ("join_encounter", "join_encounter_abandon"),
        ("raiding_village", "abandon_army"),
        ("raiding_village", "leave_army"),
        ("army_wait", "abandon_army"),
        ("army_wait", "leave_army"),
        ("army_wait_at_settlement", "leave_army"),
        ("menu_siege_strategies", "menu_siege_strategies_leave_army"),
        ("continue_siege_after_attack", "leave_army"),
        // "Leave" at sea (Naval DLC: villages and castles), castle "Disembark" and the village ferries.
        // Each one would take the soldier away from his lord's party.
        ("village", "leave_at_sea"),
        ("castle", "leave_at_sea"),
        ("castle", "disembark"),
        ("village", "ferry_target"),
    ];

    // Greyed out below officer tier, (menu id, option id).
    private static readonly (string Menu, string Option)[] _disabledBelowOfficer =
    [
        ("town_backstreet", "recruit_mercenaries"),
        ("town_backstreet", "town_recruitable"),
    ];

    // GameMenuOption.Tooltip has a private setter (1.5.7); null if it ever goes away (then only the tooltip is lost).
    private static readonly Action<GameMenuOption, TextObject>? _setTooltip = CreateTooltipSetter();

    private static Action<GameMenuOption, TextObject>? CreateTooltipSetter()
    {
        MethodInfo? setter = AccessTools.PropertySetter(typeof(GameMenuOption), nameof(GameMenuOption.Tooltip));
        if (setter != null)
            return AccessTools.MethodDelegate<Action<GameMenuOption, TextObject>>(setter);
        SaSLogger.Warn("GameMenuOptionPatch: GameMenuOption.Tooltip setter not found; officer-tier tooltip not shown.");
        return null;
    }

    // Runs on every menu refresh: no LINQ, no allocation unless an option is greyed out.
    private static void Postfix(GameMenuOption __instance, MenuContext menuContext, ref bool __result)
    {
        if (!__result || !EnlistRules.IsEnlisted || __instance == null)
            return;
        string option = __instance.IdString;
        string? menu = menuContext?.GameMenu?.StringId;
        for (int i = 0; i < _hiddenWhileEnlisted.Length; i++)
        {
            (string Menu, string Option) entry = _hiddenWhileEnlisted[i];
            if (entry.Option == option && (entry.Menu == AnyMenu || entry.Menu == menu))
            {
                __result = false;
                return;
            }
        }
        if (EnlistRules.IsOfficer)
            return;
        for (int i = 0; i < _disabledBelowOfficer.Length; i++)
        {
            (string Menu, string Option) entry = _disabledBelowOfficer[i];
            if (entry.Option == option && entry.Menu == menu)
            {
                __instance.SetEnable(false);
                _setTooltip?.Invoke(__instance, EnlistmentBehavior.NeedsTier(EnlistRules.OfficerTier));
                return;
            }
        }
    }
}