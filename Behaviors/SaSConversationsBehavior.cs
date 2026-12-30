using System.Collections.Generic;
using Helpers;
using ServeAsSoldier.Core;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Localization;

namespace ServeAsSoldier.Behaviors;

// SaS-FEATURE: Wanderer dialog lines — hire (free wanderer: "hire" line; another lord's wanderer, in his party or waiting in a town: "buy out" line naming that lord, contract price; as prisoner), tavern drinks, surgeon-duty bandaging | gate: IsEnlisted (drinks, surgeon); always (hiring; enlisted: EnlistRules.CompanionCap — 1 at tier 4, 2 at tier 5, clan limit from OfficerTier; greyed out with the tier needed).
internal class SaSConversationsBehavior : CampaignBehaviorBase
{
    private const string CoinIcon = "<img src=\"General\\Icons\\Coin@2x\" extend=\"8\">";

    private static readonly List<TextObject> _bodyParts =
    [
        Texts.BodyHead,
        Texts.BodyArm,
        Texts.BodyNeck,
        Texts.BodyChest,
        Texts.BodyLeg,
        Texts.BodyFoot,
        Texts.BodyHand,
        Texts.BodyBack,
    ];

    private Dictionary<Hero, CampaignTime> _lastDrink = new();

    public override void RegisterEvents() =>
        CampaignEvents.OnSessionLaunchedEvent.AddNonSerializedListener(this, OnSessionLaunched);

    // SyncData keys: sas_conversations_last_drink
    public override void SyncData(IDataStore dataStore)
    {
        dataStore.SyncData("sas_conversations_last_drink", ref _lastDrink);
        _lastDrink ??= new();
    }

    private void OnSessionLaunched(CampaignGameStarter starter)
    {
        AddHireWandererLines(starter);
        AddTavernDrinksLines(starter);
        AddSurgeonLines(starter);
        AddPrisonerHireLines(starter);
    }

    // hero_main_options → sas_companion_hire (refuse → lord_pretalk | price → sas_companion_hire_2 → pay / decline → lord_pretalk)
    // Free wanderer: "hire" line; another lord's wanderer: "buy out" line naming that lord.
    private static void AddHireWandererLines(CampaignGameStarter starter)
    {
        starter.AddPlayerLine("sas_hire_wanderer", "hero_main_options", "sas_companion_hire", Texts.Ids.HireWanderer, sas_hire_wanderer_on_condition, null, 100, sas_hire_wanderer_on_clickable_condition);
        starter.AddPlayerLine("sas_buy_out_wanderer", "hero_main_options", "sas_companion_hire", Texts.Ids.BuyOutWanderer, sas_buy_out_wanderer_on_condition, null, 100, sas_hire_wanderer_on_clickable_condition);
        starter.AddDialogLine("sas_companion_hire_response_a", "sas_companion_hire", "lord_pretalk", Texts.Ids.CompanionHireResponseA, sas_companion_hire_response_a_on_condition, null, 100);
        starter.AddDialogLine("sas_companion_hire_response_b", "sas_companion_hire", "lord_pretalk", Texts.Ids.CompanionHireResponseB, sas_companion_hire_response_b_on_condition, null, 99);
        starter.AddDialogLine("sas_companion_hire_response_c", "sas_companion_hire", "sas_companion_hire_2", Texts.Ids.CompanionHireResponseC, sas_companion_hire_response_c_on_condition, null, 97);
        starter.AddDialogLine("sas_companion_hire_response_d", "sas_companion_hire", "sas_companion_hire_2", Texts.Ids.CompanionHireResponseD, sas_companion_hire_response_d_on_condition, null, 96);
        starter.AddPlayerLine("sas_hire_wanderer_2_response_a", "sas_companion_hire_2", "lord_pretalk", Texts.Ids.HireWanderer2ResponseA, sas_hire_wanderer_2_response_a_on_condition, sas_hire_wanderer_2_response_a_on_consequence);
        starter.AddPlayerLine("sas_hire_wanderer_2_response_b", "sas_companion_hire_2", "lord_pretalk", Texts.Ids.HireWanderer2ResponseB, null, null);
    }

    private static bool sas_hire_wanderer_on_condition() =>
        Hero.OneToOneConversationHero is { } wanderer && CanOfferHire(wanderer) && Patron(wanderer) == null;

    // {SAS_PATRON} = the lord he is bought from (gendered title).
    private static bool sas_buy_out_wanderer_on_condition()
    {
        if (Hero.OneToOneConversationHero is not { } wanderer || !CanOfferHire(wanderer) || Patron(wanderer) is not { } patron)
            return false;
        StringHelpers.SetCharacterProperties("SAS_PATRON", patron.CharacterObject);
        return true;
    }

    // A wanderer outside the player clan and a free companion slot; not enlisted, only one of the player's faction out on the map.
    private static bool CanOfferHire(Hero wanderer) =>
        wanderer.IsWanderer && wanderer.Clan != Clan.PlayerClan && Clan.PlayerClan.Companions.Count < Clan.PlayerClan.CompanionLimit
        && (EnlistRules.IsEnlisted || (wanderer.MapFaction == Clan.PlayerClan.MapFaction && wanderer.CurrentSettlement == null));

    // The lord a wanderer is bought from: the leader of the party he serves in, else his clan's leader (a companion waiting in a town,
    // leading his own party, or a prisoner). Null = free wanderer.
    private static Hero? Patron(Hero wanderer)
    {
        Hero? leader = wanderer.PartyBelongedTo?.LeaderHero;
        if (leader != null && leader != wanderer)
            return leader;
        Hero? clanLeader = wanderer.CompanionOf?.Leader;
        return clanLeader != wanderer ? clanLeader : null;
    }
    
    // Enlisted with the tier's companion cap reached: greyed out with the first tier that allows one more.
    private static bool sas_hire_wanderer_on_clickable_condition(out TextObject? explanation)
    {
        explanation = EnlistRules.CanHireCompanion ? null : EnlistmentBehavior.NeedsTier(CompanionTierNeeded());
        return explanation == null;
    }

    // First tier whose companion cap is above the current companion count; OfficerTier at the latest.
    private static int CompanionTierNeeded()
    {
        int tier = EnlistmentState.Tier + 1;
        while (tier < EnlistRules.OfficerTier && EnlistRules.CompanionCapAt(tier) <= Clan.PlayerClan.Companions.Count)
            tier++;
        return tier;
    }

    private static bool sas_companion_hire_response_a_on_condition()
    {
        Hero? wanderer = Hero.OneToOneConversationHero;
        Hero? patron = wanderer != null ? Patron(wanderer) : null;
        if (wanderer == null || patron == null)
        {
            return false;
        }
        SetLordVariable(wanderer);
        return wanderer.GetRelation(patron) >= SubModule.Balance.HireLoyalRelation;
    }

    private static bool sas_companion_hire_response_b_on_condition() =>
        Hero.OneToOneConversationHero?.GetRelation(Hero.MainHero) <= SubModule.Balance.HireMinRelation;

    private static bool sas_companion_hire_response_c_on_condition()
    {
        Hero? wanderer = Hero.OneToOneConversationHero;
        if (wanderer == null || Patron(wanderer) == null)
        {
            return false;
        }
        SetLordVariable(wanderer);
        SetCostVariables(GetHireCost(wanderer));
        return true;
    }

    // Fallback price line: free wanderer (same split as GetHireCost).
    private static bool sas_companion_hire_response_d_on_condition()
    {
        Hero? wanderer = Hero.OneToOneConversationHero;
        if (wanderer == null || Patron(wanderer) != null)
        {
            return false;
        }
        SetCostVariables(GetHireCost(wanderer));
        return true;
    }

    private static bool sas_hire_wanderer_2_response_a_on_condition()
    {
        Hero? wanderer = Hero.OneToOneConversationHero;
        if (wanderer == null)
        {
            return false;
        }
        int cost = GetHireCost(wanderer);
        MBTextManager.SetTextVariable("GOLD_AMOUNT", cost + CoinIcon, false);
        return Hero.MainHero.Gold >= cost;
    }

    private static void sas_hire_wanderer_2_response_a_on_consequence() => HireWanderer(Hero.OneToOneConversationHero);

    // hero_main_options → sas_wanderer_tavern_drinks (refuse → lord_pretalk | accept → close_window)
    private void AddTavernDrinksLines(CampaignGameStarter starter)
    {
        starter.AddPlayerLine("sas_wanderer_tavern_drinks", "hero_main_options", "sas_wanderer_tavern_drinks", Texts.Ids.WandererTavernDrinks, sas_wanderer_tavern_drinks_on_condition, null);
        starter.AddDialogLine("sas_wanderer_tavern_drinks_response_a", "sas_wanderer_tavern_drinks", "lord_pretalk", Texts.Ids.WandererTavernDrinksResponseA, sas_wanderer_tavern_drinks_response_a_on_condition, null, 100);
        starter.AddDialogLine("sas_wanderer_tavern_drinks_response_b", "sas_wanderer_tavern_drinks", "lord_pretalk", Texts.Ids.WandererTavernDrinksResponseB, sas_wanderer_tavern_drinks_response_b_on_condition, null, 99);
        starter.AddDialogLine("sas_wanderer_tavern_drinks_response_d", "sas_wanderer_tavern_drinks", "lord_pretalk", Texts.Ids.WandererTavernDrinksResponseD, sas_wanderer_tavern_drinks_response_d_on_condition, null, 98);
        starter.AddDialogLine("sas_wanderer_tavern_drinks_response_c", "sas_wanderer_tavern_drinks", "close_window", Texts.Ids.WandererTavernDrinksResponseC, null, sas_wanderer_tavern_drinks_response_c_on_consequence, 97);
    }

    private static bool sas_wanderer_tavern_drinks_on_condition()
    {
        Hero? wanderer = Hero.OneToOneConversationHero;
        Settlement? lordSettlement = EnlistRules.LordParty?.CurrentSettlement;
        return wanderer != null && wanderer.IsWanderer && EnlistRules.IsEnlisted && lordSettlement != null && lordSettlement.IsTown && Hero.MainHero.Gold >= SubModule.Balance.DrinksCost;
    }

    private static bool sas_wanderer_tavern_drinks_response_a_on_condition() =>
        Hero.OneToOneConversationHero?.GetRelation(Hero.MainHero) <= SubModule.Balance.DrinksMinRelation;

    private bool sas_wanderer_tavern_drinks_response_b_on_condition()
    {
        Hero? wanderer = Hero.OneToOneConversationHero;
        return wanderer != null && IsDrunk(wanderer) && wanderer.Clan != null && wanderer.Clan != Clan.PlayerClan;
    }

    private bool sas_wanderer_tavern_drinks_response_d_on_condition()
    {
        Hero? wanderer = Hero.OneToOneConversationHero;
        return wanderer != null && IsDrunk(wanderer) && wanderer.Clan == Clan.PlayerClan;
    }

    private void sas_wanderer_tavern_drinks_response_c_on_consequence()
    {
        Hero wanderer = Hero.OneToOneConversationHero;
        GiveGoldAction.ApplyBetweenCharacters(Hero.MainHero, wanderer, SubModule.Balance.DrinksCost, false);
        _lastDrink[wanderer] = CampaignTime.Now;
        ApplyWandererRelation(wanderer, 1);
    }

    // hero_main_options → sas_wanderer_surgeon → close_window. Healing runs in the player-line consequence; the answers are flavour.
    private static void AddSurgeonLines(CampaignGameStarter starter)
    {
        starter.AddPlayerLine("sas_wanderer_surgeon", "hero_main_options", "sas_wanderer_surgeon", Texts.Ids.WandererSurgeon, sas_wanderer_surgeon_on_condition, sas_wanderer_surgeon_on_consequence);
        starter.AddDialogLine("sas_wanderer_surgeon_response_a", "sas_wanderer_surgeon", "close_window", Texts.Ids.WandererSurgeonResponseA, sas_wanderer_surgeon_response_a_on_condition, null, 100);
        starter.AddDialogLine("sas_wanderer_surgeon_response_b", "sas_wanderer_surgeon", "close_window", Texts.Ids.WandererSurgeonResponseB, sas_wanderer_surgeon_response_b_on_condition, null, 99);
    }

    private static bool sas_wanderer_surgeon_on_condition()
    {
        Hero? patient = Hero.OneToOneConversationHero;
        return patient != null && patient.IsWounded && !patient.IsPrisoner && EnlistRules.IsEnlisted && EnlistRules.LordParty != null && EnlistmentState.Duty == Duty.Surgeon;
    }

    private static void sas_wanderer_surgeon_on_consequence()
    {
        Hero patient = Hero.OneToOneConversationHero;
        if (patient.GetTraitLevel(DefaultTraits.Mercy) >= 0)
        {
            if (patient.IsWanderer)
            {
                ApplyWandererRelation(patient, 1);
            }
            else
            {
                ChangeRelationAction.ApplyPlayerRelation(patient, 1, false, true);
            }
        }
        int missingHp = patient.MaxHitPoints - patient.HitPoints;
        Hero.MainHero.AddSkillXp(DefaultSkills.Medicine, SubModule.Balance.SurgeonMedicineXpPerHp * missingHp);
        patient.HitPoints = patient.MaxHitPoints;
    }

    private static bool sas_wanderer_surgeon_response_a_on_condition()
    {
        Hero? patient = Hero.OneToOneConversationHero;
        return patient != null && patient.GetTraitLevel(DefaultTraits.Mercy) < 0 && patient.GetRelationWithPlayer() < SubModule.Balance.SurgeonRudeMaxRelation;
    }

    private static bool sas_wanderer_surgeon_response_b_on_condition()
    {
        MBTextManager.SetTextVariable("BODY_PART", _bodyParts.GetRandomElement(), false);
        return true;
    }

    // defeated_lord_answer → sas_prisoner_hire_response (deal → close_window | refuse → defeated_lord_answer)
    private static void AddPrisonerHireLines(CampaignGameStarter starter)
    {
        starter.AddPlayerLine("sas_prisoner_hire", "defeated_lord_answer", "sas_prisoner_hire_response", Texts.Ids.PrisonerHire, sas_prisoner_hire_on_condition, null);
        starter.AddDialogLine("sas_prisoner_hire_response_a", "sas_prisoner_hire_response", "close_window", Texts.Ids.PrisonerHireResponseA, sas_prisoner_hire_response_a_on_condition, sas_prisoner_hire_response_a_on_consequence, 100);
        starter.AddDialogLine("sas_prisoner_hire_response_b", "sas_prisoner_hire_response", "defeated_lord_answer", Texts.Ids.PrisonerHireResponseB, sas_prisoner_hire_response_b_on_condition, null, 99);
    }

    private static bool sas_prisoner_hire_on_condition()
    {
        Hero? prisoner = Hero.OneToOneConversationHero;
        if (prisoner == null || !prisoner.IsWanderer || prisoner.CompanionOf == null || prisoner.CompanionOf == Clan.PlayerClan || !EnlistRules.CanHireCompanion)
        {
            return false;
        }
        int cost = GetHireCost(prisoner);
        SetCostVariables(cost);
        return Hero.MainHero.Gold >= cost;
    }

    private static bool sas_prisoner_hire_response_a_on_condition() => !IsLoyalToPatron(Hero.OneToOneConversationHero);
    private static bool sas_prisoner_hire_response_b_on_condition() => IsLoyalToPatron(Hero.OneToOneConversationHero);
    private static void sas_prisoner_hire_response_a_on_consequence() => HireWanderer(Hero.OneToOneConversationHero);

    // Loyal = likes his patron clan's leader at least PrisonerHireLoyalRelation and not the player more. A leaderless patron clan counts as not loyal.
    private static bool IsLoyalToPatron(Hero? wanderer)
    {
        Hero? patron = wanderer?.CompanionOf?.Leader;
        if (wanderer == null || patron == null)
        {
            return false;
        }
        int patronRelation = wanderer.GetRelation(patron);
        return patronRelation >= SubModule.Balance.PrisonerHireLoyalRelation && wanderer.GetRelation(Hero.MainHero) <= patronRelation;
    }

    // (Level × HireCostPerLevel (bought out of another lord's service / free or prisoner) + battle-gear value × HireGearValueFactor) × (1 + positive
    // relation with his lord × HireLordRelationFactor). His lord = Patron (party leader, else his clan's leader).
    private static int GetHireCost(Hero wanderer)
    {
        Balance b = SubModule.Balance;
        Hero? lord = Patron(wanderer);
        int perLevel = lord != null && !wanderer.IsPrisoner ? b.HireCostPerLevelInParty : b.HireCostPerLevelFree;
        float cost = wanderer.Level * perLevel + GearValue(wanderer.CharacterObject.FirstBattleEquipment) * b.HireGearValueFactor;
        if (lord != null)
        {
            int relation = wanderer.GetRelation(lord);
            if (relation > 0)
                cost *= 1f + relation * b.HireLordRelationFactor;
        }
        return (int)cost;
    }

    private static int GearValue(Equipment equipment)
    {
        int value = 0;
        for (EquipmentIndex slot = EquipmentIndex.WeaponItemBeginSlot; slot < EquipmentIndex.NumEquipmentSetSlots; slot++)
            value += equipment[slot].ItemValue;
        return value;
    }

    private bool IsDrunk(Hero wanderer) =>
        _lastDrink.TryGetValue(wanderer, out CampaignTime lastDrink) && lastDrink.ElapsedDaysUntilNow <= SubModule.Balance.DrinksCooldownDays;

    // {LORD} = the lord he is bought from (Patron); empty when he is free.
    private static void SetLordVariable(Hero wanderer) =>
        MBTextManager.SetTextVariable("LORD", Patron(wanderer)?.EncyclopediaLinkWithName ?? TextObject.GetEmpty(), false);

    private static void SetCostVariables(int cost)
    {
        MBTextManager.SetTextVariable("GOLD", cost);
        MBTextManager.SetTextVariable("COIN", CoinIcon, false);
    }

    // Pays the hire cost and moves him into the player clan and party; he keeps his own gear (the price includes its value). Enlisted: his gear is noted for the kit hand-in.
    private static void HireWanderer(Hero wanderer)
    {
        GiveGoldAction.ApplyBetweenCharacters(Hero.MainHero, wanderer, GetHireCost(wanderer), false);
        AddCompanionAction.Apply(Clan.PlayerClan, wanderer);
        AddHeroToPartyAction.Apply(wanderer, MobileParty.MainParty, true);
        if (EnlistRules.IsEnlisted)
            EnlistmentBehavior.StoreCompanionGear(wanderer.CharacterObject);
    }

    // Pre-existing workaround kept as-is: relation is applied with CompanionOf cleared so vanilla treats him as a clan-less wanderer.
    private static void ApplyWandererRelation(Hero wanderer, int change)
    {
        Clan? clan = wanderer.Clan;
        wanderer.CompanionOf = null;
        ChangeRelationAction.ApplyPlayerRelation(wanderer, change, false, true);
        wanderer.CompanionOf = clan;
    }
}