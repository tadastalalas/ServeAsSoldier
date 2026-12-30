using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Helpers;
using HarmonyLib;
using SandBox.View.Map;
using ServeAsSoldier.Core;
using ServeAsSoldier.Diagnostics;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.ViewModelCollection;
using TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.Overlay;
using TaleWorlds.Core;
using TaleWorlds.Core.ViewModelCollection.Information;
using TaleWorlds.Localization;
// ReSharper disable UnusedType.Global
// ReSharper disable UnusedMember.Local
// ReSharper disable InconsistentNaming
namespace ServeAsSoldier.Patches;

// Bottom-right army panel while enlisted: shown the whole time the lord is in a real army (EnlistRules.ShownArmy), never for SaS's
// temporary battle army; the player and his party are counted in the lord's row. ArmyMenuOverlayVM and MapScreen's overlay code are
// the same in 1.5.7 except lines SaS does not touch; private members are string-named.
internal static class ArmyOverlayMerge
{
    private static readonly object Marker = new();
    private static readonly ConditionalWeakTable<GameMenuPartyItemVM, object> LordRows = new();

    internal static bool IsLordRow(GameMenuPartyItemVM row) => LordRows.TryGetValue(row, out _);

    internal static void MarkLordRow(GameMenuPartyItemVM row)
    {
        LordRows.Remove(row);
        LordRows.Add(row, Marker);
    }

    // Vanilla counts the army leader and his attached parties; the main party only when it is attached to the leader (lord's battle).
    internal static bool AddsMainParty(Army army) =>
        MobileParty.MainParty is { } main && main != army.LeaderParty && main.AttachedTo != army.LeaderParty;

    internal static string GetManCountText(Army army)
    {
        MobileParty leader = army.LeaderParty;
        int healthy = leader.MemberRoster.TotalHealthyCount;
        int wounded = leader.MemberRoster.TotalWounded;
        for (int i = 0; i < leader.AttachedParties.Count; i++)
        {
            healthy += leader.AttachedParties[i].MemberRoster.TotalHealthyCount;
            wounded += leader.AttachedParties[i].MemberRoster.TotalWounded;
        }
        if (AddsMainParty(army))
        {
            healthy += MobileParty.MainParty.MemberRoster.TotalHealthyCount;
            wounded += MobileParty.MainParty.MemberRoster.TotalWounded;
        }
        string text = CampaignUIHelper.GetAbbreviatedValueTextFromValue(healthy);
        return wounded > 0
            ? text + " + " + CampaignUIHelper.GetAbbreviatedValueTextFromValue(wounded) + GameTexts.FindText("str_party_nameplate_wounded_abbr")
            : text;
    }

    // Copy of vanilla CampaignUIHelper.GetArmyManCountTooltip that also counts the main party when vanilla does not.
    internal static List<TooltipProperty> GetManCountTooltip(Army army)
    {
        List<TooltipProperty> list = new();
        MobileParty leader = army.LeaderParty;
        if (leader == null)
            return list;
        list.Add(new TooltipProperty("", Texts.VanillaTroopsInArmy.ToString(), 0, false, TooltipProperty.TooltipPropertyFlags.Title));
        Dictionary<FormationClass, int> wounded = new();
        Dictionary<FormationClass, int> healthy = new();
        int total = AddRoster(leader.MemberRoster, healthy, wounded);
        for (int i = 0; i < leader.AttachedParties.Count; i++)
            total += AddRoster(leader.AttachedParties[i].MemberRoster, healthy, wounded);
        if (AddsMainParty(army))
            total += AddRoster(MobileParty.MainParty.MemberRoster, healthy, wounded);
        FormationClass[] classes = FormationClassExtensions.FormationClassValues;
        for (int i = 0; i < classes.Length; i++)
        {
            wounded.TryGetValue(classes[i], out int w);
            healthy.TryGetValue(classes[i], out int h);
            if (w + h <= 0)
                continue;
            TextObject size = new(Texts.Ids.VanillaPartySize);
            size.SetTextVariable("PARTY_SIZE", PartyBaseHelper.GetPartySizeText(h, w, true));
            list.Add(new TooltipProperty(GameTexts.FindText("str_troop_type_name", classes[i].GetName()).ToString(), size.ToString(), 0));
        }
        list.Add(new TooltipProperty("", "", 0, false, TooltipProperty.TooltipPropertyFlags.RundownSeperator));
        list.Add(new TooltipProperty(Texts.VanillaTotal.ToString(), total.ToString(), 0, false, TooltipProperty.TooltipPropertyFlags.RundownResult));
        return list;
    }

    private static int AddRoster(TroopRoster roster, Dictionary<FormationClass, int> healthy, Dictionary<FormationClass, int> wounded)
    {
        for (int i = 0; i < roster.Count; i++)
        {
            TroopRosterElement element = roster.GetElementCopyAtIndex(i);
            FormationClass formation = element.Character.DefaultFormationClass;
            wounded.TryGetValue(formation, out int w);
            wounded[formation] = w + element.WoundedNumber;
            healthy.TryGetValue(formation, out int h);
            healthy[formation] = h + element.Number - element.WoundedNumber;
        }
        return roster.TotalManCount;
    }
}

// Keeps the map's army panel in step with the lord's real army: vanilla adds/removes and refreshes it only for the main party's own army.
internal static class ArmyOverlaySync
{
    internal static readonly AccessTools.FieldRef<MapScreen, MapView> ArmyOverlay = AccessTools.FieldRefAccess<MapScreen, MapView>("_armyOverlay");
    private static readonly List<WeakReference<ArmyMenuOverlayVM>> Overlays = new();

    private static bool _active;
    private static Army? _army;
    private static int _parties;
    private static int _attached;
    private static int _cohesion;
    private static int _hour;

    internal static void Track(ArmyMenuOverlayVM vm)
    {
        for (int i = Overlays.Count - 1; i >= 0; i--)
        {
            if (!Overlays[i].TryGetTarget(out _))
                Overlays.RemoveAt(i);
        }
        Overlays.Add(new WeakReference<ArmyMenuOverlayVM>(vm));
    }

    internal static void Reset()
    {
        _active = false;
        _army = null;
        Overlays.Clear();
    }

    internal static void Tick()
    {
        if (Campaign.Current == null || GameStateManager.Current?.ActiveState is not MapState || MapScreen.Instance is not { } screen)
            return;
        try
        {
            if (!EnlistRules.IsEnlisted)
            {
                if (!_active)
                    return;
                _active = false;
                _army = null;
                // Back to vanilla: it keeps or drops the panel for the main party's own army.
                ((IMapStateHandler)screen).OnRefreshState();
                return;
            }
            _active = true;
            Army? army = EnlistRules.ShownArmy;
            bool shown = ArmyOverlay(screen) != null;
            if (army == null)
            {
                _army = null;
                if (shown)
                    screen.RemoveArmyOverlay();
                return;
            }
            if (!shown)
            {
                _army = null;
                screen.AddArmyOverlay(MapScreen.MapOverlayType.Army);
            }
            int parties = army.Parties.Count;
            int attached = army.LeaderParty.AttachedParties.Count;
            int cohesion = (int)army.Cohesion;
            int hour = (int)CampaignTime.Now.ToHours;
            if (army == _army && parties == _parties && attached == _attached && cohesion == _cohesion && hour == _hour)
                return;
            _army = army;
            _parties = parties;
            _attached = attached;
            _cohesion = cohesion;
            _hour = hour;
            for (int i = Overlays.Count - 1; i >= 0; i--)
            {
                if (Overlays[i].TryGetTarget(out ArmyMenuOverlayVM vm))
                    vm.Refresh();
                else
                    Overlays.RemoveAt(i);
            }
        }
        catch (Exception ex)
        {
            _army = null;
            SaSLogger.Error("ArmyOverlaySync.Tick failed.", ex);
        }
    }
}

// SaS-FEATURE: Army panel only for the lord's real army | gate: IsEnlisted | Prefix: no panel for SaS's temporary battle army (or no army)
[HarmonyPatch(typeof(MapScreen), nameof(MapScreen.AddArmyOverlay))]
internal class MapScreenAddArmyOverlayPatch
{
    private static bool Prefix() => !EnlistRules.IsEnlisted || EnlistRules.ShownArmy != null;
}

// SaS-FEATURE: Army panel the whole time the lord is in a real army | gate: IsEnlisted | Prefix: keeps the panel while the main party itself is out of the army (outside the lord's battles)
[HarmonyPatch(typeof(MapScreen), nameof(MapScreen.RemoveArmyOverlay))]
internal class MapScreenRemoveArmyOverlayPatch
{
    private static bool Prefix() => !EnlistRules.IsEnlisted || EnlistRules.ShownArmy == null;
}

// SaS-FEATURE: Army panel shows the lord's real army | gate: IsEnlisted | Postfix: registers the panel so ArmyOverlaySync can refresh it
[HarmonyPatch(typeof(ArmyMenuOverlayVM), MethodType.Constructor)]
internal class ArmyMenuOverlayVMCtorPatch
{
    private static void Postfix(ArmyMenuOverlayVM __instance) => ArmyOverlaySync.Track(__instance);
}

// SaS-FEATURE: Army panel shows the lord's real army | gate: IsEnlisted | Postfix: the panel reads the lord's army, never the temporary battle army
[HarmonyPatch(typeof(ArmyMenuOverlayVM), "ArmyToUse", MethodType.Getter)]
internal class ArmyMenuOverlayVMArmyToUsePatch
{
    private static void Postfix(ref Army? __result)
    {
        if (EnlistRules.IsEnlisted)
            __result = EnlistRules.ShownArmy;
    }
}

// SaS-FEATURE: Army panel lists the player and his party inside the lord's row | gate: IsEnlisted | Postfix: hides the main party's row, the lord's row counts it
[HarmonyPatch(typeof(ArmyMenuOverlayVM), "UpdateLists")]
internal class ArmyMenuOverlayVMUpdateListsPatch
{
    private static void Postfix(ArmyMenuOverlayVM __instance)
    {
        if (!EnlistRules.IsEnlisted || EnlistRules.ShownArmy == null || EnlistRules.LordParty is not { } lord)
            return;
        for (int i = __instance.PartyList.Count - 1; i >= 0; i--)
        {
            GameMenuPartyItemVM row = __instance.PartyList[i];
            if (row.Party == PartyBase.MainParty)
            {
                __instance.PartyList.RemoveAt(i);
            }
            else if (row.Party == lord.Party)
            {
                ArmyOverlayMerge.MarkLordRow(row);
                row.RefreshCounts();
            }
        }
    }
}

// SaS-FEATURE: Army panel counts the player and his party; its food is the army's without the player's own stores | gate: IsEnlisted | Postfix: rebuilds food, troop count and its tooltip
[HarmonyPatch(typeof(ArmyMenuOverlayVM), "UpdateProperties")]
internal class ArmyMenuOverlayVMUpdatePropertiesPatch
{
    private static void Postfix(ArmyMenuOverlayVM __instance)
    {
        if (!EnlistRules.IsEnlisted || EnlistRules.ShownArmy is not { } army)
            return;
        try
        {
            MobileParty leader = army.LeaderParty;
            float food = leader.Food;
            for (int i = 0; i < leader.AttachedParties.Count; i++)
            {
                if (leader.AttachedParties[i] != MobileParty.MainParty)
                    food += leader.AttachedParties[i].Food;
            }
            __instance.Food = (int)food;
            if (ArmyOverlayMerge.AddsMainParty(army))
            {
                __instance.ManCountText = ArmyOverlayMerge.GetManCountText(army);
                __instance.ManCountHint = new BasicTooltipViewModel(() => ArmyOverlayMerge.GetManCountTooltip(army));
            }
        }
        catch (Exception ex)
        {
            SaSLogger.Error("ArmyMenuOverlayVMUpdatePropertiesPatch failed.", ex);
        }
    }
}

// SaS-FEATURE: Army panel offers no "Donate troops" (the player's men already serve the lord) | gate: IsEnlisted | Postfix: removes that context entry; "Talk to leader" stays
[HarmonyPatch(typeof(ArmyMenuOverlayVM), "ExecuteOnSetAsActiveContextMenuItem")]
internal class ArmyMenuOverlayVMContextMenuPatch
{
    // GameMenuOverlay.MenuOverlayContextList.DonateTroops; the enum is protected internal, so compared by name.
    private const string DonateTroops = "DonateTroops";

    private static void Postfix(ArmyMenuOverlayVM __instance)
    {
        if (!EnlistRules.IsEnlisted)
            return;
        for (int i = __instance.ContextList.Count - 1; i >= 0; i--)
        {
            if (__instance.ContextList[i].Identifier?.ToString() == DonateTroops)
                __instance.ContextList.RemoveAt(i);
        }
    }
}

// SaS-FEATURE: Army panel gives the soldier no army management | gate: IsEnlisted | Prefix: the player never leads the army
[HarmonyPatch(typeof(ArmyMenuOverlayVM), "GetIsPlayerArmyLeader")]
internal class ArmyMenuOverlayVMIsPlayerArmyLeaderPatch
{
    private static bool Prefix(ref bool __result)
    {
        if (!EnlistRules.IsEnlisted)
            return true;
        __result = false;
        return false;
    }
}
