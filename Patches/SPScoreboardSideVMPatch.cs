using HarmonyLib;
using ServeAsSoldier.Core;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;
using TaleWorlds.MountAndBlade.ViewModelCollection.Scoreboard;
// ReSharper disable UnusedType.Global
// ReSharper disable UnusedMember.Local
// ReSharper disable InconsistentNaming
namespace ServeAsSoldier.Patches;

// Battle results / Tab scoreboard: the player's party is shown inside the row of the party he serves in (display only).
// Checked against 1.5.7. Ships keep their real owner (GetShipAddIfNotExists is not patched).
internal static class ScoreboardMerge
{
    private static MapEvent? _battle;
    private static Mission? _mission;
    private static PartyBase? _host;

    // EnlistRules.BattleHostParty, kept for the whole battle: the rows stay merged if the host leaves its MapEvent mid-battle.
    internal static PartyBase? Host
    {
        get
        {
            if (!EnlistRules.IsEnlisted || Campaign.Current == null)
                return null;
            MapEvent? battle = MobileParty.MainParty.MapEvent;
            if (battle == null)
                return _host != null && Mission.Current != null && Mission.Current == _mission ? _host : null;
            if (battle != _battle)
            {
                _battle = battle;
                _host = null;
            }
            _host ??= EnlistRules.BattleHostParty;
            _mission = Mission.Current;
            return _host;
        }
    }

    // Main party → host row. True when the row is the host's (it then tops its side, as the player's row does in vanilla).
    internal static bool Swap(ref IBattleCombatant battleCombatant)
    {
        if (battleCombatant is not PartyBase party || Host is not { } host)
            return false;
        if (party == PartyBase.MainParty)
            battleCombatant = host;
        return ReferenceEquals(battleCombatant, host);
    }

    // Vanilla highlights the row holding the player's unit as his party; the host row is not his party.
    internal static void ClearMainPartyHighlight(SPScoreboardPartyVM row)
    {
        if (row.Score is { IsMainParty: true } score && row.BattleCombatant is PartyBase party && party == Host)
            score.IsMainParty = false;
    }
}

// SaS-FEATURE: Battle results list the player and his party inside the row of the lord's party (cavalry detachment on a sortie) | gate: IsEnlisted | Prefix: main party's scores go to the host row
[HarmonyPatch(typeof(SPScoreboardSideVM), nameof(SPScoreboardSideVM.UpdateScores))]
internal class SPScoreboardSideVMUpdateScoresPatch
{
    private static void Prefix(ref IBattleCombatant battleCombatant, ref bool isPlayerParty)
    {
        if (ScoreboardMerge.Swap(ref battleCombatant))
            isPlayerParty = true;
    }
}

// SaS-FEATURE: Battle results list the player and his party inside the row of the lord's party (cavalry detachment on a sortie) | gate: IsEnlisted | Prefix: main party's skill gains go to the host row
[HarmonyPatch(typeof(SPScoreboardSideVM), nameof(SPScoreboardSideVM.UpdateHeroSkills))]
internal class SPScoreboardSideVMUpdateHeroSkillsPatch
{
    private static void Prefix(ref IBattleCombatant battleCombatant, ref bool isPlayerParty)
    {
        if (ScoreboardMerge.Swap(ref battleCombatant))
            isPlayerParty = true;
    }
}

// SaS-FEATURE: Battle results list the player and his party inside the row of the lord's party (cavalry detachment on a sortie) | gate: IsEnlisted | Prefix: no own row is created for the main party
[HarmonyPatch(typeof(SPScoreboardSideVM), nameof(SPScoreboardSideVM.GetPartyAddIfNotExists))]
internal class SPScoreboardSideVMGetPartyAddIfNotExistsPatch
{
    private static void Prefix(ref IBattleCombatant battleCombatant, ref bool isPlayerParty)
    {
        if (ScoreboardMerge.Swap(ref battleCombatant))
            isPlayerParty = true;
    }
}

// SaS-FEATURE: Battle results list the player and his party inside the row of the lord's party (cavalry detachment on a sortie) | gate: IsEnlisted | Prefix: the main party's row is the host row
[HarmonyPatch(typeof(SPScoreboardSideVM), nameof(SPScoreboardSideVM.GetParty))]
internal class SPScoreboardSideVMGetPartyPatch
{
    private static void Prefix(ref IBattleCombatant battleCombatant) => ScoreboardMerge.Swap(ref battleCombatant);
}

// SaS-FEATURE: Battle results list the player and his party inside the row of the lord's party (cavalry detachment on a sortie) | gate: IsEnlisted | Prefix: side change takes the troop from the host row (vanilla throws on a missing row)
[HarmonyPatch(typeof(SPScoreboardSideVM), nameof(SPScoreboardSideVM.RemoveTroop))]
internal class SPScoreboardSideVMRemoveTroopPatch
{
    private static void Prefix(ref IBattleCombatant battleCombatant) => ScoreboardMerge.Swap(ref battleCombatant);
}

// SaS-FEATURE: Battle results list the player and his party inside the row of the lord's party (cavalry detachment on a sortie) | gate: IsEnlisted | Prefix: side change adds the troop to the host row (vanilla throws on a missing row)
[HarmonyPatch(typeof(SPScoreboardSideVM), nameof(SPScoreboardSideVM.AddTroop))]
internal class SPScoreboardSideVMAddTroopPatch
{
    private static void Prefix(ref IBattleCombatant battleCombatant) => ScoreboardMerge.Swap(ref battleCombatant);
}

// SaS-FEATURE: Battle results list the player and his party inside the row of the lord's party (cavalry detachment on a sortie) | gate: IsEnlisted | Postfix: the host row is not highlighted as the player's party
[HarmonyPatch(typeof(SPScoreboardPartyVM), nameof(SPScoreboardPartyVM.GetUnitAddIfNotExists))]
internal class SPScoreboardPartyVMGetUnitAddIfNotExistsPatch
{
    private static void Postfix(SPScoreboardPartyVM __instance) => ScoreboardMerge.ClearMainPartyHighlight(__instance);
}

// SaS-FEATURE: Battle results list the player and his party inside the row of the lord's party (cavalry detachment on a sortie) | gate: IsEnlisted | Postfix: the host row is not highlighted as the player's party
// Internal, string-named; checked against 1.5.7.
[HarmonyPatch(typeof(SPScoreboardPartyVM), "AddUnit")]
internal class SPScoreboardPartyVMAddUnitPatch
{
    private static void Postfix(SPScoreboardPartyVM __instance) => ScoreboardMerge.ClearMainPartyHighlight(__instance);
}

// SaS-FEATURE: Battle results list the player and his party inside the row of the lord's party (cavalry detachment on a sortie) | gate: IsEnlisted | Prefix: the lord tops his row, the player follows (vanilla puts the player first)
[HarmonyPatch(typeof(SPScoreboardSortControllerVM.ItemMemberComparer), nameof(SPScoreboardSortControllerVM.ItemMemberComparer.Compare))]
internal class SPScoreboardItemMemberComparerPatch
{
    private static bool Prefix(SPScoreboardUnitVM x, SPScoreboardUnitVM y, ref int __result)
    {
        if (!EnlistRules.IsEnlisted || EnlistRules.Lord is not { } lord)
            return true;
        bool xLord = x.Character == lord.CharacterObject;
        bool yLord = y.Character == lord.CharacterObject;
        if (xLord == yLord || lord.PartyBelongedTo is not { } lordParty || ScoreboardMerge.Host != lordParty.Party)
            return true;
        __result = xLord ? -1 : 1;
        return false;
    }
}
