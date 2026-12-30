using System;
using System.Runtime.CompilerServices;
using HarmonyLib;
using ServeAsSoldier.Core;
using ServeAsSoldier.Diagnostics;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.Overlay;
using TaleWorlds.Core;
using TaleWorlds.Library;
// ReSharper disable UnusedType.Global
// ReSharper disable UnusedMember.Local
// ReSharper disable InconsistentNaming
namespace ServeAsSoldier.Patches;

// Encounter menu party list: the player's row is hidden and counted in the row of the party he serves in (display only).
// EncounterMenuOverlayVM and GameMenuPartyItemVM: private members are string-named, checked against 1.5.7.
internal static class EncounterOverlayMerge
{
    internal sealed class State
    {
        internal GameMenuPartyItemVM Main = null!;
        internal GameMenuPartyItemVM HostRow = null!;
        internal MBBindingList<GameMenuPartyItemVM> List = null!;
        // Main was made here (vanilla gave the inactive main party no row): never shown, finalized when dropped.
        internal bool Synthesized;
    }

    internal static readonly AccessTools.FieldRef<EncounterMenuOverlayVM, MBBindingList<GameMenuPartyItemVM>> AttackerList =
        AccessTools.FieldRefAccess<EncounterMenuOverlayVM, MBBindingList<GameMenuPartyItemVM>>("_attackerPartyList");
    internal static readonly AccessTools.FieldRef<EncounterMenuOverlayVM, MBBindingList<GameMenuPartyItemVM>> DefenderList =
        AccessTools.FieldRefAccess<EncounterMenuOverlayVM, MBBindingList<GameMenuPartyItemVM>>("_defenderPartyList");
    private static readonly AccessTools.FieldRef<EncounterMenuOverlayVM, GameMenuPartyItemVM> AttackerLeader =
        AccessTools.FieldRefAccess<EncounterMenuOverlayVM, GameMenuPartyItemVM>("_attackerLeadingParty");
    private static readonly AccessTools.FieldRef<EncounterMenuOverlayVM, GameMenuPartyItemVM> DefenderLeader =
        AccessTools.FieldRefAccess<EncounterMenuOverlayVM, GameMenuPartyItemVM>("_defenderLeadingParty");

    // Overlay → its hidden main-party row; host rows that show the main party's counts.
    internal static readonly ConditionalWeakTable<EncounterMenuOverlayVM, State> States = new();
    private static readonly ConditionalWeakTable<GameMenuPartyItemVM, State> HostRows = new();

    // Set while vanilla OnFrameTick runs: its UpdateLists call is skipped while the rows already match the battle (RowsMatch).
    internal static bool InFrameTick;

    internal static bool IsMergedHostRow(GameMenuPartyItemVM row) => HostRows.TryGetValue(row, out _);

    internal static bool IsLeader(EncounterMenuOverlayVM overlay, GameMenuPartyItemVM row) =>
        AttackerLeader(overlay) == row || DefenderLeader(overlay) == row;

    internal static int IndexOf(MBBindingList<GameMenuPartyItemVM> list, PartyBase party)
    {
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i].Party == party)
                return i;
        }
        return -1;
    }

    private static bool IsLeaderParty(EncounterMenuOverlayVM overlay, PartyBase party) =>
        AttackerLeader(overlay)?.Party == party || DefenderLeader(overlay)?.Party == party;

    // Vanilla UpdateLists shows an involved party only when this holds.
    private static bool IsShown(PartyBase party) => party.IsActive && party.MemberRoster.Count > 0;

    // A settlement leading row has no Party (vanilla compares its Party anyway and rebuilds it each time).
    private static bool LeaderMatches(GameMenuPartyItemVM? row, PartyBase? leader) =>
        row != null && leader != null && (leader.IsSettlement ? row.Settlement == leader.Settlement : row.Party == leader);

    // True when a vanilla UpdateLists would change no row: every row is a shown party of its side, every shown party but the main one has a row
    // (a leading party it dropped is never re-added by vanilla). Replaces vanilla's row-count check, which never matches with the main row hidden
    // or missing (the hidden main party is inactive) and rebuilt the rows every frame: counts flickered, row tooltips never opened.
    internal static bool RowsMatch(EncounterMenuOverlayVM overlay, MapEvent battle)
    {
        if (!LeaderMatches(AttackerLeader(overlay), battle.GetLeaderParty(BattleSideEnum.Attacker))
            || !LeaderMatches(DefenderLeader(overlay), battle.GetLeaderParty(BattleSideEnum.Defender)))
            return false;
        MBBindingList<GameMenuPartyItemVM> attackers = AttackerList(overlay);
        MBBindingList<GameMenuPartyItemVM> defenders = DefenderList(overlay);
        if (!RowsShown(attackers, battle, false) || !RowsShown(defenders, battle, true))
            return false;
        foreach (PartyBase party in battle.InvolvedParties)
        {
            if (party == PartyBase.MainParty || !IsShown(party))
                continue;
            MBBindingList<GameMenuPartyItemVM> list = party.Side == BattleSideEnum.Defender ? defenders : attackers;
            if (IndexOf(list, party) < 0 && !IsLeaderParty(overlay, party))
                return false;
        }
        return true;
    }

    private static bool RowsShown(MBBindingList<GameMenuPartyItemVM> list, MapEvent battle, bool defenders)
    {
        for (int i = 0; i < list.Count; i++)
        {
            PartyBase? party = list[i].Party;
            if (party == null || party == PartyBase.MainParty || party.MapEvent != battle || !IsShown(party)
                || (party.Side == BattleSideEnum.Defender) != defenders)
                return false;
        }
        return true;
    }

    // Back to vanilla rows; restoreRow puts the hidden row back so vanilla keeps or drops it itself (a leading row is never re-added by vanilla).
    internal static void Unmerge(EncounterMenuOverlayVM overlay, State state, bool restoreRow)
    {
        States.Remove(overlay);
        HostRows.Remove(state.HostRow);
        if (state.Synthesized)
            state.Main.OnFinalize();
        else if (restoreRow && IndexOf(state.List, PartyBase.MainParty) < 0)
        {
            if (IsLeader(overlay, state.Main))
                state.List.Insert(0, state.Main);
            else
                state.List.Add(state.Main);
        }
        if (state.HostRow.Party != null)
            state.HostRow.RefreshCounts();
    }

    // After vanilla built the rows: hide the main party's row (none while the hidden main party is inactive), show its counts in the host row
    // and in the side totals, keep a main-party row for the side tooltips.
    internal static void Hide(EncounterMenuOverlayVM overlay)
    {
        States.TryGetValue(overlay, out State? state);
        if (EnlistRules.BattleHostParty is not { } host)
        {
            if (state != null)
                Unmerge(overlay, state, false);
            return;
        }
        MBBindingList<GameMenuPartyItemVM> list = AttackerList(overlay);
        int hostIndex = IndexOf(list, host);
        if (hostIndex < 0)
        {
            list = DefenderList(overlay);
            hostIndex = IndexOf(list, host);
        }
        if (hostIndex < 0)
        {
            if (state != null)
                Unmerge(overlay, state, true);
            return;
        }
        GameMenuPartyItemVM hostRow = list[hostIndex];
        int mainIndex = IndexOf(list, PartyBase.MainParty);
        GameMenuPartyItemVM? mainRow = mainIndex >= 0 ? list[mainIndex] : null;
        if (mainIndex >= 0)
            list.RemoveAt(mainIndex);
        GameMenuPartyItemVM main;
        bool synthesized;
        if (mainRow != null)
        {
            if (state != null && state.Main != mainRow)
                state.Main.OnFinalize();
            main = mainRow;
            synthesized = false;
        }
        else if (state != null)
        {
            main = state.Main;
            synthesized = state.Synthesized;
        }
        else
        {
            main = new GameMenuPartyItemVM(null, PartyBase.MainParty, false);
            synthesized = true;
        }
        if (state != null && state.HostRow != hostRow)
            HostRows.Remove(state.HostRow);
        States.Remove(overlay);
        State merged = new() { Main = main, HostRow = hostRow, List = list, Synthesized = synthesized };
        States.Add(overlay, merged);
        HostRows.Remove(hostRow);
        HostRows.Add(hostRow, merged);
        hostRow.RefreshCounts();
        // The main party opened its side (cavalry sortie): the host row leads the list instead.
        hostIndex = list.IndexOf(hostRow);
        if (IsLeaderParty(overlay, PartyBase.MainParty) && hostIndex > 0)
        {
            list.RemoveAt(hostIndex);
            list.Insert(0, hostRow);
        }
        SetSideTotals(overlay, list);
    }

    // Vanilla side totals sum the rows: the main party is added here whether vanilla gave it a row or not.
    private static void SetSideTotals(EncounterMenuOverlayVM overlay, MBBindingList<GameMenuPartyItemVM> list)
    {
        PartyBase mainParty = PartyBase.MainParty;
        int count = mainParty.NumberOfHealthyMembers;
        int ships = mainParty.Ships?.Count ?? 0;
        bool hidden = false;
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i].Party is not { } party)
                continue;
            count += party.NumberOfHealthyMembers;
            ships += party.Ships?.Count ?? 0;
            hidden |= party.MobileParty is { IsInfoHidden: true };
        }
        string label = hidden ? "?" : count.ToString();
        if (list == AttackerList(overlay))
        {
            overlay.AttackerPartyCount = count;
            overlay.AttackerPartyCountLbl = label;
            overlay.AttackerShipCount = ships;
        }
        else
        {
            overlay.DefenderPartyCount = count;
            overlay.DefenderPartyCountLbl = label;
            overlay.DefenderShipCount = ships;
        }
    }
}

// SaS-FEATURE: Encounter menu lists the player and his party inside the lord's party row (cavalry detachment on a sortie) | gate: IsEnlisted | Prefix: skips vanilla's per-frame rebuild while the rows already match the battle
// SaS-FEATURE: Encounter menu lists the player and his party inside the lord's party row (cavalry detachment on a sortie) | gate: IsEnlisted | Postfix: hides the main party's row, adds it to the host row and side totals
[HarmonyPatch(typeof(EncounterMenuOverlayVM), "UpdateLists")]
internal class EncounterMenuOverlayVMUpdateListsPatch
{
    private static bool Prefix(EncounterMenuOverlayVM __instance)
    {
        if (!EncounterOverlayMerge.States.TryGetValue(__instance, out EncounterOverlayMerge.State state))
            return true;
        if (EnlistRules.BattleHostParty == null)
        {
            EncounterOverlayMerge.Unmerge(__instance, state, true);
            return true;
        }
        return !(EncounterOverlayMerge.InFrameTick && MobileParty.MainParty.MapEvent is { } battle
            && EncounterOverlayMerge.RowsMatch(__instance, battle));
    }

    private static void Postfix(EncounterMenuOverlayVM __instance, bool __runOriginal)
    {
        if (!__runOriginal || (!EnlistRules.IsEnlisted && !EncounterOverlayMerge.States.TryGetValue(__instance, out _)))
            return;
        try
        {
            EncounterOverlayMerge.Hide(__instance);
        }
        catch (Exception ex)
        {
            SaSLogger.Error("EncounterMenuOverlayVM.UpdateLists postfix failed", ex);
        }
    }
}

// SaS-FEATURE: Encounter menu lists the player and his party inside the lord's party row (cavalry detachment on a sortie) | gate: IsEnlisted | Prefix/Finalizer: marks vanilla's per-frame list check for the UpdateLists prefix
[HarmonyPatch(typeof(EncounterMenuOverlayVM), nameof(EncounterMenuOverlayVM.OnFrameTick))]
internal class EncounterMenuOverlayVMOnFrameTickPatch
{
    private static void Prefix() => EncounterOverlayMerge.InFrameTick = true;

    private static Exception? Finalizer(Exception? __exception)
    {
        EncounterOverlayMerge.InFrameTick = false;
        return __exception;
    }
}

// SaS-FEATURE: Encounter menu lists the player and his party inside the lord's party row (cavalry detachment on a sortie) | gate: IsEnlisted | Prefix/Finalizer: the side's troop and ship tooltips still count the hidden row
// Private, string-named; vanilla reads the side's row list field once at the start (the troop tooltip's lazy lines keep that list).
[HarmonyPatch]
internal class EncounterMenuOverlayVMSideTooltipPatch
{
    private static System.Collections.Generic.IEnumerable<System.Reflection.MethodBase> TargetMethods()
    {
        yield return AccessTools.Method(typeof(EncounterMenuOverlayVM), "GetEncounterSideTroopsTooltip");
        yield return AccessTools.Method(typeof(EncounterMenuOverlayVM), "GetEncounterSideShipsTooltip");
    }

    private static void Prefix(EncounterMenuOverlayVM __instance, BattleSideEnum side, out MBBindingList<GameMenuPartyItemVM>? __state)
    {
        __state = null;
        if (!EncounterOverlayMerge.States.TryGetValue(__instance, out EncounterOverlayMerge.State state))
            return;
        ref MBBindingList<GameMenuPartyItemVM> field = ref side == BattleSideEnum.Attacker ? ref EncounterOverlayMerge.AttackerList(__instance) : ref EncounterOverlayMerge.DefenderList(__instance);
        if (field != state.List)
            return;
        MBBindingList<GameMenuPartyItemVM> rows = [];
        for (int i = 0; i < field.Count; i++)
            rows.Add(field[i]);
        rows.Add(state.Main);
        __state = field;
        field = rows;
    }

    private static Exception? Finalizer(EncounterMenuOverlayVM __instance, BattleSideEnum side, MBBindingList<GameMenuPartyItemVM>? __state, Exception? __exception)
    {
        if (__state != null)
        {
            if (side == BattleSideEnum.Attacker)
                EncounterOverlayMerge.AttackerList(__instance) = __state;
            else
                EncounterOverlayMerge.DefenderList(__instance) = __state;
        }
        return __exception;
    }
}

// SaS-FEATURE: Encounter menu and army panel list the player and his party inside the lord's party row (cavalry detachment on a sortie) | gate: IsEnlisted | Prefix: the host row's troop and ship counts include the main party (vanilla counts its own party only)
[HarmonyPatch(typeof(GameMenuPartyItemVM), nameof(GameMenuPartyItemVM.RefreshCounts))]
internal class GameMenuPartyItemVMRefreshCountsPatch
{
    private static bool Prefix(GameMenuPartyItemVM __instance)
    {
        if (!EnlistRules.IsEnlisted || __instance.Party is not { } host || !(EncounterOverlayMerge.IsMergedHostRow(__instance) || ArmyOverlayMerge.IsLordRow(__instance)))
            return true;
        PartyBase main = PartyBase.MainParty;
        int healthy = host.NumberOfHealthyMembers + main.NumberOfHealthyMembers;
        int wounded = host.NumberOfAllMembers - host.NumberOfHealthyMembers + main.NumberOfAllMembers - main.NumberOfHealthyMembers;
        if (__instance.PartySize != healthy || __instance.PartyWoundedSize != wounded)
        {
            __instance.PartyWoundedSize = wounded;
            __instance.PartySize = healthy;
            __instance.PartySizeLbl = host.MobileParty is { IsInfoHidden: true } ? "?" : healthy.ToString();
        }
        __instance.ShipCount = (host.Ships?.Count ?? 0) + (main.Ships?.Count ?? 0);
        return false;
    }
}
