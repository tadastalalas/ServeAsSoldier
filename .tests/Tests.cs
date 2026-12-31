using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ServeAsSoldier;
using ServeAsSoldier.Core;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Conversation;
using TaleWorlds.CampaignSystem.GameMenus;
using TaleWorlds.Core;
using TaleWorlds.Localization;
using static World;

static class Tests
{
    private static int _ok, _bad;

    private static void Is(bool condition, string what)
    {
        if (condition) { _ok++; return; }
        _bad++;
        Console.WriteLine($"  FAILED: {what}\n     clan gold {Leader.Gold}, player gold {Player.Gold}, unpaid days {EnlistmentState.UnpaidDays}, troops unpaid {LeaderParty.HasUnpaidWages}/{VassalParty.HasUnpaidWages}, messages: {string.Join("; ", Shown)}");
    }

    private static void Case(string name, Action test)
    {
        int before = _bad;
        try { Create(); test(); }
        catch (Exception e) { _bad++; Console.WriteLine("  EXCEPTION " + string.Join("\n", (e.InnerException ?? e).ToString().Split('\n').Take(9))); }
        Console.WriteLine($"{(before == _bad ? "ok  " : "BAD ")} {name}");
    }

    private const int Rank2Wage = 24;
    private const string Unpaid = "cannot pay your wages", MayLeave = "you may go freely";

    // ---------- the real ask-for-leave talk: which lines the game would offer now ----------

    private static readonly Dictionary<string, string> LordAnswers = new()
    {
        ["FLT0000867"] = "free", ["FLT0000542"] = "buyout", ["FLT0000543"] = "officer", ["FLT0000541"] = "too early",
    };

    private static string LordAnswer()
    {
        C.ConversationManager.RemoveRelatedLines(LordAnswers);
        C.ConversationManager.AddDialogFlow(EnlistmentBehavior.CreateAskLeaveDialog(), LordAnswers);
        return string.Join("+", C.ConversationManager._sentences
            .Where(s => LordAnswers.Keys.Any(id => s.Text.Value.Contains(id)) && (s.OnCondition == null || s.OnCondition()))
            .Select(s => LordAnswers[LordAnswers.Keys.First(id => s.Text.Value.Contains(id))] + (s.OutputToken == TermsState ? "" : " (closes)")));
    }

    private static int TermsState => C.ConversationManager.GetStateIndex(EnlistmentBehavior.AskLeaveTermsToken);

    private static List<ConversationSentence> PlayerLines() =>
        C.ConversationManager._sentences.Where(s => s.InputToken == TermsState && s.IsPlayer && (s.OnCondition == null || s.OnCondition())).ToList();

    private static string PlayerOptions() => string.Join(",", PlayerLines().Select(s => s.Id.Replace("sas_ask_leave_", "")).OrderBy(x => x));

    private static MenuCallbackArgs AskLeaveMenu(out bool shown)
    {
        MenuCallbackArgs args = new((TaleWorlds.CampaignSystem.GameState.MapState)null, new TextObject("")) { IsEnabled = true };
        shown = EnlistmentBehavior.sas_party_wait_ask_leave_on_condition(args);
        return args;
    }

    private static void ServeOutTerm() => EnlistmentState.TermEndTime = CampaignTime.Now - CampaignTime.Days(1);

    public static int Run()
    {
        // ---------- pay ----------
        foreach (bool first in new[] { false, true })
        {
            string order = first ? "your clan is paid first" : "his clan is paid first";
            Case($"1 a rich lord pays, {order}", () =>
            {
                Enlist(Leader); OnlyLeaderParty(); Purse(50000); Day(first);
                Is(Player.Gold == Rank2Wage, "you got your wage");
                Is(Leader.Gold == 50000 - 300 - Rank2Wage, "his clan paid it");
                Is(EnlistmentState.UnpaidDays == 0 && Shown.Count == 0, "no unpaid day, no message");
            });
            Case($"2 the clan leader has 1500 gold and no support: his troops get nothing, you neither, {order}", () =>
            {
                Enlist(Leader); OnlyLeaderParty(); Purse(1500); Day(); int gold = Player.Gold; Purse(1500); Day(first);
                Is(LeaderParty.HasUnpaidWages >= 1f, "the game left his troops without pay");
                Is(Player.Gold == gold, "no wage for you");
                Is(EnlistmentState.UnpaidDays == 2, "both days counted");
                Is(Leader.Gold == 1500, "he keeps his gold");
            });
        }
        Case("3 the game's limit for the leader's party: 1999 unpaid, 2000 paid", () =>
        {
            Enlist(Leader); OnlyLeaderParty();
            Purse(1999); Day(); Is(EnlistRules.AreLordTroopsUnpaid && Player.Gold == 0, "1999: nobody is paid");
            Purse(2000); Day(); Is(!EnlistRules.AreLordTroopsUnpaid && Player.Gold == Rank2Wage, "2000: both are paid");
        });
        Case("4 today's income counts too: 500 gold and support from the kingdom, everybody is paid", () =>
        {
            Enlist(Leader); OnlyLeaderParty();
            Purse(500, 100000); Day(); Is(!EnlistRules.AreLordTroopsUnpaid, "his troops are paid"); Is(Player.Gold == Rank2Wage && EnlistmentState.UnpaidDays == 0, "you are paid");
        });
        Case("5 a lord who does not lead his clan: unpaid below 4000 with gold in his party's chest", () =>
        {
            Enlist(Vassal); Wages[LeaderParty] = 0; VassalParty.PartyTradeGold = 5000;
            Purse(3999); Day(); Is(EnlistRules.AreLordTroopsUnpaid && Player.Gold == 0 && EnlistmentState.UnpaidDays == 1, "3999: nobody is paid");
            Purse(4000); Day(); Is(!EnlistRules.AreLordTroopsUnpaid && Player.Gold == Rank2Wage && EnlistmentState.UnpaidDays == 0, "4000: both are paid");
        });
        Case("6 only the party you serve in counts", () =>
        {
            Enlist(Leader); VassalParty.PartyTradeGold = 5000; Purse(3000); Day();
            Is(VassalParty.HasUnpaidWages >= 1f && LeaderParty.HasUnpaidWages == 0f, "the other lord's troops are unpaid, yours are not");
            Is(Player.Gold == Rank2Wage && EnlistmentState.UnpaidDays == 0, "you are paid");
        });
        Case("7 never paid when his troops get nothing: 400 random purses", () =>
        {
            Random random = new(1); int unpaid = 0, wrong = 0;
            for (int i = 0; i < 400; i++)
            {
                Hero lord = random.Next(2) == 0 ? Leader : Vassal;
                Enlist(lord, random.Next(1, 8)); Player.Gold = 0; VassalParty.PartyTradeGold = random.Next(8000);
                Purse(random.Next(9000), random.Next(2) * 100000); Day();
                if (!EnlistRules.AreLordTroopsUnpaid) continue;
                unpaid++;
                if (Player.Gold != 0 || EnlistmentState.UnpaidDays != 1) wrong++;
            }
            Is(unpaid > 50, $"the case came up ({unpaid} times)"); Is(wrong == 0, $"{wrong} times you were paid and his troops were not");
        });

        foreach (bool first in new[] { false, true })
            Case($"7b what his clan pays for you is what you get, also when it is nearly broke, {(first ? "your clan is paid first" : "his clan is paid first")}", () =>
            {
                List<string> wrong = [];
                foreach (int troops in new[] { 0, 300, 2100 })
                    foreach (int start in new[] { 0, 10, Rank2Wage, 300, 1999, 2000, 2010, 2100, 2110, 2124, 2310, 5000 })
                    {
                        Enlist(Leader); OnlyLeaderParty(); Wages[LeaderParty] = troops; Player.Gold = 0; LeaderParty.HasUnpaidWages = 0f;
                        Purse(start);
                        foreach (Clan clan in first ? new[] { PlayerClan, LordClan } : new[] { LordClan, PlayerClan })
                        {
                            int his = Leader.Gold, yours = Player.Gold;
                            Pay(clan);
                            // At his own pay-out he pays his troops and nothing else, at yours exactly what you get.
                            int due = clan == PlayerClan ? Player.Gold - yours : his < 2000 ? 0 : Math.Min(his, troops);
                            if (his - Leader.Gold != due) wrong.Add($"gold {start}, troops {troops}, pay-out of {clan.Name}: his clan lost {his - Leader.Gold}, due {due}");
                        }
                        if (Player.Gold != 0 && Player.Gold != Rank2Wage) wrong.Add($"gold {start}: you got {Player.Gold}");
                        if (EnlistmentState.UnpaidDays != (Player.Gold == 0 ? 1 : 0)) wrong.Add($"gold {start}: got {Player.Gold}, but {EnlistmentState.UnpaidDays} unpaid days");
                    }
                Is(wrong.Count == 0, string.Join(" | ", wrong));
            });

        Case("7c his gold comes back between the two pay-outs: nobody pays for nothing", () =>
        {
            Enlist(Leader); OnlyLeaderParty(); Purse(1000); Day(true); Purse(50000); int yours = Player.Gold;
            Pay(PlayerClan); Is(Player.Gold == yours && Leader.Gold == 50000, "his troops were not paid yet, you neither, he keeps the gold");
            Pay(LordClan); Is(Leader.Gold == 50000 - 300, "he pays his troops, not your wage");
            Pay(PlayerClan); Is(Player.Gold == yours + Rank2Wage && Leader.Gold == 50000 - 300 - Rank2Wage && EnlistmentState.UnpaidDays == 0, "the next day you are paid again");
        });

        // ---------- counting ----------
        Case("8 three days in a row open the free leave, a paid day closes it", () =>
        {
            Enlist(Leader);
            for (int day = 1; day <= 4; day++)
            {
                Purse(1000); Shown.Clear(); Day();
                Is(EnlistmentState.UnpaidDays == day, $"day {day} counted once");
                Is(EnlistRules.IsUnpaidLeaveOpen == day >= 3, $"day {day}: free leave {(day >= 3 ? "open" : "closed")}");
                Is(Shown.Count == 1 && Shown[0].Contains(Unpaid) && Shown[0].Contains(MayLeave) == day >= 3 && Shown[0].Contains("Leader"), $"day {day}: one message, the right one");
            }
            Purse(50000); Shown.Clear(); Day();
            Is(EnlistmentState.UnpaidDays == 0 && !EnlistRules.IsUnpaidLeaveOpen && Shown.Count == 0, "paid: count 0, closed, no message");
            Purse(1000); Day(); Is(EnlistmentState.UnpaidDays == 1, "the count starts again");
        });
        Case("9 two unpaid days, one paid, two unpaid: not three in a row", () =>
        {
            Enlist(Leader); foreach (int gold in new[] { 1000, 1000, 50000, 1000, 1000 }) { Purse(gold); Day(); }
            Is(EnlistmentState.UnpaidDays == 2 && !EnlistRules.IsUnpaidLeaveOpen, "count 2, closed");
        });
        Case("10 looking at the finances is not a pay-out", () =>
        {
            Enlist(Leader); Purse(1000); Day(); Shown.Clear();
            for (int i = 0; i < 5; i++) { Forecast(PlayerClan); Forecast(LordClan); C.Models.ClanFinanceModel.CalculateClanIncome(PlayerClan, true); }
            Is(EnlistmentState.UnpaidDays == 1 && Shown.Count == 0, "still one day, no message");
            Is(Forecast(PlayerClan) == 0, "the forecast shows no wage");
            Purse(50000); LeaderParty.HasUnpaidWages = 0f; Is(Forecast(PlayerClan) == Rank2Wage && EnlistmentState.UnpaidDays == 1, "nor does a forecast with a wage end the count");
        });
        Case("11 not in service: nothing is counted or said", () => { Purse(0); Day(); Day(); Is(EnlistmentState.UnpaidDays == 0 && Shown.Count == 0 && !EnlistRules.IsUnpaidLeaveOpen, "nothing"); });
        Case("12 the lord has no party at the moment: his clan's gold decides, no crash", () =>
        {
            Enlist(Leader); Leader._partyBelongedTo = null; Purse(1000); Day(); Is(Player.Gold == Rank2Wage, "paid from the clan's gold");
            Purse(Rank2Wage - 1); Pay(PlayerClan); Is(EnlistmentState.UnpaidDays == 1, "too little: unpaid");
        });
        Case("13 LeaveUnpaidDays: 0 = never, 1 = on the first day", () =>
        {
            Enlist(Leader); Purse(1000); SubModule.Balance.LeaveUnpaidDays = 0; Day(); Is(!EnlistRules.IsUnpaidLeaveOpen && !Shown.Last().Contains(MayLeave), "0: never");
            SubModule.Balance.LeaveUnpaidDays = 1; Is(EnlistRules.IsUnpaidLeaveOpen, "1: open");
        });
        Case("14 term served: the retirement offer is the way out, not this", () => { Enlist(Leader); EnlistmentState.UnpaidDays = 5; ServeOutTerm(); Is(!EnlistRules.IsUnpaidLeaveOpen, "closed"); AskLeaveMenu(out bool shown); Is(!shown, "the option is hidden as before"); });

        // ---------- the talk ----------
        foreach (int tier in new[] { 1, 5, 6, 7 })
            foreach (int served in new[] { 3, 30 })
                Case($"15 the talk at rank {tier} after {served} days", () =>
                {
                    bool officer = tier >= 6;
                    Enlist(Leader, tier, served);
                    foreach (int days in new[] { 0, 2 })
                    {
                        EnlistmentState.UnpaidDays = days; EnlistmentState.LeavePleaUsed = false;
                        Is(LordAnswer() == (served < 14 ? "too early (closes)" : officer ? "officer" : "buyout"), $"{days} unpaid days: the normal answer, got '{LordAnswer()}'");
                        Is(PlayerOptions() == (officer ? "go,plea,stay" : "pay,plea,serve"), $"{days} unpaid days: the normal options, got '{PlayerOptions()}'");
                    }
                    foreach (bool plea in new[] { false, true })
                    {
                        EnlistmentState.UnpaidDays = 3; EnlistmentState.LeavePleaUsed = plea;
                        Is(LordAnswer() == "free", $"3 unpaid days: exactly the free answer, got '{LordAnswer()}'");
                        Is(PlayerOptions() == "unpaid_go,unpaid_stay", $"3 unpaid days: go or stay, got '{PlayerOptions()}'");
                    }
                });
        foreach (int tier in new[] { 2, 6 })
            Case($"16 leaving for free at rank {tier}", () =>
            {
                Enlist(Leader, tier, 3); EnlistmentState.UnpaidDays = 3; Player.Gold = 777; Leader.Gold = 10; int relation = Player.GetRelation(Leader);
                PlayerLines().Single(s => s.Id == "sas_ask_leave_unpaid_go").OnConsequence();
                Is(!EnlistRules.IsEnlisted, "out of the service");
                Is(Player.Gold == 777 && Leader.Gold == 10, "nothing paid"); Is(Player.GetRelation(Leader) == relation, "no relation lost");
                Is(EnlistmentBehavior.LastServiceEnd(Leader) == PastServiceEnd.Released && EnlistmentBehavior.LastServiceTier(Leader) == tier, "remembered as released, rank kept");
                Is(EnlistmentState.UnpaidDays == 0, "count cleared");
            });
        Case("17 staying keeps the offer open", () => { Enlist(Leader); EnlistmentState.UnpaidDays = 3; PlayerLines().Single(s => s.Id == "sas_ask_leave_unpaid_stay").OnConsequence?.Invoke(); Is(EnlistRules.IsEnlisted && EnlistRules.IsUnpaidLeaveOpen, "still in service, still free to go"); });

        // ---------- the camp menu ----------
        Case("18 the menu option: greyed after a blundered plea, but not while he owes you pay", () =>
        {
            Enlist(Leader); EnlistmentState.LeaveAskBlockedUntil = CampaignTime.DaysFromNow(5);
            MenuCallbackArgs blocked = AskLeaveMenu(out bool shown); Is(shown && !blocked.IsEnabled, "greyed");
            EnlistmentState.UnpaidDays = 3; MenuCallbackArgs open = AskLeaveMenu(out shown);
            Is(shown && open.IsEnabled, "open"); Is(open.Tooltip?.ToString().Contains("Leader") == true && open.Tooltip.ToString().Contains("3"), $"tooltip names lord and days: {open.Tooltip}");
            EnlistmentState.UnpaidDays = 0; Is(!AskLeaveMenu(out _).IsEnabled, "greyed again once he has paid");
        });

        Case("18b the open camp menu follows the days: rebuilt only when the option changes", () =>
        {
            Enlist(Leader); EnlistmentState.LeaveAskBlockedUntil = CampaignTime.DaysFromNow(30); GameMenuOption option = OpenCampMenu();
            void Frame() { for (int i = 0; i < 3; i++) EnlistmentBehavior.RefreshAskLeaveOption(); }
            Frame(); Is(MenuBuilds == 1 && !option.IsEnabled, "greyed, not rebuilt");
            foreach (int day in new[] { 1, 2 }) { Purse(1000); Day(); Frame(); Is(MenuBuilds == 1 && !option.IsEnabled, $"day {day}: as it was"); }
            Purse(1000); Day(); Frame(); Is(MenuBuilds == 2 && option.IsEnabled && option.Tooltip?.ToString().Contains(": 3.") == true, $"day 3: rebuilt once, open, tooltip {option.Tooltip}");
            Purse(1000); Day(); Frame(); Is(MenuBuilds == 3 && option.Tooltip?.ToString().Contains(": 4.") == true, $"day 4: tooltip {option.Tooltip}");
            Purse(50000); Day(); Frame(); Is(MenuBuilds == 4 && !option.IsEnabled, "paid: greyed again");
        });

        // ---------- saves ----------
        Case("19 save and load in the middle", () =>
        {
            Enlist(Leader); Purse(1000); Day(); Day(); CampaignBehaviorDataStore.BehaviorSaveData save = Save();
            EnlistmentState.ResetCampaign(); Is(EnlistmentState.UnpaidDays == 0, "a new campaign starts at 0"); Load(save);
            Is(EnlistmentState.UnpaidDays == 2 && EnlistRules.Lord == Leader, "2 days are back"); Purse(1000); Day(); Is(EnlistRules.IsUnpaidLeaveOpen, "the third day opens it");
        });
        Case("20 an enlisted save of 1.5.8.0, without the new value", () =>
        {
            Enlist(Leader); CampaignBehaviorDataStore.BehaviorSaveData save = Save(); Is(save._records.Remove("sas_unpaid_days"), "the key is saved");
            EnlistmentState.ResetCampaign(); Load(save); Is(EnlistRules.Lord == Leader && EnlistmentState.UnpaidDays == 0 && !EnlistRules.IsUnpaidLeaveOpen, "loads with 0");
        });
        Case("21 SaS_Balance.xml", () => { Is(BalanceFromXml().LeaveUnpaidDays == 3 && new Balance().LeaveUnpaidDays == 3, "3 in the file and as default"); });

        // ---------- the player's own balance numbers (MyBalance.xml in Documents) ----------
        string shipped = File.ReadAllText(Path.Combine(Program.ModFiles, "ModuleData", "SaS_Balance.xml"));
        string All(Balance b) => string.Join(";", typeof(Balance).GetFields().Select(f => f.Name + "=" + f.GetValue(b)));
        string normal = All(BalanceFromXml());
        Case("22 MyBalance.xml as the mod creates it changes nothing", () =>
        {
            Balance b = BalanceFromXml(); Is(PersonalBalance.Apply(b, PersonalBalance.Explanation).Count == 0 && All(b) == normal, "all numbers as in SaS_Balance.xml");
        });
        Case("23 only the numbers in MyBalance.xml change", () =>
        {
            Balance b = BalanceFromXml(); int officer = b.OfficerTier;
            Is(PersonalBalance.Apply(b, "<MyBalance><VisitSettlementMinTier>2</VisitSettlementMinTier><EnlistMaxCrimeRating> 12.5 </EnlistMaxCrimeRating><ReformDifficulty>Hard</ReformDifficulty></MyBalance>").Count == 3, "3 changes for the log");
            Is(b.VisitSettlementMinTier == 2 && b.EnlistMaxCrimeRating == 12.5f && b.ReformDifficulty.ToString() == "Hard" && b.OfficerTier == officer, "whole number, decimal, word; the rest stays");
        });
        Case("24 wrong lines in MyBalance.xml are left out, the others count", () =>
        {
            Balance b = BalanceFromXml(); float crime = b.EnlistMaxCrimeRating;
            Is(PersonalBalance.Apply(b, "<MyBalance><NoSuchNumber>1</NoSuchNumber><MaxTier>abc</MaxTier><EnlistMaxCrimeRating>0,25</EnlistMaxCrimeRating><ReformDifficulty>99</ReformDifficulty><DailyXP/><CompanionsPerTier/><VisitSettlementMinTier>1</VisitSettlementMinTier></MyBalance>").Count == 1, "1 change");
            Is(b.VisitSettlementMinTier == 1 && b.MaxTier == 7 && b.EnlistMaxCrimeRating == crime && b.CompanionsPerTier == 1, "the good line counts, the bad ones do not");
        });
        Case("25 a broken or empty MyBalance.xml changes nothing", () =>
        {
            foreach (string text in new[] { "", "<MyBalance><MaxTier>5</MaxTier>", "no xml" }) { Balance b = BalanceFromXml(); Is(PersonalBalance.Apply(b, text).Count == 0 && All(b) == normal, $"\"{text}\""); }
        });
        Case("26 a whole copy of SaS_Balance.xml works too", () => { Balance b = new(); PersonalBalance.Apply(b, shipped); Is(All(b) == normal, "every number is found and read the same way"); });

        // ---------- XP for each rank ----------
        Case("27 rank XP comes from the settings at once", () =>
        {
            Is(EnlistmentState.NextLevelXp.SequenceEqual(new[] { 0, 1840, 3750, 6230, 9870, 14780, 20940, int.MaxValue }), "defaults");
            ServeAsSoldier.Data.ModConfiguration old = ModSettings._xml;
            ModSettings._xml = new(); ModSettings._xml.Ranks.Level2XP = 5000; Is(EnlistmentBehavior.TierStartXp(3) == 5001, "changed in the middle of a game");
            Enlist(Leader); EnlistmentState.Tier = 3; EnlistmentState.Xp = 4000; EnlistmentBehavior.RemoveServiceXp(100); Is(EnlistmentState.Xp == 4000, $"taking XP away never adds some, {EnlistmentState.Xp}");
            ModSettings._xml = old; EnlistmentBehavior.RemoveServiceXp(100); Is(EnlistmentState.Xp == 3900, "normal"); EnlistmentBehavior.RemoveServiceXp(5000); Is(EnlistmentState.Xp == 3751, "not below the rank's start");
        });

        Console.WriteLine($"{_ok} checks passed, {_bad} failed");
        return _bad == 0 ? 0 : 1;
    }

    private static CampaignBehaviorDataStore.BehaviorSaveData Save()
    {
        CampaignBehaviorDataStore.BehaviorSaveData save = new(true);
        SubModule.Enlistment.SyncData(save);
        return save;
    }

    private static void Load(CampaignBehaviorDataStore.BehaviorSaveData save)
    {
        Set(save, "_isSaving", false);
        SubModule.Enlistment = new EnlistmentBehavior();
        SubModule.Enlistment.SyncData(save);
    }
}
