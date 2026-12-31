using System;
using ServeAsSoldier.Diagnostics;
using TaleWorlds.Library;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.Core;
using TaleWorlds.Localization;

namespace ServeAsSoldier.Core;

// SaS-FEATURE: Daily soldier's wage = tier × Balance.WagePerTier (× Balance.PerkStandardBearerWageFactor with Standard Bearer), paid by the lord's clan (SaSClanFinanceModel) plus a negotiated raise for the term (pay bargaining), nothing on days his clan cannot afford it or his own troops get no pay at all (vanilla's MobileParty.HasUnpaidWages); days without pay in a row are counted and from Balance.LeaveUnpaidDays open a free discharge (Enlist.cs); every other SaS payment moves gold out of a real purse (TryPay), nothing when the payer cannot cover all of it; kill pay for the player's own kills in the lord's battles (yellow chat line per kill; paid after a win, from 10 kills handed over in a conversation by his best soldier / from OfficerTier the lord, with lord reputation per 10 kills; a purse that cannot cover it: the talk still comes with an apology, the gold is forgiven for more lord reputation and relation); random-event pay = Balance.EventRewardWageDays × wage (EventReward), ambush / poachers wins add it to the kill pay | gate: IsEnlisted
public partial class EnlistmentBehavior
{
    // Recomputes today's soldier's wage into EnlistmentState.DailyWage and returns it.
    internal static int UpdateDailyWage()
    {
        float perkFactor = Hero.MainHero.GetPerkValue(DefaultPerks.Polearm.StandardBearer) ? SubModule.Balance.PerkStandardBearerWageFactor : 1f;
        EnlistmentState.DailyWage = (int)(TierWage(EnlistmentState.Tier) * perkFactor);
        return EnlistmentState.DailyWage;
    }

    // Base wage of a tier, before perks.
    internal static int TierWage(int tier) => tier * SubModule.Balance.WagePerTier;
    
    // Negotiated raise in denars a day: WageRaisePercent of the tier's base wage (perks excluded), at least min(tier, Balance.BargainRaiseMinGold); 0 = standard pay.
    internal static int WageRaise() => WageRaise(EnlistmentState.Tier, EnlistmentState.WageRaisePercent);

    internal static int WageRaise(int tier, int percent) =>
        percent <= 0 ? 0 : Math.Max((int)Math.Round(TierWage(tier) * percent / (double)PercentScale), Math.Min(tier, SubModule.Balance.BargainRaiseMinGold));

    // The lord's clan holds enough gold for today's wage and negotiated raise, and the lord's own troops are paid too; otherwise nothing is paid. Refreshes DailyWage.
    internal static bool LordCanPay()
    {
        int wage = UpdateDailyWage() + WageRaise();
        return EnlistRules.Lord?.Clan is Clan clan && clan.Gold >= wage && !EnlistRules.AreLordTroopsUnpaid;
    }

    // The player clan's daily pay-out (SaSClanFinanceModel; the wage lines are in its result already). Paid: the same gold leaves the lord's clan and the count ends.
    // Unpaid: counted and told to the player, with the free discharge once it is open.
    internal static void SettleWageDay(bool paid)
    {
        if (EnlistRules.Lord is not { } lord)
            return;
        if (paid)
        {
            if (LordPayer is { } payer)
                GiveGoldAction.ApplyBetweenCharacters(payer, null, EnlistmentState.DailyWage + WageRaise(), true);
            EnlistmentState.UnpaidDays = 0;
            return;
        }
        EnlistmentState.UnpaidDays++;
        SaSLogger.Debug($"No wage today: {lord.Name}'s clan has {lord.Clan?.Gold} gold, his troops' unpaid share {EnlistRules.LordParty?.HasUnpaidWages}; days without pay {EnlistmentState.UnpaidDays}.");
        TextObject text = new(EnlistRules.IsUnpaidLeaveOpen ? Texts.Ids.UnpaidMayLeave : Texts.Ids.ClanCannotPayYourWages);
        text.SetTextVariable("LORD", lord.Name);
        text.SetTextVariable("DAYS", EnlistmentState.UnpaidDays);
        MBInformationManager.AddQuickInformation(text, 0, lord.CharacterObject, null, "");
    }

    // Purse of the lord's clan (a clan's gold is its leader's).
    internal static Hero? LordPayer => EnlistRules.Lord?.Clan?.Leader;

    // Moves the whole amount from payer to the player; nothing (with a notice) when he cannot cover all of it.
    internal static bool TryPay(Hero? payer, int amount)
    {
        if (payer == null || amount <= 0)
            return false;
        if (payer.Gold < amount)
        {
            TextObject unpaid = new(Texts.Ids.CannotPayYouTheDenars);
            unpaid.SetTextVariable("PAYER", payer.Name);
            unpaid.SetTextVariable("AMOUNT", amount);
            MBInformationManager.AddQuickInformation(unpaid, 0, payer.CharacterObject, null, "");
            return false;
        }
        GiveGoldAction.ApplyBetweenCharacters(payer, Hero.MainHero, amount, false);
        return true;
    }

    // In Best Light: extra player relation with the notable whose village the player defended.
    internal static void InBestLightRelation(Hero? notable)
    {
        if (notable == null || !Hero.MainHero.GetPerkValue(DefaultPerks.Roguery.InBestLight))
            return;
        int relation = SubModule.Balance.PerkInBestLightNotableRelation;
        ChangeRelationAction.ApplyPlayerRelation(notable, relation, true, true);
        PerkMessages.ShowRelation(DefaultPerks.Roguery.InBestLight, notable, relation);
    }

    // Carver: a town street-fight reward × Balance.PerkCarverRewardFactor.
    internal static int CarverReward(int gold) =>
        Hero.MainHero.GetPerkValue(DefaultPerks.Roguery.Carver) ? (int)Math.Round(gold * SubModule.Balance.PerkCarverRewardFactor) : gold;

    // Pays a town street-fight reward with Carver's bonus; the bonus is named in a chat line once paid.
    internal static bool TryPayCarver(Hero? payer, int gold)
    {
        int total = CarverReward(gold);
        if (!TryPay(payer, total))
            return false;
        PerkMessages.ShowGold(Hero.MainHero, DefaultPerks.Roguery.Carver, total - gold);
        return true;
    }
    
      // ---------- kill pay (SoldierMission → OnBattleEnded → FollowLord) ----------

      // Player's own kill / knockout in the lord's battle: max(tier, 1) × KillGoldPerTier (lord / wanderer: clan tier × KillGoldHeroFactor) + KillGoldStep × his earlier kills in this battle.
      internal static int AddKillPay(CharacterObject victim)
      {
          Balance b = SubModule.Balance;
          int gold = victim.IsHero
              ? Math.Max(victim.HeroObject.Clan?.Tier ?? 1, 1) * b.KillGoldPerTier * b.KillGoldHeroFactor
              : Math.Max(victim.Tier, 1) * b.KillGoldPerTier;
          gold += b.KillGoldStep * EnlistmentState.BattleKills;
          EnlistmentState.BattleKills++;
          EnlistmentState.BattleKillGold += gold;
          TextObject text = new(Texts.Ids.DenarsForThisKillKills);
          text.SetTextVariable("GOLD", gold);
          text.SetTextVariable("KILLS", EnlistmentState.BattleKills);
          text.SetTextVariable("TOTAL", EnlistmentState.BattleKillGold);
          InformationManager.DisplayMessage(new InformationMessage(text.ToString(), Colors.Yellow));
          return gold;
      }

      // End of the lord's battle: a win queues this battle's kill gold for the hand-over; a loss or retreat forfeits it.
      private static void SettleKillPay(bool won)
      {
          if (won)
          {
              EnlistmentState.KillPayKills += EnlistmentState.BattleKills;
              EnlistmentState.KillPayGold += EnlistmentState.BattleKillGold;
          }
          else if (EnlistmentState.BattleKills > 0)
          {
              TextObject lost = new(Texts.Ids.TheBattleIsLostNobody);
              lost.SetTextVariable("KILLS", EnlistmentState.BattleKills);
              MBInformationManager.AddQuickInformation(lost, 0, Hero.MainHero.CharacterObject, null, "");
          }
          EnlistmentState.BattleKills = EnlistmentState.BattleKillGold = 0;
      }

      // On the camp menu once nothing else runs. Fewer than KillPayConversationMinKills kills: paid (or refused) at once, no reputation.
      // Otherwise the lord's best regular (from OfficerTier the lord) brings it in person; a purse that cannot cover it: the talk still comes, with an apology.
      private static void TickKillPay()
      {
          if (EnlistmentState.KillPayGold <= 0 || EnlistmentState.Conversation != SaSConversation.None || EnlistmentState.OngoingEvent
              || EnlistRules.Lord is not { } lord || Campaign.Current.ConversationManager.IsConversationInProgress)
              return;
          Hero? payer = LordPayer;
          if (EnlistmentState.KillPayKills < SubModule.Balance.KillPayConversationMinKills)
          {
              TryPay(payer, EnlistmentState.KillPayGold);
              ClearKillPay();
              return;
          }
          bool unpaid = payer == null || payer.Gold < EnlistmentState.KillPayGold;
          EnlistmentState.Conversation = SaSConversation.KillPay;
          OpenMapConversation(DutySpeaker(lord), CreateKillPayDialog(unpaid));
      }

      private static DialogFlow CreateKillPayDialog(bool unpaid)
      {
          TextObject intro = EnlistRules.IsOfficer
              ? new TextObject(unpaid ? Texts.Ids.KillPayUnpaidOfficer : Texts.Ids.IWatchedYouCutThrough)
              : new TextObject(unpaid ? Texts.Ids.KillPayUnpaidSoldier : Texts.Ids.OfTheEnemyFellBy);
          return DialogFlow.CreateDialogFlow("start", LordDialogPriority)
              .NpcLine(intro)
              .Condition(() => KillPayOnCondition(intro))
              .Consequence(() => PayKillPay(unpaid))
              .BeginPlayerOptions()
                  .PlayerOption(Texts.IOnlyDidMyDuty)
                  .CloseDialog()
                  .PlayerOption(unpaid ? Texts.KillPayUnpaidUnderstand : Texts.TonightTheFirstRoundIs)
                  .CloseDialog()
              .EndPlayerOptions()
              .CloseDialog();
      }

      private static bool KillPayOnCondition(TextObject intro)
      {
          if (EnlistRules.Lord is not { } lord || EnlistmentState.Conversation != SaSConversation.KillPay)
              return false;
          intro.SetTextVariable("HERO", Hero.MainHero.EncyclopediaLinkWithName);
          intro.SetTextVariable("LORD", lord.EncyclopediaLinkWithName);
          intro.SetTextVariable("KILLS", EnlistmentState.KillPayKills);
          intro.SetTextVariable("GOLD", EnlistmentState.KillPayGold);
          intro.SetTextVariable("COIN", CoinIcon);
          return true;
      }

      // Paid: lord reputation KillPayLordReputation per KillPayConversationMinKills kills (+ the kingdom's share). Unpaid (or the purse emptied meanwhile): the gold is forgiven,
      // lord reputation × KillPayUnpaidReputationFactor (kingdom share of the normal amount only) and +KillPayUnpaidRelation relation with the lord.
      private static void PayKillPay(bool unpaid)
      {
          ClearConversation();
          Balance b = SubModule.Balance;
          int reputation = EnlistmentState.KillPayKills / Math.Max(b.KillPayConversationMinKills, 1) * b.KillPayLordReputation;
          bool paid = !unpaid && TryPay(LordPayer, EnlistmentState.KillPayGold);
          if (EnlistRules.Lord is { } lord)
          {
              if (paid)
                  GainServiceReputation(lord, reputation);
              else
              {
                  GainLordReputation(lord, reputation * b.KillPayUnpaidReputationFactor);
                  GainKingdomReputation(lord.MapFaction, KingdomShare(reputation));
                  ChangeRelationAction.ApplyPlayerRelation(lord, b.KillPayUnpaidRelation, true, true);
              }
          }
          ClearKillPay();
      }

      private static void ClearKillPay() => EnlistmentState.KillPayKills = EnlistmentState.KillPayGold = 0;
      
      // Random-event pay: Balance.EventRewardWageDays × today's wage.
      internal static int EventReward() => SubModule.Balance.EventRewardWageDays * UpdateDailyWage();

      // Event battle won beside the lord (ambush, poachers): the event pay joins the owed kill pay; his clan pays both on the camp menu (TickKillPay).
      internal static void AddEventBattleBonus()
      {
          if (EnlistRules.Lord is not { } lord)
              return;
          int gold = EventReward();
          EnlistmentState.KillPayGold += gold;
          TextObject text = new(Texts.Ids.AddsDenarsToYourPay);
          text.SetTextVariable("LORD", lord.Name);
          text.SetTextVariable("GOLD", gold);
          InformationManager.DisplayMessage(new InformationMessage(text.ToString(), Colors.Yellow));
      }
}