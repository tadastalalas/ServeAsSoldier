using System;
using System.Collections.Generic;
using System.Globalization;
using HarmonyLib;
using SandBox.ViewModelCollection;
using ServeAsSoldier.Core;
using ServeAsSoldier.Diagnostics;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;
using TaleWorlds.Core.ViewModelCollection;
using TaleWorlds.Core.ViewModelCollection.Information;
using TaleWorlds.Library;
using TaleWorlds.Localization;
// ReSharper disable UnusedType.Global
// ReSharper disable UnusedMember.Local
// ReSharper disable InconsistentNaming
namespace ServeAsSoldier.Patches;

// SaS-FEATURE: Battle results window lists everything the player gained while enlisted, without vanilla's morale line | gate: IsEnlisted | Postfix: vanilla fills BattleResults in this private method
// Private, string-named; checked against 1.5.7. Runs before SaS's own battle end (EnlistmentBehavior.OnBattleEnded on MapEventEnded), so kill pay, the battle's
// reputation and the Know-How share are shown from the same rules that give them later. Display only: nothing is given here.
[HarmonyPatch(typeof(SPScoreboardVM), "GetBattleRewards")]
internal class SPScoreboardVMGetBattleRewardsPatch
{
    // Mirrors vanilla SPScoreboardVM.GetBattleRewards: the loot line shows above this share of the battle contribution.
    private const float VanillaLootLineMinRate = 0.1f;

    private static void Postfix(SPScoreboardVM __instance, bool playerVictory)
    {
        if (!EnlistRules.IsEnlisted || EnlistRules.Lord is not { } lord || PlayerEncounter.Battle is not { } battle || __instance.BattleResults is not { } results)
            return;
        try
        {
            // Before AddLines: ReplaceLootLine inserts at the end of vanilla's lines.
            if (playerVictory)
                RemoveMoraleLine(results);
            AddLines(results, lord, battle, playerVictory, results.Count);
        }
        catch (Exception ex)
        {
            SaSLogger.Error("SPScoreboardVM.GetBattleRewards postfix failed", ex);
        }
    }

    private static void AddLines(MBBindingList<BattleResultVM> results, Hero lord, MapEvent battle, bool playerVictory, int vanillaCount)
    {
        MobileParty? lordParty = EnlistRules.LordParty;
        bool lordBattle = lordParty != null && lordParty.MapEvent == battle;
        bool decided = battle.BattleState != BattleState.None;
        bool won = lordBattle && decided && battle.WinningSide == lordParty!.Party.Side;

        // Renown and service XP come only from the hits and kills of the player and his companions in this battle's mission (BattleGains).
        bool mission = BattleGains.IsFor(battle);
        if (mission)
        {
            AddRenownLine(results);
            AddServiceXpLine(results);
        }
        if (lordBattle)
        {
            AddReputationLines(results, lord, battle, won, decided);
            AddKillPayLine(results, lord, won, decided);
        }
        if (mission)
            AddHeadHunterLine(results);
        AddKnowHowLine(results, battle);
        if (playerVictory && EnlistRules.IsInLordBattle)
            ReplaceLootLine(results, lord, battle, vanillaCount);
    }

    private static void AddRenownLine(MBBindingList<BattleResultVM> results)
    {
        List<(string, string)> rows = [];
        float total = 0f;
        if (BattleGains.KillRenown > 0f)
        {
            total += BattleGains.KillRenown;
            rows.Add((new TextObject(Texts.Ids.ResultYourKills).ToString(), Plus(BattleGains.KillRenown)));
        }
        foreach (KeyValuePair<PerkObject, float> perk in BattleGains.PerkRenown)
        {
            total += perk.Value;
            rows.Add((perk.Key.Name.ToString(), Plus(perk.Value)));
        }
        if (total <= 0f)
            return;
        TextObject line = new(Texts.Ids.ResultRenown);
        line.SetTextVariable("AMOUNT", Format(total));
        Add(results, line.ToString(), rows);
    }

    private static void AddServiceXpLine(MBBindingList<BattleResultVM> results)
    {
        int total = BattleGains.ServiceXp;
        if (total <= 0)
            return;
        List<(string, string)> rows = [];
        int perkXp = 0;
        foreach (KeyValuePair<PerkObject, int> perk in BattleGains.PerkServiceXp)
            perkXp += perk.Value;
        if (total - perkXp > 0)
            rows.Add((new TextObject(Texts.Ids.ResultHitsAndKills).ToString(), Plus(total - perkXp)));
        foreach (KeyValuePair<PerkObject, int> perk in BattleGains.PerkServiceXp)
            rows.Add((perk.Key.Name.ToString(), Plus(perk.Value)));
        rows.Add((EnlistmentBehavior.NextRankText(), ""));
        TextObject line = new(Texts.Ids.ResultServiceXp);
        line.SetTextVariable("XP", total);
        Add(results, line.ToString(), rows);
    }

    // The lord's battle only: the same rules OnBattleEnded grants by (EnlistmentBehavior.BattleReputationFor); lord gains and kingdom gains apart, each with its own reasons.
    private static void AddReputationLines(MBBindingList<BattleResultVM> results, Hero lord, MapEvent battle, bool won, bool decided)
    {
        EnlistmentBehavior.BattleReputation reputation = EnlistmentBehavior.BattleReputationFor(lord, battle, decided, won);
        if (reputation.Lord > 0)
            AddReputationLine(results, lord.Name, reputation.Lord, reputation.LordRows);
        if (reputation.Kingdom > 0 && lord.MapFaction is { } faction)
            AddReputationLine(results, faction.Name, reputation.Kingdom, reputation.KingdomRows);
    }

    private static void AddReputationLine(MBBindingList<BattleResultVM> results, TextObject name, int amount, List<(TextObject Label, int Amount)> reasons)
    {
        TextObject line = new(Texts.Ids.ResultReputation);
        line.SetTextVariable("NAME", name);
        line.SetTextVariable("AMOUNT", amount);
        List<(string, string)> rows = [];
        for (int i = 0; i < reasons.Count; i++)
            rows.Add((reasons[i].Label.ToString(), Plus(reasons[i].Amount)));
        Add(results, line.ToString(), rows);
    }

    // The lord's battle only: EnlistmentBehavior.SettleKillPay pays it at the battle end if the lord's side won, else it is forfeited.
    private static void AddKillPayLine(MBBindingList<BattleResultVM> results, Hero lord, bool won, bool decided)
    {
        if (EnlistmentState.BattleKills <= 0)
            return;
        TextObject line = new(won ? Texts.Ids.ResultKillPayWon : decided ? Texts.Ids.ResultKillPayLost : Texts.Ids.ResultKillPayPending);
        line.SetTextVariable("GOLD", EnlistmentState.BattleKillGold);
        line.SetTextVariable("KILLS", EnlistmentState.BattleKills);
        line.SetTextVariable("LORD", lord.Name);
        List<(string, string)> rows = [];
        foreach (KeyValuePair<string, (int Count, int Gold)> kill in BattleGains.KillPay)
        {
            TextObject name = new(Texts.Ids.RawNameCount);
            name.SetTextVariable("NAME", kill.Key);
            name.SetTextVariable("COUNT", kill.Value.Count);
            rows.Add((name.ToString(), Plus(kill.Value.Gold)));
        }
        Add(results, line.ToString(), rows);
    }

    private static void AddHeadHunterLine(MBBindingList<BattleResultVM> results)
    {
        if (BattleGains.HeadHunterGold <= 0)
            return;
        TextObject line = new(Texts.Ids.PerkMessageGold);
        line.SetTextVariable("PERK", DefaultPerks.Throwing.HeadHunter.Name);
        line.SetTextVariable("AMOUNT", BattleGains.HeadHunterGold);
        List<(string, string)> rows = [(new TextObject(Texts.Ids.ResultHeroesSlain).ToString(), BattleGains.HeadHunterKills.ToString())];
        if (EnlistmentBehavior.LordPayer is { } payer)
            rows.Add((new TextObject(Texts.Ids.ResultPaidBy).ToString(), payer.Name.ToString()));
        Add(results, line.ToString(), rows);
    }

    private static void AddKnowHowLine(MBBindingList<BattleResultVM> results, MapEvent battle)
    {
        if (SubModule.Enlistment is not { } enlistment)
            return;
        int gold = enlistment.KnowHowSharePreview(battle, out int carried);
        if (gold <= 0)
            return;
        TextObject line = new(Texts.Ids.ResultKnowHow);
        line.SetTextVariable("PERK", DefaultPerks.Roguery.KnowHow.Name);
        line.SetTextVariable("GOLD", gold);
        TextObject share = new(Texts.Ids.RawPercent);
        share.SetTextVariable("AMOUNT", SubModule.Balance.PerkKnowHowLootSharePercent);
        List<(string, string)> rows =
        [
            (new TextObject(Texts.Ids.ResultValueCarried).ToString(), carried.ToString()),
            (new TextObject(Texts.Ids.ResultYourShare).ToString(), share.ToString()),
        ];
        if (EnlistmentBehavior.LordPayer is { } payer)
            rows.Add((new TextObject(Texts.Ids.ResultPaidBy).ToString(), payer.Name.ToString()));
        Add(results, line.ToString(), rows);
    }

    // Vanilla's "You earned X% of the loot." (same text as SPScoreboardVM builds it); the plunder goes to the lord (MapEventPartyCommitGoldChangesPatch, PlayerEncounterPatch).
    // Vanilla shows it only if the player's side has more than one row; with the player shown inside the host row (ScoreboardMerge)
    // a side of the lord and the player has one row, so the line is added at the end of vanilla's lines on vanilla's own rate condition.
    private static void ReplaceLootLine(MBBindingList<BattleResultVM> results, Hero lord, MapEvent battle, int vanillaCount)
    {
        float rate = battle.GetPlayerBattleContributionRate();
        string vanilla = new TextObject(Texts.Ids.VanillaLootShare).Format(rate * 100f);
        TextObject line = new(Texts.Ids.ResultSpoilsGoToLord);
        line.SetTextVariable("LORD", lord.Name);
        TextObject detail = new(Texts.Ids.ResultSpoilsDetail);
        detail.SetTextVariable("LORD", lord.Name);
        List<(string, string)> rows = [(detail.ToString(), "")];
        for (int i = 0; i < results.Count; i++)
        {
            if (results[i].Text != vanilla)
                continue;
            results[i] = new BattleResultVM(line.ToString(), () => Tooltip(rows));
            return;
        }
        if (rate > VanillaLootLineMinRate && ScoreboardMerge.Host != null)
            results.Insert(vanillaCount, new BattleResultVM(line.ToString(), () => Tooltip(rows)));
    }

    // Vanilla's "You gained X morale." (rebuilt as SPScoreboardVM does): while enlisted the main party's morale is the lord's
    // (MobilePartyLordStatsPatch), so the gain shown is not the player's. Not found → nothing changed.
    private static void RemoveMoraleLine(MBBindingList<BattleResultVM> results)
    {
        if (PlayerEncounter.Current is not { } encounter)
            return;
        encounter.GetBattleRewards(out _, out _, out ExplainedNumber morale, out _, out _);
        string vanilla = new TextObject(Texts.Ids.VanillaMoraleGained).Format(morale.ResultNumber);
        for (int i = 0; i < results.Count; i++)
        {
            if (results[i].Text != vanilla)
                continue;
            results.RemoveAt(i);
            return;
        }
    }

    private static void Add(MBBindingList<BattleResultVM> results, string text, List<(string, string)> rows) =>
        results.Add(new BattleResultVM(text, () => Tooltip(rows)));

    private static List<TooltipProperty> Tooltip(List<(string Label, string Value)> rows)
    {
        List<TooltipProperty> properties = [];
        for (int i = 0; i < rows.Count; i++)
            properties.Add(new TooltipProperty(rows[i].Label, rows[i].Value, 0));
        return properties;
    }

    private static string Plus(float value) => "+" + Format(value);

    private static string Plus(int value) => "+" + value;

    private static string Format(float value) => value.ToString("0.##", CultureInfo.InvariantCulture);
}
