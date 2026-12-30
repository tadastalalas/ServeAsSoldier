using System;
using System.Collections.Generic;
using System.Text;
using ServeAsSoldier.Compat;
using ServeAsSoldier.Core;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace ServeAsSoldier.Diagnostics;

// sas.enlist — the only command that needs you NOT enlisted: lists the lords you may enlist with, or enlists with one through EnlistmentBehavior.JoinPartyAction (same code as the lord dialog).
// sas.past_service — enlisted or not: lists, writes or clears a lord's record of the last service with him (EnlistmentBehavior.Return.cs), to test the return greeting;
// the list also shows the interrupted service (EnlistmentBehavior.Resume.cs).
// sas.interrupt — enlisted: ends the service as if the lord or the player had been captured, the lord had lost his party or left the kingdom, to test picking
// the term up again and transfers (EnlistmentBehavior.Resume.cs).
internal static partial class SaSConsoleCommands
{
    private const string FilterAtSea = "at_sea";
    private const string FilterInTown = "in_town";
    private const string FilterInArmy = "in_army";
    private const string FilterBesieging = "besieging";
    private const int EnlistListMax = 15;
    private const string PastServiceClear = "clear";
    // sas.past_service <ending> <days ago> <tier> <lord>: the lord's id or name starts at this argument.
    private const int PastServiceLordArg = 3;
    private const string PastServiceUsage = "Use: sas.past_service | sas.past_service <ending> <days ago> <tier> <lord id or name> | sas.past_service clear <lord id or name>. Endings: ";

    // sas.enlist → nearest lords you may enlist with; sas.enlist at_sea / in_town / in_army / besieging → filtered list; sas.enlist <id or name> → enlist on the next tick.
    [CommandLineFunctionality.CommandLineArgumentFunction("enlist", Group)]
    private static string Enlist(List<string> args)
    {
        if (CampaignError() is { } campaignError)
            return Fail("enlist", campaignError);
        if (EnlistRules.Lord is { } current)
            return Fail("enlist", $"Already enlisted with {current.Name}.");
        if (PlayerEnlistError() is { } playerError)
            return Fail("enlist", playerError);

        string query = JoinArgs(args);
        if (query.Length == 0 || query is FilterAtSea or FilterInTown or FilterInArmy or FilterBesieging)
            return ListEnlistCandidates(query);

        List<Hero> matches = FindLords(query);
        if (matches.Count == 0)
            return Fail("enlist", $"No living lord with the id or name '{query}'.");
        if (matches.Count > 1)
            return Fail("enlist", $"{matches.Count} lords are named '{query}', use an id: {LordIds(matches)}");
        Hero lord = matches[0];
        if (LordEnlistError(lord) is { } lordError)
            return Fail("enlist", $"{lord.Name}: {lordError}");
        // Out of the console callback, like the dialog consequence.
        SubModule.ExecuteActionOnNextTick(() => EnlistNextTick(lord));
        return Done("enlist", $"Enlisting with {lord.Name} ({lord.StringId}) on the next tick.");
    }

    // Re-checked: a battle or encounter can start before the queued action runs.
    private static void EnlistNextTick(Hero lord)
    {
        string? error = CampaignError() ?? (EnlistRules.IsEnlisted ? "Already enlisted." : null) ?? PlayerEnlistError() ?? LordEnlistError(lord);
        if (error != null)
        {
            SaSLogger.Warn($"Console sas.enlist cancelled: {error}");
            return;
        }
        SubModule.Enlistment.JoinPartyAction(lord);
        SaSLogger.Debug($"Console sas.enlist: enlisted with {lord.Name} ({lord.StringId}).");
    }

    // Your side of the lord dialog (sas_lord_enlist_on_condition) plus a quiet map: no mission, encounter, battle, army, settlement or sea.
    private static string? PlayerEnlistError()
    {
        MobileParty main = MobileParty.MainParty;
        if (Hero.MainHero.IsPrisoner)
            return "You are a prisoner.";
        if (Hero.MainHero.Clan.Kingdom != null)
            return "Your clan is in a kingdom.";
        if (Mission.Current != null)
            return "Not on the campaign map (a mission is running).";
        if (Campaign.Current.ConversationManager.IsConversationInProgress)
            return "A conversation is open.";
        if (PlayerEncounter.Current != null)
            return "An encounter is open, finish it first.";
        if (main.MapEvent != null)
            return "Your party is in a battle.";
        if (main.Army != null)
            return "Your party is in an army.";
        if (main.CurrentSettlement != null)
            return "Leave the settlement first.";
        if (main.IsCurrentlyAtSea)
            return "Your party is at sea.";
        return null;
    }

    // The lord dialog's rules (sas_lord_enlist_on_clickable_condition and the two refusal lines) plus: alive, free, not at war with you, not in a battle.
    private static string? LordEnlistError(Hero lord)
    {
        if (!lord.IsLord || !lord.IsAlive || lord.IsPrisoner)
            return "not a free, living lord.";
        if (lord.PartyBelongedTo is not { } party)
            return "has no party to join.";
        if (party.LeaderHero != lord)
            return "does not lead the party.";
        if (lord.Clan == null || lord.Clan.IsMinorFaction)
            return "clan is a mercenary clan.";
        if (lord.Clan.Kingdom == null)
            return "clan has no kingdom.";
        if (lord.MapFaction.IsAtWarWith(Hero.MainHero.MapFaction))
            return "kingdom is at war with you.";
        if (lord.MapFaction.MainHeroCrimeRating > SubModule.Balance.EnlistMaxCrimeRating)
            return "your crime rating with that kingdom is too high.";
        if (lord.GetRelationWithPlayer() <= SubModule.Balance.EnlistMinRelation)
            return "relation with you is too low.";
        if (party.MapEvent != null)
            return "party is in a battle.";
        return null;
    }

    // An exact id wins; otherwise every living lord with that name (names repeat). Case-insensitive.
    private static List<Hero> FindLords(string query)
    {
        List<Hero> byName = [];
        foreach (Clan clan in Clan.All)
        {
            foreach (Hero hero in clan.Heroes)
            {
                if (!hero.IsLord || !hero.IsAlive || hero == Hero.MainHero)
                    continue;
                if (string.Equals(hero.StringId, query, StringComparison.OrdinalIgnoreCase))
                    return [hero];
                if (string.Equals(hero.Name?.ToString(), query, StringComparison.OrdinalIgnoreCase))
                    byName.Add(hero);
            }
        }
        return byName;
    }

    private static string LordIds(List<Hero> lords)
    {
        StringBuilder text = new();
        for (int i = 0; i < lords.Count; i++)
        {
            if (i > 0)
                text.Append(", ");
            text.Append($"{lords[i].StringId} ({lords[i].Clan?.Name})");
        }
        return text.ToString();
    }

    // Nearest first, at most EnlistListMax lines.
    private static string ListEnlistCandidates(string filter)
    {
        List<(float Distance, Hero Lord)> candidates = [];
        foreach (Clan clan in Clan.All)
        {
            if (clan.IsMinorFaction || clan.Kingdom == null)
                continue;
            foreach (Hero hero in clan.Heroes)
            {
                if (hero.PartyBelongedTo is { } party && LordEnlistError(hero) == null && MatchesFilter(party, filter))
                    candidates.Add((party.Position.Distance(MobileParty.MainParty.Position), hero));
            }
        }
        if (candidates.Count == 0)
            return Fail("enlist", filter.Length == 0 ? "No lord you can enlist with." : $"No lord you can enlist with matches '{filter}'.");
        candidates.Sort((a, b) => a.Distance.CompareTo(b.Distance));
        int shown = Math.Min(candidates.Count, EnlistListMax);
        StringBuilder text = new();
        text.Append($"{candidates.Count} lords you can enlist with, nearest {shown} (sas.enlist <id>):");
        for (int i = 0; i < shown; i++)
        {
            Hero lord = candidates[i].Lord;
            text.AppendLine();
            text.Append($"  {lord.StringId} | {lord.Name} | {lord.Clan?.Kingdom?.Name} | distance {candidates[i].Distance:0} | {PartyState(lord.PartyBelongedTo)}");
        }
        return Done("enlist", text.ToString());
    }

    private static bool MatchesFilter(MobileParty party, string filter) => filter switch
    {
        FilterAtSea => party.IsCurrentlyAtSea,
        FilterInTown => party.CurrentSettlement is { IsTown: true },
        FilterInArmy => party.Army != null,
        FilterBesieging => party.BesiegedSettlement != null,
        _ => true,
    };

    // ---------- sas.past_service ----------

    // sas.past_service → every record; <ending> <days ago> <tier> <lord> → a test record through the normal recording code (a Retired one reopens the
    // enlist bargain); clear <lord> → no record. Never for the lord you serve now: his record is written when this service ends.
    [CommandLineFunctionality.CommandLineArgumentFunction("past_service", Group)]
    private static string PastService(List<string> args)
    {
        if (CampaignError() is { } campaignError)
            return Fail("past_service", campaignError);
        List<string> parts = NonEmptyArgs(args);
        if (parts.Count == 0)
            return ListPastServices();

        bool clear = string.Equals(parts[0], PastServiceClear, StringComparison.OrdinalIgnoreCase);
        int lordArg = clear ? 1 : PastServiceLordArg;
        if (parts.Count <= lordArg)
            return Fail("past_service", PastServiceUsage + PastServiceEndNames());
        string query = string.Join(" ", parts.GetRange(lordArg, parts.Count - lordArg));
        List<Hero> matches = FindLords(query);
        if (matches.Count == 0)
            return Fail("past_service", $"No living lord with the id or name '{query}'.");
        if (matches.Count > 1)
            return Fail("past_service", $"{matches.Count} lords are named '{query}', use an id: {LordIds(matches)}");
        Hero lord = matches[0];
        if (lord == EnlistRules.Lord)
            return Fail("past_service", $"You serve {lord.Name} now; his record is written when this service ends.");

        if (clear)
        {
            EnlistmentBehavior.ForgetPastService(lord);
            return Done("past_service", $"{lord.Name} ({lord.StringId}): record cleared.");
        }
        if (ParsePastServiceEnd(parts[0]) is not { } end)
            return Fail("past_service", $"Unknown ending '{parts[0]}'. Endings: {PastServiceEndNames()}");
        if (!int.TryParse(parts[1], out int daysAgo) || daysAgo < 0)
            return Fail("past_service", $"Days ago must be 0 or more, not '{parts[1]}'.");
        if (!int.TryParse(parts[2], out int tier) || tier < 1 || tier > EnlistRules.MaxTier)
            return Fail("past_service", $"Tier must be 1 to {EnlistRules.MaxTier}, not '{parts[2]}'.");
        EnlistmentBehavior.RecordPastService(lord, end, tier, 0, EnlistmentBehavior.CampaignDay - daysAgo);
        return Done("past_service", $"{lord.Name} ({lord.StringId}): {PastServiceLabel(lord)}");
    }

    private static string ListPastServices()
    {
        StringBuilder text = new();
        int count = 0;
        foreach (KeyValuePair<Hero, int> entry in EnlistmentState.PastServiceEnds)
        {
            if (entry.Key is not { } lord)
                continue;
            text.AppendLine();
            text.Append($"  {lord.StringId} | {lord.Name} | {PastServiceLabel(lord)}");
            count++;
        }
        string records = count == 0 ? "No lord remembers a past service." : $"{count} lords remember a past service:{text}";
        return Done("past_service", $"{records}\nInterrupted service: {InterruptedServiceLabel()}");
    }

    // Enum name, any case; numbers refused (Enum.TryParse would take any number).
    private static PastServiceEnd? ParsePastServiceEnd(string name)
    {
        foreach (PastServiceEnd end in Enum.GetValues(typeof(PastServiceEnd)))
        {
            if (string.Equals(end.ToString(), name, StringComparison.OrdinalIgnoreCase))
                return end;
        }
        return null;
    }

    private static string PastServiceEndNames() => string.Join(", ", Enum.GetNames(typeof(PastServiceEnd)));

    // ---------- sas.interrupt ----------

    // The endings that keep an interrupted service (EnlistmentBehavior.Resume.cs); not lord_died, as the lord lives on.
    private static readonly string[] InterruptReasons =
        [SaSApiPublisher.EndLordCaptured, SaSApiPublisher.EndPlayerCaptured, SaSApiPublisher.EndLordLostParty, SaSApiPublisher.EndLordLeftKingdom];

    // sas.interrupt <reason> → the service ends on the next tick through the normal ending code with that reason: kit kept, baggage lost, the past service and
    // the interrupted service recorded. Nothing happens to the lord or you; other mods are told that reason (public API).
    [CommandLineFunctionality.CommandLineArgumentFunction("interrupt", Group)]
    private static string Interrupt(List<string> args)
    {
        if (ReadyError() is { } error)
            return Fail("interrupt", error);
        string reason = JoinArgs(args).ToLowerInvariant();
        if (Array.IndexOf(InterruptReasons, reason) < 0)
            return Fail("interrupt", $"Use: sas.interrupt {string.Join(" | ", InterruptReasons)}");
        QueueIfReady("interrupt", _ => EnlistmentBehavior.InterruptServiceByConsole(reason));
        return Done("interrupt", $"Ending the service as '{reason}' on the next tick.");
    }

    // The console splits on single spaces: empty pieces (double spaces) dropped.
    private static List<string> NonEmptyArgs(List<string>? args)
    {
        List<string> parts = [];
        if (args == null)
            return parts;
        for (int i = 0; i < args.Count; i++)
        {
            if (!string.IsNullOrWhiteSpace(args[i]))
                parts.Add(args[i].Trim());
        }
        return parts;
    }
}