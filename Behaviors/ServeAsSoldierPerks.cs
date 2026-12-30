using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using HarmonyLib;
using ServeAsSoldier.Core;
using ServeAsSoldier.Diagnostics;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.Core;
using TaleWorlds.Localization;

namespace ServeAsSoldier.Behaviors;

// SaS-FEATURE: Perk descriptions list the extra SaS effect of 33 vanilla perks (perk-choice popup; character-screen tooltip via CampaignUIHelperPatch) | gate: always
internal class ServeAsSoldierPerks : CampaignBehaviorBase
{
    // PropertyObject.Description is get-only; the text is replaced through its private backing field.
    private static readonly FieldInfo? DescriptionField = AccessTools.Field(typeof(PropertyObject), "_description");

    public override void RegisterEvents() =>
        CampaignEvents.OnSessionLaunchedEvent.AddNonSerializedListener(this, _ => AppendPerkDescriptions());

    // No saved state.
    public override void SyncData(IDataStore dataStore) { }

    // The vanilla perks with an SaS effect and the line appended to their description (numbers from Balance); also listed by sas.perk.
    internal static (PerkObject Perk, TextObject Effect)[] SaSPerkEffects()
    {
        Balance b = SubModule.Balance;
        return
        [
            (DefaultPerks.OneHanded.Duelist, Text(Texts.Ids.PerkTournamentXp, "PERCENT", Percent(b.PerkDuelistTournamentXpFactor - 1f))),
            (DefaultPerks.OneHanded.Trainer, Text(Texts.Ids.PerkDamageXpFactor, "FACTOR", Number(b.PerkTrainerDamageFactor))),
            (DefaultPerks.TwoHanded.ShowOfStrength, Text(Texts.Ids.PerkTwoHandedKnockDownRenown, "RENOWN", Number(b.PerkShowOfStrengthRenown))),
            (DefaultPerks.TwoHanded.BaptisedInBlood, Text(Texts.Ids.PerkLowHpMeleeKillRenown, "PERCENT", Percent(b.PerkBaptisedInBloodHealthRatio))
                .SetTextVariable("RENOWN", Number(b.PerkBaptisedInBloodRenown))),
            (DefaultPerks.Polearm.Phalanx, Text(Texts.Ids.PerkPolearmKnockBackRenown, "RENOWN", Number(b.PerkPhalanxRenown))),
            (DefaultPerks.Polearm.StandardBearer, Text(Texts.Ids.PerkWagesIncreased, "PERCENT", Percent(b.PerkStandardBearerWageFactor - 1f))),
            (DefaultPerks.Bow.RenownedArcher, Text(Texts.Ids.PerkBowKillRenown, "RENOWN", Number(b.PerkRenownedArcherRenown))),
            (DefaultPerks.Bow.BullsEye, Texts.PerkBowHeadshotXp),
            (DefaultPerks.Crossbow.LongShots, Text(Texts.Ids.PerkLongCrossbowShotXp, "DISTANCE", Number(b.PerkLongShotsMinDistance))),
            (DefaultPerks.Crossbow.Steady, Texts.PerkMountedCrossbowXp),
            (DefaultPerks.Crossbow.DonkeysSwiftness, Text(Texts.Ids.PerkMovingTargetCrossbowXp, "SPEED", Number(b.PerkDonkeysSwiftnessMinTargetSpeed))),
            (DefaultPerks.Crossbow.PeasantLeader, Text(Texts.Ids.PerkRecruitTrainingProgress, "PERCENT", Percent(b.PerkPeasantLeaderTrainingProgressFactor - 1f))),
            (DefaultPerks.Throwing.HeadHunter, Text(Texts.Ids.PerkThrowingHeroKill, "GOLD", b.PerkHeadHunterGold.ToString(CultureInfo.InvariantCulture))),
            (DefaultPerks.Throwing.SlingingCompetitions, Text(Texts.Ids.PerkThrowingTrainingKillRenown, "RENOWN", Number(b.PerkSlingingCompetitionsRenown))),
            (DefaultPerks.Throwing.PerfectTechnique, Text(Texts.Ids.PerkLongThrowXp, "DISTANCE", Number(b.PerkPerfectTechniqueMinDistance))),
            (DefaultPerks.Charm.Camaraderie, Text(Texts.Ids.PerkLordReputationFactor, "FACTOR", Number(b.PerkCamaraderieLordReputationFactor))),
            (DefaultPerks.Charm.PublicSpeaker, new TextObject(Texts.Ids.PerkEasierArguments)),
            (DefaultPerks.Crossbow.Sheriff, Texts.PerkCrossbowHeadshotXp),
            (DefaultPerks.Crossbow.RenownMarksmen, Text(Texts.Ids.PerkCrossbowKillRenown, "RENOWN", Number(b.PerkRenownMarksmenRenown))),
            (DefaultPerks.Throwing.LongReach, Text(Texts.Ids.PerkKillRenownIncreased, "PERCENT", Percent(b.PerkLongReachKillRenownFactor - 1f))),
            (DefaultPerks.OneHanded.MilitaryTradition, Text(Texts.Ids.PerkExtraServiceXp, "XP", b.PerkMilitaryTraditionDailyXp.ToString(CultureInfo.InvariantCulture))),
            (DefaultPerks.OneHanded.CorpsACorps, Text(Texts.Ids.PerkMeleeOnFootServiceXp, "PERCENT", Percent(b.PerkCorpsACorpsServiceXpFactor - 1f))),
            (DefaultPerks.Steward.DrillSergant, Text(Texts.Ids.PerkSergeantDutyTroopXp, "XP", b.PerkDrillSergeantTroopXp.ToString(CultureInfo.InvariantCulture))),
            (DefaultPerks.Steward.SevenVeterans, Text(Texts.Ids.PerkSergeantDutyVeteranXp, "TIER", b.PerkSevenVeteransMinTier.ToString(CultureInfo.InvariantCulture))
                .SetTextVariable("XP", b.PerkSevenVeteransTroopXp.ToString(CultureInfo.InvariantCulture))),
            (DefaultPerks.Leadership.CombatTips, Text(Texts.Ids.PerkLordTroopsXp, "XP", b.PerkCombatTipsTroopXp.ToString(CultureInfo.InvariantCulture))),
            (DefaultPerks.Leadership.RaiseTheMeek, Text(Texts.Ids.PerkLordTroopsUpToTierXp, "TIER", b.PerkRaiseTheMeekMaxTier.ToString(CultureInfo.InvariantCulture))
                .SetTextVariable("XP", b.PerkRaiseTheMeekTroopXp.ToString(CultureInfo.InvariantCulture))),
            (DefaultPerks.Charm.Parade, Text(Texts.Ids.PerkArmyDailyChance, "PERCENT", b.PerkParadeChancePercent.ToString(CultureInfo.InvariantCulture))),
            (DefaultPerks.Charm.YoungAndRespectful, Text(Texts.Ids.PerkSameGenderReputation, "PERCENT", Percent(b.PerkYoungAndRespectfulReputationFactor - 1f))),
            (DefaultPerks.Charm.InBloom, Text(Texts.Ids.PerkOppositeGenderReputation, "PERCENT", Percent(b.PerkInBloomReputationFactor - 1f))),
            (DefaultPerks.Roguery.RansomBroker, Text(Texts.Ids.PerkPrisonerGold, "PERCENT", Percent(b.PerkRansomBrokerGoldFactor - 1f))),
            (DefaultPerks.Roguery.KnowHow, Text(Texts.Ids.PerkSortieReward, "PERCENT", b.PerkKnowHowLootSharePercent.ToString(CultureInfo.InvariantCulture))),
            (DefaultPerks.Roguery.InBestLight, Text(Texts.Ids.PerkVillageNotableRelation, "RELATION", b.PerkInBestLightNotableRelation.ToString(CultureInfo.InvariantCulture))),
            (DefaultPerks.Roguery.Carver, Text(Texts.Ids.PerkAlleyFightReward, "PERCENT", Percent(b.PerkCarverRewardFactor - 1f))),
        ];
    }

    private static TextObject Text(string text, string tag, string value) => new TextObject(text).SetTextVariable(tag, value);

    // 0.3 → "0.3", 2 → "2".
    private static string Number(float value) => value.ToString("0.##", CultureInfo.InvariantCulture);

    // 0.2 → "20".
    private static string Percent(float fraction) => Math.Round(fraction * 100f).ToString(CultureInfo.InvariantCulture);

    // Session language, rebuilt per campaign (perk objects belong to it); read by CampaignUIHelperPatch on tooltip hover.
    private static Dictionary<PerkObject, string> _tooltipEffects = new();

    internal static string? TooltipEffect(PerkObject perk) => _tooltipEffects.TryGetValue(perk, out string? effect) ? effect : null;

    private static void AppendPerkDescriptions()
    {
        (PerkObject Perk, TextObject Effect)[] effects = SaSPerkEffects();
        Dictionary<PerkObject, string> tooltipEffects = new(effects.Length);
        for (int i = 0; i < effects.Length; i++)
            tooltipEffects[effects[i].Perk] = effects[i].Effect.ToString();
        _tooltipEffects = tooltipEffects;

        if (DescriptionField == null)
        {
            SaSLogger.Warn("PropertyObject._description not found, SaS perk descriptions skipped in the perk-choice popup.");
            return;
        }
        for (int i = 0; i < effects.Length; i++)
            AppendDescription(effects[i].Perk, tooltipEffects[effects[i].Perk]);
    }

    // Flattened in the session's language: vanilla text, blank line, SaS effect.
    private static void AppendDescription(PerkObject perk, string sasEffect) =>
        DescriptionField!.SetValue(perk, new TextObject($"{perk.Description}\n \n{sasEffect}"));
}