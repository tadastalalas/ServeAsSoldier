using System;
using ServeAsSoldier.Compat;
using ServeAsSoldier.Diagnostics;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.Localization;

namespace ServeAsSoldier.Core;

// SaS-FEATURE: Returning to a lord served before — every ending with a reason (not his death) and a defection record how the service with him ended, the day, the tier left at and the XP earned within it; enlisting with him again he greets the player by that ending (a deserter by his Mercy), a time away under Balance.ReturnShortAbsenceDays or from Balance.ReturnLongAbsenceDays, and the old rank kept or lost; back at the rank left at, Balance.ReturnXpKeptPercent of that XP comes back (JoiningXp); after a desertion, jail or defection he takes the player back on probation for the term (caught deserting: jail, no plea) and hears no pay bargain; retiring opens the pay bargain once more, from Balance.ReturnBargainMinDays after it; none while an interrupted term with him is picked up (Resume.cs) | gate: always
public partial class EnlistmentBehavior
{
    // Whole campaign days; the record keeps the day a service ended.
    internal static int CampaignDay => (int)CampaignTime.Now.ToDays;

    // ---------- record ----------

    // LeaveLordPartyAction: SaSApiPublisher.End* id → the ending recorded; null = none (clean-up without a reason; the lord died and will never ask).
    private static PastServiceEnd? PastServiceEndFor(string endReason) => endReason switch
    {
        "" or SaSApiPublisher.EndLordDied => null,
        SaSApiPublisher.EndRetired => PastServiceEnd.Retired,
        SaSApiPublisher.EndReleased => PastServiceEnd.Released,
        SaSApiPublisher.EndDeserted => PastServiceEnd.Deserted,
        SaSApiPublisher.EndJailedForDesertion => PastServiceEnd.Jailed,
        SaSApiPublisher.EndLordCaptured => PastServiceEnd.LordCaptured,
        SaSApiPublisher.EndPlayerCaptured => PastServiceEnd.PlayerCaptured,
        _ => PastServiceEnd.Other,
    };

    // Every ending of a service with a reason (LeaveLordPartyAction, Lord still set), a defection, sas.past_service. Replaces the lord's last record.
    // xp: service XP earned within that tier (TierXpEarned), given back on joining him again at it (JoiningXp).
    internal static void RecordPastService(Hero lord, PastServiceEnd end, int tier, int xp, int endDay)
    {
        EnlistmentState.PastServiceCounts.TryGetValue(lord, out int count);
        EnlistmentState.PastServiceEnds[lord] = (int)end;
        EnlistmentState.PastServiceEndDays[lord] = endDay;
        EnlistmentState.PastServiceTiers[lord] = tier;
        EnlistmentState.PastServiceXp[lord] = Math.Max(0, xp);
        EnlistmentState.PastServiceCounts[lord] = count + 1;
        // Retiring opens his pay bargain once more (CanBargainOnEnlist: from Balance.ReturnBargainMinDays after it; used up again by MarkBargained).
        if (end == PastServiceEnd.Retired)
            EnlistmentState.BargainedLords.Remove(lord);
        SaSLogger.Debug($"Past service with {lord.Name} ({lord.StringId}): {end}, day {endDay}, tier {tier}, XP within it {xp}, services {count + 1}.");
    }

    // sas.past_service clear.
    internal static void ForgetPastService(Hero lord)
    {
        EnlistmentState.PastServiceEnds.Remove(lord);
        EnlistmentState.PastServiceEndDays.Remove(lord);
        EnlistmentState.PastServiceTiers.Remove(lord);
        EnlistmentState.PastServiceXp.Remove(lord);
        EnlistmentState.PastServiceCounts.Remove(lord);
    }

    // ---------- read ----------

    // null = never served him (or no ending recorded).
    internal static PastServiceEnd? LastServiceEnd(Hero lord) =>
        EnlistmentState.PastServiceEnds.TryGetValue(lord, out int end) ? (PastServiceEnd)end : null;

    internal static int DaysSinceLastService(Hero lord) =>
        EnlistmentState.PastServiceEndDays.TryGetValue(lord, out int day) ? CampaignDay - day : 0;

    internal static int LastServiceTier(Hero lord) =>
        EnlistmentState.PastServiceTiers.TryGetValue(lord, out int tier) ? tier : 1;

    // 0 = none recorded (no record, or one written before 1.5.7.8).
    internal static int LastServiceXp(Hero lord) =>
        EnlistmentState.PastServiceXp.TryGetValue(lord, out int xp) ? xp : 0;

    internal static int PastServiceCount(Hero lord) =>
        EnlistmentState.PastServiceCounts.TryGetValue(lord, out int count) ? count : 0;

    // The player deserted (away or jailed) or went over to the enemy: probation (JoinPartyAction), no pay bargain.
    internal static bool LeftAsDeserter(Hero lord) =>
        LastServiceEnd(lord) is PastServiceEnd.Deserted or PastServiceEnd.Jailed or PastServiceEnd.Defected;

    // ---------- enlist talk ----------

    // The pay bargain once per lord (BargainedLords); retiring from his service opens it again (RecordPastService), from Balance.ReturnBargainMinDays after it;
    // never after a desertion or defection, nor while an interrupted term with him is picked up (Resume.cs: its pay holds). Also shown by sas.past_service.
    internal static bool CanBargainOnEnlist(Hero lord) =>
        !EnlistmentState.BargainedLords.Contains(lord) && !LeftAsDeserter(lord) && !IsResumeOpen(lord)
        && !(LastServiceEnd(lord) == PastServiceEnd.Retired && DaysSinceLastService(lord) < SubModule.Balance.ReturnBargainMinDays);

    // Opening line: the rank greeting; for a lord served before, how the last service ended, the time away (short / long) and the old rank kept or lost.
    private static TextObject EnlistGreeting(Hero lord, int tier)
    {
        if (LastServiceEnd(lord) is not { } end)
            return RankGreeting(tier);
        Balance b = SubModule.Balance;
        TextObject greeting = ReturnGreeting(lord, end);
        int daysAway = DaysSinceLastService(lord);
        if (daysAway < b.ReturnShortAbsenceDays)
            greeting = TwoSentences(greeting, Texts.ReturnSoon);
        else if (daysAway >= b.ReturnLongAbsenceDays)
            greeting = TwoSentences(greeting, Texts.ReturnLongAway);
        int oldTier = LastServiceTier(lord);
        if (oldTier > 1 && tier <= oldTier)
        {
            TextObject rank = new(tier == oldTier ? Texts.Ids.ReturnRankKept : Texts.Ids.ReturnRankLost);
            rank.SetTextVariable("OLD_RANK", RankName(oldTier));
            rank.SetTextVariable("RANK", RankName(tier));
            greeting = TwoSentences(greeting, rank);
        }
        return greeting;
    }

    private static TextObject ReturnGreeting(Hero lord, PastServiceEnd end) => end switch
    {
        PastServiceEnd.Retired => Texts.ReturnRetired,
        PastServiceEnd.Released => Texts.ReturnReleased,
        PastServiceEnd.Deserted => lord.GetTraitLevel(DefaultTraits.Mercy) > 0 ? Texts.ReturnDesertedMerciful : Texts.ReturnDesertedHarsh,
        PastServiceEnd.Jailed => Texts.ReturnJailed,
        PastServiceEnd.Defected => Texts.ReturnDefected,
        PastServiceEnd.LordCaptured => Texts.ReturnLordCaptured,
        PastServiceEnd.PlayerCaptured => Texts.ReturnPlayerCaptured,
        _ => Texts.ReturnOther,
    };

    private static TextObject TwoSentences(TextObject first, TextObject second)
    {
        TextObject text = new(Texts.Ids.RawTwoSentences);
        text.SetTextVariable("FIRST", first);
        text.SetTextVariable("SECOND", second);
        return text;
    }
}
