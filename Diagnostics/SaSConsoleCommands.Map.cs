using System;
using System.Collections.Generic;
using Helpers;
using ServeAsSoldier.Behaviors;
using ServeAsSoldier.Core;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Library;

namespace ServeAsSoldier.Diagnostics;

// sas.goto / sas.raid — a normal AI move / raid order for the lord's party with his AI paused until it is over (Behaviors\ConsoleOrdersBehavior), so settlement entry, the random events and the raid run their real code. By land; settlements by id.
internal static partial class SaSConsoleCommands
{
    private const string GotoTown = "town";
    private const string GotoVillage = "village";
    private const string GotoStop = "stop";
    private const string GotoUsage = "Usage: sas.goto town / village (nearest of the lord's faction) / <settlement id or name> / stop.";
    private const string OrdersNotRegistered = "ConsoleOrdersBehavior is not registered.";

    [CommandLineFunctionality.CommandLineArgumentFunction("goto", Group)]
    private static string Goto(List<string> args)
    {
        if (ReadyError() is { } error)
            return Fail("goto", error);
        if (Campaign.Current.GetCampaignBehavior<ConsoleOrdersBehavior>() is not { } orders)
            return Fail("goto", OrdersNotRegistered);
        string query = JoinArgs(args);
        if (query.Length == 0)
            return Fail("goto", GotoUsage);
        if (query == GotoStop)
        {
            if (!orders.HasOrder)
                return Fail("goto", "No sas.goto / sas.raid order is running.");
            QueueIfReady("goto", _ => orders.Cancel());
            return Done("goto", $"Cancelling on the next tick: {orders.Describe()}.");
        }
        if (OrderError(orders) is { } orderError)
            return Fail("goto", orderError);
        if (EnlistRules.Lord is not { } lord || EnlistRules.LordParty is not { } lordParty)
            return Fail("goto", "Not enlisted.");
        Settlement? target = query switch
        {
            GotoTown => NearestOwnSettlement(lord, lordParty, true),
            GotoVillage => NearestOwnSettlement(lord, lordParty, false),
            _ => FindSettlement(query),
        };
        if (target == null)
            return Fail("goto", query is GotoTown or GotoVillage ? $"No {query} of the lord's faction reachable by land." : $"No settlement with the id or name '{query}'.");
        if (GotoTargetError(lord, lordParty, target) is { } targetError)
            return Fail("goto", $"{SettlementLabel(target)}: {targetError}");
        QueueIfReady("goto", _ => OrderNextTick(orders, target, false));
        return Done("goto", $"Sending the lord's party to {SettlementLabel(target)} ({(target.IsTown ? "town" : "village")}, distance {lordParty.Position.Distance(target.GatePosition):0}) on the next tick. His AI is paused until he arrives, a battle ends, the service ends or {ConsoleOrdersBehavior.OrderTimeoutHours:0} h pass; sas.goto stop cancels.");
    }

    // sas.raid → the nearest village (by land) of a faction at war with the lord's; sas.raid <village id or name> → that one.
    [CommandLineFunctionality.CommandLineArgumentFunction("raid", Group)]
    private static string Raid(List<string> args)
    {
        if (ReadyError() is { } error)
            return Fail("raid", error);
        if (Campaign.Current.GetCampaignBehavior<ConsoleOrdersBehavior>() is not { } orders)
            return Fail("raid", OrdersNotRegistered);
        if (OrderError(orders) is { } orderError)
            return Fail("raid", orderError);
        if (EnlistRules.Lord is not { } lord || EnlistRules.LordParty is not { } lordParty)
            return Fail("raid", "Not enlisted.");
        string query = JoinArgs(args);
        Settlement? target = query.Length == 0
            ? SettlementHelper.FindNearestSettlementToMobileParty(lordParty, MobileParty.NavigationType.Default, s => RaidTargetError(lord, s) == null)
            : FindSettlement(query);
        if (target == null)
            return Fail("raid", query.Length == 0 ? "No village of a faction at war with the lord's reachable by land." : $"No settlement with the id or name '{query}'.");
        if (RaidTargetError(lord, target) is { } targetError)
            return Fail("raid", $"{SettlementLabel(target)}: {targetError}");
        QueueIfReady("raid", _ => OrderNextTick(orders, target, true));
        return Done("raid", $"Sending the lord's party to raid {SettlementLabel(target)} (distance {lordParty.Position.Distance(target.GatePosition):0}) on the next tick. His AI is paused until the raid or a battle ends. You stay in camp unless a party defends the village.");
    }

    // The lord's party can take a console order: none running, on land, on its own, not besieging.
    private static string? OrderError(ConsoleOrdersBehavior orders)
    {
        if (orders.HasOrder)
            return $"An order is running ({orders.Describe()}); sas.goto stop cancels it.";
        if (orders.HasSiege)
            return $"A sas.siege is running ({orders.DescribeSiege()}); sas.siege stop lifts it.";
        if (EnlistRules.LordParty is not { } lordParty)
            return "The lord has no party.";
        if (lordParty.IsCurrentlyAtSea)
            return "The lord's party is at sea (land orders only).";
        if (lordParty.Army != null)
            return "The lord's party is in an army.";
        if (lordParty.BesiegedSettlement is { } besieged)
            return $"The lord's party is besieging {SettlementLabel(besieged)}.";
        return null;
    }

    // Towns and villages not at war with the lord's faction; villages in their normal state.
    private static string? GotoTargetError(Hero lord, MobileParty lordParty, Settlement target)
    {
        if (!target.IsTown && !target.IsVillage)
            return "only towns and villages.";
        if (target == lordParty.CurrentSettlement)
            return "the lord's party is already there.";
        if (target.MapFaction.IsAtWarWith(lord.MapFaction))
            return "it belongs to an enemy of the lord's faction (sas.raid for villages).";
        if (target.IsVillage && target.Village.VillageState != Village.VillageStates.Normal)
            return "the village is not in its normal state (e.g. raided).";
        return null;
    }

    private static string? RaidTargetError(Hero lord, Settlement target)
    {
        if (!target.IsVillage)
            return "only villages can be raided.";
        if (!target.MapFaction.IsAtWarWith(lord.MapFaction))
            return "it does not belong to a faction at war with the lord's.";
        if (target.Village.VillageState != Village.VillageStates.Normal)
            return "the village is not in its normal state (e.g. already raided).";
        return null;
    }

    // Nearest by land of the lord's own faction (the town / village events need that), not the one he is in; villages in their normal state.
    private static Settlement? NearestOwnSettlement(Hero lord, MobileParty lordParty, bool town) =>
        SettlementHelper.FindNearestSettlementToMobileParty(lordParty, MobileParty.NavigationType.Default,
            s => s != lordParty.CurrentSettlement && s.MapFaction == lord.MapFaction
                 && (town ? s.IsTown : s.IsVillage && s.Village.VillageState == Village.VillageStates.Normal));

    // By id, else by name; case-insensitive.
    private static Settlement? FindSettlement(string query)
    {
        Settlement? byName = null;
        foreach (Settlement settlement in Settlement.All)
        {
            if (string.Equals(settlement.StringId, query, StringComparison.OrdinalIgnoreCase))
                return settlement;
            if (byName == null && string.Equals(settlement.Name?.ToString(), query, StringComparison.OrdinalIgnoreCase))
                byName = settlement;
        }
        return byName;
    }

    // Checked again on the tick it runs.
    private static void OrderNextTick(ConsoleOrdersBehavior orders, Settlement target, bool raid)
    {
        if (EnlistRules.Lord is not { } lord || EnlistRules.LordParty is not { } lordParty)
            return;
        string? error = OrderError(orders) ?? (raid ? RaidTargetError(lord, target) : GotoTargetError(lord, lordParty, target));
        if (error != null)
        {
            SaSLogger.Warn($"Console sas.{(raid ? "raid" : "goto")} cancelled: {error}");
            return;
        }
        orders.Order(lordParty, target, raid);
    }
}