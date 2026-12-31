using System;
using System.Collections.Generic;
using System.Text;
using ServeAsSoldier.Behaviors;
using ServeAsSoldier.Compat;
using ServeAsSoldier.Core;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace ServeAsSoldier.Diagnostics;

// SaS-FEATURE: Test console commands (sas.*, developer console) that reach hard-to-reach situations through the normal SaS code; each checks its conditions first and prints an error instead of changing anything | gate: IsEnlisted (sas.enlist: !IsEnlisted; sas.past_service, sas.api: any)
// Registered by TaleWorlds.Library.CommandLineFunctionality.CollectCommandLineFunctions: static + attribute, signature exactly string (List<string>) — any other signature throws inside that scan. Full name "sas.<name>"; the first registration of a name wins.
// The console call is unguarded: commands validate everything before changing anything and must never throw.
internal static partial class SaSConsoleCommands
{
    private const string Group = "sas";
    private const string ErrorPrefix = "SaS error: ";
    private const string OkPrefix = "SaS: ";
    private const float HoursPerDay = 24f;

    // ---------- sas.status (read-only: anywhere while enlisted, also in a mission) ----------

    [CommandLineFunctionality.CommandLineArgumentFunction("status", Group)]
    private static string Status(List<string> args)
    {
        if (EnlistedError() is { } error)
            return Fail("status", error);
        if (EnlistRules.Lord is not { } lord || lord.MapFaction is not { } faction)
            return Fail("status", "The lord has no faction.");

        int tier = EnlistmentState.Tier;
        string nextXp = tier >= 0 && tier < EnlistRules.MaxTier && tier < EnlistmentState.NextLevelXp.Length
            ? EnlistmentState.NextLevelXp[tier].ToString()
            : "none (max tier)";
        string term = EnlistmentState.TermEndTime == CampaignTime.Zero ? "not started yet"
            : EnlistmentState.RetirementAskTime.IsFuture ? $"served, retirement offer again in {EnlistmentState.RetirementAskTime.RemainingDaysFromNow:0.0} days"
            : EnlistmentState.TermEndTime.IsPast ? "served, retirement offer due"
            : $"{EnlistmentState.TermEndTime.RemainingDaysFromNow:0.0} days left";
        bool vassalOffered = EnlistmentState.KingVassalOffered?.Contains(faction) == true;
        float quietLeft = SubModule.Balance.EventSiegeQuietHours - EnlistmentState.SiegeWonTime.ElapsedHoursUntilNow;
        MobileParty main = MobileParty.MainParty;

        StringBuilder text = new();
        text.AppendLine($"Lord {lord.Name} ({lord.StringId}), clan {lord.Clan?.Name}, {faction.Name}; serving {EnlistmentState.EnlistTime.ElapsedHoursUntilNow / HoursPerDay:0.0} days");
        text.AppendLine($"Tier {tier} (officer {EnlistRules.OfficerTier}, max {EnlistRules.MaxTier}); XP {EnlistmentState.Xp}, next tier when XP > {nextXp}; duty {EnlistmentState.Duty}; daily wage {EnlistmentState.DailyWage} (+{EnlistmentBehavior.WageRaise()} negotiated, {EnlistmentState.WageRaisePercent}%)");
        text.AppendLine($"Pay: lord's clan gold {lord.Clan?.Gold}, can pay you {EnlistmentBehavior.LordCanPay()}, his troops unpaid {EnlistRules.AreLordTroopsUnpaid}; days without pay {EnlistmentState.UnpaidDays}, free to leave {EnlistRules.IsUnpaidLeaveOpen} (from {SubModule.Balance.LeaveUnpaidDays})");
        text.AppendLine($"Reputation: kingdom {EnlistmentBehavior.GetKingdomReputation(faction)} ({EnlistmentBehavior.KingdomBand(faction)}), lord {EnlistmentBehavior.GetLordReputation(lord)} ({EnlistmentBehavior.LordBand(lord)}), relation carry {EnlistmentState.RelationCarry}; term {term}; vassal requirements met {EnlistmentBehavior.IsVassalReputationMet(lord)} ({(vassalOffered ? "offer already made" : SubModule.Settings.VassalageOfferEnabled ? "offer not made yet" : "offer off in Settings.xml")})");
        text.AppendLine($"Past service with this lord: {PastServiceLabel(lord)}; probation {EnlistmentState.Probation}, desertions pardoned {EnlistmentState.DesertionsCaught}");
        text.AppendLine($"Flags: event {EnlistmentState.OngoingEvent}, conversation '{EnlistmentState.Conversation}', no retreat {EnlistmentState.NoRetreat}, props off {EnlistmentState.DisableProps}, XP off {EnlistmentState.XpDisabled}, in reserve {EnlistmentState.WaitingInReserve}, bait run {EnlistRules.IsBaitRunning}, cavalry sortie {EnlistRules.IsSortieRunning}");
        text.AppendLine($"Random events allowed: {EnlistRules.IsEventAllowed}; lord besieged {EnlistRules.IsLordBesieged}; siege quiet hours left: {(quietLeft > 0f ? quietLeft.ToString("0.0") : "none")}");
        text.AppendLine(EnlistRules.LordParty is { } lordParty
            ? $"Lord's party: {PartyState(lordParty)}; men {lordParty.MemberRoster.TotalHealthyCount} healthy of {lordParty.MemberRoster.TotalManCount}, size ratio {lordParty.PartySizeRatio:0.00}, cavalry estimate {EnlistmentBehavior.PartyCavalryEstimatedStrength()}"
            : "Lord's party: none");
        text.AppendLine($"Your party: {PartyState(main)}; active {main.IsActive}. You: wounded {Hero.MainHero.IsWounded}, mounted {Hero.MainHero.CharacterObject.IsMounted}");
        ConsoleOrdersBehavior? orders = Campaign.Current.GetCampaignBehavior<ConsoleOrdersBehavior>();
        text.AppendLine($"Console order (sas.goto / sas.raid): {orders?.Describe() ?? "none"}; sas.battle bandits: {orders?.DescribeAttack() ?? "none"}; sas.siege: {orders?.DescribeSiege() ?? "none"}");
        text.Append($"Screen: menu '{Campaign.Current.CurrentMenuContext?.GameMenu?.StringId}', mission {Mission.Current != null}, encounter {PlayerEncounter.Current != null}");
        return Done("status", text.ToString());
    }

    // ---------- sas.api (read-only: anywhere, enlisted or not) ----------

    // Public API version and every mod listening to its events or hooked into SaS decisions (Compat\SaSPublicApi.cs): which add-on changes what.
    [CommandLineFunctionality.CommandLineArgumentFunction("api", Group)]
    private static string Api(List<string> args) => Done("api", SaSPublicApi.DescribeListeners());

    // ---------- shared ----------

    // The enlistment statics outlive a campaign (main menu, custom battle): the campaign is checked first.
    private static string? CampaignError() => Campaign.Current == null ? "No campaign running." : null;

    private static string? EnlistedError() => CampaignError() ?? (EnlistRules.IsEnlisted ? null : "Not enlisted.");
    
    
    // Base check of every command that changes something: a living lord with a party, the campaign map with nothing open, the lord out of battle, no SaS event running.
    private static string? ReadyError()
    {
        if (EnlistedError() is { } error)
            return error;
        if (EnlistRules.Lord is not { IsAlive: true } || EnlistRules.LordParty == null)
            return "The lord is dead or has no party.";
        if (Mission.Current != null)
            return "Not on the campaign map (a mission is running).";
        if (Campaign.Current.ConversationManager.IsConversationInProgress)
            return "A conversation is open.";
        if (PlayerEncounter.Current != null)
            return "An encounter is open, finish it first.";
        if (EnlistmentState.Conversation != SaSConversation.None)
            return $"An SaS conversation is pending ({EnlistmentState.Conversation}).";
        if (EnlistRules.IsLordInBattle)
            return "The lord's party is in a battle.";
        if (EnlistmentState.OngoingEvent)
            return "An SaS event is running.";
        return null;
    }

    // Runs on the next tick, out of the console call, only if the base check still passes then: a battle or encounter can start in between.
    private static void QueueIfReady(string command, Action<Hero> action) =>
        SubModule.ExecuteActionOnNextTick(() => RunIfReady(command, action));

    private static void RunIfReady(string command, Action<Hero> action)
    {
        string? error = ReadyError();
        if (error != null || EnlistRules.Lord is not { } lord)
        {
            SaSLogger.Warn($"Console sas.{command} cancelled: {error ?? "Not enlisted."}");
            return;
        }
        SaSLogger.Debug($"Console sas.{command}: running.");
        action(lord);
    }

    // The console splits on single spaces: empty pieces (double spaces) are dropped, multi-word names joined again.
    private static string JoinArgs(List<string>? args)
    {
        if (args == null)
            return string.Empty;
        StringBuilder text = new();
        for (int i = 0; i < args.Count; i++)
        {
            if (string.IsNullOrWhiteSpace(args[i]))
                continue;
            if (text.Length > 0)
                text.Append(' ');
            text.Append(args[i].Trim());
        }
        return text.ToString();
    }

    // Battle, army and place of a party, for the status and list lines.
    private static string PartyState(MobileParty party)
    {
        string battle = party.MapEvent is { } mapEvent ? (mapEvent.IsSiegeAssault ? "siege assault" : "in battle") : "no battle";
        string army = party.Army is { } partyArmy ? (partyArmy.LeaderParty == party ? "army leader" : $"in the army of {partyArmy.LeaderParty?.Name}") : "no army";
        string place = party.CurrentSettlement is { } settlement ? $"in {SettlementLabel(settlement)}"
            : party.BesiegedSettlement is { } besieged ? $"besieging {SettlementLabel(besieged)}"
            : party.IsCurrentlyAtSea ? "at sea" : "on land";
        return $"{battle}, {army}, {place}";
    }
    
    // Name and id, e.g. "Pen Cannoc (town_B1)"; the commands accept either.
    private static string SettlementLabel(Settlement settlement) => $"{settlement.Name} ({settlement.StringId})";

    // The lord's record of the last service with him (EnlistmentBehavior.Return.cs), for sas.status and sas.past_service.
    private static string PastServiceLabel(Hero lord) =>
        EnlistmentBehavior.LastServiceEnd(lord) is { } end
            ? $"{end} {EnlistmentBehavior.DaysSinceLastService(lord)} days ago at tier {EnlistmentBehavior.LastServiceTier(lord)} (XP within it {EnlistmentBehavior.LastServiceXp(lord)}), services ended {EnlistmentBehavior.PastServiceCount(lord)}, enlist bargain {(EnlistmentBehavior.CanBargainOnEnlist(lord) ? "open" : "closed")}"
            : "none";

    // The interrupted service (EnlistmentBehavior.Resume.cs), for sas.past_service: the windows in hours counted / allowed.
    private static string InterruptedServiceLabel()
    {
        if (EnlistmentState.InterruptedLord is not { } lord)
            return "none";
        int window = EnlistmentBehavior.ResumeWindowHours;
        string sameTerm = EnlistmentState.InterruptedResumable
            ? $"{(EnlistmentBehavior.IsResumeOpen(lord) ? "open" : "closed")} ({EnlistmentState.InterruptedLordFreeHours}/{window} hours with him able to take you back; "
              + $"term days left {EnlistmentBehavior.InterruptedTermDaysLeft()?.ToString() ?? "none"}, raise {EnlistmentState.InterruptedWageRaisePercent}%)"
            : "not possible";
        return $"{lord.Name} ({lord.StringId}), {EnlistmentState.InterruptedKingdom?.Name?.ToString() ?? "no kingdom"}, tier {EnlistmentState.InterruptedTier} "
               + $"(XP within it {EnlistmentState.InterruptedXp}); same term {sameTerm}; transfer {(EnlistmentBehavior.IsTransferOpen ? "open" : "closed")} "
               + $"({EnlistmentState.InterruptedFreeHours}/{window} hours free)";
    }

    private static string Fail(string command, string reason)
    {
        SaSLogger.Debug($"Console sas.{command} refused: {reason}");
        return ErrorPrefix + reason;
    }

    private static string Done(string command, string message)
    {
        SaSLogger.Debug($"Console sas.{command}: {message}");
        return OkPrefix + message;
    }
}