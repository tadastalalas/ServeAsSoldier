using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using ServeAsSoldier.Compat;
using ServeAsSoldier.Diagnostics;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;

namespace ServeAsSoldier.Core;

// SaS-FEATURE: The lord's settlement stay counts for the player's party: while the lord's party is in a town, castle or village and the hidden main party waits outside it (no visit, no SaS event inside, not out on the map), every hour the player and the companions with him recover smithing stamina at the game's rate (with Better Smithing Continued: its inside-towns rate, Compat\BetterSmithingCompat.cs), and the player's body weight counts it as a settlement visit (wages: Models\SaSPartyWageModel) | gate: IsEnlisted + EnlistRules.StaySettlement | Hourly: vanilla's CraftingCampaignBehavior.HourlyTick and DynamicBodyCampaignBehavior only count heroes whose own party is inside a settlement
public partial class EnlistmentBehavior
{
    // Vanilla's hourly rate (5 + Smithing / 40, Athletics Stamina perk), private static in 1.5.7. Called, not copied: patches on it apply
    // (Better Smithing Continued sets it to 0 and recovers stamina itself: BetterSmithingCompat gives its rate instead).
    private static readonly Func<Hero, int>? StaminaHourlyRecovery = FindStaminaHourlyRecovery();

    // DynamicBodyCampaignBehavior.DailyTick: last settlement visit within a day → weight up (to 130% of the character's own), else down (to 70%).
    private static readonly AccessTools.FieldRef<DynamicBodyCampaignBehavior, CampaignTime>? LastSettlementVisitTime = FindLastSettlementVisitTime();

    // From HourlyTick. A visit or an SaS event puts the main party itself inside: vanilla counts it then.
    private static void TickSettlementStay()
    {
        if (EnlistRules.StaySettlement is not { } settlement)
            return;
        RecoverCraftingStamina(settlement);
        NoteSettlementVisit();
    }

    // Same step as vanilla's hourly tick, for every hero of the main party. Better Smithing Continued replaces vanilla's recovery: its inside-towns rate then (Compat\BetterSmithingCompat.cs).
    private static void RecoverCraftingStamina(Settlement settlement)
    {
        if (Campaign.Current.GetCampaignBehavior<ICraftingCampaignBehavior>() is not { } crafting)
            return;
        List<TroopRosterElement> roster = MobileParty.MainParty.MemberRoster.GetTroopRoster();
        for (int i = 0; i < roster.Count; i++)
        {
            if (roster[i].Character.HeroObject is not { } hero)
                continue;
            int max = crafting.GetMaxHeroCraftingStamina(hero);
            int stamina = crafting.GetHeroCraftingStamina(hero);
            if (stamina >= max)
                continue;
            int gain = BetterSmithingCompat.SettlementStayGain(hero) ?? StaminaHourlyRecovery?.Invoke(hero) ?? SubModule.Balance.CraftingStaminaHourlyFallback;
            if (gain <= 0)
            {
                if (SaSLogger.IsDebugEnabled)
                    SaSLogger.Debug($"Smithing stamina of {hero.Name}: {stamina} / {max}, hourly rate 0 (lord's party in {settlement.Name}).");
                continue;
            }
            int recovered = Math.Min(max, stamina + gain);
            crafting.SetHeroCraftingStamina(hero, recovered);
            if (SaSLogger.IsDebugEnabled)
                SaSLogger.Debug($"Smithing stamina of {hero.Name}: {stamina} -> {recovered} / {max} (lord's party in {settlement.Name}).");
        }
    }

    private static void NoteSettlementVisit()
    {
        if (LastSettlementVisitTime != null && Campaign.Current.GetCampaignBehavior<DynamicBodyCampaignBehavior>() is { } body)
            LastSettlementVisitTime(body) = CampaignTime.Now;
    }

    private static Func<Hero, int>? FindStaminaHourlyRecovery()
    {
        MethodInfo? method = AccessTools.Method(typeof(CraftingCampaignBehavior), "GetStaminaHourlyRecoveryRate", [typeof(Hero)]);
        if (method is { IsStatic: true } && method.ReturnType == typeof(int))
            return AccessTools.MethodDelegate<Func<Hero, int>>(method);
        SaSLogger.Warn("CraftingCampaignBehavior.GetStaminaHourlyRecoveryRate(Hero) not found: in the lord's settlement smithing stamina recovers Balance.CraftingStaminaHourlyFallback an hour.");
        return null;
    }

    private static AccessTools.FieldRef<DynamicBodyCampaignBehavior, CampaignTime>? FindLastSettlementVisitTime()
    {
        FieldInfo? field = AccessTools.Field(typeof(DynamicBodyCampaignBehavior), "_lastSettlementVisitTime");
        if (field is { IsStatic: false } && field.FieldType == typeof(CampaignTime))
            return AccessTools.FieldRefAccess<DynamicBodyCampaignBehavior, CampaignTime>(field);
        SaSLogger.Warn("DynamicBodyCampaignBehavior._lastSettlementVisitTime not found: the lord's settlement stays do not count as settlement visits for the player's body weight.");
        return null;
    }
}
