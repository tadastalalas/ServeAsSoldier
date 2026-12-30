using System;
using ServeAsSoldier.Compat;
using ServeAsSoldier.Diagnostics;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Localization;

namespace ServeAsSoldier.Core;

// SaS-FEATURE: Interrupted service — a service ended without the player's choice stays one record (EnlistmentState.Interrupted*). After the lord's capture, the player's
// capture or the lord losing his party, enlisting with that lord again within Balance.ResumeServiceDays (only days on which the player is free and the lord leads a party in
// a kingdom count) picks up the same term: days left, pay raise, leave plea and its lock, probation and pardons; the days away are not served, paid or given XP, and the enlist
// talk names the days left instead of offering the pay bargain. After any of those, the lord's death or his leaving the kingdom, within Balance.ResumeServiceDays of days the
// player is free, another lord of the same kingdom takes him at the rank left at minus Balance.TransferRankLoss (an officer rank only with that lord's Trusted reputation; the
// XP earned within the rank comes along when no rank is lost; never raises the rank a lord gives a deserter of his: JoiningTier). The record ends with the next enlistment,
// used or not, or once both windows are over | gate: always (windows: not enlisted)
public partial class EnlistmentBehavior
{
    // ---------- record (LeaveLordPartyAction, Lord still set) ----------

    // Endings that keep the term open with the same lord.
    private static bool IsResumableEnd(string endReason) =>
        endReason is SaSApiPublisher.EndLordCaptured or SaSApiPublisher.EndPlayerCaptured or SaSApiPublisher.EndLordLostParty;

    // Endings without the player's choice: all of them open the transfer.
    private static bool IsInterruptedEnd(string endReason) =>
        IsResumableEnd(endReason) || endReason is SaSApiPublisher.EndLordDied or SaSApiPublisher.EndLordLeftKingdom;

    // Every ending replaces the record; one of the player's choice leaves none.
    private static void RecordInterruptedService(Hero lord, string endReason)
    {
        EnlistmentState.ClearInterruptedService();
        if (!IsInterruptedEnd(endReason) || SubModule.Balance.ResumeServiceDays <= 0)
            return;
        bool resumable = IsResumableEnd(endReason);
        // Left the kingdom: his clan is already out of it.
        Kingdom? kingdom = EnlistmentState.ServedKingdom ?? lord.Clan?.Kingdom;
        // Nothing to use: no term to pick up, no kingdom to be taken in by.
        if (!resumable && kingdom == null)
            return;
        EnlistmentState.InterruptedLord = lord;
        EnlistmentState.InterruptedKingdom = kingdom;
        EnlistmentState.InterruptedResumable = resumable;
        EnlistmentState.InterruptedTier = EnlistmentState.Tier;
        EnlistmentState.InterruptedXp = TierXpEarned();
        EnlistmentState.InterruptedTime = CampaignTime.Now;
        EnlistmentState.InterruptedEnlistTime = EnlistmentState.EnlistTime;
        EnlistmentState.InterruptedTermEndTime = EnlistmentState.TermEndTime;
        EnlistmentState.InterruptedRetirementAskTime = EnlistmentState.RetirementAskTime;
        EnlistmentState.InterruptedWageRaisePercent = EnlistmentState.WageRaisePercent;
        EnlistmentState.InterruptedLeavePleaUsed = EnlistmentState.LeavePleaUsed;
        EnlistmentState.InterruptedLeaveAskBlockedUntil = EnlistmentState.LeaveAskBlockedUntil;
        EnlistmentState.InterruptedProbation = EnlistmentState.Probation;
        EnlistmentState.InterruptedDesertionsCaught = EnlistmentState.DesertionsCaught;
        SaSLogger.Debug($"Interrupted service with {lord.Name} ({lord.StringId}), {endReason}: kingdom {kingdom?.Name}, tier {EnlistmentState.InterruptedTier}, "
                        + $"XP within it {EnlistmentState.InterruptedXp}, resumable {resumable}, term days left {InterruptedTermDaysLeft()}.");
    }

    // ---------- windows (HourlyTick) ----------

    internal static int ResumeWindowHours => SubModule.Balance.ResumeServiceDays * CampaignTime.HoursInDay;

    // The lord could take the player back now: alive, free, leading a party, his clan in a kingdom.
    private static bool CanTakeBack(Hero lord) =>
        lord is { IsAlive: true, IsPrisoner: false } && lord.PartyBelongedTo?.LeaderHero == lord && lord.Clan is { Kingdom: not null };

    // Every hour while not enlisted and free: the transfer window runs, the resume window only while the lord could take him back; both over → no record.
    private static void TickInterruptedService()
    {
        if (EnlistmentState.InterruptedLord is not { } lord || EnlistRules.IsEnlisted || Hero.MainHero.IsPrisoner)
            return;
        EnlistmentState.InterruptedFreeHours++;
        if (EnlistmentState.InterruptedResumable && CanTakeBack(lord))
            EnlistmentState.InterruptedLordFreeHours++;
        if (IsTransferOpen || IsResumeOpen(lord))
            return;
        SaSLogger.Debug($"Interrupted service with {lord.Name} ({lord.StringId}) dropped: free hours {EnlistmentState.InterruptedFreeHours}, "
                        + $"with the lord able to take you back {EnlistmentState.InterruptedLordFreeHours}, window {ResumeWindowHours}.");
        EnlistmentState.ClearInterruptedService();
    }

    // ---------- reads (enlist talk, JoiningTier / JoiningXp, JoinPartyAction, sas.past_service) ----------

    // The interrupted term with this lord can be picked up.
    internal static bool IsResumeOpen(Hero lord) =>
        EnlistmentState.InterruptedResumable && EnlistmentState.InterruptedLord == lord && lord.IsAlive
        && EnlistmentState.InterruptedLordFreeHours <= ResumeWindowHours;

    // A lord of the kingdom served can take the player in by the interrupted service.
    internal static bool IsTransferOpen =>
        EnlistmentState.InterruptedLord != null && EnlistmentState.InterruptedKingdom is { IsEliminated: false }
        && EnlistmentState.InterruptedFreeHours <= ResumeWindowHours;

    // Rank this lord gives by the interrupted service (JoiningTier); 0 = none (no record, window over, another kingdom, kingdom gone).
    internal static int TransferTier(Hero lord)
    {
        if (!IsTransferOpen || lord.Clan?.Kingdom is not { } kingdom || kingdom != EnlistmentState.InterruptedKingdom)
            return 0;
        int tier = Math.Max(1, EnlistmentState.InterruptedTier - Math.Max(0, SubModule.Balance.TransferRankLoss));
        // The officer ranks need this lord's trust, as a promotion into them does (IsOfficerGateClosed).
        if (tier >= EnlistRules.OfficerTier && LordBand(lord) < ReputationBand.Trusted)
            tier = EnlistRules.OfficerTier - 1;
        return tier;
    }

    // Days left of the interrupted term when it stopped (0 = it was served); null = it had none (service saved before terms existed: a new one starts).
    internal static int? InterruptedTermDaysLeft()
    {
        if (EnlistmentState.InterruptedTermEndTime == CampaignTime.Zero)
            return null;
        double days = (EnlistmentState.InterruptedTermEndTime - EnlistmentState.InterruptedTime).ToDays;
        return days > 0 ? (int)Math.Ceiling(days) : 0;
    }

    // ---------- picking the term up (JoinPartyAction, after EnlistmentState.Reset) ----------

    // The term as it stood; its dates move by the days away, so those are neither served nor paid and it keeps its days left. Zero dates stay zero.
    // LeaveAskBlockedUntil keeps its date: the lord's "not for N days" runs on the calendar. raisePercent: a raise bargained now (none: the bargain is not offered).
    private static void ResumeInterruptedTerm(Hero lord, int raisePercent)
    {
        CampaignTime away = CampaignTime.Now - EnlistmentState.InterruptedTime;
        EnlistmentState.EnlistTime = Later(EnlistmentState.InterruptedEnlistTime, away);
        EnlistmentState.TermEndTime = Later(EnlistmentState.InterruptedTermEndTime, away);
        EnlistmentState.RetirementAskTime = Later(EnlistmentState.InterruptedRetirementAskTime, away);
        EnlistmentState.WageRaisePercent = Math.Max(raisePercent, EnlistmentState.InterruptedWageRaisePercent);
        EnlistmentState.LeavePleaUsed = EnlistmentState.InterruptedLeavePleaUsed;
        EnlistmentState.LeaveAskBlockedUntil = EnlistmentState.InterruptedLeaveAskBlockedUntil;
        EnlistmentState.Probation = EnlistmentState.InterruptedProbation;
        EnlistmentState.DesertionsCaught = EnlistmentState.InterruptedDesertionsCaught;
        SaSLogger.Debug($"Term with {lord.Name} picked up after {away.ToDays:0.0} days away: term days left {InterruptedTermDaysLeft()}, raise {EnlistmentState.WageRaisePercent}%, "
                        + $"plea used {EnlistmentState.LeavePleaUsed}, probation {EnlistmentState.Probation}, pardons {EnlistmentState.DesertionsCaught}.");
    }

    private static CampaignTime Later(CampaignTime time, CampaignTime by) => time == CampaignTime.Zero ? time : time + by;

    // ---------- texts ----------

    // Enlist talk terms line (Dialogs.cs EnlistTerms) while the term can be picked up: its days left (or served) at its pay, raise included.
    // null = not picked up, or a term that never started (standard terms).
    private static TextObject? ResumedTermsLine(Hero lord, int tier)
    {
        if (!IsResumeOpen(lord) || InterruptedTermDaysLeft() is not { } daysLeft)
            return null;
        TextObject line = new(daysLeft > 0 ? Texts.Ids.ResumeTermsDaysLeft : Texts.Ids.ResumeTermsServed);
        line.SetTextVariable("DAYS", daysLeft);
        line.SetTextVariable("WAGE", TierWage(tier) + WageRaise(tier, EnlistmentState.InterruptedWageRaisePercent));
        line.SetTextVariable("COIN", CoinIcon);
        return line;
    }

    private static void ShowResumedTerm(Hero lord)
    {
        TextObject text = new(Texts.Ids.ResumedTerm);
        text.SetTextVariable("HERO", Hero.MainHero.Name.ToString());
        text.SetTextVariable("LORD", lord.Name.ToString());
        MBInformationManager.AddQuickInformation(text, 0, Hero.MainHero.CharacterObject, null, "");
    }

    // ---------- sas.interrupt ----------

    // Ends the service through the normal ending code as if endReason had happened (nothing happens to the lord or the player): kit kept, baggage lost.
    internal static void InterruptServiceByConsole(string endReason) => LeaveService(ServiceEnd.BaggageLost, endReason);
}
