using System.Collections.Generic;
using Helpers;
using ServeAsSoldier.Core;
using ServeAsSoldier.Events;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Library;

namespace ServeAsSoldier.Diagnostics;

// sas.event <name> — starts a random event through its own code (StartError → Prepare → Start), skipping only the chance roll: its setting and every start condition still apply. Orphan uses the village nearest the lord's party (no raid needed).
internal static partial class SaSConsoleCommands
{
    private const string EventAmbush = "ambush";
    private const string EventRobber = "robber";
    private const string EventGang = "gang";
    private const string EventDeserters = "deserters";
    private const string EventPoachers = "poachers";
    private const string EventTrain = "train";
    private const string EventOrphan = "orphan";
    private const string EventUsage = "Usage: sas.event ambush / robber / gang / deserters / poachers / train / orphan.";
    private const string EventNotRegistered = "The event's behavior is not registered.";
    private const string NotInSettlement = "The lord's party is not in a settlement.";

    [CommandLineFunctionality.CommandLineArgumentFunction("event", Group)]
    private static string Event(List<string> args)
    {
        if (ReadyError() is { } error)
            return Fail("event", error);
        string name = JoinArgs(args);
        if (name is not (EventAmbush or EventRobber or EventGang or EventDeserters or EventPoachers or EventTrain or EventOrphan))
            return Fail("event", EventUsage);
        if (RunEvent(name, false) is { } reason)
            return Fail("event", $"{name}: {reason}");
        QueueIfReady("event", _ => StartEventNextTick(name));
        return Done("event", $"Starting {name} on the next tick.");
    }

    // Everything is checked again and the picks are made afresh on the tick it starts.
    private static void StartEventNextTick(string name)
    {
        if (RunEvent(name, true) is { } reason)
            SaSLogger.Warn($"Console sas.event {name} cancelled: {reason}");
    }

    // The event's StartError, then its picks (Prepare: nothing changes in the world); with start, Start fires it. Null = it can start / it started.
    private static string? RunEvent(string name, bool start)
    {
        if (EnlistRules.Lord is not { } lord || EnlistRules.LordParty is not { } lordParty)
            return "Not enlisted.";
        Settlement? settlement = lordParty.CurrentSettlement;
        return name switch
        {
            EventAmbush => RunAmbush(lordParty, start),
            EventRobber => RunRobber(lord, settlement, start),
            EventGang => RunGang(settlement, start),
            EventDeserters => RunDeserters(lord, lordParty, settlement, start),
            EventPoachers => RunPoachers(lord, lordParty, settlement, start),
            EventTrain => RunTrain(lord, lordParty, settlement, start),
            EventOrphan => RunOrphan(lordParty, start),
            _ => EventUsage,
        };
    }

    private static string? RunAmbush(MobileParty lordParty, bool start)
    {
        if (Campaign.Current.GetCampaignBehavior<BanditAmbushEvent>() is not { } ambush)
            return EventNotRegistered;
        string? error = BanditAmbushEvent.StartError(lordParty) ?? ambush.Prepare();
        if (error == null && start)
            ambush.Start(lordParty);
        return error;
    }

    private static string? RunRobber(Hero lord, Settlement? settlement, bool start)
    {
        if (Campaign.Current.GetCampaignBehavior<TownRobberEvent>() is not { } robber)
            return EventNotRegistered;
        if (settlement == null)
            return NotInSettlement;
        string? error = TownRobberEvent.StartError(lord, settlement) ?? robber.Prepare(settlement);
        if (error == null && start)
            robber.Start();
        return error;
    }

    private static string? RunGang(Settlement? settlement, bool start)
    {
        if (Campaign.Current.GetCampaignBehavior<RivalGangEvent>() is not { } gang)
            return EventNotRegistered;
        if (settlement == null)
            return NotInSettlement;
        string? error = RivalGangEvent.StartError(settlement) ?? gang.Prepare(settlement);
        if (error == null && start)
            gang.Start();
        return error;
    }

    private static string? RunDeserters(Hero lord, MobileParty lordParty, Settlement? settlement, bool start)
    {
        if (Campaign.Current.GetCampaignBehavior<ExtortionByDesertersEvent>() is not { } deserters)
            return EventNotRegistered;
        if (settlement == null)
            return NotInSettlement;
        string? error = ExtortionByDesertersEvent.StartError(lord, lordParty, settlement);
        if (error == null && start)
            deserters.Start(lord, settlement);
        return error;
    }

    private static string? RunPoachers(Hero lord, MobileParty lordParty, Settlement? settlement, bool start)
    {
        if (Campaign.Current.GetCampaignBehavior<IllegalPoachersEvent>() is not { } poachers)
            return EventNotRegistered;
        if (settlement == null)
            return NotInSettlement;
        string? error = IllegalPoachersEvent.StartError(lord, lordParty, settlement) ?? poachers.Prepare(settlement);
        if (error == null && start)
            poachers.Start(lord);
        return error;
    }

    private static string? RunTrain(Hero lord, MobileParty lordParty, Settlement? settlement, bool start)
    {
        if (Campaign.Current.GetCampaignBehavior<TrainTroopsEvent>() is not { } train)
            return EventNotRegistered;
        if (settlement == null)
            return NotInSettlement;
        string? error = TrainTroopsEvent.StartError(lord, lordParty, settlement);
        if (error == null && start)
            TrainTroopsEvent.Start(lord);
        return error;
    }
    
    private static string? RunOrphan(MobileParty lordParty, bool start)
    {
        if (Campaign.Current.GetCampaignBehavior<AbandonedOrphanEvent>() is not { } orphan)
            return EventNotRegistered;
        Settlement? village = SettlementHelper.FindNearestSettlementToMobileParty(lordParty, MobileParty.NavigationType.Default, s => s.IsVillage);
        if (village == null)
            return "No village found.";
        string? error = AbandonedOrphanEvent.StartError(village);
        if (error == null && start)
            orphan.Start(village);
        return error;
    }
}