using HarmonyLib;
using ServeAsSoldier.Core;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.Party;
// ReSharper disable UnusedType.Global
// ReSharper disable UnusedMember.Local
// ReSharper disable InconsistentNaming
namespace ServeAsSoldier.Patches;

// The player's party lives on the lord's morale, sight and food while enlisted (real values, not display only).
// MobileParty getters, checked against 1.5.7; every game use and the NavalDLC models go through them.
internal static class LordStats
{
    // The lord's party for the main party while enlisted; null otherwise (and for any other party).
    internal static MobileParty? MoraleSource(MobileParty party) =>
        EnlistRules.IsEnlisted && party == MobileParty.MainParty && EnlistRules.LordParty is { } lord && lord != party ? lord : null;

    // The party the player travels in (cavalry detachment on a sortie); null on a bait run, where his own party rides alone.
    internal static MobileParty? SightSource(MobileParty party) =>
        EnlistRules.IsEnlisted && party == MobileParty.MainParty && EnlistRules.HostParty is { } host && host != party ? host : null;

    // The lord's party while enlisted: it feeds the player's men.
    internal static bool FeedsMainParty(MobileParty party) =>
        EnlistRules.IsEnlisted && party == EnlistRules.LordParty && party != MobileParty.MainParty;

    // Daily food the player's men eat from the lord's stores; vanilla base rule (members + half the prisoners), never below one man.
    internal static float MainPartyFoodShare
    {
        get
        {
            PartyBase main = PartyBase.MainParty;
            int eaters = main.NumberOfAllMembers + main.NumberOfPrisoners / 2;
            if (eaters < 1)
                eaters = 1;
            return -(float)eaters / Campaign.Current.Models.MobilePartyFoodConsumptionModel.NumberOfMenOnMapToEatOneFood;
        }
    }
}

// SaS-FEATURE: The player's party has the lord's morale | gate: IsEnlisted | Prefix: returns the lord's party morale for the main party
[HarmonyPatch(typeof(MobileParty), nameof(MobileParty.Morale), MethodType.Getter)]
internal class MobilePartyMoralePatch
{
    private static bool Prefix(MobileParty __instance, ref float __result)
    {
        if (LordStats.MoraleSource(__instance) is not { } lord)
            return true;
        __result = lord.Morale;
        return false;
    }
}

// SaS-FEATURE: The player's party has the lord's morale | gate: IsEnlisted | Prefix: the morale tooltip explains the lord's party morale
[HarmonyPatch(typeof(MobileParty), nameof(MobileParty.MoraleExplained), MethodType.Getter)]
internal class MobilePartyMoraleExplainedPatch
{
    private static bool Prefix(MobileParty __instance, ref ExplainedNumber __result)
    {
        if (LordStats.MoraleSource(__instance) is not { } lord)
            return true;
        __result = lord.MoraleExplained;
        return false;
    }
}

// SaS-FEATURE: The player sees as far as the party he travels in (own sight on a bait run) | gate: IsEnlisted | Prefix: returns the host party's seeing range for the main party
[HarmonyPatch(typeof(MobileParty), nameof(MobileParty.SeeingRange), MethodType.Getter)]
internal class MobilePartySeeingRangePatch
{
    private static bool Prefix(MobileParty __instance, ref float __result)
    {
        if (LordStats.SightSource(__instance) is not { } host)
            return true;
        __result = host.SeeingRange;
        return false;
    }
}

// SaS-FEATURE: The player sees as far as the party he travels in (own sight on a bait run) | gate: IsEnlisted | Prefix: the view distance tooltip explains the host party's seeing range
[HarmonyPatch(typeof(MobileParty), nameof(MobileParty.SeeingRangeExplanation), MethodType.Getter)]
internal class MobilePartySeeingRangeExplanationPatch
{
    private static bool Prefix(MobileParty __instance, ref ExplainedNumber __result)
    {
        if (LordStats.SightSource(__instance) is not { } host)
            return true;
        __result = host.SeeingRangeExplanation;
        return false;
    }
}

// SaS-FEATURE: The lord feeds the player's men | gate: IsEnlisted | Postfix: the lord's daily food use includes the main party's men
[HarmonyPatch(typeof(MobileParty), nameof(MobileParty.FoodChange), MethodType.Getter)]
internal class MobilePartyFoodChangePatch
{
    private static void Postfix(MobileParty __instance, ref float __result)
    {
        if (LordStats.FeedsMainParty(__instance))
            __result += LordStats.MainPartyFoodShare;
    }
}

// SaS-FEATURE: The lord feeds the player's men | gate: IsEnlisted | Postfix: the lord's base food use includes the main party's men
[HarmonyPatch(typeof(MobileParty), nameof(MobileParty.BaseFoodChange), MethodType.Getter)]
internal class MobilePartyBaseFoodChangePatch
{
    private static void Postfix(MobileParty __instance, ref float __result)
    {
        if (LordStats.FeedsMainParty(__instance))
            __result += LordStats.MainPartyFoodShare;
    }
}

// SaS-FEATURE: The lord feeds the player's men | gate: IsEnlisted | Postfix: the lord's food tooltip shows the main party's share as its own line
[HarmonyPatch(typeof(MobileParty), nameof(MobileParty.FoodChangeExplained), MethodType.Getter)]
internal class MobilePartyFoodChangeExplainedPatch
{
    private static void Postfix(MobileParty __instance, ref ExplainedNumber __result)
    {
        if (LordStats.FeedsMainParty(__instance))
            __result.Add(LordStats.MainPartyFoodShare, Texts.MainPartyFoodShare);
    }
}

// SaS-FEATURE: The lord feeds the player's men | gate: IsEnlisted | Prefix: the main party eats nothing of its own (daily, starving and army-attach paths all go through here); clears starving
// Private, string-named; checked against 1.5.7.
[HarmonyPatch(typeof(FoodConsumptionBehavior), "PartyConsumeFood")]
internal class FoodConsumptionBehaviorPartyConsumeFoodPatch
{
    private static bool Prefix(MobileParty mobileParty)
    {
        if (!EnlistRules.IsEnlisted || mobileParty != MobileParty.MainParty)
            return true;
        if (mobileParty.Party.RemainingFoodPercentage < 0)
            mobileParty.Party.RemainingFoodPercentage = 0;
        return false;
    }
}
