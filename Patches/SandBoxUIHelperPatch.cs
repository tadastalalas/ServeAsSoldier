using HarmonyLib;
using ServeAsSoldier.Core;
using TaleWorlds.CampaignSystem.Party;
using SandBox.ViewModelCollection;
// ReSharper disable UnusedType.Global
// ReSharper disable UnusedMember.Local
// ReSharper disable InconsistentNaming
namespace ServeAsSoldier.Patches;

// SandBoxUIHelper count helpers, checked against 1.5.7; only the map party nameplates call them.
internal static class NameplateMerge
{
    // The nameplate of the party the player serves in, or of the army it is attached to, counts the main party too,
    // unless vanilla already does (main party attached to that army leader in the lord's battle).
    internal static bool AddsMainParty(MobileParty party)
    {
        if (EnlistRules.HostParty is not { } host)
            return false;
        bool isArmyLeader = party.Army != null && party.Army.LeaderParty == party;
        if (isArmyLeader && MobileParty.MainParty.AttachedTo == party)
            return false;
        return party == host || (isArmyLeader && host.AttachedTo == party);
    }
}

// SaS-FEATURE: Map nameplate of the lord's party (or his army, cavalry detachment on a sortie) counts the player and his party | gate: IsEnlisted | Postfix: adds the main party's healthy members
[HarmonyPatch(typeof(SandBoxUIHelper), nameof(SandBoxUIHelper.GetPartyHealthyCount))]
internal class SandBoxUIHelperHealthyCountPatch
{
    private static void Postfix(MobileParty party, ref int __result)
    {
        if (EnlistRules.IsEnlisted && NameplateMerge.AddsMainParty(party))
            __result += PartyBase.MainParty.NumberOfHealthyMembers;
    }
}

// SaS-FEATURE: Map nameplate of the lord's party (or his army, cavalry detachment on a sortie) counts the player and his party | gate: IsEnlisted | Postfix: adds the main party's wounded
[HarmonyPatch(typeof(SandBoxUIHelper), nameof(SandBoxUIHelper.GetAllWoundedMembersAmount))]
internal class SandBoxUIHelperWoundedCountPatch
{
    private static void Postfix(MobileParty party, ref int __result)
    {
        if (EnlistRules.IsEnlisted && NameplateMerge.AddsMainParty(party))
            __result += PartyBase.MainParty.NumberOfWoundedTotalMembers;
    }
}

// SaS-FEATURE: Map nameplate of the lord's party (or his army, cavalry detachment on a sortie) counts the player and his party | gate: IsEnlisted | Postfix: adds the main party's prisoners
[HarmonyPatch(typeof(SandBoxUIHelper), nameof(SandBoxUIHelper.GetAllPrisonerMembersAmount))]
internal class SandBoxUIHelperPrisonerCountPatch
{
    private static void Postfix(MobileParty party, ref int __result)
    {
        if (EnlistRules.IsEnlisted && NameplateMerge.AddsMainParty(party))
            __result += PartyBase.MainParty.NumberOfPrisoners;
    }
}
