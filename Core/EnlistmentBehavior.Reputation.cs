using System;
using System.Collections.Generic;
using ServeAsSoldier.Compat;
using ServeAsSoldier.Diagnostics;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.Core;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade;

namespace ServeAsSoldier.Core;

// SaS-FEATURE: Lord and kingdom reputation, separate from service XP: 0..Balance.ReputationMax per lord and per kingdom, bands Unknown / Known / Trusted / Valued / Favoured;
// earned in the lord's battles (own kills from the second one: every second one + a tier bonus; enemy lords slain; every tenth kill of the player's companions and troops;
// battle won, more against a stronger side; siege assault won), kill pay, terms, officer promotion, retirement, tournaments, random events, recruit training, noble prisoners,
// the arena and a reform-party talk; the kingdom gets a share of the served lord's gains from rank KingdomReputationMinTier; every RelationCarryStep lord reputation gained
// with the served lord = +RelationCarryGain relation; Camaraderie (battle kills) and Young and Respectful / In Bloom raise lord gains, never the kingdom's | gate: IsEnlisted
public partial class EnlistmentBehavior
{
    // Order = rank of the band; append only (compared with < / >=).
    internal enum ReputationBand
    {
        Unknown,
        Known,
        Trusted,
        Valued,
        Favoured,
    }

    // ---------- values ----------

    internal static int GetLordReputation(Hero hero) =>
        EnlistmentState.LordReputation.TryGetValue(hero, out int value) ? value : 0;

    internal static int GetKingdomReputation(IFaction faction) =>
        EnlistmentState.FactionReputation.TryGetValue(faction, out int value) ? value : 0;

    internal static void SetLordReputation(Hero hero, int value) =>
        EnlistmentState.LordReputation[hero] = ClampReputation(value);

    internal static void SetKingdomReputation(IFaction faction, int value) =>
        EnlistmentState.FactionReputation[faction] = ClampReputation(value);

    // Plain change: no perks, no relation carry, no kingdom share (penalties, fixed amounts).
    internal static void ChangeLordReputation(Hero hero, int amount) => SetLordReputation(hero, GetLordReputation(hero) + amount);

    internal static void ChangeKingdomReputation(IFaction faction, int amount) => SetKingdomReputation(faction, GetKingdomReputation(faction) + amount);

    private static int ClampReputation(int value) => Math.Max(0, Math.Min(value, SubModule.Balance.ReputationMax));

    // ---------- bands ----------

    internal static ReputationBand BandOf(int reputation)
    {
        Balance b = SubModule.Balance;
        if (reputation >= b.ReputationFavoured)
            return ReputationBand.Favoured;
        if (reputation >= b.ReputationValued)
            return ReputationBand.Valued;
        if (reputation >= b.ReputationTrusted)
            return ReputationBand.Trusted;
        return reputation >= b.ReputationKnown ? ReputationBand.Known : ReputationBand.Unknown;
    }

    internal static int BandFloor(ReputationBand band)
    {
        Balance b = SubModule.Balance;
        return band switch
        {
            ReputationBand.Favoured => b.ReputationFavoured,
            ReputationBand.Valued => b.ReputationValued,
            ReputationBand.Trusted => b.ReputationTrusted,
            ReputationBand.Known => b.ReputationKnown,
            _ => 0,
        };
    }

    internal static ReputationBand LordBand(Hero hero) => BandOf(GetLordReputation(hero));

    internal static ReputationBand KingdomBand(IFaction faction) => BandOf(GetKingdomReputation(faction));

    internal static TextObject BandName(ReputationBand band) => band switch
    {
        ReputationBand.Favoured => Texts.ReputationFavoured,
        ReputationBand.Valued => Texts.ReputationValued,
        ReputationBand.Trusted => Texts.ReputationTrusted,
        ReputationBand.Known => Texts.ReputationKnown,
        _ => Texts.ReputationUnknown,
    };

    // ---------- gains ----------

    // Percent of the served lord's gain the kingdom also gets: none below KingdomReputationMinTier, KingdomSharePercent below OfficerTier, KingdomShareOfficerPercent from it.
    internal static int KingdomSharePercent(int tier)
    {
        Balance b = SubModule.Balance;
        if (tier < b.KingdomReputationMinTier)
            return 0;
        return tier >= EnlistRules.OfficerTier ? b.KingdomShareOfficerPercent : b.KingdomSharePercent;
    }

    // Share of a lord gain (before perks) at the current rank.
    internal static int KingdomShare(int lordBase) => lordBase <= 0 ? 0 : lordBase * KingdomSharePercent(EnlistmentState.Tier) / PercentScale;

    // A fixed kingdom amount that is only earned from rank KingdomReputationMinTier.
    internal static int KingdomGainAtRank(int amount) => EnlistmentState.Tier >= SubModule.Balance.KingdomReputationMinTier ? amount : 0;

    // What GainLordReputation adds, without adding it; perk = Young and Respectful / In Bloom when one raised it (by the lord's gender).
    internal static int LordReputationGain(Hero lord, int amount, out PerkObject? perk)
    {
        perk = null;
        if (amount <= 0)
            return amount;
        Hero hero = Hero.MainHero;
        bool sameGender = hero.IsFemale == lord.IsFemale;
        float factor = 1f;
        if (sameGender && hero.GetPerkValue(DefaultPerks.Charm.YoungAndRespectful))
        {
            perk = DefaultPerks.Charm.YoungAndRespectful;
            factor = SubModule.Balance.PerkYoungAndRespectfulReputationFactor;
        }
        else if (!sameGender && hero.GetPerkValue(DefaultPerks.Charm.InBloom))
        {
            perk = DefaultPerks.Charm.InBloom;
            factor = SubModule.Balance.PerkInBloomReputationFactor;
        }
        return perk != null ? (int)(amount * factor) : amount;
    }

    // Earned lord reputation: perks (Young and Respectful / In Bloom) unless perks is false; with the served lord it also feeds the relation carry (gain before the cap).
    internal static void GainLordReputation(Hero lord, int amount, bool perks = true)
    {
        if (amount <= 0)
            return;
        int gain = amount;
        if (perks)
        {
            gain = LordReputationGain(lord, amount, out PerkObject? perk);
            if (perk != null)
                PerkMessages.AddLordReputation(perk, lord, gain - amount);
        }
        ChangeLordReputation(lord, gain);
        SaSLogger.Debug($"Reputation: {lord.Name} +{gain} = {GetLordReputation(lord)}.");
        if (lord != EnlistRules.Lord)
            return;
        EnlistmentState.RelationCarry += gain;
        FlushRelationCarry(false);
    }

    internal static void GainKingdomReputation(IFaction? faction, int amount)
    {
        if (faction == null || amount <= 0)
            return;
        ChangeKingdomReputation(faction, amount);
        SaSLogger.Debug($"Reputation: {faction.Name} +{amount} = {GetKingdomReputation(faction)}.");
    }

    // A gain with the served lord that has no kingdom amount of its own: the lord's (with perks) + the kingdom's share of the base amount.
    internal static void GainServiceReputation(Hero lord, int amount)
    {
        GainLordReputation(lord, amount);
        GainKingdomReputation(lord.MapFaction, KingdomShare(amount));
    }

    // End of a random-event battle, read before PlayerEncounter.Finish. Won: EventWonLordReputation (+ kingdom share).
    // canRetreat (event battles that block retreat unless setting AllowEventBattleSkip): left the fight while able = EventRetreatLordReputation;
    // a defeat or being knocked out is not leaving.
    internal static void SettleEventBattleReputation(bool won, bool canRetreat)
    {
        if (EnlistRules.Lord is not { } lord)
            return;
        Balance b = SubModule.Balance;
        if (won)
            GainServiceReputation(lord, b.EventWonLordReputation);
        else if (canRetreat && SubModule.Settings.AllowEventBattleSkip && !EnlistmentState.EventKnockedOut && PlayerEncounter.CampaignBattleResult?.PlayerDefeat != true)
        {
            ChangeLordReputation(lord, b.EventRetreatLordReputation);
            SaSLogger.Debug($"Reputation: {lord.Name} {b.EventRetreatLordReputation} (left an event battle) = {GetLordReputation(lord)}.");
        }
    }

    // Every RelationCarryStep of the carry = +RelationCarryGain vanilla relation with the served lord. Not inside a mission (the relation notice and
    // the lord's map state); force: when leaving service, wherever the player is.
    internal static void FlushRelationCarry(bool force)
    {
        Balance b = SubModule.Balance;
        if (EnlistRules.Lord is not { IsAlive: true } lord || b.RelationCarryStep <= 0 || (!force && Mission.Current != null))
            return;
        int steps = EnlistmentState.RelationCarry / b.RelationCarryStep;
        if (steps <= 0)
            return;
        EnlistmentState.RelationCarry -= steps * b.RelationCarryStep;
        ChangeRelationAction.ApplyPlayerRelation(lord, steps * b.RelationCarryGain, true, true);
    }

    // ---------- saved values ----------

    // sas_lord_reputation_v2 / sas_faction_reputation_v2 (1.5.7.7). Older saves hold the old scale (service XP) under the old keys:
    // read once, × ReputationMax / ReputationLegacyScale, capped; the old keys are never written again.
    private static void SyncReputation(IDataStore dataStore)
    {
        if (!dataStore.SyncData("sas_faction_reputation_v2", ref EnlistmentState.FactionReputation) && dataStore.IsLoading)
        {
            Dictionary<IFaction, int>? legacy = null;
            if (dataStore.SyncData("sas_faction_reputation", ref legacy) && legacy != null)
                EnlistmentState.FactionReputation = ConvertLegacyReputation(legacy);
        }
        if (!dataStore.SyncData("sas_lord_reputation_v2", ref EnlistmentState.LordReputation) && dataStore.IsLoading)
        {
            Dictionary<Hero, int>? legacy = null;
            if (dataStore.SyncData("sas_lord_reputation", ref legacy) && legacy != null)
                EnlistmentState.LordReputation = ConvertLegacyReputation(legacy);
        }
    }

    private static Dictionary<T, int> ConvertLegacyReputation<T>(Dictionary<T, int> legacy)
    {
        Balance b = SubModule.Balance;
        Dictionary<T, int> converted = [];
        foreach (KeyValuePair<T, int> entry in legacy)
        {
            if (entry.Key == null)
                continue;
            long scaled = b.ReputationLegacyScale > 0 ? (long)Math.Max(0, entry.Value) * b.ReputationMax / b.ReputationLegacyScale : 0;
            converted[entry.Key] = (int)Math.Min(scaled, b.ReputationMax);
        }
        SaSLogger.Debug($"Reputation: {converted.Count} legacy value(s) converted to the 0..{b.ReputationMax} scale.");
        return converted;
    }

    // ---------- battle (SoldierMission counts, OnBattleEnded grants, the battle results window previews) ----------

    // A kill that counts for reputation: an enemy lord, or a victim of at least min(rank, KillRepTierCap) - KillRepTierMargin.
    internal static bool IsReputationKill(CharacterObject victim) =>
        IsEnemyLord(victim) || victim.Tier >= Math.Min(EnlistmentState.Tier, SubModule.Balance.KillRepTierCap) - SubModule.Balance.KillRepTierMargin;

    private static bool IsEnemyLord(CharacterObject victim) => victim.IsHero && victim.HeroObject is { IsLord: true };

    // The player's own kill / knockout in the lord's battle. The first counting kill gives nothing; every KillRepEvery-th one KillRepGain;
    // every one after the first a tier bonus for a regular KillRepBonusMinGap+ ranks above the player: min(gap - KillRepBonusMinGap + 1, KillRepBonusMax).
    internal static void CountOwnReputationKill(CharacterObject victim)
    {
        if (!IsReputationKill(victim))
            return;
        Balance b = SubModule.Balance;
        int count = ++EnlistmentState.BattleRepKills;
        if (IsEnemyLord(victim))
            EnlistmentState.BattleHeroKills++;
        if (count <= 1)
            return;
        int gain = b.KillRepEvery > 0 && count % b.KillRepEvery == 0 ? b.KillRepGain : 0;
        int gap = victim.Tier - EnlistmentState.Tier;
        if (!victim.IsHero && gap >= b.KillRepBonusMinGap)
            gain += Math.Min(gap - b.KillRepBonusMinGap + 1, b.KillRepBonusMax);
        EnlistmentState.BattleOwnKillRep += gain;
    }

    // A companion's or one of the player's troops' kill / knockout in the lord's battle.
    internal static void CountTeamReputationKill(CharacterObject victim)
    {
        if (IsReputationKill(victim))
            EnlistmentState.BattleTeamKills++;
    }

    internal sealed class BattleReputation
    {
        internal readonly List<(TextObject Label, int Amount)> LordRows = [];
        internal readonly List<(TextObject Label, int Amount)> KingdomRows = [];
        internal int Lord;
        internal int Kingdom;
        // Shown in a chat line when granted.
        internal int CamaraderieExtra;
        internal PerkObject? BoostPerk;
        internal int BoostExtra;
    }

    // This battle's reputation; decided / won: the battle is over and the lord's side won (only then the win and siege parts). Nothing changes here.
    internal static BattleReputation BattleReputationFor(Hero lord, MapEvent battle, bool decided, bool won)
    {
        Balance b = SubModule.Balance;
        BattleReputation result = new();
        int ownKills = EnlistmentState.BattleOwnKillRep;
        int heroLord = EnlistmentState.BattleHeroKills * b.HeroKillLordReputation;
        int heroKingdom = EnlistmentState.BattleHeroKills * b.HeroKillKingdomReputation;
        int teamSteps = b.TeamKillsStep > 0 ? EnlistmentState.BattleTeamKills / b.TeamKillsStep : 0;
        int teamLord = teamSteps * b.TeamKillsLordReputation;
        int teamKingdom = KingdomGainAtRank(teamSteps * b.TeamKillsKingdomReputation);

        int wonLord = 0;
        int strongerLord = 0;
        bool siege = false;
        if (decided && won && lord.PartyBelongedTo is { } party)
        {
            BattleSideEnum lordSide = party.Party.Side;
            if (EnlistmentState.BattleFought)
            {
                wonLord = b.BattleWonLordReputation;
                if (battle.StrengthOfSide[(int)lordSide.GetOppositeSide()] > battle.StrengthOfSide[(int)lordSide])
                    strongerLord = b.BattleStrongerLordReputation;
            }
            siege = lordSide == BattleSideEnum.Attacker && battle.IsSiegeAssault;
        }

        AddRow(result.LordRows, Texts.ResultRepYourKills, ownKills);
        AddRow(result.LordRows, Texts.ResultRepEnemyLords, heroLord);
        AddRow(result.LordRows, Texts.ResultRepYourMen, teamLord);
        AddRow(result.LordRows, Texts.ResultRepBattleWon, wonLord);
        AddRow(result.LordRows, Texts.ResultRepStrongerEnemy, strongerLord);

        int killsLord = ownKills + heroLord + teamLord;
        if (killsLord > 0 && Hero.MainHero.GetPerkValue(DefaultPerks.Charm.Camaraderie))
        {
            result.CamaraderieExtra = (int)(killsLord * (b.PerkCamaraderieLordReputationFactor - 1f));
            AddRow(result.LordRows, DefaultPerks.Charm.Camaraderie.Name, result.CamaraderieExtra);
        }
        int lordBase = killsLord + wonLord + strongerLord + result.CamaraderieExtra;
        result.Lord = LordReputationGain(lord, lordBase, out result.BoostPerk);
        result.BoostExtra = result.Lord - lordBase;
        if (result.BoostPerk != null)
            AddRow(result.LordRows, result.BoostPerk.Name, result.BoostExtra);

        // Share of the gains without a kingdom amount of their own (own kills, the win), before perks.
        int share = KingdomShare(ownKills + wonLord + strongerLord);
        if (share > 0)
        {
            TextObject label = new(Texts.Ids.ResultRepKingdomShare);
            label.SetTextVariable("PERCENT", KingdomSharePercent(EnlistmentState.Tier));
            AddRow(result.KingdomRows, label, share);
        }
        AddRow(result.KingdomRows, Texts.ResultRepEnemyLords, heroKingdom);
        AddRow(result.KingdomRows, Texts.ResultRepYourMen, teamKingdom);
        int siegeKingdom = siege ? KingdomGainAtRank(b.SiegeWonKingdomReputation) : 0;
        AddRow(result.KingdomRows, Texts.ResultRepSiegeWon, siegeKingdom);
        result.Kingdom = share + heroKingdom + teamKingdom + siegeKingdom;
        return result;
    }

    private static void AddRow(List<(TextObject, int)> rows, TextObject label, int amount)
    {
        if (amount > 0)
            rows.Add((label, amount));
    }

    // End of the lord's battle (OnBattleEnded): grants this battle's reputation and clears the counters.
    private static void GrantBattleReputation(Hero lord, MapEvent battle, bool decided, bool won)
    {
        BattleReputation result = BattleReputationFor(lord, battle, decided, won);
        ClearBattleReputation();
        if (result.CamaraderieExtra > 0)
            PerkMessages.AddLordReputation(DefaultPerks.Charm.Camaraderie, lord, result.CamaraderieExtra);
        if (result.BoostPerk != null)
            PerkMessages.AddLordReputation(result.BoostPerk, lord, result.BoostExtra);
        GainLordReputation(lord, result.Lord, false);
        GainKingdomReputation(lord.MapFaction, result.Kingdom);
        if (result.Lord > 0 || result.Kingdom > 0)
            SaSLogger.Debug($"Battle reputation: {lord.Name} +{result.Lord}, {lord.MapFaction?.Name} +{result.Kingdom}.");
    }

    private static void ClearBattleReputation()
    {
        EnlistmentState.BattleRepKills = EnlistmentState.BattleOwnKillRep = EnlistmentState.BattleHeroKills = EnlistmentState.BattleTeamKills = 0;
        EnlistmentState.BattleFought = false;
    }

    // ---------- gates ----------

    // Promotion into OfficerTier waits until the served lord trusts the player (Trusted band); XP keeps adding up meanwhile. Ranks above it are not gated again.
    internal static bool IsOfficerGateClosed(int nextTier) =>
        nextTier == EnlistRules.OfficerTier && EnlistRules.Lord is { } lord && LordBand(lord) < ReputationBand.Trusted;

    // Vassalage offer: the highest rank, Valued with the kingdom, Favoured with the lord.
    internal static bool IsVassalReputationMet(Hero lord) =>
        EnlistRules.IsMaxTier && lord.MapFaction is { } faction && KingdomBand(faction) >= ReputationBand.Valued && LordBand(lord) >= ReputationBand.Favoured;

    // ---------- joining rank ----------

    // Rank a kingdom's reputation band earns on enlisting: Unknown 1, Known 2, Trusted 3, Valued 4, Favoured 5.
    internal static int KingdomBandRank(IFaction? faction) => faction == null ? 1 : (int)KingdomBand(faction) + 1;

    // Rank on enlisting with this lord: his past record (left as a deserter, jailed or a defector: one rank below it, never raised by the kingdom or a transfer),
    // else the highest of the record, the kingdom's band rank and a transfer after an interrupted service in his kingdom (Resume.cs TransferTier);
    // no record: the higher of the band rank and the transfer. Within 1..MaxTier; then another mod may change it (public API JoiningRankFilter).
    internal static int JoiningTier(Hero lord)
    {
        int kingdomRank = KingdomBandRank(lord.MapFaction);
        int tier = kingdomRank;
        bool deserter = LeftAsDeserter(lord);
        if (EnlistmentState.PastServiceTiers.TryGetValue(lord, out int pastTier) && pastTier > 0)
            tier = deserter ? pastTier - 1 : Math.Max(pastTier, kingdomRank);
        if (!deserter)
            tier = Math.Max(tier, TransferTier(lord));
        return SaSApiHooks.FilterJoiningRank(lord, Math.Max(1, Math.Min(tier, EnlistRules.MaxTier)));
    }

    // XP on enlisting at the joining tier: its start, plus Balance.ReturnXpKeptPercent (0..100) of the XP earned within that rank before — with this lord when
    // it is the rank left at with him, or in the interrupted service when a transfer gives that same rank. A lord left as a deserter, from his jail or by
    // defecting: the rank's start only, as JoiningTier gives him no transfer.
    internal static int JoiningXp(Hero lord, int tier)
    {
        if (LeftAsDeserter(lord))
            return TierStartXp(tier);
        int earned = 0;
        if (EnlistmentState.PastServiceTiers.TryGetValue(lord, out int pastTier) && pastTier == tier)
            earned = LastServiceXp(lord);
        if (EnlistmentState.InterruptedTier == tier && TransferTier(lord) == tier)
            earned = Math.Max(earned, EnlistmentState.InterruptedXp);
        int percent = Math.Max(0, Math.Min(100, SubModule.Balance.ReturnXpKeptPercent));
        return TierStartXp(tier) + (int)((long)Math.Max(0, earned) * percent / 100);
    }
}
