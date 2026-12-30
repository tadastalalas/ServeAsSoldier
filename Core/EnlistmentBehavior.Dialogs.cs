using System;
using System.Collections.Generic;
using System.Text;
using Helpers;
using ServeAsSoldier.Compat;
using ServeAsSoldier.Diagnostics;
using ServeAsSoldier.Patches;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.Election;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace ServeAsSoldier.Core;

// SaS-FEATURE: Lord conversations — enlist request (when not enlisted), vassalage offers (lord relays the king with vanilla's farewell / king in person; accepting leads into the vanilla oath by culture, which joins the kingdom and gives vanilla's vassal rewards once; then the SaS reward = a spare castle of the king's clan (it keeps Balance.VassalFiefKingKeepsCastles, never its home; Bellum Civile: clean crown barony, legal title, no crown claim), else the reason and gold), prisoner hand-over reward (gold from the lord's clan, or service XP + Balance.NoblePrisonerKingdomReputation kingdom reputation per enemy lord); vassalage gold = Balance.VassalRewardBaseGold + VassalRewardGoldPerDay × days served + VassalRewardKingGoldPercent of the king's gold, at least VassalRewardMinGold, from the king (at most Balance.VassalRewardMaxKingGoldPercent of his gold), change of duty ([Role] / [Training] options, effect and requirement on hover, no bribe; asked to the best regular soldier below officer tier); talking to the enlisted lord (greeting by tier, campaign news, standing by lord reputation band, orders by duty; the king: "About that lordship..." while his offer is open) | gate: IsEnlisted
public partial class EnlistmentBehavior
{
    internal const string CoinIcon = "<img src=\"General\\Icons\\Coin@2x\" extend=\"8\">";
    // Above vanilla "start" lines (100) so our lord-initiated flows win the opening sentence.
    internal const int LordDialogPriority = 125;

    private static readonly TextObject _dutyGranted = Texts.OkayYouCanDoThat;

    private void OnSessionLaunched(CampaignGameStarter starter)
    {
        EnlistmentState.KingVassalOffered ??= [];
        EnlistmentState.BargainedLords ??= [];
        EnlistmentState.PastServiceEnds ??= [];
        EnlistmentState.PastServiceEndDays ??= [];
        EnlistmentState.PastServiceTiers ??= [];
        EnlistmentState.PastServiceCounts ??= [];
        EnlistmentState.PastServiceXp ??= [];
        EnlistmentState.FactionReputation ??= [];
        EnlistmentState.LordReputation ??= [];
        EnlistmentState.ReformRefusedDays ??= [];
        // Enlisted saves from before companion inventory edits were allowed; services started on 1.4.8.0 get their own gear's slots (Gear.cs).
        if (EnlistRules.IsEnlisted)
        {
            StorePartyCompanionsGear();
            ConvertLegacyOwnGear();
        }
        AddWeaponsmithDialog(starter);
        AddEnlistDialog(starter);
        AddPersuasionLines(starter);
        AddReenlistBargainLines(starter);
        AddDischargeLines(starter);
        AddDesertionPleaLines(starter);
        AddReformLines(starter);
        AddVassalOfferDialog(starter);
        AddLordTalkDialog(starter);
        AddMenus(starter);
    }

    // ---------- enlist (lord_talk_speak_diplomacy_2) ----------

    // Terms line (carrier, EnlistTerms): standard pay for a new term, or the interrupted term picked up (Resume.cs).
    private const string EnlistTermsText = Texts.Ids.RawEnlistTerms;

    // sas_lord_enlist → refusal (crime | relation) → lord_pretalk, or: rank greeting → trait line (skipped without a trait) → terms →
    // agree / bargain (first enlistment with this lord: persuasion talk, Bargain.cs) / later. Won → raise and join; lost → standard pay or walk away.
    // Every "welcome" line (joined) ends the conversation (close_window); refusals and "later" return to lord_pretalk.
    private void AddEnlistDialog(CampaignGameStarter starter)
    {
        starter.AddPlayerLine("sas_lord_enlist", "lord_talk_speak_diplomacy_2", "sas_lord_enlist_response", Texts.Ids.LordEnlist, sas_lord_enlist_on_condition, sas_lord_enlist_on_consequence, 100, sas_lord_enlist_on_clickable_condition);
        starter.AddDialogLine("sas_lord_enlist_refuse_crime", "sas_lord_enlist_response", "lord_pretalk", Texts.Ids.LordEnlistRefuseCrime, sas_lord_enlist_refuse_crime_on_condition, null);
        starter.AddDialogLine("sas_lord_enlist_refuse_relation", "sas_lord_enlist_response", "lord_pretalk", Texts.Ids.LordEnlistRefuseRelation, sas_lord_enlist_refuse_relation_on_condition, null);
        starter.AddDialogLine("sas_lord_enlist_greeting", "sas_lord_enlist_response", "sas_lord_enlist_personality", Texts.Ids.RawEnlistGreeting, sas_lord_enlist_greeting_on_condition, null);
        starter.AddDialogLine("sas_lord_enlist_personality", "sas_lord_enlist_personality", "sas_lord_enlist_terms", Texts.Ids.RawEnlistPersonality, sas_lord_enlist_personality_on_condition, null);
        starter.AddDialogLine("sas_lord_enlist_terms_plain", "sas_lord_enlist_personality", "sas_lord_enlist_options", EnlistTermsText, sas_lord_enlist_terms_on_condition, null);
        starter.AddDialogLine("sas_lord_enlist_terms", "sas_lord_enlist_terms", "sas_lord_enlist_options", EnlistTermsText, sas_lord_enlist_terms_on_condition, null);
        starter.AddPlayerLine("sas_lord_enlist_agree", "sas_lord_enlist_options", "sas_lord_enlist_welcome", Texts.Ids.LordEnlistAgree, null, null);
        starter.AddPlayerLine("sas_lord_enlist_bargain", "sas_lord_enlist_options", PersuasionRoundToken, Texts.Ids.LordEnlistBargain, sas_lord_enlist_bargain_on_condition, sas_lord_enlist_bargain_on_consequence, 100, BargainHint);
        starter.AddPlayerLine("sas_lord_enlist_later", "sas_lord_enlist_options", "lord_pretalk", Texts.Ids.LordEnlistLater, null, null);
        starter.AddDialogLine("sas_lord_enlist_bargain_won", PersuasionRoundToken, "close_window", Texts.Ids.RawBargainReply, sas_lord_enlist_bargain_won_on_condition, sas_lord_enlist_bargain_won_on_consequence);
        starter.AddDialogLine("sas_lord_enlist_bargain_lost", PersuasionRoundToken, "sas_lord_enlist_after_refusal", Texts.Ids.RawBargainReply, sas_lord_enlist_bargain_lost_on_condition, sas_lord_enlist_bargain_lost_on_consequence);
        starter.AddDialogLine("sas_lord_enlist_bargain_blunder", PersuasionRoundToken, "sas_lord_enlist_after_refusal", BargainBlunderText, sas_lord_enlist_bargain_blunder_on_condition, sas_lord_enlist_bargain_blunder_on_consequence);
        starter.AddPlayerLine("sas_lord_enlist_standard_pay", "sas_lord_enlist_after_refusal", "sas_lord_enlist_welcome", Texts.Ids.LordEnlistStandardPay, null, null);
        starter.AddPlayerLine("sas_lord_enlist_walk_away", "sas_lord_enlist_after_refusal", "lord_pretalk", Texts.Ids.LordEnlistWalkAway, null, null);
        starter.AddDialogLine("sas_lord_enlist_welcome", "sas_lord_enlist_welcome", "close_window", Texts.Ids.RawEnlistWelcome, sas_lord_enlist_welcome_on_condition, sas_lord_enlist_welcome_on_consequence);
    }

    private static bool sas_lord_enlist_on_condition() =>
        Hero.OneToOneConversationHero is { IsLord: true } && !EnlistRules.IsEnlisted && Hero.MainHero.Clan.Kingdom == null;

    // Greyed out with the reason instead of hidden; null explanation = no tooltip.
    private static bool sas_lord_enlist_on_clickable_condition(out TextObject? explanation)
    {
        if (Hero.OneToOneConversationHero is not { } lord)
        {
            explanation = null;
            return false;
        }
        if (lord.PartyBelongedTo == null)
            explanation = Texts.TheNobleHasNoParty;
        else if (lord.PartyBelongedTo.LeaderHero != lord)
            explanation = Texts.TheNobleDoesNotLead;
        else if (lord.Clan.IsMinorFaction)
            explanation = Texts.CanTEnlistWithMercenary;
        else if (lord.Clan.Kingdom == null)
            explanation = Texts.TheNobleDoesNotBelong;
        else
            // Another mod may keep the player from enlisting in this talk (public API EnlistVeto).
            explanation = SaSApiHooks.EnlistVetoReason(lord, SaSApiHooks.EnlistLordTalk);
        return explanation == null;
    }

    private static bool sas_lord_enlist_refuse_crime_on_condition() =>
        Hero.OneToOneConversationHero?.MapFaction?.MainHeroCrimeRating > SubModule.Balance.EnlistMaxCrimeRating;

    private static bool sas_lord_enlist_refuse_relation_on_condition() =>
        Hero.OneToOneConversationHero?.GetRelationWithPlayer() <= SubModule.Balance.EnlistMinRelation;

    private void sas_lord_enlist_on_consequence()
    {
        if (Hero.OneToOneConversationHero is { } lord)
            PrepareBargain(JoiningTier(lord));
    }

    private bool sas_lord_enlist_greeting_on_condition()
    {
        TextObject greeting = Hero.OneToOneConversationHero is { } lord ? EnlistGreeting(lord, _bargainTier) : RankGreeting(_bargainTier);
        MBTextManager.SetTextVariable("SAS_ENLIST_GREETING", greeting, false);
        return true;
    }

    private static bool sas_lord_enlist_personality_on_condition()
    {
        if (Hero.OneToOneConversationHero is not { } lord || PersonalityLine(lord) is not { } line)
            return false;
        MBTextManager.SetTextVariable("SAS_ENLIST_PERSONALITY", line, false);
        return true;
    }

    private bool sas_lord_enlist_terms_on_condition()
    {
        MBTextManager.SetTextVariable("WAGE", TierWage(_bargainTier));
        MBTextManager.SetTextVariable("TERM", SubModule.Balance.RetireTermDays);
        MBTextManager.SetTextVariable("COIN", CoinIcon, false);
        MBTextManager.SetTextVariable("SAS_ENLIST_TERMS", EnlistTerms(Hero.OneToOneConversationHero), false);
        return true;
    }

    // Standard pay at the joining rank for a term of Balance.RetireTermDays, or the interrupted term with this lord picked up: its days left at its pay (Resume.cs).
    private TextObject EnlistTerms(Hero? lord)
    {
        if (lord != null && ResumedTermsLine(lord, _bargainTier) is { } resumed)
            return resumed;
        TextObject terms = new(Texts.Ids.StandardPayAtYourRank);
        terms.SetTextVariable("WAGE", TierWage(_bargainTier));
        terms.SetTextVariable("TERM", SubModule.Balance.RetireTermDays);
        terms.SetTextVariable("COIN", CoinIcon);
        return terms;
    }

    private static bool sas_lord_enlist_bargain_on_condition() =>
        Hero.OneToOneConversationHero is { } lord && CanBargainOnEnlist(lord);

    // The lord's first bargain is used up when the talk starts.
    private void sas_lord_enlist_bargain_on_consequence()
    {
        if (Hero.OneToOneConversationHero is not { } lord)
            return;
        MarkBargained(lord);
        StartBargainTalk(lord, PersuasionTopic.Enlist);
    }

    private bool sas_lord_enlist_bargain_won_on_condition()
    {
        if (!IsPersuasionStage(PersuasionTopic.Enlist, PersuasionStage.Won))
            return false;
        _bargainRaisePercent = CurrentBargainRaise();
        MBTextManager.SetTextVariable("SAS_BARGAIN_REPLY", WithTroopsTaken(BargainReply(true, _bargainTier, _bargainRaisePercent), _bargainTier), false);
        return true;
    }

    private bool sas_lord_enlist_bargain_lost_on_condition()
    {
        if (!IsPersuasionStage(PersuasionTopic.Enlist, PersuasionStage.Lost))
            return false;
        MBTextManager.SetTextVariable("SAS_BARGAIN_REPLY", BargainReply(false, _bargainTier, 0), false);
        return true;
    }

    private static bool sas_lord_enlist_bargain_blunder_on_condition() => IsPersuasionStage(PersuasionTopic.Enlist, PersuasionStage.Blunder);

    private void sas_lord_enlist_bargain_won_on_consequence()
    {
        FinishPersuasionTalk(true);
        EnlistWithRaise(Hero.OneToOneConversationHero, _bargainRaisePercent);
    }

    private static void sas_lord_enlist_bargain_lost_on_consequence() => LoseBargain(SubModule.Balance.BargainFailRelation);
    private static void sas_lord_enlist_bargain_blunder_on_consequence() => LoseBargain(SubModule.Balance.BargainBlunderRelation);
    private bool sas_lord_enlist_welcome_on_condition()
    {
        MBTextManager.SetTextVariable("SAS_ENLIST_WELCOME", WithTroopsTaken(Texts.LordEnlistWelcome, _bargainTier), false);
        return true;
    }

    private void sas_lord_enlist_welcome_on_consequence() => EnlistWithRaise(Hero.OneToOneConversationHero, 0);

    // ---------- vassalage: king in person (lord_talk_speak_diplomacy_2), the vanilla oath and the reward ----------

    // Vanilla oath states (LordConversationsCampaignBehavior, 1.5.7): lord_give_oath_1 ("I am ready" / give up) → lord_give_oath_2
    // (first oath line, by culture) → lord_give_oath_3 … → lord_give_oath_go_on_2 (joins the kingdom; vanilla's items, troops and relation once per campaign; influence)
    // → lord_give_oath_go_on_3 → lord_give_conclude.
    private const string VanillaOathStartToken = "lord_give_oath_1";
    private const string VanillaOathFirstLineToken = "lord_give_oath_2";
    private const string VanillaOathSecondLineToken = "lord_give_oath_3";
    private const string VanillaOathRewardToken = "lord_give_oath_go_on_3";
    private const string VanillaOathConcludeToken = "lord_give_conclude";
    private const string VassalRewardGoldToken = "sas_vassal_reward_gold";
    private const string VassalRewardWiseToken = "sas_vassal_reward_wise";

    // Set when an SaS offer hands over to the vanilla oath, cleared when the talk ends: backing out of the oath keeps the offer open.
    private static bool _vassalOathPending;
    private static Settlement? _offeredFief;
    private static int _vassalRewardGold;

    // "About that lordship..." only while a daily-tick offer for his faction is open (KingVassalOffered): not enlisted under vanilla's Discussions;
    // while enlisted only with the king himself, in his own talk (hero_main_options: Discussions is hidden while enlisted; another lord relays the offer first). After the oath, above vanilla's "1210" line: a spare castle of his clan (PickOfferedFief),
    // else why not and gold; then vanilla's closing words. Conditions exclude each other, so the line order does not matter.
    private void AddVassalOfferDialog(CampaignGameStarter starter)
    {
        starter.AddPlayerLine("sas_vassal_offer", "lord_talk_speak_diplomacy_2", "sas_vassal_offer_king", Texts.Ids.VassalOffer, sas_vassal_offer_on_condition, null);
        starter.AddPlayerLine("sas_vassal_offer_enlisted", "hero_main_options", "sas_vassal_offer_king", Texts.Ids.VassalOffer, sas_vassal_offer_enlisted_on_condition, null);
        starter.AddDialogLine("sas_vassal_offer_oath", "sas_vassal_offer_king", VanillaOathStartToken, Texts.Ids.VassalOathAsk, SetVassalOathVariables, StartVassalOath);
        starter.AddDialogLine("sas_vassal_oath_start", VanillaOathFirstLineToken, VanillaOathSecondLineToken, Texts.Ids.VassalOathRepeat, sas_vassal_oath_start_on_condition, sas_vassal_oath_start_on_consequence, LordDialogPriority);
        starter.AddDialogLine("sas_vassal_reward_fief", VanillaOathRewardToken, VassalRewardWiseToken, Texts.Ids.VassalOfferFief, sas_vassal_reward_fief_on_condition, sas_vassal_reward_fief_on_consequence, LordDialogPriority);
        starter.AddDialogLine("sas_vassal_reward_too_few", VanillaOathRewardToken, VassalRewardGoldToken, Texts.Ids.VassalNoFiefTooFew, sas_vassal_reward_too_few_on_condition, null, LordDialogPriority);
        starter.AddDialogLine("sas_vassal_reward_not_now", VanillaOathRewardToken, VassalRewardGoldToken, Texts.Ids.VassalNoFiefNotNow, sas_vassal_reward_not_now_on_condition, null, LordDialogPriority);
        starter.AddDialogLine("sas_vassal_reward_gold", VassalRewardGoldToken, VassalRewardWiseToken, Texts.Ids.IWillGrantYouA, sas_vassal_reward_gold_on_condition, sas_vassal_reward_gold_on_consequence);
        starter.AddDialogLine("sas_vassal_reward_no_gold", VassalRewardGoldToken, VanillaOathConcludeToken, Texts.Ids.VassalOathWiseThing, sas_vassal_reward_no_gold_on_condition, FinishVassalOath);
        starter.AddDialogLine("sas_vassal_reward_wise", VassalRewardWiseToken, VanillaOathConcludeToken, Texts.Ids.VassalOathWiseThing, SetVassalOathVariables, FinishVassalOath);
    }

    private static bool sas_vassal_offer_on_condition() => !EnlistRules.IsEnlisted && IsVassalOfferOpen();

    // Enlisted with the king: vanilla's Discussions branch is hidden while enlisted, so the line sits in his own talk.
    private static bool sas_vassal_offer_enlisted_on_condition() => IsTalkingToEnlistedLord() && IsVassalOfferOpen();

    private static bool IsVassalOfferOpen() =>
        Hero.OneToOneConversationHero is { IsFactionLeader: true, Clan.IsMinorFaction: false } king
        && Hero.MainHero.Clan.Kingdom == null && EnlistmentState.KingVassalOffered.Contains(king.MapFaction);

    // The service is not ended here: backing out of the oath ("Forgive me...") keeps the player enlisted and the offer open.
    private static void StartVassalOath()
    {
        _vassalOathPending = true;
        Campaign.Current.ConversationManager.ConversationEndOneShot += () => _vassalOathPending = false;
    }

    // Enlisted: replaces vanilla's first oath line (same text and next state) after "I am ready", so the service ends only once the player has said yes.
    private static bool sas_vassal_oath_start_on_condition()
    {
        if (!_vassalOathPending || !EnlistRules.IsEnlisted || Hero.OneToOneConversationHero != EnlistRules.Lord)
            return false;
        if (Campaign.Current.GetCampaignBehavior<LordConversationsCampaignBehavior>() is { } vanilla)
            vanilla.conversation_set_oath_phrases_on_condition();
        else
            SaSLogger.Warn("LordConversationsCampaignBehavior not found: the oath lines are empty.");
        return true;
    }

    // Enlisted with the king himself: the service ends here, the issued gear kept.
    private static void sas_vassal_oath_start_on_consequence() => LeaveService(ServiceEnd.KitKept, SaSApiPublisher.EndVassalage);

    // Vanilla lines read {PLAYER} and {CONVERSATION_NPC}; set here as well, since an SaS flow opens the talk instead of vanilla's "start" lines.
    private static bool SetVassalOathVariables()
    {
        StringHelpers.SetCharacterProperties("PLAYER", Hero.MainHero.CharacterObject, null, false);
        if (CharacterObject.OneToOneConversationCharacter is { } npc)
            StringHelpers.SetCharacterProperties("CONVERSATION_NPC", npc, null, false);
        return true;
    }

    // Only after an SaS handover, once vanilla's line before has made the player a vassal of this king.
    private static bool IsVassalRewardDue() =>
        _vassalOathPending && Hero.OneToOneConversationHero is { IsFactionLeader: true } king && king.Clan?.Kingdom is { } kingdom
        && Hero.MainHero.Clan.Kingdom == kingdom && EnlistmentState.KingVassalOffered.Contains(king.MapFaction);

    private static Clan? OfferingCrown => Hero.OneToOneConversationHero?.Clan?.Kingdom?.RulingClan;

    private static bool sas_vassal_reward_fief_on_condition() => IsVassalRewardDue() && TryOfferFief();
    private static void sas_vassal_reward_fief_on_consequence()
    {
        if (_offeredFief != null)
            BellumCivileCompat.GiftCastle(_offeredFief, Hero.MainHero);
    }

    private static bool sas_vassal_reward_too_few_on_condition() => IsVassalRewardDue() && OfferingCrown is { } crown && !HasSpareCastle(crown);

    private static bool sas_vassal_reward_not_now_on_condition() =>
        IsVassalRewardDue() && OfferingCrown is { } crown && HasSpareCastle(crown) && PickOfferedFief(crown) == null;

    private static bool sas_vassal_reward_gold_on_condition()
    {
        _vassalRewardGold = VassalRewardGold(Hero.OneToOneConversationHero);
        MBTextManager.SetTextVariable("COIN", CoinIcon, false);
        MBTextManager.SetTextVariable("AMOUNT", _vassalRewardGold);
        return _vassalRewardGold > 0;
    }

    // Nothing if the king cannot pay it.
    private static void sas_vassal_reward_gold_on_consequence() => TryPay(Hero.OneToOneConversationHero, _vassalRewardGold);

    private static bool sas_vassal_reward_no_gold_on_condition() => VassalRewardGold(Hero.OneToOneConversationHero) <= 0 && SetVassalOathVariables();

    private static void FinishVassalOath()
    {
        if (Hero.OneToOneConversationHero is { } king)
            EnlistmentState.KingVassalOffered.Remove(king.MapFaction);
        _vassalOathPending = false;
    }

    // VassalRewardBaseGold + VassalRewardGoldPerDay × days served when the offer came + VassalRewardKingGoldPercent of the king's gold,
    // at least VassalRewardMinGold (no upper limit), then at most VassalRewardMaxKingGoldPercent of the king's gold.
    private static int VassalRewardGold(Hero? king)
    {
        Balance balance = SubModule.Balance;
        int kingGold = king?.Gold ?? 0;
        // Offer saved by SaS 1.5.7.0 or older (no day count): the days of the current service, if any.
        int days = EnlistmentState.VassalRewardDays > 0 ? EnlistmentState.VassalRewardDays : EnlistRules.IsEnlisted ? ServedDays : 0;
        int gold = balance.VassalRewardBaseGold + balance.VassalRewardGoldPerDay * days + kingGold / 100 * balance.VassalRewardKingGoldPercent;
        gold = Math.Max(balance.VassalRewardMinGold, gold);
        return Math.Min(gold, kingGold / 100 * balance.VassalRewardMaxKingGoldPercent);
    }

    // Picks the fief and exposes it as {FIEF} for the reward line.
    private static bool TryOfferFief()
    {
        _offeredFief = OfferingCrown is { } crown ? PickOfferedFief(crown) : null;
        if (_offeredFief == null)
            return false;
        MBTextManager.SetTextVariable("FIEF", _offeredFief.EncyclopediaLinkWithName, false);
        return true;
    }

    // The crown clan keeps Balance.VassalFiefKingKeepsCastles castles after giving one.
    private static bool HasSpareCastle(Clan crown)
    {
        int castles = 0;
        foreach (Settlement settlement in crown.Settlements)
        {
            if (settlement.IsCastle)
                castles++;
        }
        return castles - 1 >= SubModule.Balance.VassalFiefKingKeepsCastles;
    }

    // Random spare castle of the crown clan (HasSpareCastle): not its home, under siege, awaiting an owner or in an open fief vote;
    // with Bellum Civile a clean crown barony. Null → the gold reward.
    private static Settlement? PickOfferedFief(Clan crown)
    {
        if (crown.Kingdom is not { } kingdom || !HasSpareCastle(crown))
            return null;
        List<Settlement> candidates = [];
        foreach (Settlement settlement in crown.Settlements)
        {
            if (settlement.IsCastle && settlement != crown.HomeSettlement && !settlement.IsUnderSiege && !settlement.Town.IsOwnerUnassigned
                && !HasOpenFiefVote(kingdom, settlement) && BellumCivileCompat.IsCleanCrownBarony(settlement, crown))
                candidates.Add(settlement);
        }
        return candidates.Count > 0 ? candidates.GetRandomElement() : null;
    }
    private static bool HasOpenFiefVote(Kingdom kingdom, Settlement settlement)
    {
        foreach (KingdomDecision decision in kingdom.UnresolvedDecisions)
        {
            if (decision is SettlementClaimantDecision claim && claim.Settlement == settlement)
                return true;
        }
        return false;
    }

    // ---------- vassalage: daily-tick flows (SaSConversation.Vassalage / Vassalage2) ----------

    // The enlisted lord is not the king: he relays the invitation; the player may leave (gear kept) to go and see the king,
    // with vanilla's farewell from a liege (lord_ask_leave_service_end).
    private static DialogFlow CreateVassalageRelayDialog()
    {
        TextObject intro = new(Texts.Ids.IReceivedAMessageFrom);
        TextObject thanks = new(Texts.Ids.VassalRelayThanks);
        TextObject farewell = new(Texts.Ids.VassalRelayFarewell);
        return DialogFlow.CreateDialogFlow("start", LordDialogPriority)
            .NpcLine(intro)
            .Condition(() => VassalageRelayOnCondition(intro))
            .Consequence(ClearConversation)
            .BeginPlayerOptions()
                .PlayerOption(Texts.IWouldRatherStayHere)
                .CloseDialog()
                .PlayerOption(thanks)
                .NpcLine(farewell)
                .Consequence(() => LeaveService(ServiceEnd.KitKept, SaSApiPublisher.EndLeftForVassalage))
                .CloseDialog()
            .EndPlayerOptions()
            .CloseDialog();
    }

    private static bool VassalageRelayOnCondition(TextObject intro)
    {
        SetVassalOathVariables();
        if (EnlistRules.Lord?.Clan?.Kingdom?.Leader is { } king)
        {
            intro.SetTextVariable("HERO", Hero.MainHero.EncyclopediaLinkWithName);
            intro.SetTextVariable("KING", king.EncyclopediaLinkWithName);
            intro.SetTextVariable("KING_GENDER_PRONOUN", king.IsFemale ? Texts.GenderShe : Texts.GenderHe);
        }
        return EnlistmentState.Conversation == SaSConversation.Vassalage;
    }

    // The enlisted lord is the king: offer in person. Accepting leads into the vanilla oath; the service ends (issued gear kept) only after
    // "I am ready" (sas_vassal_oath_start); the reward follows the oath (AddVassalOfferDialog).
    private static DialogFlow CreateVassalageKingDialog()
    {
        TextObject intro = new(Texts.Ids.YouHaveShownYourselfTo);
        TextObject oathAsk = new(Texts.Ids.VassalOathAsk);
        // The closing CloseDialog() below re-points the flow's last line to close_window (see CreateAskLeaveDialog),
        // so the option that goes on into the oath comes first and the one that closes anyway goes last.
        return DialogFlow.CreateDialogFlow("start", LordDialogPriority)
            .NpcLine(intro)
            .Condition(() => LordConversationOnCondition(intro, SaSConversation.Vassalage2))
            .Consequence(ClearConversation)
            .BeginPlayerOptions()
                .PlayerOption(Texts.ItWouldBeAnHonor)
                .NpcLine(oathAsk)
                .Condition(SetVassalOathVariables)
                .Consequence(StartVassalOath)
                .GotoDialogState(VanillaOathStartToken)
                .PlayerOption(Texts.MyPlaceIsAsA)
                .NpcLine(Texts.TalkToMeAgainIf)
                .CloseDialog()
            .EndPlayerOptions()
            .CloseDialog();
    }

    // Opening line of every lord-initiated flow: {HERO} link; only for our lord with the matching conversation key.
    internal static bool LordConversationOnCondition(TextObject intro, string key)
    {
        intro.SetTextVariable("HERO", Hero.MainHero.EncyclopediaLinkWithName);
        return EnlistRules.IsEnlisted && Hero.OneToOneConversationHero == EnlistRules.Lord && EnlistmentState.Conversation == key;
    }

    internal static void ClearConversation() => EnlistmentState.Conversation = SaSConversation.None;

    // ---------- prisoners (party_wait "Hand over prisoners") ----------

    private static DialogFlow CreateGivePrisonersDialog()
    {
        TextObject intro = new(Texts.Ids.YouHaveDoneWellIn);
        TextObject gold = new(Texts.Ids.CaptureRewardGold);
        gold.SetTextVariable("COIN", CoinIcon);
        return DialogFlow.CreateDialogFlow("start", LordDialogPriority)
            .NpcLine(intro)
            .Condition(() => LordConversationOnCondition(intro, SaSConversation.GivePrisoners))
            .Consequence(ClearConversation)
            .BeginPlayerOptions()
                .PlayerOption(gold)
                .Consequence(GivePrisonersForGold)
                .CloseDialog()
                .PlayerOption(Texts.CaptureRewardPromotion)
                .Consequence(GivePrisonersForXp)
                .CloseDialog()
            .EndPlayerOptions()
            .CloseDialog();
    }

    // The lord's clan buys them; the prisoners change hands only when it pays the whole sum.
    private static void GivePrisonersForGold()
    {
        if (EnlistRules.Lord is not { } lord)
            return;
        int gold = HandOverEnemyPrisoners(lord, false) / SubModule.Balance.PrisonerHandoverGoldDivisor;
        int baseGold = gold;
        if (Hero.MainHero.GetPerkValue(DefaultPerks.Roguery.RansomBroker))
            gold = (int)(gold * SubModule.Balance.PerkRansomBrokerGoldFactor);
        if (TryPay(LordPayer, gold))
        {
            HandOverEnemyPrisoners(lord, true);
            PerkMessages.ShowGold(Hero.MainHero, DefaultPerks.Roguery.RansomBroker, gold - baseGold);
        }
    }

    // "Promotion" = enlistment XP; each enemy lord handed over also earns Balance.NoblePrisonerKingdomReputation with the kingdom.
    private static void GivePrisonersForXp()
    {
        if (EnlistRules.Lord is not { } lord)
            return;
        int nobles = CountEnemyLordPrisoners(lord);
        int xp = AddServiceXp(HandOverEnemyPrisoners(lord, true) / SubModule.Balance.PrisonerHandoverXpDivisor, SaSApiHooks.XpPrisoners);
        GainKingdomReputation(lord.MapFaction, nobles * SubModule.Balance.NoblePrisonerKingdomReputation);
        TextObject text = new(Texts.Ids.EnlistmentXpGained);
        text.SetTextVariable("AMOUNT", xp);
        InformationManager.DisplayMessage(new InformationMessage(text.ToString()));
    }

    private static int CountEnemyLordPrisoners(Hero lord)
    {
        int count = 0;
        foreach (CharacterObject prisoner in PartyBase.MainParty.PrisonerHeroes)
        {
            if (prisoner.HeroObject is { IsLord: true } hero && hero.MapFaction?.IsAtWarWith(lord.MapFaction) == true)
                count++;
        }
        return count;
    }

    // Summed ransom value of every hero prisoner whose faction is at war with the lord's; with transfer they also move into his party.
    private static int HandOverEnemyPrisoners(Hero lord, bool transfer)
    {
        List<CharacterObject> enemies = [];
        foreach (CharacterObject prisoner in PartyBase.MainParty.PrisonerHeroes)
        {
            if (prisoner.HeroObject?.MapFaction?.IsAtWarWith(lord.MapFaction) == true)
                enemies.Add(prisoner);
        }
        int ransom = 0;
        for (int i = 0; i < enemies.Count; i++)
        {
            ransom += Campaign.Current.Models.RansomValueCalculationModel.PrisonerRansomValue(enemies[i], null);
            if (transfer)
                TransferPrisonerAction.Apply(enemies[i], PartyBase.MainParty, lord.PartyBelongedTo.Party);
        }
        return ransom;
    }

    // ---------- duties (party_wait "Ask for a different assignment") ----------

    // Below OfficerTier the lord's best regular soldier hands out duties, from it the lord himself. [Role] duties (real effect on the
    // lord's party) come first, then [Training] (skill XP only). Each option shows its effect on hover and is greyed out with the
    // reason when not allowed; no bribes.
    private static DialogFlow CreateAskAssignmentDialog()
    {
        TextObject intro = new(Texts.Ids.IHeardYouAreNot);
        DialogFlow flow = DialogFlow.CreateDialogFlow("start", LordDialogPriority)
            .NpcLine(intro)
            .Condition(() => AskDutyOnCondition(intro))
            .Consequence(ClearConversation)
            .BeginPlayerOptions();
        AddDutyOption(flow, Duty.Scout, Texts.Ids.IWantToLeadThe);
        AddDutyOption(flow, Duty.Quartermaster, Texts.Ids.IWantToManageLogistics);
        AddDutyOption(flow, Duty.Surgeon, Texts.Ids.IWantToTakeCare);
        AddDutyOption(flow, Duty.Engineer, Texts.Ids.IWantToBuildWar);
        AddDutyOption(flow, Duty.FirstMate, Texts.Ids.IWantToKeepThe);
        AddDutyOption(flow, Duty.Navigator, Texts.Ids.IWantToChartThe);
        AddDutyOption(flow, Duty.Sergeant, Texts.Ids.IWantToDrillThe);
        AddDutyOption(flow, Duty.GruntWork, Texts.Ids.IWantToDoManual);
        AddDutyOption(flow, Duty.GuardDuty, Texts.Ids.IWantToDoGuard);
        AddDutyOption(flow, Duty.Cook, Texts.Ids.IWantToPrepareThe);
        AddDutyOption(flow, Duty.Artisan, Texts.Ids.IWantToWorkWith);
        AddDutyOption(flow, Duty.SpecialProvisioner, Texts.Ids.IWantToMakeSure);
        AddDutyOption(flow, Duty.Suttler, Texts.Ids.IWantToTradeWith);
        AddDutyOption(flow, Duty.Strategist, Texts.Ids.IWantToDiscussWar);
        AddDutyOption(flow, Duty.Diplomat, Texts.Ids.IWouldLikeToSpeak);
        return flow
                .PlayerOption(Texts.IWillContinueInMy)
                .NpcLine(Texts.NoNeedToWasteMy)
                .CloseDialog()
            .EndPlayerOptions()
            .CloseDialog();
    }

    private static bool AskDutyOnCondition(TextObject intro)
    {
        intro.SetTextVariable("HERO", Hero.MainHero.EncyclopediaLinkWithName);
        return EnlistRules.IsEnlisted && EnlistmentState.Conversation == SaSConversation.AskDuty;
    }

    // Below OfficerTier the highest-tier regular of the lord's party answers (duties, kill pay); from it, or when he has no regulars, the lord.
    private static CharacterObject DutySpeaker(Hero lord)
    {
        if (EnlistRules.IsOfficer || lord.PartyBelongedTo is not { } party)
            return lord.CharacterObject;
        CharacterObject? best = null;
        List<TroopRosterElement> troops = party.MemberRoster.GetTroopRoster();
        for (int i = 0; i < troops.Count; i++)
        {
            CharacterObject troop = troops[i].Character;
            if (!troop.IsHero && (best == null || troop.Tier > best.Tier))
                best = troop;
        }
        return best ?? lord.CharacterObject;
    }

    private static void AddDutyOption(DialogFlow flow, Duty duty, string request) =>
        flow.PlayerOption(new TextObject(request))
            .Condition(() => IsDutyOffered(duty))
            .ClickableCondition((out TextObject explanation) => CanTakeDuty(duty, out explanation))
            .Consequence(() => EnlistmentState.Duty = duty)
            .NpcLine(_dutyGranted)
            .CloseDialog();

    // Hides the current duty and roles the game does not offer (War Sails off).
    private static bool IsDutyOffered(Duty duty)
    {
        if (EnlistmentState.Duty == duty)
            return false;
        PartyRole role = EnlistedPartyRole.ToPartyRole(duty);
        return role == PartyRole.None || EnlistedPartyRole.IsAvailable(role);
    }

    // Hover: the duty's effect, then why it is greyed out — or, for a free [Role], the player's skill against the lord's.
    private static bool CanTakeDuty(Duty duty, out TextObject explanation)
    {
        TextObject? reason = DutyBlockReason(duty);
        TextObject? detail = reason ?? RoleSkillComparison(duty);
        explanation = DutyEffect(duty);
        if (detail != null)
        {
            TextObject combined = new(Texts.Ids.RawEffectDetail);
            combined.SetTextVariable("EFFECT", explanation);
            combined.SetTextVariable("DETAIL", detail);
            explanation = combined;
        }
        return reason == null;
    }

    private static TextObject? DutyBlockReason(Duty duty)
    {
        PartyRole role = EnlistedPartyRole.ToPartyRole(duty);
        if (role != PartyRole.None)
            return EnlistRules.LordParty is { } party ? EnlistedPartyRole.BlockReason(party, role) : null;
        Balance b = SubModule.Balance;
        return duty switch
        {
            Duty.Sergeant => CommandReason(b.DutySergeantMinTier, DefaultSkills.Leadership),
            Duty.Strategist => CommandReason(b.DutyStrategistMinTier, DefaultSkills.Tactics),
            Duty.Diplomat => DiplomatReason(),
            _ => null
        };
    }

    // Sergeant / Strategist: tier, then skill, then relation with the lord.
    private static TextObject? CommandReason(int minTier, SkillObject skill)
    {
        Balance b = SubModule.Balance;
        if (!EnlistRules.HasTier(minTier))
            return NeedsTier(minTier);
        if (Hero.MainHero.GetSkillValue(skill) < b.DutyCommandMinSkill)
        {
            TextObject text = new(Texts.Ids.DutyNeedsSkill);
            text.SetTextVariable("SKILL", skill.Name);
            text.SetTextVariable("VALUE", b.DutyCommandMinSkill);
            return text;
        }
        if ((EnlistRules.Lord?.GetRelationWithPlayer() ?? 0f) < b.DutyCommandMinRelation)
        {
            TextObject text = new(Texts.Ids.DutyNeedsRelation);
            text.SetTextVariable("VALUE", b.DutyCommandMinRelation);
            return text;
        }
        return null;
    }

    // OfficerTier plus relation + Charm / DutyDiplomatCharmDivisor >= DutyDiplomatApprovalScore.
    private static TextObject? DiplomatReason()
    {
        if (!EnlistRules.IsOfficer)
            return NeedsTier(EnlistRules.OfficerTier);
        return DiplomatScore() < SubModule.Balance.DutyDiplomatApprovalScore
            ? Texts.DutyNeedsRelationOrCharm
            : null;
    }

    private static float DiplomatScore() =>
        (EnlistRules.Lord?.GetRelationWithPlayer() ?? 0f) + Hero.MainHero.GetSkillValue(DefaultSkills.Charm) / SubModule.Balance.DutyDiplomatCharmDivisor;

    internal static TextObject NeedsTier(int tier)
    {
        TextObject text = new(Texts.Ids.DutyNeedsTier);
        text.SetTextVariable("TIER", tier);
        return text;
    }

    private static TextObject? RoleSkillComparison(Duty duty)
    {
        PartyRole role = EnlistedPartyRole.ToPartyRole(duty);
        if (role == PartyRole.None || EnlistRules.Lord is not { } lord || EnlistedPartyRole.RelevantSkill(role) is not { } skill)
            return null;
        TextObject text = new(Texts.Ids.DutySkillComparison);
        text.SetTextVariable("SKILL", skill.Name);
        text.SetTextVariable("PLAYER_SKILL", Hero.MainHero.GetSkillValue(skill));
        text.SetTextVariable("LORD", lord.Name);
        text.SetTextVariable("LORD_SKILL", lord.GetSkillValue(skill));
        return text;
    }

    private static TextObject DutyEffect(Duty duty) => duty switch
    {
        Duty.Scout => Texts.RealEffectScout,
        Duty.Quartermaster => Texts.RealEffectQuartermaster,
        Duty.Surgeon => Texts.RealEffectSurgeon,
        Duty.Engineer => Texts.RealEffectEngineer,
        Duty.FirstMate => Texts.RealEffectFirstMate,
        Duty.Navigator => Texts.RealEffectNavigator,
        Duty.Sergeant => Texts.RealEffectSergeant,
        _ => TrainingEffect(duty)
    };

    private static TextObject TrainingEffect(Duty duty)
    {
        TextObject text = new(Texts.Ids.TrainingOnlyEffect);
        text.SetTextVariable("SKILL", TrainingSkill(duty).Name);
        return text;
    }

    // Main skill of each [Training] duty (the one ApplyDutySkillXp can grant a focus point in).
    private static SkillObject TrainingSkill(Duty duty) => duty switch
    {
        Duty.GuardDuty => DefaultSkills.Scouting,
        Duty.Cook => DefaultSkills.Steward,
        Duty.Artisan => DefaultSkills.Crafting,
        Duty.SpecialProvisioner => DefaultSkills.Roguery,
        Duty.Suttler => DefaultSkills.Trade,
        Duty.Strategist => DefaultSkills.Tactics,
        Duty.Diplomat => DefaultSkills.Charm,
        _ => DefaultSkills.Athletics
    };
    
    // ---------- lord talk (party_wait "Talk to…" → the enlisted lord) ----------

    // Above vanilla lord greetings (100), below quest / SaS-initiated flows (LordDialogPriority).
    private const int LordTalkGreetingPriority = 110;
    // Greeting bands below OfficerTier: recruits up to this tier, soldiers above.
    private const int LordTalkRecruitMaxTier = 2;

    // start → greeting by tier → hero_main_options (vanilla options + campaign news, standing, orders) → lord_pretalk.
    private static void AddLordTalkDialog(CampaignGameStarter starter)
    {
        starter.AddDialogLine("sas_lord_talk_greeting", "start", "hero_main_options", Texts.Ids.RawLordGreeting, sas_lord_talk_greeting_on_condition, null, LordTalkGreetingPriority);
        starter.AddPlayerLine("sas_lord_talk_campaign", "hero_main_options", "sas_lord_talk_campaign_answer", Texts.Ids.LordTalkCampaign, sas_lord_talk_campaign_on_condition, null);
        starter.AddDialogLine("sas_lord_talk_campaign_answer", "sas_lord_talk_campaign_answer", "lord_pretalk", Texts.Ids.RawLordCampaign, sas_lord_talk_campaign_answer_on_condition, null);
        starter.AddPlayerLine("sas_lord_talk_standing", "hero_main_options", "sas_lord_talk_standing_answer", Texts.Ids.LordTalkStanding, sas_lord_talk_standing_on_condition, null);
        starter.AddDialogLine("sas_lord_talk_standing_answer", "sas_lord_talk_standing_answer", "lord_pretalk", Texts.Ids.RawLordStanding, sas_lord_talk_standing_answer_on_condition, null);
        starter.AddPlayerLine("sas_lord_talk_orders", "hero_main_options", "sas_lord_talk_orders_answer", Texts.Ids.LordTalkOrders, sas_lord_talk_orders_on_condition, null);
        starter.AddDialogLine("sas_lord_talk_orders_answer", "sas_lord_talk_orders_answer", "lord_pretalk", Texts.Ids.RawLordOrders, sas_lord_talk_orders_answer_on_condition, null);
    }

    // The player opened the talk himself: no SaS flow pending.
    private static bool IsTalkingToEnlistedLord() =>
        EnlistRules.Lord is { } lord && Hero.OneToOneConversationHero == lord && EnlistmentState.Conversation == SaSConversation.None;

    private static bool sas_lord_talk_campaign_on_condition() => IsTalkingToEnlistedLord();
    private static bool sas_lord_talk_standing_on_condition() => IsTalkingToEnlistedLord();
    private static bool sas_lord_talk_orders_on_condition() => IsTalkingToEnlistedLord();

    private static bool sas_lord_talk_greeting_on_condition()
    {
        if (!IsTalkingToEnlistedLord() || Hero.OneToOneConversationHero.IsPrisoner)
            return false;
        TextObject greeting = EnlistRules.IsOfficer
            ? new TextObject(Texts.Ids.AhWalkWithMe)
            : EnlistmentState.Tier <= LordTalkRecruitMaxTier
                ? Texts.SoldierSpeakQuickly
                : new TextObject(Texts.Ids.WhatIsIt);
        greeting.SetTextVariable("HERO", Hero.MainHero.Name);
        MBTextManager.SetTextVariable("SAS_LORD_GREETING", greeting);
        return true;
    }

    private static bool sas_lord_talk_campaign_answer_on_condition()
    {
        MBTextManager.SetTextVariable("SAS_LORD_CAMPAIGN", CampaignNews());
        return true;
    }

    // Siege, then another lord's army, then war, then peace.
    private static TextObject CampaignNews()
    {
        TextObject peace = Texts.QuietForNowUseIt;
        if (EnlistRules.Lord is not { } lord || EnlistRules.LordParty is not { } party)
            return peace;
        if (party.BesiegedSettlement != null)
            return Texts.TheWallsWillFallIt;
        if (party.Army?.LeaderParty?.LeaderHero is { } armyLeader && armyLeader != lord)
            return new TextObject(Texts.Ids.WeMarchWithArmyStay).SetTextVariable("ARMY_LEADER", armyLeader.Name);
        string enemies = EnemyKingdomNames(lord.MapFaction);
        return enemies.Length > 0
            ? new TextObject(Texts.Ids.WeAreAtWarWith).SetTextVariable("ENEMIES", enemies)
            : peace;
    }

    private static string EnemyKingdomNames(IFaction faction)
    {
        StringBuilder names = new();
        MBReadOnlyList<Kingdom> kingdoms = Kingdom.All;
        for (int i = 0; i < kingdoms.Count; i++)
        {
            Kingdom kingdom = kingdoms[i];
            if (kingdom == faction || kingdom.IsEliminated || !FactionManager.IsAtWarAgainstFaction(faction, kingdom))
                continue;
            if (names.Length > 0)
                names.Append(", ");
            names.Append(kingdom.Name);
        }
        return names.ToString();
    }

    // By the lord reputation band: Valued+ / Trusted / below.
    private static bool sas_lord_talk_standing_answer_on_condition()
    {
        ReputationBand band = EnlistRules.Lord is { } lord ? LordBand(lord) : ReputationBand.Unknown;
        TextObject answer = band >= ReputationBand.Valued
            ? new TextObject(Texts.Ids.YouAreOneOfMy).SetTextVariable("HERO", Hero.MainHero.Name)
            : band >= ReputationBand.Trusted
                ? Texts.YouHaveServedWellI
                : Texts.YouDoYourDutyLittle;
        MBTextManager.SetTextVariable("SAS_LORD_STANDING", answer);
        return true;
    }

    private static bool sas_lord_talk_orders_answer_on_condition()
    {
        MBTextManager.SetTextVariable("SAS_LORD_ORDERS", LordOrders(EnlistmentState.Duty));
        return true;
    }

    private static TextObject LordOrders(Duty duty) => duty switch
    {
        Duty.GruntWork => Texts.TheLatrinesWillNotDig,
        Duty.GuardDuty => Texts.KeepYourEyesOnThe,
        Duty.Cook => Texts.TheMenFightOnTheir,
        Duty.Surgeon => Texts.ThereAreWoundedInThe,
        Duty.Engineer => Texts.LookOverTheSiegeGear,
        Duty.Quartermaster => Texts.CountTheStoresAndThe,
        Duty.Scout => Texts.TakeYourRidersAheadAnd,
        Duty.FirstMate => Texts.CheckTheRiggingAndThe,
        Duty.Navigator => Texts.PlotUsACourseI,
        Duty.Sergeant => Texts.DrillTheNewMenI,
        Duty.Strategist => Texts.JoinMeInTheTent,
        Duty.Artisan => Texts.HalfTheSpearsInThis,
        Duty.SpecialProvisioner => Texts.FindMeWhatWeAre,
        Duty.Diplomat => Texts.ThereAreVillageHeadmenTo,
        Duty.Suttler => Texts.KeepYourWaresFairI,
        _ => Texts.FindSomethingUsefulToDo,
    };
}