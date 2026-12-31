using System.Collections.Generic;
using ServeAsSoldier.Compat;
using ServeAsSoldier.Core;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Library;

namespace ServeAsSoldier.Diagnostics;

// sas.add_xp / sas.daily / sas.promote — rank progress through the normal code: service XP as after a battle, then the SaS daily tick (rank-up → promotion dialog, else vassal / retirement offer); sas.tier / sas.demote / sas.remove_xp set the rank or lower XP directly; sas.reputation sets the lord or kingdom reputation.
internal static partial class SaSConsoleCommands
{
    // sas.add_xp <n>: service XP only (reputation is apart); rank-ups come with the next daily tick.
    [CommandLineFunctionality.CommandLineArgumentFunction("add_xp", Group)]
    private static string AddXp(List<string> args)
    {
        if (ReadyError() is { } error)
            return Fail("add_xp", error);
        int max = SubModule.Balance.ConsoleMaxXp;
        if (!int.TryParse(JoinArgs(args), out int xp) || xp < 1 || xp > max)
            return Fail("add_xp", $"Usage: sas.add_xp <1-{max}>.");
        QueueIfReady("add_xp", _ => EnlistmentBehavior.AddServiceXp(xp, SaSApiHooks.XpConsole));
        return Done("add_xp", $"Adding {xp} service XP on the next tick (XP {EnlistmentState.Xp} -> {EnlistmentState.Xp + xp}); rank-ups come with the next daily tick (sas.daily).");
    }

    // sas.daily: the SaS daily tick once (vanilla's does not run): daily XP, duty XP, rank-up → promotion dialog, else vassal / retirement offer. The wage comes with the game's own day.
    [CommandLineFunctionality.CommandLineArgumentFunction("daily", Group)]
    private static string Daily(List<string> args)
    {
        if (ReadyError() is { } error)
            return Fail("daily", error);
        QueueIfReady("daily", _ => SubModule.Enlistment.DailyTick());
        return Done("daily", "Running the SaS daily tick on the next tick.");
    }

    // sas.unpaid <n>: days in a row without pay, as if the lord's clan had been broke (EnlistRules.IsUnpaidLeaveOpen); the next paid day clears it.
    [CommandLineFunctionality.CommandLineArgumentFunction("unpaid", Group)]
    private static string Unpaid(List<string> args)
    {
        if (ReadyError() is { } error)
            return Fail("unpaid", error);
        if (!int.TryParse(JoinArgs(args), out int days) || days < 0 || days > SubModule.Balance.RetireTermDays)
            return Fail("unpaid", $"Usage: sas.unpaid <0-{SubModule.Balance.RetireTermDays}>.");
        QueueIfReady("unpaid", _ => EnlistmentState.UnpaidDays = days);
        return Done("unpaid", $"Setting days without pay {EnlistmentState.UnpaidDays} -> {days} on the next tick (free to leave from {SubModule.Balance.LeaveUnpaidDays}).");
    }

    // sas.promote: the XP the next tier still needs, then the daily tick → the normal promotion dialog.
    [CommandLineFunctionality.CommandLineArgumentFunction("promote", Group)]
    private static string Promote(List<string> args)
    {
        if ((ReadyError() ?? PromoteError()) is { } error)
            return Fail("promote", error);
        QueueIfReady("promote", PromoteNow);
        return Done("promote", $"Promoting to tier {EnlistmentState.Tier + 1} on the next tick (missing XP + one SaS daily tick).");
    }

    private static string? PromoteError() =>
        EnlistRules.IsMaxTier || EnlistmentState.Tier < 0 || EnlistmentState.Tier >= EnlistmentState.NextLevelXp.Length ? "Already at max tier."
        : EnlistmentBehavior.IsOfficerGateClosed(EnlistmentState.Tier + 1) ? $"The officer ranks need {EnlistmentBehavior.ReputationBand.Trusted} lord reputation (sas.reputation lord {SubModule.Balance.ReputationTrusted})."
        : SaSApiHooks.PromotionVetoReason(EnlistmentState.Tier + 1) is { } held ? $"Another mod holds the promotion (public API PromotionVeto, see sas.api): {held}"
        : null;

    // The rank-up happens when XP > the current tier's threshold.
    private static void PromoteNow(Hero lord)
    {
        if (PromoteError() is { } error)
        {
            SaSLogger.Warn($"Console sas.promote cancelled: {error}");
            return;
        }
        int missing = EnlistmentState.NextLevelXp[EnlistmentState.Tier] + 1 - EnlistmentState.Xp;
        if (missing > 0)
            EnlistmentBehavior.AddServiceXp(missing, SaSApiHooks.XpConsole);
        SubModule.Enlistment.DailyTick();
    }
    
    // sas.tier <1-7>: that tier at its starting XP, without the promotion dialog.
    [CommandLineFunctionality.CommandLineArgumentFunction("tier", Group)]
    private static string SetTier(List<string> args)
    {
        if (ReadyError() is { } error)
            return Fail("tier", error);
        if (!int.TryParse(JoinArgs(args), out int tier) || tier < 1 || tier > EnlistRules.MaxTier)
            return Fail("tier", $"Usage: sas.tier <1-{EnlistRules.MaxTier}>.");
        QueueIfReady("tier", _ => EnlistmentBehavior.SetTier(tier));
        return Done("tier", $"Setting tier {EnlistmentState.Tier} -> {tier} on the next tick (XP -> {EnlistmentBehavior.TierStartXp(tier)}).");
    }

    // sas.demote: one tier down, XP as on reaching it.
    [CommandLineFunctionality.CommandLineArgumentFunction("demote", Group)]
    private static string Demote(List<string> args)
    {
        if ((ReadyError() ?? DemoteError()) is { } error)
            return Fail("demote", error);
        QueueIfReady("demote", _ => DemoteNow());
        return Done("demote", $"Demoting to tier {EnlistmentState.Tier - 1} on the next tick (XP -> {EnlistmentBehavior.TierStartXp(EnlistmentState.Tier - 1)}).");
    }

    private static string? DemoteError() => EnlistmentState.Tier <= 1 ? "Already at tier 1." : null;

    private static void DemoteNow()
    {
        if (DemoteError() is { } error)
        {
            SaSLogger.Warn($"Console sas.demote cancelled: {error}");
            return;
        }
        EnlistmentBehavior.SetTier(EnlistmentState.Tier - 1);
    }

    // sas.remove_xp <n>: service XP only, not below the current tier's starting XP (sas.demote lowers the tier).
    [CommandLineFunctionality.CommandLineArgumentFunction("remove_xp", Group)]
    private static string RemoveXp(List<string> args)
    {
        if (ReadyError() is { } error)
            return Fail("remove_xp", error);
        int max = SubModule.Balance.ConsoleMaxXp;
        if (!int.TryParse(JoinArgs(args), out int xp) || xp < 1 || xp > max)
            return Fail("remove_xp", $"Usage: sas.remove_xp <1-{max}>.");
        QueueIfReady("remove_xp", _ => EnlistmentBehavior.RemoveServiceXp(xp));
        return Done("remove_xp", $"Removing up to {xp} service XP on the next tick (XP {EnlistmentState.Xp}, floor {EnlistmentBehavior.TierStartXp(EnlistmentState.Tier)}).");
    }

    // sas.reputation <lord|kingdom> <0-ReputationMax>: sets the reputation with the served lord or his kingdom (no perks, no relation carry, no kingdom share).
    [CommandLineFunctionality.CommandLineArgumentFunction("reputation", Group)]
    private static string Reputation(List<string> args)
    {
        if (ReadyError() is { } error)
            return Fail("reputation", error);
        int max = SubModule.Balance.ReputationMax;
        string usage = $"Usage: sas.reputation <lord|kingdom> <0-{max}>.";
        if (args.Count != 2 || !int.TryParse(args[1], out int value) || value < 0 || value > max)
            return Fail("reputation", usage);
        bool kingdom = args[0] == "kingdom";
        if (!kingdom && args[0] != "lord")
            return Fail("reputation", usage);
        QueueIfReady("reputation", lord =>
        {
            if (kingdom)
                EnlistmentBehavior.SetKingdomReputation(lord.MapFaction, value);
            else
                EnlistmentBehavior.SetLordReputation(lord, value);
        });
        return Done("reputation", $"Setting {args[0]} reputation to {value} ({EnlistmentBehavior.BandOf(value)}) on the next tick.");
    }
}