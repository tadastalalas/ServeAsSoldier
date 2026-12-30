using System.Collections.Generic;
using Helpers;
using ServeAsSoldier.Compat;
using ServeAsSoldier.Diagnostics;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.Conversation.Persuasion;
using TaleWorlds.Core;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade;

namespace ServeAsSoldier.Core;

// SaS-FEATURE: Reform-party talk — a kingdom lord the player served before (not left as a deserter, jailed or defector) waits in a settlement without a party; with Trusted lord reputation
// the player talks him into raising a party again (persuasion talk, three rounds, Balance.ReformGoal / ReformDifficulty) and enlists with him at the joining rank (JoiningTier);
// greyed out with the reason while his clan leads as many parties as it may (Clan.WarPartyLimit), he cannot lead a party, the trust is missing, the record is a desertion
// or he refused within Balance.ReformRefusedDays; won: + ReformLordReputation (+ ReformKingdomReputation from KingdomReputationMinTier joining rank); lost: refused for
// ReformRefusedDays; blunder: also ReformBlunderRelation relation | gate: not enlisted (always)
// Lives on the vanilla "something to discuss" branch (lord_talk_speak_diplomacy_2), which SaS hides while enlisted.
public partial class EnlistmentBehavior
{
    private void AddReformLines(CampaignGameStarter starter)
    {
        starter.AddPlayerLine("sas_reform_party", "lord_talk_speak_diplomacy_2", PersuasionRoundToken, Texts.Ids.ReformPartyStart, sas_reform_party_on_condition, sas_reform_party_on_consequence, 100, sas_reform_party_on_clickable_condition);
        starter.AddDialogLine("sas_reform_party_won", PersuasionRoundToken, "close_window", Texts.Ids.RawReformReply, sas_reform_party_won_on_condition, sas_reform_party_won_on_consequence);
        starter.AddDialogLine("sas_reform_party_lost", PersuasionRoundToken, "lord_pretalk", Texts.Ids.ReformPartyLost, sas_reform_party_lost_on_condition, sas_reform_party_lost_on_consequence);
        starter.AddDialogLine("sas_reform_party_blunder", PersuasionRoundToken, "close_window", Texts.Ids.ReformPartyBlunder, sas_reform_party_blunder_on_condition, sas_reform_party_blunder_on_consequence);
    }

    // Shown for a kingdom lord the player served before, sitting in a settlement without a party, while the player is not serving and has no kingdom.
    private static bool sas_reform_party_on_condition() =>
        Hero.OneToOneConversationHero is { IsLord: true, IsActive: true, PartyBelongedTo: null, CurrentSettlement: not null } lord
        && !EnlistRules.IsEnlisted
        && Mission.Current == null
        && lord.Clan is { IsMinorFaction: false, Kingdom: not null }
        && Clan.PlayerClan.Kingdom == null
        && LastServiceEnd(lord) != null;

    // Greyed out with the reason; available: what is at stake.
    private static bool sas_reform_party_on_clickable_condition(out TextObject? explanation)
    {
        explanation = Hero.OneToOneConversationHero is { } lord ? ReformBlockReason(lord) : null;
        if (explanation != null)
            return false;
        explanation = new TextObject(Texts.Ids.ReformPartyHint);
        explanation.SetTextVariable("DAYS", SubModule.Balance.ReformRefusedDays);
        explanation.SetTextVariable("BLUNDER", SubModule.Balance.ReformBlunderRelation);
        return true;
    }

    private static TextObject? ReformBlockReason(Hero lord)
    {
        Balance b = SubModule.Balance;
        if (LeftAsDeserter(lord))
            return Texts.ReformBlockedDeserter;
        if (LordBand(lord) < ReputationBand.Trusted)
        {
            TextObject trust = new(Texts.Ids.ReformBlockedTrust);
            trust.SetTextVariable("BAND", BandName(ReputationBand.Trusted));
            trust.SetTextVariable("AMOUNT", GetLordReputation(lord));
            trust.SetTextVariable("NEEDED", b.ReputationTrusted);
            return trust;
        }
        if (EnlistmentState.ReformRefusedDays.TryGetValue(lord, out int refusedDay) && CampaignDay - refusedDay < b.ReformRefusedDays)
        {
            TextObject refused = new(Texts.Ids.ReformBlockedRefused);
            refused.SetTextVariable("DAYS", b.ReformRefusedDays - (CampaignDay - refusedDay));
            return refused;
        }
        if (lord.Clan.WarPartyComponents.Count >= lord.Clan.WarPartyLimit)
        {
            TextObject limit = new(Texts.Ids.ReformBlockedPartyLimit);
            limit.SetTextVariable("CLAN", lord.Clan.Name);
            limit.SetTextVariable("LIMIT", lord.Clan.WarPartyLimit);
            return limit;
        }
        if (!lord.CanLeadParty())
            return Texts.ReformBlockedCannotLead;
        // Another mod may keep the player from enlisting in this talk (public API EnlistVeto).
        return SaSApiHooks.EnlistVetoReason(lord, SaSApiHooks.EnlistReformTalk);
    }

    private static void sas_reform_party_on_consequence()
    {
        if (Hero.OneToOneConversationHero is not { } lord)
            return;
        Balance b = SubModule.Balance;
        StartPersuasionTalk(PersuasionTopic.Reform, lord, ReformRounds(lord), b.ReformGoal, b.ReformDifficulty);
    }

    private static bool sas_reform_party_won_on_condition()
    {
        if (!IsPersuasionStage(PersuasionTopic.Reform, PersuasionStage.Won) || Hero.OneToOneConversationHero is not { } lord)
            return false;
        MBTextManager.SetTextVariable("SAS_REFORM_REPLY", WithTroopsTaken(Texts.ReformPartyWon, JoiningTier(lord)), false);
        return true;
    }

    private static bool sas_reform_party_lost_on_condition() => IsPersuasionStage(PersuasionTopic.Reform, PersuasionStage.Lost);

    private static bool sas_reform_party_blunder_on_condition() => IsPersuasionStage(PersuasionTopic.Reform, PersuasionStage.Blunder);

    // He raises a party at the settlement's gate; the join waits until the talk closes and one tick more, as EnlistWithRaise (JoinPartyAction finishes the encounter and closes the menus).
    private static void sas_reform_party_won_on_consequence()
    {
        FinishPersuasionTalk(true);
        if (Hero.OneToOneConversationHero is not { CurrentSettlement: { } settlement } lord)
            return;
        Balance b = SubModule.Balance;
        GainLordReputation(lord, b.ReformLordReputation);
        if (JoiningTier(lord) >= b.KingdomReputationMinTier)
            GainKingdomReputation(lord.MapFaction, b.ReformKingdomReputation);
        EnlistmentState.ReformRefusedDays.Remove(lord);
        MobilePartyHelper.SpawnLordParty(lord, settlement);
        SaSLogger.Debug($"Reform party: {lord.Name} raised a party at {settlement.Name}.");
        Campaign.Current.ConversationManager.ConversationEndOneShot += () => SubModule.ExecuteActionOnNextTick(() => SubModule.Enlistment.JoinPartyAction(lord));
    }

    private static void sas_reform_party_lost_on_consequence()
    {
        RefuseReform();
        FinishPersuasionTalk(false);
    }

    private static void sas_reform_party_blunder_on_consequence()
    {
        if (Hero.OneToOneConversationHero is { } lord)
            ChangeRelationAction.ApplyPlayerRelation(lord, SubModule.Balance.ReformBlunderRelation, true, true);
        RefuseReform();
        FinishPersuasionTalk(false);
    }

    private static void RefuseReform()
    {
        if (Hero.OneToOneConversationHero is { } lord)
            EnlistmentState.ReformRefusedDays[lord] = CampaignDay;
    }

    // Rounds: the shame of the last defeat, the cost of a new party, why trust the player. Each argument moves with one of the lord's traits.
    private static List<PersuasionTask> ReformRounds(Hero lord)
    {
        int valor = lord.GetTraitLevel(DefaultTraits.Valor);
        int generosity = lord.GetTraitLevel(DefaultTraits.Generosity);
        int calculating = lord.GetTraitLevel(DefaultTraits.Calculating);
        int honor = lord.GetTraitLevel(DefaultTraits.Honor);

        PersuasionTask shameRound = PersuasionRound(0, Texts.ReformObjectionShame, Texts.ReformFailShame,
            PersuasionArgument(DefaultSkills.Leadership, DefaultTraits.Valor, valor, Texts.Ids.ReformArgumentStandAgain),
            PersuasionArgument(DefaultSkills.Charm, DefaultTraits.Honor, honor, Texts.Ids.ReformArgumentOath),
            PersuasionArgument(DefaultSkills.Tactics, DefaultTraits.Calculating, calculating, Texts.Ids.ReformArgumentLesson));

        PersuasionTask costRound = PersuasionRound(1, Texts.ReformObjectionCost, Texts.ReformFailCost,
            PersuasionArgument(DefaultSkills.Trade, DefaultTraits.Calculating, calculating, Texts.Ids.ReformArgumentPlunder),
            PersuasionArgument(DefaultSkills.Leadership, DefaultTraits.Generosity, generosity, Texts.Ids.ReformArgumentPayWell),
            PersuasionArgument(DefaultSkills.Roguery, DefaultTraits.Calculating, -1 - honor, Texts.Ids.ReformArgumentRivals, true));

        PersuasionTask trustRound = PersuasionRound(2, Texts.ReformObjectionTrust, Texts.ReformFailTrust,
            PersuasionArgument(DefaultSkills.Charm, DefaultTraits.Honor, honor, Texts.Ids.ReformArgumentKeptFaith),
            PersuasionArgument(DefaultSkills.Leadership, DefaultTraits.Valor, valor, Texts.Ids.ReformArgumentFirstDay),
            PersuasionArgument(DefaultSkills.Tactics, DefaultTraits.Calculating, calculating, Texts.Ids.ReformArgumentKnowYourMen));

        return [shameRound, costRound, trustRound];
    }
}
