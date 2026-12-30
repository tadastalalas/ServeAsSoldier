using System;
using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.Conversation.Persuasion;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace ServeAsSoldier.Core;

// SaS-FEATURE: Pay bargaining — first enlistment with each lord (rank greeting or, for a lord served before, the return greeting of Return.cs; line from his strongest trait, terms; reopened once by retiring from his service, never for a deserter or defector) and every re-enlistment; one persuasion talk (Persuasion.cs) of three rounds: the soldier's worth, the lord's purse, the example a raise sets; arguments eased for officers, hardened for recruits, and by his Valor / Generosity / Calculating / Honor. Once convinced — in any round, or on relation alone — the talk ends: he names a raise within Balance.BargainRaise*Percent (officers Balance.BargainOfficerRaise*Percent) of the tier's base wage, the top in the first round, the bottom in the last. The raise (at least min(tier, Balance.BargainRaiseMinGold) denars a day) is paid by his clan until the term ends. Not offered while an interrupted term with him is picked up (Resume.cs: its pay holds). Not convinced = Balance.BargainFailRelation, blunder = Balance.BargainBlunderRelation; standard pay stays on offer | gate: always
public partial class EnlistmentBehavior
{
    private const int PercentScale = 100;
    private const string ReenlistAfterRefusalToken = "sas_reenlist_after_refusal";
    private const string BargainBlunderText = Texts.Ids.EnoughYouHaggleLikeA;

    // Current negotiation (not saved): rank it is held at, the raise on offer.
    private int _bargainTier = 1;
    private int _bargainRaisePercent;

    // tier = joining tier (first enlistment) or current tier (re-enlistment).
    private void PrepareBargain(int tier)
    {
        _bargainTier = tier;
        _bargainRaisePercent = 0;
    }

    private void StartBargainTalk(Hero lord, PersuasionTopic topic)
    {
        Balance b = SubModule.Balance;
        StartPersuasionTalk(topic, lord, BargainRounds(lord, _bargainTier), b.BargainPersuasionGoal, b.BargainPersuasionDifficulty);
    }

    // Hover on "I am worth more": how the talk works and what it risks.
    private bool BargainHint(out TextObject explanation)
    {
        Balance b = SubModule.Balance;
        bool officer = IsOfficerRank(_bargainTier);
        explanation = new TextObject(Texts.Ids.ThreeRoundsOfArgumentThe);
        explanation.SetTextVariable("MIN", officer ? b.BargainOfficerRaiseMinPercent : b.BargainRaiseMinPercent);
        explanation.SetTextVariable("MAX", officer ? b.BargainOfficerRaiseMaxPercent : b.BargainRaiseMaxPercent);
        explanation.SetTextVariable("FAIL", b.BargainFailRelation);
        explanation.SetTextVariable("BLUNDER", b.BargainBlunderRelation);
        return true;
    }

    // Raise for the won talk, by how soon the lord was convinced: top of the rank's band in the first round (or on relation alone), bottom in the last.
    private int CurrentBargainRaise()
    {
        Balance b = SubModule.Balance;
        bool officer = IsOfficerRank(_bargainTier);
        int min = officer ? b.BargainOfficerRaiseMinPercent : b.BargainRaiseMinPercent;
        int max = officer ? b.BargainOfficerRaiseMaxPercent : b.BargainRaiseMaxPercent;
        return min + (int)Math.Round(PersuasionSpeed() * (max - min));
    }

    // Not convinced / blunder: relation loss, talk over; standard pay stays on offer.
    private static void LoseBargain(int relation)
    {
        if (Hero.OneToOneConversationHero is { } lord)
            ChangeRelationAction.ApplyPlayerRelation(lord, relation, true, true);
        FinishPersuasionTalk(false);
    }

    // ---------- rounds: worth, purse, precedent ----------

    // Strength: recruits argue one step harder, officers one step easier; each argument then moves with one of the lord's traits.
    private static List<PersuasionTask> BargainRounds(Hero lord, int tier)
    {
        int rank = IsOfficerRank(tier) ? 1 : IsVeteranRank(tier) ? 0 : -1;
        int valor = lord.GetTraitLevel(DefaultTraits.Valor);
        int generosity = lord.GetTraitLevel(DefaultTraits.Generosity);
        int calculating = lord.GetTraitLevel(DefaultTraits.Calculating);
        int honor = lord.GetTraitLevel(DefaultTraits.Honor);

        TextObject worth = IsOfficerRank(tier) ? Texts.MyOfficersAreAlreadyPaid
            : IsVeteranRank(tier) ? Texts.EveryVeteranInMyRanks
            : Texts.YouHaveNotBledFor;
        PersuasionTask worthRound = PersuasionRound(0, worth, Texts.WordsIHaveHeardThem,
            PersuasionArgument(DefaultSkills.Tactics, DefaultTraits.Valor, rank + valor, Texts.Ids.AskYourSergeantsWhoHeld),
            PersuasionArgument(DefaultSkills.Leadership, DefaultTraits.Honor, rank + generosity, Texts.Ids.TheMenListenToMe),
            PersuasionArgument(DefaultSkills.Charm, DefaultTraits.Generosity, rank - 1 + generosity, Texts.Ids.ALordWhoRewardsHis, true));

        TextObject purse = (lord.Clan?.Leader?.Gold ?? lord.Gold) < SubModule.Balance.BargainPoorPurseGold
            ? Texts.MyCoffersAreThinnerThan
            : calculating > 0 ? Texts.IKeepCarefulAccountsShow
            : Texts.WarEatsGoldFasterThan;
        PersuasionTask purseRound = PersuasionRound(1, purse, Texts.ThatDoesNotFillMy,
            PersuasionArgument(DefaultSkills.Trade, DefaultTraits.Calculating, rank + calculating, Texts.Ids.AFewDenarsMoreFor),
            PersuasionArgument(DefaultSkills.Tactics, DefaultTraits.Valor, rank + valor, Texts.Ids.PayMeWhatIAm),
            PersuasionArgument(DefaultSkills.Roguery, DefaultTraits.Calculating, rank - 1 - honor, Texts.Ids.OtherLordsHaveMadeMe, true));

        TextObject precedent = honor > 0 ? Texts.WhateverIPayYouI
            : Texts.RaiseYourPayAndHalf;
        PersuasionTask precedentRound = PersuasionRound(2, precedent, Texts.NoIWillNotSet,
            PersuasionArgument(DefaultSkills.Leadership, DefaultTraits.Valor, rank + valor, Texts.Ids.ThenLetThemEarnIt),
            PersuasionArgument(DefaultSkills.Trade, DefaultTraits.Calculating, rank - 1 + calculating, Texts.Ids.CallItPayForMy, true),
            PersuasionArgument(DefaultSkills.Charm, DefaultTraits.Honor, rank - honor, Texts.Ids.ThenLetItStayBetween));

        return [worthRound, purseRound, precedentRound];
    }

    // ---------- helpers ----------

    // Dialog enlistment: the lord's first bargain is used up. The join waits until the talk closes (JoinPartyAction finishes the map encounter,
    // which would cut his last line off) and one tick more (out of EndConversation); JoinPartyAction sets the raise after its Reset.
    private void EnlistWithRaise(Hero? lord, int raisePercent)
    {
        if (lord == null)
            return;
        MarkBargained(lord);
        Campaign.Current.ConversationManager.ConversationEndOneShot += () => SubModule.ExecuteActionOnNextTick(() => JoinPartyAction(lord, raisePercent));
    }

    private static void MarkBargained(Hero lord)
    {
        if (!EnlistmentState.BargainedLords.Contains(lord))
            EnlistmentState.BargainedLords.Add(lord);
    }

    private static bool IsOfficerRank(int tier) => tier >= EnlistRules.OfficerTier;
    private static bool IsVeteranRank(int tier) => !IsOfficerRank(tier) && tier >= SubModule.Balance.BargainVeteranMinTier;

    private static TextObject RankGreeting(int tier) =>
        IsOfficerRank(tier) ? Texts.SomeoneOfYourStandingIn
        : IsVeteranRank(tier) ? Texts.IHaveHeardOfYou
        : Texts.AnotherMouthToFeedYou;

    // Strongest trait (first of equals: Valor, Generosity, Honor, Mercy, Calculating); null when he has none.
    private static TextObject? PersonalityLine(Hero lord)
    {
        TraitObject[] traits = [DefaultTraits.Valor, DefaultTraits.Generosity, DefaultTraits.Honor, DefaultTraits.Mercy, DefaultTraits.Calculating];
        TraitObject? strongest = null;
        int level = 0;
        for (int i = 0; i < traits.Length; i++)
        {
            int current = lord.GetTraitLevel(traits[i]);
            if (Math.Abs(current) > Math.Abs(level))
            {
                strongest = traits[i];
                level = current;
            }
        }
        if (strongest == null)
            return null;
        bool positive = level > 0;
        if (strongest == DefaultTraits.Valor)
            return positive ? Texts.StandYourGroundWhenThe
                : Texts.IDonTNeedHeroes;
        if (strongest == DefaultTraits.Generosity)
            return positive ? Texts.ILookAfterMyMen
                : Texts.EveryDenarIPayYou;
        if (strongest == DefaultTraits.Honor)
            return positive ? Texts.SwearThatYouWillNever
                : Texts.IDonTCareWhat;
        if (strongest == DefaultTraits.Mercy)
            return positive ? Texts.WeDoNotLeaveOur
                : Texts.DesertersHangRememberThatAnd;
        return positive ? Texts.IKeepCarefulAccountsYou
            : Texts.EnoughTalkTheMarchWon;
    }

    private static TextObject BargainReply(bool won, int tier, int raisePercent)
    {
        if (!won)
            return IsOfficerRank(tier) ? Texts.IValueYouButMy
                : IsVeteranRank(tier) ? Texts.NoStandardPayIsWhat
                : Texts.DonTPushYourLuck;
        TextObject reply = IsOfficerRank(tier) ? new TextObject(Texts.Ids.ForSomeoneOfYourStanding)
            : IsVeteranRank(tier) ? new TextObject(Texts.Ids.GoodSoldiersAreHardTo)
            : new TextObject(Texts.Ids.HaBoldWordsFromA);
        reply.SetTextVariable("RAISE", WageRaise(tier, raisePercent));
        reply.SetTextVariable("COIN", CoinIcon);
        return reply;
    }
}