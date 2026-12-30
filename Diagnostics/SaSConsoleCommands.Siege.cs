using System.Collections.Generic;
using System.Globalization;
using Helpers;
using ServeAsSoldier.Behaviors;
using ServeAsSoldier.Core;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.Siege;
using TaleWorlds.Library;

namespace ServeAsSoldier.Diagnostics;

// sas.siege — the lord inside a besieged castle or town of his faction, and the assault on it: a real siege by real enemy lords (Behaviors\ConsoleOrdersBehavior holds both sides), so the camp menu, the battle and its outcome run the normal code.
internal static partial class SaSConsoleCommands
{
    private const string SiegeAssault = "assault";
    private const string SiegeStop = "stop";
    private const string SiegeUsage = "Usage: sas.siege [0.1-10] [castle or town id or name] (besiegers per defender, default 1; the nearest castle of the lord's faction) / assault / stop.";
    private const float SiegeMinSize = 0.1f;
    private const float SiegeMaxSize = 10f;
    // Enemy lords moved to one siege at most.
    private const int SiegeMaxParties = 8;

    [CommandLineFunctionality.CommandLineArgumentFunction("siege", Group)]
    private static string Siege(List<string> args)
    {
        if (ReadyError() is { } error)
            return Fail("siege", error);
        if (Campaign.Current.GetCampaignBehavior<ConsoleOrdersBehavior>() is not { } orders)
            return Fail("siege", OrdersNotRegistered);
        string query = JoinArgs(args);
        if (query == SiegeStop)
        {
            if (!orders.HasSiege)
                return Fail("siege", "No sas.siege is running.");
            QueueIfReady("siege", _ => orders.StopSiege());
            return Done("siege", $"Lifting the siege on the next tick: {orders.DescribeSiege()}.");
        }
        if (query == SiegeAssault)
        {
            if (AssaultError() is { } assaultError)
                return Fail("siege", assaultError);
            QueueIfReady("siege", _ => AssaultNextTick());
            return Done("siege", "The besiegers storm the walls on the next tick.");
        }

        float size = 1f;
        string[] words = query.Split([' '], 2);
        if (float.TryParse(words[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float given))
        {
            if (!(given >= SiegeMinSize && given <= SiegeMaxSize))
                return Fail("siege", SiegeUsage);
            size = given;
            query = words.Length > 1 ? words[1] : string.Empty;
        }
        if (OrderError(orders) is { } orderError)
            return Fail("siege", orderError);
        if (EnlistRules.Lord is not { } lord || EnlistRules.LordParty is not { } lordParty)
            return Fail("siege", "Not enlisted.");
        Settlement? target = query.Length == 0
            ? SettlementHelper.FindNearestSettlementToMobileParty(lordParty, MobileParty.NavigationType.Default, s => s.IsCastle && SiegeTargetError(lord, s) == null)
            : FindSettlement(query);
        if (target == null)
            return Fail("siege", query.Length == 0 ? "No free castle of the lord's faction reachable by land; name a town instead." : $"No settlement with the id or name '{query}'. {SiegeUsage}");
        if (SiegeTargetError(lord, target) is { } targetError)
            return Fail("siege", $"{SettlementLabel(target)}: {targetError}");
        int defenders = Defenders(target, lordParty);
        List<MobileParty> besiegers = FindBesiegers(target, defenders * size);
        if (besiegers.Count == 0)
            return Fail("siege", "No free lord's party of a kingdom at war with the lord's (on land, in no army, settlement, siege or battle).");
        QueueIfReady("siege", _ => SiegeNextTick(orders, target, size));
        return Done("siege", $"On the next tick the lord's party moves into {SettlementLabel(target)} and {besiegers.Count} enemy lord(s) of {besiegers[0].MapFaction.Name} besiege it: {HealthyMen(besiegers)} men against {defenders}. sas.siege assault starts the assault at once, sas.siege stop lifts the siege.");
    }

    // A castle or town of the lord's own faction, in no siege or battle.
    private static string? SiegeTargetError(Hero lord, Settlement target)
    {
        if (!target.IsFortification)
            return "only castles and towns.";
        if (target.MapFaction != lord.MapFaction)
            return "it does not belong to the lord's faction.";
        if (target.IsUnderSiege)
            return "it is already under siege.";
        if (target.Party.MapEvent != null)
            return "a battle is going on there.";
        return null;
    }

    // Any siege of the place the lord is in, not only one of sas.siege.
    private static string? AssaultError()
    {
        if (EnlistRules.LordParty is not { CurrentSettlement: { SiegeEvent: { } siege } settlement } lordParty)
            return "The lord is not inside a besieged castle or town (sas.siege puts him there).";
        if (settlement.Party.MapEvent != null || siege.BesiegerCamp.LeaderParty is not { MapEvent: null })
            return "A battle of this siege is already going on.";
        if (lordParty.MemberRoster.TotalHealthyCount == 0)
            return "The lord's party has no healthy men.";
        return null;
    }

    // Checked again on the tick it runs, as below. Vanilla's own assault, with the preparations done and without its odds check.
    private static void AssaultNextTick()
    {
        string? error = AssaultError();
        if (error != null || EnlistRules.LordParty?.CurrentSettlement is not { SiegeEvent: { } siege } settlement)
        {
            SaSLogger.Warn($"Console sas.siege assault cancelled: {error ?? "no siege."}");
            return;
        }
        siege.BesiegerCamp.SiegeEngines.SiegePreparations.SetProgress(1f);
        StartBattleAction.ApplyStartAssaultAgainstWalls(siege.BesiegerCamp.LeaderParty, settlement);
    }

    private static void SiegeNextTick(ConsoleOrdersBehavior orders, Settlement target, float size)
    {
        if (EnlistRules.Lord is not { } lord || EnlistRules.LordParty is not { } lordParty)
            return;
        string? error = OrderError(orders) ?? SiegeTargetError(lord, target);
        List<MobileParty> besiegers = error == null ? FindBesiegers(target, Defenders(target, lordParty) * size) : [];
        if (besiegers.Count == 0)
        {
            SaSLogger.Warn($"Console sas.siege cancelled: {error ?? "no free enemy lord's party."}");
            return;
        }
        orders.StartSiege(lordParty, target, besiegers);
    }

    // Garrison, militia and lords inside, with the lord's party. Not Settlement.GetInvolvedPartiesForEventType: it reads the siege, and there is none yet.
    private static int Defenders(Settlement target, MobileParty lordParty)
    {
        int men = lordParty.CurrentSettlement == target ? 0 : lordParty.MemberRoster.TotalHealthyCount;
        foreach (MobileParty party in target.Parties)
            if (party is { IsActive: true, IsVillager: false, IsCaravan: false, IsMainParty: false })
                men += party.MemberRoster.TotalHealthyCount;
        return men;
    }

    private static int HealthyMen(List<MobileParty> parties)
    {
        int men = 0;
        foreach (MobileParty party in parties)
            men += party.MemberRoster.TotalHealthyCount;
        return men;
    }

    // The strongest free enemy lord and then others of his kingdom, strongest first, until they have that many healthy men (at most SiegeMaxParties).
    private static List<MobileParty> FindBesiegers(Settlement target, float men)
    {
        List<MobileParty> free = [];
        foreach (MobileParty party in MobileParty.AllLordParties)
            if (IsFreeBesieger(party, target))
                free.Add(party);
        free.Sort((a, b) => b.MemberRoster.TotalHealthyCount.CompareTo(a.MemberRoster.TotalHealthyCount));

        List<MobileParty> chosen = [];
        int total = 0;
        foreach (MobileParty party in free)
        {
            if (chosen.Count > 0 && party.MapFaction != chosen[0].MapFaction)
                continue;
            chosen.Add(party);
            total += party.MemberRoster.TotalHealthyCount;
            if (total >= men || chosen.Count == SiegeMaxParties)
                break;
        }
        return chosen;
    }

    private static bool IsFreeBesieger(MobileParty party, Settlement target) =>
        party is { IsActive: true, IsDisbanding: false, IsCurrentlyAtSea: false, Army: null, MapEvent: null, CurrentSettlement: null, BesiegerCamp: null, LeaderHero: { } leader }
        && leader.Clan != Clan.PlayerClan && party.MapFaction is { IsKingdomFaction: true } faction && faction.IsAtWarWith(target.MapFaction)
        && party.MemberRoster.TotalHealthyCount > 0;
}
