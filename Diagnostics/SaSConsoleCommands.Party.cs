using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Helpers;
using ServeAsSoldier.Behaviors;
using ServeAsSoldier.Core;
using ServeAsSoldier.Events;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.Map;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.ObjectSystem;

namespace ServeAsSoldier.Diagnostics;

// sas.battle / sas.bring / sas.add_troops / sas.perk — battles, sortie targets, troops and perks for tests, through the same code as normal play.
internal static partial class SaSConsoleCommands
{
    private const float BattleMinScale = 0.1f;
    private const float BattleMaxScale = 10f;
    private const string BringVillager = "villager";
    private const string BringCaravan = "caravan";
    private const string BringBandit = "bandit";
    // Map units around the lord searched for a villager / caravan party.
    private const float BringSearchRadius = 100f;
    // A tenth of the bandit ambush: a few men to trick into attacking.
    private const float BringBanditScale = 0.1f;
    private const string TroopsCavalry = "cavalry";
    private const string TroopsRecruits = "recruits";
    private const string TroopsWounded = "wounded";

    // ---------- sas.battle ----------

    // sas.battle [x]: bandits of the nearest hideout's clan, x times the bandit ambush's size (default 1), spawn beside the lord's party and attack it → a normal map battle the player joins through the usual code.
    [CommandLineFunctionality.CommandLineArgumentFunction("battle", Group)]
    private static string Battle(List<string> args)
    {
        if (ReadyError() is { } error)
            return Fail("battle", error);
        if (Campaign.Current.GetCampaignBehavior<ConsoleOrdersBehavior>() is not { } orders)
            return Fail("battle", OrdersNotRegistered);
        string text = JoinArgs(args);
        float scale = 1f;
        if (text.Length > 0 && (!float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out scale) || scale < BattleMinScale || scale > BattleMaxScale))
            return Fail("battle", "Usage: sas.battle [0.1-10] (times the bandit ambush's size, default 1).");
        if (BattleError(orders) is { } battleError)
            return Fail("battle", battleError);
        QueueIfReady("battle", _ => BattleNextTick(orders, scale));
        return Done("battle", $"Bandits ({scale.ToString("0.##", CultureInfo.InvariantCulture)} x the ambush size) attack the lord's party on the next tick.");
    }

    // Bandits can reach the lord's party: on land, out of settlements, armies and sieges; you fit to fight; the last attackers gone; a hideout for their clan.
    private static string? BattleError(ConsoleOrdersBehavior orders)
    {
        if (EnlistRules.LordParty is not { } lordParty)
            return "The lord has no party.";
        if (orders.HasAttackers)
            return $"The bandits of the last sas.battle are still around ({orders.DescribeAttack()}).";
        if (Hero.MainHero.IsWounded)
            return "You are wounded.";
        if (lordParty.IsCurrentlyAtSea)
            return "The lord's party is at sea.";
        if (lordParty.CurrentSettlement != null)
            return "The lord's party is in a settlement.";
        if (lordParty.Army != null)
            return "The lord's party is in an army.";
        if (lordParty.BesiegedSettlement != null)
            return "The lord's party is besieging.";
        if (NearestHideout() == null)
            return "No hideout on the map (the bandits come from one).";
        return null;
    }

    private static Hideout? NearestHideout() =>
        EnlistRules.LordParty is { } lordParty ? BanditAmbushEvent.NearestHideout(lordParty) : null;

    // Checked again on the tick it runs.
    private static void BattleNextTick(ConsoleOrdersBehavior orders, float scale)
    {
        string? error = BattleError(orders);
        if (error != null || EnlistRules.LordParty is not { } lordParty || NearestHideout() is not { } hideout)
        {
            SaSLogger.Warn($"Console sas.battle cancelled: {error ?? "no lord's party or hideout."}");
            return;
        }
        if (CreateBandits(lordParty, hideout, scale) is { } bandits)
            orders.Attack(bandits, lordParty);
    }

    // The ambush's party at that scale; removed again when empty (scale too small for a small lord's party).
    private static MobileParty? CreateBandits(MobileParty lordParty, Hideout hideout, float scale)
    {
        MobileParty bandits = BanditAmbushEvent.CreateAmbushParty(lordParty, hideout, scale);
        if (bandits.MemberRoster.TotalManCount > 0)
            return bandits;
        DestroyPartyAction.Apply(null, bandits);
        SaSLogger.Warn("Console: the bandit party was empty at this scale (too few healthy men in the lord's party) and was removed.");
        return null;
    }

    // ---------- sas.bring ----------

    // sas.bring villager / caravan → the nearest free one at war with you within BringSearchRadius is put on the lord's position; bandit → a small new bandit party beside him. Time stops so the camp menu's sortie can be picked.
    [CommandLineFunctionality.CommandLineArgumentFunction("bring", Group)]
    private static string Bring(List<string> args)
    {
        if (ReadyError() is { } error)
            return Fail("bring", error);
        string kind = JoinArgs(args);
        if (kind is not (BringVillager or BringCaravan or BringBandit))
            return Fail("bring", "Usage: sas.bring villager / caravan / bandit.");
        if (BringError(kind) is { } bringError)
            return Fail("bring", bringError);
        QueueIfReady("bring", _ => BringNextTick(kind));
        return Done("bring", $"Bringing a {kind} party to the lord and stopping time on the next tick; then pick the sortie in the camp menu (villagers from tier {SubModule.Balance.CavalryVillagerMinTier}, caravans from tier {SubModule.Balance.CavalryCaravanMinTier}: sas.tier <n>). Cavalry estimate {EnlistmentBehavior.PartyCavalryEstimatedStrength()} (villagers need {SubModule.Balance.CavalryVillagerMinStrength}, a caravan {SubModule.Balance.CavalryCaravanMinStrength}: sas.add_troops cavalry <n>).");
    }

    // The camp menu's sorties: the lord's party on land and out of settlements, you mounted and unhurt; something to bring.
    private static string? BringError(string kind)
    {
        if (EnlistRules.LordParty is not { } lordParty)
            return "The lord has no party.";
        if (lordParty.IsCurrentlyAtSea)
            return "The lord's party is at sea.";
        if (lordParty.CurrentSettlement != null)
            return "The lord's party is in a settlement (the sorties need it on the march).";
        if (!Hero.MainHero.CharacterObject.IsMounted)
            return "You are not mounted (the sorties need it).";
        if (Hero.MainHero.IsWounded)
            return "You are wounded.";
        if (kind == BringBandit)
            return NearestHideout() == null ? "No hideout on the map (the bandits come from one)." : null;
        return FindBringTarget(lordParty, kind == BringVillager) == null ? $"No free {kind} party at war with you within {BringSearchRadius:0} map units." : null;
    }

    // The camp menu's villager / caravan filter, plus not in a battle; the nearest to the lord.
    private static MobileParty? FindBringTarget(MobileParty lordParty, bool villager)
    {
        MobileParty? nearest = null;
        float nearestDistance = float.MaxValue;
        LocatableSearchData<MobileParty> search = MobileParty.StartFindingLocatablesAroundPosition(lordParty.Position.ToVec2(), BringSearchRadius);
        for (MobileParty? party = MobileParty.FindNextLocatable(ref search); party != null; party = MobileParty.FindNextLocatable(ref search))
        {
            if (!(villager ? party.IsVillager : party.IsCaravan) || party.CurrentSettlement != null || party.MapEvent != null
                || !party.MapFaction.IsAtWarWith(Hero.MainHero.MapFaction))
                continue;
            float distance = party.Position.Distance(lordParty.Position);
            if (distance < nearestDistance)
            {
                nearest = party;
                nearestDistance = distance;
            }
        }
        return nearest;
    }

    // Checked again on the tick it runs. The lord's own position is always a valid spot on the map.
    private static void BringNextTick(string kind)
    {
        string? error = BringError(kind);
        if (error != null || EnlistRules.LordParty is not { } lordParty)
        {
            SaSLogger.Warn($"Console sas.bring cancelled: {error ?? "no lord's party."}");
            return;
        }
        if (kind == BringBandit)
        {
            if (NearestHideout() is not { } hideout || CreateBandits(lordParty, hideout, BringBanditScale) == null)
                return;
        }
        else if (FindBringTarget(lordParty, kind == BringVillager) is { } target)
            target.Position = lordParty.Position;
        else
            return;
        Campaign.Current.TimeControlMode = CampaignTimeControlMode.Stop;
    }

    // ---------- sas.add_troops ----------

    // sas.add_troops cavalry / recruits <n> [wounded]: the lord culture's first mounted regular / basic recruit into his party, up to its size limit.
    [CommandLineFunctionality.CommandLineArgumentFunction("add_troops", Group)]
    private static string AddTroops(List<string> args)
    {
        if (ReadyError() is { } error)
            return Fail("add_troops", error);
        if (EnlistRules.Lord is not { } lord || EnlistRules.LordParty is not { } lordParty)
            return Fail("add_troops", "Not enlisted.");
        string[] words = JoinArgs(args).Split(' ');
        if (words.Length is < 2 or > 3 || words[0] is not (TroopsCavalry or TroopsRecruits) || !int.TryParse(words[1], out int count)
            || (words.Length == 3 && words[2] != TroopsWounded))
            return Fail("add_troops", "Usage: sas.add_troops cavalry / recruits <n> [wounded].");
        int free = FreePartySpace(lordParty);
        if (free < 1)
            return Fail("add_troops", $"The lord's party is full ({lordParty.MemberRoster.TotalManCount} of {lordParty.Party.PartySizeLimit} men).");
        if (count < 1 || count > free)
            return Fail("add_troops", $"n must be 1-{free} (room left in the lord's party).");
        CharacterObject? troop = words[0] == TroopsCavalry ? CultureCavalry(lord) : lord.Culture.BasicTroop;
        if (troop == null)
            return Fail("add_troops", "The lord's culture has no mounted regular troop.");
        bool wounded = words.Length == 3;
        QueueIfReady("add_troops", _ => AddTroopsNextTick(troop, count, wounded));
        return Done("add_troops", $"Adding {count} {troop.Name} ({troop.StringId}){(wounded ? ", wounded," : "")} to the lord's party on the next tick.");
    }

    private static int FreePartySpace(MobileParty party) => party.Party.PartySizeLimit - party.MemberRoster.TotalManCount;

    // The first mounted regular of the lord culture's troop trees (EnlistmentBehavior.GetTroopsList order: basic, elite, then upgrades).
    private static CharacterObject? CultureCavalry(Hero lord)
    {
        List<CharacterObject> troops = EnlistmentBehavior.GetTroopsList(lord.Culture);
        for (int i = 0; i < troops.Count; i++)
        {
            if (troops[i].IsMounted && !troops[i].IsHero)
                return troops[i];
        }
        return null;
    }

    // Checked again on the tick it runs.
    private static void AddTroopsNextTick(CharacterObject troop, int count, bool wounded)
    {
        if (EnlistRules.LordParty is not { } lordParty || count > FreePartySpace(lordParty))
        {
            SaSLogger.Warn("Console sas.add_troops cancelled: no lord's party or not enough room.");
            return;
        }
        lordParty.MemberRoster.AddToCounts(troop, count, false, wounded ? count : 0, 0, true, -1);
    }

    // ---------- sas.perk ----------

    // sas.perk → the perks with an SaS effect, their ids and whether you can take them; sas.perk <id> → gives that perk (any perk id, case-sensitive) unless you have it or its alternative.
    [CommandLineFunctionality.CommandLineArgumentFunction("perk", Group)]
    private static string Perk(List<string> args)
    {
        if (ReadyError() is { } error)
            return Fail("perk", error);
        string id = JoinArgs(args);
        if (id.Length == 0)
            return Done("perk", SaSPerkList());
        if (MBObjectManager.Instance.GetObject<PerkObject>(id) is not { } perk)
            return Fail("perk", $"No perk with the id '{id}' (ids are case-sensitive; sas.perk lists the SaS ones).");
        if (PerkError(perk) is { } perkError)
            return Fail("perk", $"{perk.Name} ({perk.StringId}): {perkError}");
        QueueIfReady("perk", _ => GivePerkNextTick(perk));
        return Done("perk", $"Giving {perk.Name} ({perk.StringId}) on the next tick.");
    }

    // One of each vanilla pair: not when you have the perk or its alternative.
    private static string? PerkError(PerkObject perk)
    {
        if (Hero.MainHero.GetPerkValue(perk))
            return "you already have it.";
        if (perk.AlternativePerk is { } alternative && Hero.MainHero.GetPerkValue(alternative))
            return $"you have its alternative {alternative.Name} ({alternative.StringId}).";
        return null;
    }

    private static string SaSPerkList()
    {
        StringBuilder text = new();
        text.Append("Perks with an SaS effect (sas.perk <id>):");
        (PerkObject Perk, TextObject Effect)[] effects = ServeAsSoldierPerks.SaSPerkEffects();
        for (int i = 0; i < effects.Length; i++)
        {
            PerkObject perk = effects[i].Perk;
            text.AppendLine();
            text.Append($"  {perk.StringId} | {perk.Name} | {PerkError(perk) ?? "can be given"}");
        }
        return text.ToString();
    }

    // Checked again on the tick it runs.
    private static void GivePerkNextTick(PerkObject perk)
    {
        if (PerkError(perk) is { } error)
        {
            SaSLogger.Warn($"Console sas.perk cancelled: {error}");
            return;
        }
        Hero.MainHero.HeroDeveloper.AddPerk(perk);
    }
}