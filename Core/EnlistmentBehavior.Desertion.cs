using System;
using System.Collections.Generic;
using ServeAsSoldier.Compat;
using ServeAsSoldier.Diagnostics;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.Conversation.Persuasion;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace ServeAsSoldier.Core;

// SaS-FEATURE: Desertion (party_wait "Abandon Party") — escape roll from Roguery / Scouting / Riding, night, camp, army and rank; away: kit kept, baggage lost, reputation with the lord lost and kingdom reputation down by Balance.DesertKingdomReputation, crime and relation losses; caught a first time: the player pleads (persuasion talk, three rounds, the lord's Mercy eases or hardens every argument): won = pardon (lash, fine, kill pay lost, one rank down, Balance.DesertPardonLordReputation lord reputation; with a critical success only the rank and the reputation; demoted below officer rank: his own troops go to the lord's party), lost or blunder = the player and his companions are jailed (kit kept, baggage lost); caught again, or on probation (taken back after a desertion or defection, Return.cs): jail without a plea, the Abandon tooltip says so; "Abandon Party" in the lord's battle menus (FleeBattle: always gets away, same penalties as a desertion that got away; greyed out at sea and in a sally-out) | gate: IsEnlisted
public partial class EnlistmentBehavior
{
    private static bool IsDesertionAtSea => EnlistRules.LordParty?.IsCurrentlyAtSea == true || MobileParty.MainParty.IsCurrentlyAtSea;
    private static bool IsEarlyDesertion => ServedDays < SubModule.Balance.DesertEarlyDays;

    // Escape chance in percent (formula in Balance, Desertion block).
    private static int DesertChance()
    {
        Balance b = SubModule.Balance;
        Hero player = Hero.MainHero;
        float chance = b.DesertBaseChance
            + player.GetSkillValue(DefaultSkills.Roguery) * b.DesertRogueryFactor
            + player.GetSkillValue(DefaultSkills.Scouting) * b.DesertScoutingFactor;
        if (player.CharacterObject.IsMounted)
            chance += player.GetSkillValue(DefaultSkills.Riding) * b.DesertRidingFactor;
        if (Campaign.Current.IsNight)
            chance += b.DesertNightBonus;
        if (EnlistRules.LordParty is { } party)
        {
            if (party.CurrentSettlement != null || party.BesiegedSettlement != null)
                chance -= b.DesertCampPenalty;
            if (party.Army != null)
                chance -= b.DesertArmyPenalty;
        }
        chance -= (EnlistmentState.Tier - 1) * b.DesertTierPenalty;
        return Math.Max(b.DesertMinChance, Math.Min(b.DesertMaxChance, (int)chance));
    }

    private static TextObject DesertTooltip(Hero lord)
    {
        TextObject tooltip = new(Texts.Ids.SlipOutOfCampChance);
        tooltip.SetTextVariable("LORD", lord.Name);
        tooltip.SetTextVariable("CHANCE", DesertChance());
        tooltip.SetTextVariable("FACTION", lord.MapFaction.Name);
        if (!IsDesertionPleaBarred)
            return tooltip;
        TextObject note = new(Texts.Ids.DesertNoHearing);
        note.SetTextVariable("LORD", lord.Name);
        return TwoSentences(tooltip, note);
    }

    // Caught deserting, no plea: pardoned once this service already, or on probation (taken back after a desertion or defection, Return.cs).
    private static bool IsDesertionPleaBarred => EnlistmentState.DesertionsCaught > 0 || EnlistmentState.Probation;

    // Inquiry "Yes". The lord may have entered a battle or put to sea while it was open; leaving mid-encounter breaks it.
    private static void AbandonParty()
    {
        if (EnlistRules.Lord is not { } lord || EnlistRules.IsLordInBattle || IsDesertionAtSea)
            return;
        if (MBRandom.RandomInt(100) < DesertChance())
        {
            bool early = IsEarlyDesertion;
            LeaveService(ServiceEnd.BaggageLost, SaSApiPublisher.EndDeserted);
            ApplyDesertionPenalties(lord, early);
            ShowSlippedAway(lord);
            return;
        }
        EnlistmentState.Conversation = SaSConversation.Desertion;
        OpenLordConversation(lord, CreateDesertionCaughtDialog());
    }

    // Battle-menu "Abandon Party" (Menus.cs, inquiry "Yes"): no escape roll, no one stops a man in the chaos of a battle; otherwise a desertion that got away.
    // Out of the battle like "Wait in reserve" first (out of the army, then Finish), so the lord's side fights on without the player.
    private static void FleeBattle()
    {
        if (EnlistRules.Lord is not { } lord || EnlistRules.IsTermServed || IsDesertionAtSea || IsInSallyOut)
            return;
        bool early = IsEarlyDesertion;
        // A raid encounter would start the raid again on Finish (vanilla's own "Abandon army" clears it too).
        if (PlayerEncounter.Current is { } encounter)
            encounter.ForceRaid = false;
        LeaveArmyForReserve();
        if (PlayerEncounter.Current != null)
            PlayerEncounter.Finish(true);
        LeaveService(ServiceEnd.BaggageLost, SaSApiPublisher.EndDeserted);
        ApplyDesertionPenalties(lord, early);
        ShowFledBattle(lord);
    }

    // A sally-out: the gates are shut behind the sortie (vanilla hides its own "Abandon army" there too).
    private static bool IsInSallyOut => EnlistRules.LordParty?.MapEvent is { IsSallyOut: true } || MobileParty.MainParty.MapEvent is { IsSallyOut: true };

    private static void ShowFledBattle(Hero lord)
    {
        TextObject text = new(Texts.Ids.YouFledTheBattle);
        text.SetTextVariable("FACTION", lord.MapFaction.Name);
        MBInformationManager.AddQuickInformation(text, 0, Hero.MainHero.CharacterObject, null, "");
    }

    // After leaving (and after TakePrisonerAction: vanilla's execution roll reads the captor's relation at capture).
    // Reputation with the lord is lost, the kingdom's drops by Balance.DesertKingdomReputation; crime, early-desertion relation, clan leaders' relation.
    private static void ApplyDesertionPenalties(Hero lord, bool early)
    {
        Balance b = SubModule.Balance;
        IFaction faction = lord.MapFaction;
        SetLordReputation(lord, 0);
        ChangeKingdomReputation(faction, b.DesertKingdomReputation);
        ChangeCrimeRatingAction.Apply(faction, b.AbandonCrimeRating, true);
        if (early)
            ChangeRelationAction.ApplyPlayerRelation(lord, b.DesertEarlyLordRelation, true, true);
        if (lord.Clan?.Kingdom is not { } kingdom)
            return;
        foreach (Clan clan in kingdom.Clans)
        {
            if (!clan.IsUnderMercenaryService && clan.Leader is { } leader)
                ChangeRelationAction.ApplyPlayerRelation(leader, b.AbandonClanLeaderRelation, true, true);
        }
    }

    private static void ShowSlippedAway(Hero lord)
    {
        TextObject text = new(Texts.Ids.YouSlippedOutOfCamp);
        text.SetTextVariable("FACTION", lord.MapFaction.Name);
        MBInformationManager.AddQuickInformation(text, 0, Hero.MainHero.CharacterObject, null, "");
    }

    private static void ShowDesertionMessage(TextObject text) => InformationManager.DisplayMessage(new InformationMessage(text.ToString()));

    // ---------- caught ----------

    // First offence: the player pleads (persuasion talk, exits below); caught again, or on probation: no plea, jail.
    private static DialogFlow CreateDesertionCaughtDialog()
    {
        TextObject intro = new(Texts.Ids.MySentriesDraggedYouBack);
        TextObject noPlea = EnlistmentState.Probation ? Texts.ProbationNoPlea : Texts.IForgaveYouOnceI;
        return DialogFlow.CreateDialogFlow("start", LordDialogPriority)
            .NpcLine(intro)
            .Condition(() => LordConversationOnCondition(intro, SaSConversation.Desertion))
            .Consequence(ClearConversation)
            .BeginPlayerOptions()
                .PlayerOption(Texts.HearMeOutMyLord)
                .Condition(() => !IsDesertionPleaBarred)
                .ClickableCondition(DesertionPleaHint)
                .Consequence(StartDesertionPlea)
                .GotoDialogState(PersuasionRoundToken)
                .PlayerOption(Texts.IHaveNoExcuseMy)
                .Condition(() => IsDesertionPleaBarred)
                .NpcLine(noPlea)
                .Consequence(JailDeserter)
                .CloseDialog()
            .EndPlayerOptions()
            .CloseDialog();
    }

    private void AddDesertionPleaLines(CampaignGameStarter starter)
    {
        starter.AddDialogLine("sas_desertion_plea_pardon_lenient", PersuasionRoundToken, "close_window", Texts.Ids.DesertionPleaPardonLenient, sas_desertion_plea_pardon_lenient_on_condition, sas_desertion_plea_pardon_lenient_on_consequence);
        starter.AddDialogLine("sas_desertion_plea_pardon", PersuasionRoundToken, "close_window", Texts.Ids.DesertionPleaPardon, sas_desertion_plea_pardon_on_condition, sas_desertion_plea_pardon_on_consequence);
        starter.AddDialogLine("sas_desertion_plea_jail", PersuasionRoundToken, "close_window", Texts.Ids.DesertionPleaJail, sas_desertion_plea_jail_on_condition, sas_desertion_plea_jail_on_consequence);
        starter.AddDialogLine("sas_desertion_plea_blunder", PersuasionRoundToken, "close_window", Texts.Ids.DesertionPleaBlunder, sas_desertion_plea_blunder_on_condition, sas_desertion_plea_jail_on_consequence);
    }

    private static bool DesertionPleaHint(out TextObject explanation)
    {
        explanation = Texts.ThreeRoundsOfArgumentHis;
        return true;
    }

    // Mercy eases (or hardens) every argument; relation gives the talk a head start.
    private static void StartDesertionPlea()
    {
        if (EnlistRules.Lord is not { } lord)
            return;
        Balance b = SubModule.Balance;
        StartPersuasionTalk(PersuasionTopic.DesertionPlea, lord, DesertionPleaRounds(lord), b.DesertPleaGoal, b.DesertPleaDifficulty);
    }

    // Rounds: why he ran, the example it sets, trust.
    private static List<PersuasionTask> DesertionPleaRounds(Hero lord)
    {
        int mercy = lord.GetTraitLevel(DefaultTraits.Mercy);
        int valor = lord.GetTraitLevel(DefaultTraits.Valor);
        int calculating = lord.GetTraitLevel(DefaultTraits.Calculating);
        int honor = lord.GetTraitLevel(DefaultTraits.Honor);

        TextObject why = mercy < 0 ? Texts.InMyCampDesertersHang
            : mercy > 0 ? Texts.ITakeNoJoyIn
            : Texts.YouSworeAnOathUnder;
        PersuasionTask whyRound = PersuasionRound(0, why, Texts.ThatChangesNothing,
            PersuasionArgument(DefaultSkills.Charm, DefaultTraits.Honor, mercy + honor, Texts.Ids.IHaveNoExcuseFear),
            PersuasionArgument(DefaultSkills.Roguery, DefaultTraits.Calculating, mercy - 1 - calculating, Texts.Ids.IWasNotRunningMy, true),
            PersuasionArgument(DefaultSkills.Leadership, DefaultTraits.Valor, mercy + valor, Texts.Ids.AskTheMenHowI));

        PersuasionTask exampleRound = PersuasionRound(1, Texts.IfILetThisPass, Texts.TheMenWouldSeeOnly,
            PersuasionArgument(DefaultSkills.Leadership, DefaultTraits.Mercy, mercy + mercy, Texts.Ids.TellThemYouPunishedMe),
            PersuasionArgument(DefaultSkills.Tactics, DefaultTraits.Calculating, mercy + calculating, Texts.Ids.YouAreShortOfTrained),
            PersuasionArgument(DefaultSkills.Charm, DefaultTraits.Mercy, mercy + valor, Texts.Ids.AHangedManFightsFor));

        PersuasionTask trustRound = PersuasionRound(2, Texts.AndWhyShouldIEver, Texts.TrustIsEarnedNotBegged,
            PersuasionArgument(DefaultSkills.Charm, DefaultTraits.Honor, mercy - 1 + honor, Texts.Ids.BecauseIGiveYouMy, true),
            PersuasionArgument(DefaultSkills.Leadership, DefaultTraits.Valor, mercy - 1 + valor, Texts.Ids.PutMeInTheFront, true),
            PersuasionArgument(DefaultSkills.Roguery, DefaultTraits.Calculating, mercy - 1 - honor, Texts.Ids.BecauseIKnowWhoElse));

        return [whyRound, exampleRound, trustRound];
    }

    // Won with a critical success in any round: the lenient pardon.
    private static bool sas_desertion_plea_pardon_lenient_on_condition() =>
        IsPersuasionStage(PersuasionTopic.DesertionPlea, PersuasionStage.Won) && HasCriticalPersuasionSuccess();

    private static bool sas_desertion_plea_pardon_on_condition() =>
        IsPersuasionStage(PersuasionTopic.DesertionPlea, PersuasionStage.Won) && !HasCriticalPersuasionSuccess();

    private static bool sas_desertion_plea_jail_on_condition() => IsPersuasionStage(PersuasionTopic.DesertionPlea, PersuasionStage.Lost);
    private static bool sas_desertion_plea_blunder_on_condition() => IsPersuasionStage(PersuasionTopic.DesertionPlea, PersuasionStage.Blunder);

    private static void sas_desertion_plea_pardon_lenient_on_consequence()
    {
        FinishPersuasionTalk(true);
        PardonDeserter(true);
    }

    private static void sas_desertion_plea_pardon_on_consequence()
    {
        FinishPersuasionTalk(true);
        PardonDeserter(false);
    }

    private static void sas_desertion_plea_jail_on_consequence()
    {
        FinishPersuasionTalk(false);
        JailDeserter();
    }

    // Lord reputation Balance.DesertPardonLordReputation and one rank down; not lenient: also the lash, the fine and the kill pay.
    private static void PardonDeserter(bool lenient)
    {
        if (EnlistRules.Lord is not { } lord)
            return;
        Balance b = SubModule.Balance;
        Hero player = Hero.MainHero;
        EnlistmentState.DesertionsCaught++;
        if (!lenient)
        {
            int lashed = Math.Max(0, Math.Min(b.DesertFlogHp, player.HitPoints - 1));
            if (lashed > 0)
            {
                player.HitPoints -= lashed;
                TextObject text = new(Texts.Ids.YouTookTheLashAnd);
                text.SetTextVariable("HP", lashed);
                ShowDesertionMessage(text);
            }
            int fine = Math.Min(player.Gold, b.DesertFineWageDays * UpdateDailyWage());
            if (fine > 0)
            {
                GiveGoldAction.ApplyBetweenCharacters(player, lord, fine, false);
                TextObject text = new(Texts.Ids.YouPaidAFineOf);
                text.SetTextVariable("AMOUNT", fine);
                text.SetTextVariable("COIN", CoinIcon);
                ShowDesertionMessage(text);
            }
            ClearKillPay();
        }
        ChangeLordReputation(lord, b.DesertPardonLordReputation);
        if (EnlistmentState.Tier > 1)
        {
            bool wasOfficer = EnlistRules.IsOfficer;
            SetTier(EnlistmentState.Tier - 1);
            TextObject text = new(Texts.Ids.YouWereDemotedTo);
            text.SetTextVariable("RANK", RankName(EnlistmentState.Tier));
            ShowDesertionMessage(text);
            // Below officer rank the player leads no men of his own (as on enlisting).
            if (wasOfficer && !EnlistRules.IsOfficer && HasOwnTroops())
            {
                DisbandParty();
                TextObject troops = new(Texts.Ids.PardonTroopsTaken);
                troops.SetTextVariable("LORD", lord.Name);
                ShowDesertionMessage(troops);
            }
        }
    }

    // Service ended inside the conversation (as ask-for-leave), kit kept, baggage lost; the arrest waits until the conversation is closed.
    private static void JailDeserter()
    {
        if (EnlistRules.Lord is not { } lord)
            return;
        bool early = IsEarlyDesertion;
        DisbandParty();
        LeaveService(ServiceEnd.BaggageLost, SaSApiPublisher.EndJailedForDesertion);
        SubModule.ExecuteActionOnNextTick(() => ImprisonDeserter(lord, early));
    }

    private static void ImprisonDeserter(Hero lord, bool early)
    {
        if (Campaign.Current.ConversationManager.IsConversationInProgress)
        {
            SubModule.ExecuteActionOnNextTick(() => ImprisonDeserter(lord, early));
            return;
        }
        if (ImprisonError(lord) is { } error)
        {
            SaSLogger.Warn($"Desertion: cannot jail the player ({error}); he goes free with the penalties.");
            ApplyDesertionPenalties(lord, early);
            ShowSlippedAway(lord);
            return;
        }
        PartyBase captor = lord.PartyBelongedTo!.Party;
        // Vanilla never leaves a captive player's party with members: companions and family go to the cells with him.
        TroopRoster roster = MobileParty.MainParty.MemberRoster;
        List<Hero> heroes = [];
        for (int i = 0; i < roster.Count; i++)
        {
            CharacterObject character = roster.GetCharacterAtIndex(i);
            if (character.IsHero && character.HeroObject != Hero.MainHero)
                heroes.Add(character.HeroObject);
        }
        for (int i = 0; i < heroes.Count; i++)
            TakePrisonerAction.Apply(captor, heroes[i]);
        TakePrisonerAction.Apply(captor, Hero.MainHero);
        ApplyDesertionPenalties(lord, early);
        IFaction faction = lord.MapFaction;
        if (!Campaign.Current.Models.CrimeModel.IsPlayerCrimeRatingModerate(faction) && !Campaign.Current.Models.CrimeModel.IsPlayerCrimeRatingSevere(faction))
            SaSLogger.Warn($"Desertion: crime with {faction.Name} is below moderate; vanilla will release the player at once.");
        SaSLogger.Debug($"Desertion: player jailed by {lord.Name} with {heroes.Count} companion(s).");
    }

    // Reason the arrest is unsafe now; null = go.
    private static string? ImprisonError(Hero lord)
    {
        Hero player = Hero.MainHero;
        MobileParty main = MobileParty.MainParty;
        if (!player.IsAlive || player.IsPrisoner || EnlistRules.IsEnlisted)
            return "player dead, already a prisoner or enlisted again";
        if (!lord.IsAlive || lord.IsPrisoner || lord.PartyBelongedTo is not { IsActive: true } party)
            return "lord dead, captured or without a party";
        if (party.MapEvent != null || main.MapEvent != null || PlayerEncounter.Current != null)
            return "battle or encounter";
        if (party.IsCurrentlyAtSea || main.IsCurrentlyAtSea)
            return "at sea";
        return null;
    }
}