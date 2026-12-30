using System;
using HarmonyLib;
using ServeAsSoldier.Core;
using ServeAsSoldier.Diagnostics;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
// ReSharper disable UnusedType.Global
// ReSharper disable UnusedMember.Local

namespace ServeAsSoldier.Patches;

// SaS-FEATURE: The player's share of the plundered gold from the lord's battles (loot and sunk ships) goes to the lord | gate: IsEnlisted | Prefix: vanilla pays the share and shows the "plunder gained" notice inside this method; the share goes to the lord and is set to 0 first, gold lost in a defeat stays vanilla
// Internal method and the PlunderedGold accessors by name, checked against 1.5.7.
[HarmonyPatch(typeof(MapEventParty), "CommitGoldChanges")]
internal class MapEventPartyCommitGoldChangesPatch
{
    private static readonly Func<MapEventParty, int> GetPlunderedGold =
        AccessTools.MethodDelegate<Func<MapEventParty, int>>(AccessTools.PropertyGetter(typeof(MapEventParty), "PlunderedGold"));
    private static readonly Action<MapEventParty, int> SetPlunderedGold =
        AccessTools.MethodDelegate<Action<MapEventParty, int>>(AccessTools.PropertySetter(typeof(MapEventParty), "PlunderedGold"));

    private static void Prefix(MapEventParty __instance)
    {
        if (!EnlistRules.IsEnlisted || __instance?.Party != PartyBase.MainParty
                                    || EnlistRules.Lord is not { IsAlive: true } lord || EnlistRules.LordParty is not { MapEvent: { } battle }
                                    || MobileParty.MainParty.MapEvent != battle)
            return;
        int gold = GetPlunderedGold(__instance);
        if (gold <= 0)
            return;
        SetPlunderedGold(__instance, 0);
        GiveGoldAction.ApplyBetweenCharacters(null, lord, gold, true);
        SaSLogger.Debug($"Plunder share of {gold} denars from the lord's battle given to {lord.Name}.");
    }
}

// SaS-FEATURE: No base-game battle renown or influence for the player while enlisted (lord's battles / own fights, each with its own switch) | gate: IsEnlisted + setting:LordBattleRenownEnabled / setting:EventBattleRenownEnabled | Prefix: sets the main party's renown and influence share to 0 before the results screen shows it and the game adds it; morale untouched
// Public method, checked against 1.5.7; called only from MapEvent.CalculateWinnerPartiesRenownInfluenceAndMoraleShares.
[HarmonyPatch(typeof(MapEventParty), nameof(MapEventParty.SetRenownInfluenceAndMoraleOnBattleEnd))]
internal class MapEventPartySetRenownInfluencePatch
{
    private static void Prefix(MapEventParty __instance, ref ExplainedNumber renown, ref ExplainedNumber influence)
    {
        if (!EnlistRules.IsEnlisted || __instance?.Party != PartyBase.MainParty)
            return;
        bool ownFight = EnlistRules.IsOwnFight;
        if (ownFight ? SubModule.Settings.EventBattleRenownEnabled : SubModule.Settings.LordBattleRenownEnabled)
            return;
        if (SaSLogger.IsDebugEnabled)
            SaSLogger.Debug($"Base-game battle reward blocked ({(ownFight ? "own fight" : "lord's battle")}): renown {renown.ResultNumber:0.##}, influence {influence.ResultNumber:0.##}.");
        renown = new ExplainedNumber(0f);
        influence = new ExplainedNumber(0f);
    }
}