using System;
using System.Collections.Generic;
using System.Text;
using ServeAsSoldier.Compat;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.Core;
using TaleWorlds.Engine;
using TaleWorlds.Localization;

namespace ServeAsSoldier.Core;

// SaS-FEATURE: Daily duty rewards (skill XP per duty, lord's troop XP (Sergeant duty, Drill Sergeant, Combat Tips, Raise the Meek), Military Tradition service XP, Parade relation in an army, rare focus/attribute point), promotion conversation (one speech per tier; below OfficerTier a regular one tier above brings it, else the lord with an exception line; lord only from OfficerTier), duty description in party_wait | gate: IsEnlisted
public partial class EnlistmentBehavior
{
    // Vanilla focus cap per skill.
    private const int MaxFocusPerSkill = 5;
    private const string LevelUpSound = "event:/ui/notification/levelup";

    // ---------- service XP ----------

    // Enlistment XP only (daily tick, battles, missions, prisoners, arena bonus, sas.add_xp); reputation is earned apart (Reputation.cs).
    // source: SaSApiHooks.Xp* id; another mod may change the amount (public API ServiceXpFilter; not console XP). victim: the troop hit or beaten. Returns the XP added.
    internal static int AddServiceXp(int xp, string source, CharacterObject? victim = null)
    {
        int granted = SaSApiHooks.FilterServiceXp(xp, source, victim);
        EnlistmentState.Xp += granted;
        return granted;
    }
    
    // XP on reaching a tier: one over the previous tier's threshold (DailyTick ranks up on XP > threshold); 0 at tier 1.
    internal static int TierStartXp(int tier) => tier > 1 ? EnlistmentState.NextLevelXp[tier - 1] + 1 : 0;

    // Service XP earned within the current tier (above its starting XP): kept by a past-service record and an interrupted service (JoiningXp).
    internal static int TierXpEarned() => Math.Max(0, EnlistmentState.Xp - TierStartXp(EnlistmentState.Tier));

    // sas.tier / sas.demote: the tier at its starting XP, no promotion dialog; a duty the tier no longer allows falls back to grunt work.
    internal static void SetTier(int tier)
    {
        EnlistmentState.Tier = tier;
        EnlistmentState.Xp = TierStartXp(tier);
        if (DutyBlockReason(EnlistmentState.Duty) != null)
            EnlistmentState.Duty = Duty.GruntWork;
        UpdateDailyWage();
    }

    // sas.remove_xp: service XP only (reputation unchanged), never below the current tier's starting XP. When a raised rank setting put that above
    // the XP already, the XP stays: taking XP away must never add some.
    internal static void RemoveServiceXp(int xp) =>
        EnlistmentState.Xp = Math.Max(Math.Min(EnlistmentState.Xp, TierStartXp(EnlistmentState.Tier)), EnlistmentState.Xp - xp);
    
    // ---------- daily duty (DailyTick) ----------

    private static void GrantDailyDutyXp()
    {
        Hero hero = Hero.MainHero;
        Duty duty = EnlistmentState.Duty;
        TrainLordTroops(hero, duty == Duty.Sergeant);
        if (ApplyDutySkillXp(hero, duty) is not { } focusSkill)
            return;
        Balance b = SubModule.Balance;
        int focusChance = duty == Duty.Diplomat ? b.DutyDiplomatFocusChancePercent : b.DutyFocusChancePercent;
        if (MBRandom.RandomInt(100) < focusChance)
            GrantFocusOrAttribute(hero, focusSkill,
                new TextObject(Texts.Ids.DutyFocusPointGained),
                new TextObject(Texts.Ids.DutyAttributePointGained),
                true);
    }

    // Daily skill XP of the duty; returns the skill that can earn a focus point (null when idle).
    private static SkillObject? ApplyDutySkillXp(Hero hero, Duty duty)
    {
        Balance b = SubModule.Balance;
        switch (duty)
        {
            case Duty.GruntWork:
                hero.AddSkillXp(DefaultSkills.Athletics, b.DutyGruntAthleticsXp);
                hero.AddSkillXp(DefaultSkills.Engineering, b.DutyGruntEngineeringXp);
                return DefaultSkills.Athletics;
            case Duty.GuardDuty:
                hero.AddSkillXp(DefaultSkills.Scouting, b.DutyGuardScoutingXp);
                hero.AddSkillXp(DefaultSkills.Tactics, b.DutyGuardTacticsXp);
                return DefaultSkills.Scouting;
            case Duty.Cook:
                hero.AddSkillXp(DefaultSkills.Steward, b.DutyCookStewardXp);
                hero.AddSkillXp(DefaultSkills.Medicine, b.DutyCookMedicineXp);
                return DefaultSkills.Steward;
            case Duty.Surgeon:
                hero.AddSkillXp(DefaultSkills.Medicine, b.DutySurgeonMedicineXp);
                return DefaultSkills.Medicine;
            case Duty.Engineer:
                hero.AddSkillXp(DefaultSkills.Engineering, b.DutyEngineerEngineeringXp);
                return DefaultSkills.Engineering;
            case Duty.Quartermaster:
                hero.AddSkillXp(DefaultSkills.Steward, b.DutyQuartermasterStewardXp);
                return DefaultSkills.Steward;
            case Duty.Scout:
                // Scouting XP comes only from the lord's party (HeroDeveloperPatch duty mirror).
                return DefaultSkills.Scouting;
            case Duty.Sergeant:
                hero.AddSkillXp(DefaultSkills.Leadership, b.DutySergeantLeadershipXp);
                return DefaultSkills.Leadership;
            case Duty.Strategist:
                hero.AddSkillXp(DefaultSkills.Tactics, b.DutyStrategistTacticsXp);
                return DefaultSkills.Tactics;
            case Duty.Artisan:
                hero.AddSkillXp(DefaultSkills.Crafting, b.DutyArtisanCraftingXp);
                hero.AddSkillXp(DefaultSkills.Trade, b.DutyArtisanTradeXp);
                return DefaultSkills.Crafting;
            case Duty.SpecialProvisioner:
                hero.AddSkillXp(DefaultSkills.Roguery, b.DutyProvisionerRogueryXp);
                hero.AddSkillXp(DefaultSkills.Charm, b.DutyProvisionerCharmXp);
                return DefaultSkills.Roguery;
            case Duty.Diplomat:
                hero.AddSkillXp(DefaultSkills.Charm, b.DutyDiplomatCharmXp);
                hero.AddSkillXp(DefaultSkills.Leadership, b.DutyDiplomatLeadershipXp);
                hero.AddSkillXp(DefaultSkills.Steward, b.DutyDiplomatStewardXp);
                hero.AddSkillXp(DefaultSkills.Trade, b.DutyDiplomatTradeXp);
                hero.AddSkillXp(DefaultSkills.Tactics, b.DutyDiplomatTacticsXp);
                return DefaultSkills.Charm;
            case Duty.Suttler:
                hero.AddSkillXp(DefaultSkills.Trade, b.DutySuttlerTradeXp);
                hero.AddSkillXp(DefaultSkills.Steward, b.DutySuttlerStewardXp);
                return DefaultSkills.Trade;
            default:
                return null;
        }
    }

    // Daily XP to the lord's upgradeable regulars: Sergeant duty (+ Drill Sergeant, + Seven Veterans for tier >= PerkSevenVeteransMinTier), Combat Tips (all), Raise the Meek (tier <= PerkRaiseTheMeekMaxTier); each perk's total named in a chat line.
    // Added one source at a time to measure what each really gave: vanilla caps a stack's XP at its upgrade cost (PartyBase.OnXpChanged), and step-by-step capping ends where one add would.
    private static void TrainLordTroops(Hero hero, bool sergeant)
    {
        Balance b = SubModule.Balance;
        int dutyXp = sergeant ? b.DutySergeantTroopXp : 0;
        int drillXp = sergeant && hero.GetPerkValue(DefaultPerks.Steward.DrillSergant) ? b.PerkDrillSergeantTroopXp : 0;
        int vetXp = sergeant && hero.GetPerkValue(DefaultPerks.Steward.SevenVeterans) ? b.PerkSevenVeteransTroopXp : 0;
        int tipsXp = hero.GetPerkValue(DefaultPerks.Leadership.CombatTips) ? b.PerkCombatTipsTroopXp : 0;
        int meekXp = hero.GetPerkValue(DefaultPerks.Leadership.RaiseTheMeek) ? b.PerkRaiseTheMeekTroopXp : 0;
        if ((dutyXp + drillXp + tipsXp == 0 && meekXp == 0 && vetXp == 0) || EnlistRules.LordParty?.MemberRoster is not { } roster)
            return;
        int drillTotal = 0, vetTotal = 0, tipsTotal = 0, meekTotal = 0;
        List<TroopRosterElement> troops = roster.GetTroopRoster();
        for (int i = 0; i < troops.Count; i++)
        {
            CharacterObject troop = troops[i].Character;
            if (troop.IsHero || troop.UpgradeTargets is not { Length: > 0 })
                continue;
            AddTroopXp(roster, troop, dutyXp);
            drillTotal += AddTroopXp(roster, troop, drillXp);
            if (troop.Tier >= b.PerkSevenVeteransMinTier)
                vetTotal += AddTroopXp(roster, troop, vetXp);
            tipsTotal += AddTroopXp(roster, troop, tipsXp);
            if (troop.Tier <= b.PerkRaiseTheMeekMaxTier)
                meekTotal += AddTroopXp(roster, troop, meekXp);
        }
        if (EnlistRules.Lord is not { } lord)
            return;
        PerkMessages.ShowTroopXp(DefaultPerks.Steward.DrillSergant, lord, drillTotal);
        PerkMessages.ShowTroopXp(DefaultPerks.Steward.SevenVeterans, lord, vetTotal);
        PerkMessages.ShowTroopXp(DefaultPerks.Leadership.CombatTips, lord, tipsTotal);
        PerkMessages.ShowTroopXp(DefaultPerks.Leadership.RaiseTheMeek, lord, meekTotal);
    }

    // XP the stack really gained (after vanilla's cap).
    private static int AddTroopXp(TroopRoster roster, CharacterObject troop, int xp)
    {
        if (xp <= 0)
            return 0;
        int before = roster.GetElementXp(troop);
        roster.AddXpToTroop(troop, xp);
        return roster.GetElementXp(troop) - before;
    }

    // Player's daily perk rewards while enlisted: Military Tradition service XP, Parade relation roll in an army.
    private static void GrantDailyPerkRewards(Hero lord)
    {
        Hero hero = Hero.MainHero;
        Balance b = SubModule.Balance;
        if (hero.GetPerkValue(DefaultPerks.OneHanded.MilitaryTradition))
        {
            int xp = AddServiceXp(b.PerkMilitaryTraditionDailyXp, SaSApiHooks.XpPerk);
            PerkMessages.ShowServiceXp(hero, DefaultPerks.OneHanded.MilitaryTradition, xp);
        }
        if (hero.GetPerkValue(DefaultPerks.Charm.Parade) && MBRandom.RandomInt(100) < b.PerkParadeChancePercent && RandomArmyLord() is { } armyLord)
        {
            ChangeRelationAction.ApplyPlayerRelation(armyLord, 1, true, true);
            PerkMessages.ShowRelation(DefaultPerks.Charm.Parade, armyLord, 1);
        }
    }

    // Even pick among the leaders of the lord's army parties (the enlisted lord included, the player not); null outside an army.
    private static Hero? RandomArmyLord()
    {
        if (EnlistRules.LordParty?.Army is not { } army)
            return null;
        Hero? pick = null;
        int count = 0;
        for (int i = 0; i < army.Parties.Count; i++)
        {
            if (army.Parties[i].LeaderHero is { } leader && leader != Hero.MainHero && MBRandom.RandomInt(++count) == 0)
                pick = leader;
        }
        return pick;
    }

    // Focus point in the skill; once that skill's focus is full, a point in its governing attribute instead.
    // focusText takes {SKILL}, attributeText {ATTRIBUTE}; no toast/sound when notify is false. Shared with the arena sparring mission.
    internal static void GrantFocusOrAttribute(Hero hero, SkillObject skill, TextObject focusText, TextObject attributeText, bool notify)
    {
        HeroDeveloper developer = hero.HeroDeveloper;
        TextObject message;
        if (developer.GetFocus(skill) < MaxFocusPerSkill)
        {
            developer.AddFocus(skill, 1, false);
            focusText.SetTextVariable("SKILL", skill.Name.ToString());
            message = focusText;
        }
        else
        {
            CharacterAttribute attribute = GetPrimaryAttribute(skill);
            developer.AddAttribute(attribute, 1, false);
            attributeText.SetTextVariable("ATTRIBUTE", attribute.Name.ToString());
            message = attributeText;
        }
        if (!notify)
            return;
        MBInformationManager.AddQuickInformation(message, 0, hero.CharacterObject, null, "");
        SoundEvent.PlaySound2D(SoundEvent.GetEventIdFromString(LevelUpSound));
    }
    
    private static CharacterAttribute GetPrimaryAttribute(SkillObject skill)
    {
        if (skill == DefaultSkills.OneHanded || skill == DefaultSkills.TwoHanded || skill == DefaultSkills.Polearm)
            return DefaultCharacterAttributes.Vigor;
        if (skill == DefaultSkills.Bow || skill == DefaultSkills.Crossbow || skill == DefaultSkills.Throwing)
            return DefaultCharacterAttributes.Control;
        if (skill == DefaultSkills.Tactics || skill == DefaultSkills.Scouting || skill == DefaultSkills.Roguery)
            return DefaultCharacterAttributes.Cunning;
        if (skill == DefaultSkills.Charm || skill == DefaultSkills.Leadership || skill == DefaultSkills.Trade)
            return DefaultCharacterAttributes.Social;
        if (skill == DefaultSkills.Steward || skill == DefaultSkills.Medicine || skill == DefaultSkills.Engineering)
            return DefaultCharacterAttributes.Intelligence;
        // Riding, Athletics, Crafting and any unknown skill.
        return DefaultCharacterAttributes.Endurance;
    }

    // ---------- rank names & privileges (party_wait rank line, Service record) ----------

    // Vanilla troop tier icons exist for tiers 1–7 (CampaignUIHelper.GetCharacterTierData).
    private const string TierIconFormat = "<img src=\"General\\TroopTierIcons\\icon_tier_{0}\" extend=\"8\"> ";
    private const int TierIconMaxTier = 7;

    // One name per tier; tiers past the list keep the last name.
    private static readonly TextObject[] _rankNames =
    [
        Texts.Private,
        Texts.Soldier,
        Texts.Corporal,
        Texts.Sergeant,
        Texts.Veteran,
        Texts.Captain,
        Texts.Champion,
    ];
    private static readonly TextObject _privilegesNowHeader = Texts.AllowedAtYourRank;
    private static readonly TextObject _privilegesLaterHeader = Texts.UnlockedByLaterRanks;

    internal static TextObject RankName(int tier) => _rankNames[tier < 1 ? 0 : tier > _rankNames.Length ? _rankNames.Length - 1 : tier - 1];

    // "<icon> [Tier 4] Sergeant"; withIcon false for plain-text widgets (popup title).
    internal static string RankTitle(int tier, bool withIcon)
    {
        TextObject title = new(Texts.Ids.RankTitleWithTier);
        title.SetTextVariable("ICON", withIcon && tier >= 1 && tier <= TierIconMaxTier ? string.Format(TierIconFormat, tier) : "");
        title.SetTextVariable("TIER", tier);
        title.SetTextVariable("RANK", RankName(tier));
        return title.ToString();
    }

    // Service record: bold "allowed now" / "unlocked later" blocks, one privilege per line, a blank line after each; thresholds from Balance, tier order.
    internal static void AppendRankPrivileges(StringBuilder text)
    {
        StringBuilder now = new();
        StringBuilder later = new();
        for (int tier = 1; tier <= EnlistRules.MaxTier; tier++)
            AppendPrivilegesAt(tier, now, later);
        text.Append(Bold(_privilegesNowHeader)).Append('\n').Append(now).Append('\n');
        if (later.Length > 0)
            text.Append(Bold(_privilegesLaterHeader)).Append('\n').Append(later).Append('\n');
    }

    private static void AppendPrivilegesAt(int tier, StringBuilder now, StringBuilder later)
    {
        Balance b = SubModule.Balance;
        if (tier == 1)
            AppendPrivilege(tier, Texts.WageAndKitADaily, now, later);
        if (tier == b.VisitSettlementMinTier)
            AppendPrivilege(tier, Texts.TownVisitsLeaveTheCamp, now, later);
        if (tier == b.BaitMinTier)
            AppendPrivilege(tier, Texts.BaitRunsRideOutAlone, now, later);
        if (tier == b.CavalryVillagerMinTier)
            AppendPrivilege(tier, Texts.VillagerRaidsLeadTheLord, now, later);
        if (tier == b.CavalryCaravanMinTier)
            AppendPrivilege(tier, Texts.CaravanRaidsLeadTheLord, now, later);
        if (tier == b.CompanionMinTier)
        {
            TextObject companions = new(Texts.Ids.CompanionsKeepUpToCompanions);
            companions.SetTextVariable("COUNT", EnlistRules.CompanionCapAt(EnlistRules.HasTier(tier) ? EnlistmentState.Tier : tier));
            AppendPrivilege(tier, companions, now, later);
        }
        if (tier == b.DutySergeantMinTier)
            AppendPrivilege(tier, Texts.SergeantDutyDrillTheLord, now, later);
        if (tier == b.DutyStrategistMinTier)
            AppendPrivilege(tier, Texts.StrategistDutyDailyTacticsXP, now, later);
        if (tier == b.OfficerTier)
        {
            AppendPrivilege(tier, Texts.OfficerCommandAFormationAnd, now, later);
            AppendPrivilege(tier, Texts.BaggageTakeYourOwn, now, later);
        }
        if (tier == b.MaxTier)
            AppendPrivilege(tier, Texts.ChampionTheWeaponsmithGearOf, now, later);
    }

    // Reached: "- text"; later: "<icon>[Tier 5] Veteran: text".
    private static void AppendPrivilege(int unlockTier, TextObject privilege, StringBuilder now, StringBuilder later)
    {
        if (EnlistRules.HasTier(unlockTier))
        {
            now.Append("- ").Append(privilege.ToString()).Append('\n');
            return;
        }
        TextObject line = new(Texts.Ids.RankWithText);
        line.SetTextVariable("RANK", RankTitle(unlockTier, true));
        line.SetTextVariable("TEXT", privilege);
        later.Append(line.ToString()).Append('\n');
    }
    
    // ---------- promotion (DailyTick rank-up, SaSConversation.Promotion) ----------

    // One speech per tier reached (several ranks in one day: the highest). Below OfficerTier a regular above the player brings it; with none, the lord adds an exception line.
    private static DialogFlow CreatePromotionDialog(bool bySoldier)
    {
        if (bySoldier)
            return CreateSoldierPromotionDialog();
        TextObject intro = PromotionSpeech(EnlistmentState.Tier);
        DialogFlow flow = DialogFlow.CreateDialogFlow("start", LordDialogPriority)
            .NpcLine(intro)
            .Condition(() => LordConversationOnCondition(intro, SaSConversation.Promotion))
            .Consequence(ApplyPromotion);
        if (!EnlistRules.IsOfficer)
            flow.NpcLine(Texts.SuchNewsUsuallyComesFrom);
        AddUnlockLines(flow, false);
        return flow
            .BeginPlayerOptions()
            .PlayerOption(Texts.ItIsAnHonorMy)
            .CloseDialog()
            .PlayerOption(Texts.IWillNotLetYou)
            .CloseDialog()
            .EndPlayerOptions()
            .CloseDialog();
    }

    // Voiced: no player name, no gendered words; privileges follow as separate lines (AddUnlockLines).
    private static TextObject PromotionSpeech(int tier)
    {
        if (tier >= EnlistRules.MaxTier)
            return Texts.ThereIsNoOneIn;
        if (tier >= EnlistRules.OfficerTier)
            return Texts.YouHaveProvenYourselfAgain;
        return tier switch
        {
            <= 2 => Texts.YouVeStoodYourGround,
            3 => Texts.TheMenSpeakWellOf,
            4 => Texts.YouHaveBledForThis,
            _ => Texts.TheYoungerSoldiersLookTo,
        };
    }

    // Lowest-tier regular of the lord's party above the player's new tier (wounded too, ties at random); null from OfficerTier or if there is none.
    // Also picks his pose: wounded by his troop's wounded share, else proud.
    private static CharacterObject? PromotionSoldier(Hero lord)
    {
        if (EnlistRules.IsOfficer || lord.PartyBelongedTo is not { } party)
            return null;
        int best = -1;
        int ties = 0;
        List<TroopRosterElement> troops = party.MemberRoster.GetTroopRoster();
        for (int i = 0; i < troops.Count; i++)
        {
            CharacterObject troop = troops[i].Character;
            if (troop.IsHero || troop.Tier <= EnlistmentState.Tier)
                continue;
            if (best < 0 || troop.Tier < troops[best].Character.Tier)
            {
                best = i;
                ties = 1;
            }
            else if (troop.Tier == troops[best].Character.Tier && MBRandom.RandomInt(++ties) == 0)
                best = i;
        }
        if (best < 0)
            return null;
        TroopRosterElement speaker = troops[best];
        EnlistmentState.PromotionSpeakerPose = MBRandom.RandomInt(speaker.Number) < speaker.WoundedNumber
            ? _woundedPoses[MBRandom.RandomInt(_woundedPoses.Length)]
            : ProudPose;
        return speaker.Character;
    }

    private static void ClearPromotionSpeaker()
    {
        EnlistmentState.PromotionSpeaker = null;
        EnlistmentState.PromotionSpeakerPose = null;
    }

    private static DialogFlow CreateSoldierPromotionDialog()
    {
        DialogFlow flow = DialogFlow.CreateDialogFlow("start", LordDialogPriority)
            .NpcLine(SoldierPromotionSpeech(EnlistmentState.Tier))
            .Condition(SoldierPromotionOnCondition)
            .Consequence(ApplyPromotion);
        AddUnlockLines(flow, true);
        return flow
            .BeginPlayerOptions()
            .PlayerOption(Texts.ThankYouIWillNot)
            .CloseDialog()
            .PlayerOption(Texts.TonightTheFirstRoundIs)
            .CloseDialog()
            .EndPlayerOptions()
            .CloseDialog();
    }

    private static bool SoldierPromotionOnCondition() =>
        EnlistRules.IsEnlisted && Hero.OneToOneConversationHero == null && EnlistmentState.Conversation == SaSConversation.Promotion;

    // Voiced: no player name, no words that depend on the player's or the lord's gender.
    private static TextObject SoldierPromotionSpeech(int tier) => tier switch
    {
        <= 2 => Texts.WordCameDownFromThe,
        3 => Texts.WellLookAtYouThe,
        4 => Texts.IRememberWhenYouCouldn,
        _ => Texts.TheYoungerOnesAlreadyLook,
    };
    
    // Tier before the rank-up being offered; set by OfferPromotion right before the conversation opens.
    private static int _promotedFromTier;
    // Vanilla conversation idle names (CharacterHelper.GetStandingBodyIdle).
    private static readonly string[] _woundedPoses = ["weary", "weary2"];
    private const string ProudPose = "warrior2";

    private static bool CrossedTier(int tier) => _promotedFromTier < tier && EnlistmentState.Tier >= tier;

    // One extra line per privilege the rank-up reached (thresholds from Balance); officer lines last and they cover companions. Voiced: no names, no gendered words.
    private static void AddUnlockLines(DialogFlow flow, bool bySoldier)
    {
        Balance b = SubModule.Balance;
        bool officer = CrossedTier(b.OfficerTier);
        if (CrossedTier(b.VisitSettlementMinTier))
            flow.NpcLine(bySoldier
                ? Texts.AndOneMoreThingYou
                : Texts.YouHaveAlsoEarnedMy);
        if (CrossedTier(b.BaitMinTier))
            flow.NpcLine(bySoldier
                ? Texts.AndIfYouVeA
                : Texts.YouMayAlsoRideOut);
        if (CrossedTier(b.CavalryVillagerMinTier))
            flow.NpcLine(bySoldier
                ? Texts.AndTheLordTrustsYou
                : Texts.IAlsoTrustYouWith);
        if (CrossedTier(b.CavalryCaravanMinTier))
            flow.NpcLine(bySoldier
                ? Texts.EnemyCaravansTooNowWhen
                : Texts.YouMayNowLeadMy);
        int oldCap = EnlistRules.CompanionCapAt(_promotedFromTier);
        if (!officer && EnlistRules.CompanionCapAt(EnlistmentState.Tier) > oldCap)
            flow.NpcLine(oldCap == 0
                ? bySoldier
                    ? Texts.TheLordAlsoSaysYou
                    : Texts.IfThereIsABlade
                : bySoldier
                    ? Texts.AndYouMayKeepAnother
                    : Texts.YouMayAlsoKeepAnother);
        if (CrossedTier(b.DutySergeantMinTier))
            flow.NpcLine(bySoldier
                ? Texts.YouCanAskTheLord
                : Texts.YouMayNowAskMe);
        if (CrossedTier(b.DutyStrategistMinTier))
            flow.NpcLine(bySoldier
                ? Texts.TheLordMayEvenWant
                : Texts.IfYouHaveAHead);
        if (officer)
        {
            flow.NpcLine(Texts.HearMeWellForThis);
            flow.NpcLine(Texts.YouMayAlsoRecruitMen);
        }
    }
    
    // Relation bonus scales with the new tier; the map stays paused after the conversation.
    private static void ApplyPromotion()
    {
        ClearConversation();
        if (EnlistRules.Lord is { } lord)
            ChangeRelationAction.ApplyPlayerRelation(lord, SubModule.Balance.EnlistPromotionRelationPerTier * EnlistmentState.Tier, true, true);
        Campaign.Current.TimeControlMode = CampaignTimeControlMode.Stop;
    }

    // ---------- duty description (party_wait status text) ----------

    private static string GetDutyDescription(Duty duty) => DutyText(duty).ToString();

    // Also the public API's snapshot DutyDescription.
    internal static TextObject DutyText(Duty duty) => duty switch
    {
        Duty.GruntWork => Texts.GruntWorkHaulingDiggingAnd,
        Duty.GuardDuty => Texts.GuardDutyYouStandWatch,
        Duty.Cook => Texts.CookYouFeedTheCamp,
        Duty.Surgeon => Texts.SurgeonYouTendTheParty,
        Duty.Engineer => Texts.EngineerThePartyReliesOn,
        Duty.Quartermaster => Texts.QuartermasterYouKeepTheParty,
        Duty.Scout => Texts.ScoutYouLeadTheScouting,
        Duty.Sergeant => Texts.SergeantYouDrillTheMen,
        Duty.Strategist => Texts.StrategistYouSpendYourDays,
        Duty.Artisan => Texts.ArtisanYouWorkWithThe,
        Duty.SpecialProvisioner => Texts.ProvisionerYouKnowABuyer,
        Duty.Diplomat => Texts.DiplomatYouSpeakForThe,
        Duty.Suttler => Texts.SuttlerWithAFewPack,
        Duty.FirstMate => Texts.FirstMateYouKeepThe,
        Duty.Navigator => Texts.NavigatorYouChartTheCourse,
        _ => Texts.NoDutyYouPassThe,
    };
}