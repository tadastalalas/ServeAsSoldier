using System;
using HarmonyLib;
using ServeAsSoldier.Core;
using ServeAsSoldier.Diagnostics;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.ViewModelCollection;
using TaleWorlds.Core;
using TaleWorlds.Core.ViewModelCollection.Information;
using TaleWorlds.Library;
using TaleWorlds.Localization;
// ReSharper disable UnusedType.Global
// ReSharper disable UnusedMember.Local
// ReSharper disable InconsistentNaming
namespace ServeAsSoldier.Patches;

// Map tooltips of the party the player serves in (and of its army) list the player, his companions, troops and prisoners (display only).
// TooltipRefresherCollection checked against 1.5.7; AddPartyTroopProperties is private (string-named).
internal static class TooltipMerge
{
    private const string TroopsTitleId = "str_map_tooltip_troops";
    private const string PrisonersTitleId = "str_map_tooltip_prisoners";

    // Host party while vanilla builds a tooltip that should include the main party; null otherwise.
    internal static MobileParty? Host;

    internal static bool IsTitle(TextObject title, string id) => title.ToString() == GameTexts.FindText(id).ToString();

    internal static bool TryMerge(TextObject title, ref TroopRoster troopRoster, ref Func<TroopRoster>? funcToDoBeforeLambda)
    {
        if (Host is not { } host)
            return false;
        bool prisoners;
        if (IsTitle(title, TroopsTitleId))
            prisoners = false;
        else if (IsTitle(title, PrisonersTitleId))
            prisoners = true;
        else
            return false;
        TroopRoster original = troopRoster;
        Func<TroopRoster>? originalFunc = funcToDoBeforeLambda;
        troopRoster = Merge(original, host, prisoners);
        funcToDoBeforeLambda = () =>
        {
            TroopRoster roster = originalFunc != null ? originalFunc() : original;
            return EnlistRules.IsEnlisted ? Merge(roster, host, prisoners) : roster;
        };
        return true;
    }

    // Copy of the vanilla roster with the main party's heroes right after the host's leader (player first) and its troops added on.
    private static TroopRoster Merge(TroopRoster roster, MobileParty host, bool prisoners)
    {
        TroopRoster main = prisoners ? MobileParty.MainParty.PrisonRoster : MobileParty.MainParty.MemberRoster;
        TroopRoster merged = TroopRoster.CreateDummyTroopRoster();
        CharacterObject? leader = prisoners ? null : host.LeaderHero?.CharacterObject;
        bool heroesAdded = prisoners || leader == null || roster.FindIndexOfTroop(leader) < 0;
        if (heroesAdded && !prisoners)
            AddHeroes(merged, main);
        for (int i = 0; i < roster.Count; i++)
        {
            TroopRosterElement element = roster.GetElementCopyAtIndex(i);
            merged.AddToCounts(element.Character, element.Number, insertAtFront: false, element.WoundedNumber);
            if (!heroesAdded && element.Character == leader)
            {
                AddHeroes(merged, main);
                heroesAdded = true;
            }
        }
        for (int i = 0; i < main.Count; i++)
        {
            TroopRosterElement element = main.GetElementCopyAtIndex(i);
            if (prisoners || !element.Character.IsHero)
                merged.AddToCounts(element.Character, element.Number, insertAtFront: false, element.WoundedNumber);
        }
        return merged;
    }

    private static void AddHeroes(TroopRoster merged, TroopRoster main)
    {
        for (int i = 0; i < main.Count; i++)
        {
            TroopRosterElement element = main.GetElementCopyAtIndex(i);
            if (element.Character.IsHero)
                merged.AddToCounts(element.Character, element.Number, insertAtFront: false, element.WoundedNumber);
        }
    }
}

// SaS-FEATURE: Map tooltip of the lord's party (cavalry detachment on a sortie) lists the player, his companions, troops and prisoners | gate: IsEnlisted | Prefix/Finalizer: marks the tooltip being built
[HarmonyPatch(typeof(TooltipRefresherCollection), nameof(TooltipRefresherCollection.RefreshMobilePartyTooltip))]
internal class TooltipRefresherCollectionMobilePartyPatch
{
    private static void Prefix(object[] args)
    {
        if (EnlistRules.HostParty is { } host && args is { Length: > 0 } && args[0] == host)
            TooltipMerge.Host = host;
    }

    private static Exception? Finalizer(Exception? __exception)
    {
        TooltipMerge.Host = null;
        return __exception;
    }
}

// SaS-FEATURE: Map tooltip of the army the lord's party is in lists the player, his companions, troops and prisoners | gate: IsEnlisted | Prefix/Finalizer: marks the tooltip being built (not when the main party is attached: vanilla counts it then)
[HarmonyPatch(typeof(TooltipRefresherCollection), nameof(TooltipRefresherCollection.RefreshArmyTooltip))]
internal class TooltipRefresherCollectionArmyPatch
{
    private static void Prefix(object[] args)
    {
        if (EnlistRules.HostParty is not { } host || args is not { Length: > 0 } || args[0] is not Army { LeaderParty: { } leader })
            return;
        if ((host == leader || host.AttachedTo == leader) && MobileParty.MainParty.AttachedTo == null)
            TooltipMerge.Host = host;
    }

    private static Exception? Finalizer(Exception? __exception)
    {
        TooltipMerge.Host = null;
        return __exception;
    }
}

// Battle / raid / siege map tooltips: the main party's name row is dropped when the host party is on the same side (its troops stay in the side's count).
// AddEncounterParties is private, two overloads (string-named, checked against 1.5.7): first property = BattleMode, then one name row per index of the longer side.
internal static class EncounterTooltipMerge
{
    internal static int IndexOfMainParty<T>(MBReadOnlyList<T> parties, Func<T, PartyBase?> party)
    {
        if (EnlistRules.HostParty is not { } host)
            return -1;
        int main = -1;
        bool hostFound = false;
        for (int i = 0; i < parties.Count; i++)
        {
            PartyBase? p = party(parties[i]);
            if (p == PartyBase.MainParty)
                main = i;
            else if (p?.MobileParty == host)
                hostFound = true;
        }
        return hostFound ? main : -1;
    }

    internal static void DropNameRow(PropertyBasedTooltipVM vm, int start, int count1, int count2, int main1, int main2)
    {
        if (main1 < 0 && main2 < 0)
            return;
        MBBindingList<TooltipProperty> list = vm.TooltipPropertyList;
        int first = start + 1;
        int rows = Math.Max(count1, count2);
        if (list.Count < first + rows)
            return;
        if (main1 >= 0)
            Shift(list, first, rows, main1, definition: true);
        if (main2 >= 0)
            Shift(list, first, rows, main2, definition: false);
        int newRows = Math.Max(main1 >= 0 ? count1 - 1 : count1, main2 >= 0 ? count2 - 1 : count2);
        for (int r = rows - 1; r >= newRows; r--)
            list.RemoveAt(first + r);
    }

    private static void Shift(MBBindingList<TooltipProperty> list, int first, int rows, int index, bool definition)
    {
        for (int r = index; r < rows; r++)
        {
            string label = r + 1 < rows ? Label(list[first + r + 1], definition) : string.Empty;
            if (definition)
                list[first + r].DefinitionLabel = label;
            else
                list[first + r].ValueLabel = label;
        }
    }

    private static string Label(TooltipProperty property, bool definition) => definition ? property.DefinitionLabel : property.ValueLabel;
}

// SaS-FEATURE: Battle / raid map tooltip of the lord's map event shows no separate player party (its troops stay in the side's count) | gate: IsEnlisted | Postfix: drops the main party's name row
[HarmonyPatch(typeof(TooltipRefresherCollection), "AddEncounterParties", typeof(PropertyBasedTooltipVM), typeof(MBReadOnlyList<MapEventParty>), typeof(MBReadOnlyList<MapEventParty>), typeof(bool))]
internal class TooltipRefresherCollectionAddEncounterMapEventPartiesPatch
{
    private static void Prefix(PropertyBasedTooltipVM propertyBasedTooltipVM, out int __state) => __state = propertyBasedTooltipVM.TooltipPropertyList.Count;

    private static void Postfix(PropertyBasedTooltipVM propertyBasedTooltipVM, MBReadOnlyList<MapEventParty> parties1, MBReadOnlyList<MapEventParty> parties2, int __state)
    {
        try
        {
            int main1 = EncounterTooltipMerge.IndexOfMainParty(parties1, p => p.Party);
            int main2 = EncounterTooltipMerge.IndexOfMainParty(parties2, p => p.Party);
            EncounterTooltipMerge.DropNameRow(propertyBasedTooltipVM, __state, parties1.Count, parties2.Count, main1, main2);
        }
        catch (Exception ex)
        {
            SaSLogger.Error("Map event tooltip merge failed", ex);
        }
    }
}

// SaS-FEATURE: Siege map tooltip of the lord's siege shows no separate player party (its troops stay in the side's count) | gate: IsEnlisted | Postfix: drops the main party's name row
[HarmonyPatch(typeof(TooltipRefresherCollection), "AddEncounterParties", typeof(PropertyBasedTooltipVM), typeof(MBReadOnlyList<PartyBase>), typeof(MBReadOnlyList<PartyBase>), typeof(bool))]
internal class TooltipRefresherCollectionAddEncounterPartiesPatch
{
    private static void Prefix(PropertyBasedTooltipVM propertyBasedTooltipVM, out int __state) => __state = propertyBasedTooltipVM.TooltipPropertyList.Count;

    private static void Postfix(PropertyBasedTooltipVM propertyBasedTooltipVM, MBReadOnlyList<PartyBase> parties1, MBReadOnlyList<PartyBase> parties2, int __state)
    {
        try
        {
            int main1 = EncounterTooltipMerge.IndexOfMainParty(parties1, p => p);
            int main2 = EncounterTooltipMerge.IndexOfMainParty(parties2, p => p);
            EncounterTooltipMerge.DropNameRow(propertyBasedTooltipVM, __state, parties1.Count, parties2.Count, main1, main2);
        }
        catch (Exception ex)
        {
            SaSLogger.Error("Siege tooltip merge failed", ex);
        }
    }
}

// SaS-FEATURE: Map tooltips of the lord's party and army list the player, his companions, troops and prisoners | gate: IsEnlisted | Prefix: swaps in rosters merged with the main party
[HarmonyPatch(typeof(TooltipRefresherCollection), "AddPartyTroopProperties")]
internal class TooltipRefresherCollectionAddPartyTroopPropertiesPatch
{
    private static void Prefix(ref TroopRoster troopRoster, TextObject title, ref Func<TroopRoster>? funcToDoBeforeLambda)
    {
        if (TooltipMerge.Host == null)
            return;
        try
        {
            TooltipMerge.TryMerge(title, ref troopRoster, ref funcToDoBeforeLambda);
        }
        catch (Exception ex)
        {
            TooltipMerge.Host = null;
            SaSLogger.Error("Tooltip roster merge failed", ex);
        }
    }
}
