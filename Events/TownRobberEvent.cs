using System;
using System.Collections.Generic;
using ServeAsSoldier.Compat;
using ServeAsSoldier.Core;
using ServeAsSoldier.Diagnostics;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.Conversation;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.GameMenus;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.Settlements.Locations;
using TaleWorlds.CampaignSystem.Settlements.Workshops;
using TaleWorlds.Core;
using TaleWorlds.Localization;
using TaleWorlds.ObjectSystem;

namespace ServeAsSoldier.Events;

// SaS-FEATURE: Random event — in a town of the lord's faction that he enters (TownRobberChance %), a shop owner calls for help against a gang leader's thugs: alley fight in the town center against EventRobberBodyguardsBase + rand(EventRobberBodyguardsRandom) thugs; win: power and town security up, EventWonLordReputation lord reputation (+ kingdom share), relation with the shop owner up and the gang leader down, Trade XP and the shop's trade goods (into the inventory) and EventRewardWageDays × wage from the shop owner (× PerkCarverRewardFactor with Carver), plus a reply that shifts a trait level; loss: power and security the other way, relation with the shop owner still up; refusing: relation with the shop owner down, his power down EventRobberRefusePowerLoss, town prosperity down EventRobberRefuseProsperityLoss | gate: IsEnlisted + IsEventAllowed + setting:TownRobberEnabled
internal class TownRobberEvent : CampaignBehaviorBase
{
    private const string RobberyAftermathMenu = "robbery_aftermath";
    private const string GangPartyId = "gang_party";
    private const string TownCenterId = "center";
    private const float SpawnRadius = 1f;
    private const float MinSpawnRadius = 0.5f;

    // Not saved: the event runs from the call for help through the alley fight to the shop owner's answer without a save point.
    private Settlement? _eventSettlement;
    private Hero? _shopOwner;
    private Hero? _gangLeader;
    // Picked when the event starts, so the thanks line can name it.
    private ItemObject? _rewardGood;
    private int _rewardCount;
    private MobileParty? _gangParty;
    // Heroes of the player's party when the fight starts.
    private readonly List<Hero> _partyHeroes = [];

    public override void RegisterEvents()
    {
        CampaignEvents.OnSessionLaunchedEvent.AddNonSerializedListener(this, AddMenus);
        CampaignEvents.GameMenuOpened.AddNonSerializedListener(this, OnGameMenuOpened);
        if (RivalGangEvent.EncounterSettlementAuxProperty is not { CanWrite: true })
        {
            SaSLogger.Warn("PlayerEncounter.EncounterSettlementAux setter not found, town robbery event disabled.");
            return;
        }
        CampaignEvents.SettlementEntered.AddNonSerializedListener(this, OnSettlementEntered);
    }

    public override void SyncData(IDataStore dataStore) { }

    // ---------- trigger (town entered) ----------

        private void OnSettlementEntered(MobileParty party, Settlement settlement, Hero hero)
    {
        if (EnlistRules.Lord is not { } lord || hero != lord || StartError(lord, settlement) != null
            || MBRandom.RandomInt(100) >= SubModule.Settings.TownRobberChance)
            return;
        if (Prepare(settlement) == null)
            Start();
    }

    // Everything but the chance roll (shared with sas.event): the setting; a town of the lord's own faction whose culture has gang bodyguards (the thugs); the player is fit and an event may start (EnlistRules.IsEventAllowed).
    internal static string? StartError(Hero lord, Settlement settlement)
    {
        if (!SubModule.Settings.TownRobberEnabled)
            return "TownRobberEnabled is off in Settings.xml.";
        if (RivalGangEvent.EncounterSettlementAuxProperty is not { CanWrite: true })
            return "PlayerEncounter.EncounterSettlementAux setter not found, event off (see the SaS log).";
        if (!EnlistRules.IsEventAllowed)
            return EnlistRules.EventOnHoldReason;
        if (Hero.MainHero.IsWounded)
            return "You are wounded.";
        if (!settlement.IsTown)
            return "The lord's party is not in a town.";
        if (settlement.MapFaction != lord.MapFaction)
            return "The town is not of the lord's faction.";
        if (settlement.Culture.GangleaderBodyguard == null)
            return "The town's culture has no gang bodyguards.";
        return null;
    }

    // Picks the gang leader, the robbed shop owner and the reward; nothing changes in the world.
    internal string? Prepare(Settlement town)
    {
        if (town.Notables.GetRandomElementWithPredicate(notable => notable.IsGangLeader) is not { } gangLeader)
            return "The town has no gang leader.";
        if (town.Notables.GetRandomElementWithPredicate(notable => !notable.IsGangLeader && OwnsTradeWorkshop(notable)) is not { } shopOwner)
            return "No notable of the town owns a workshop making a valued trade good.";
        Workshop shop = shopOwner.OwnedWorkshops.GetRandomElementWithPredicate(workshop => TradeGoods(workshop).Count > 0);
        ItemObject good = TradeGoods(shop).GetRandomElement();
        _eventSettlement = town;
        _gangLeader = gangLeader;
        _shopOwner = shopOwner;
        _rewardGood = good;
        _rewardCount = RewardCount(shop, good);
        return null;
    }

    // The shop owner calls for help.
    internal void Start()
    {
        if (_shopOwner == null)
            return;
        EnlistmentState.OngoingEvent = true;
        EnlistmentState.Conversation = SaSConversation.TownRobbery;
        EnlistmentBehavior.OpenMapConversation(_shopOwner.CharacterObject, CreateCallForHelpDialog());
    }

    private static bool OwnsTradeWorkshop(Hero notable)
    {
        foreach (Workshop workshop in notable.OwnedWorkshops)
        {
            if (TradeGoods(workshop).Count > 0)
                return true;
        }
        return false;
    }

    // Valued items whose id is a trade-good output category of the visible workshop (worthless outputs, e.g. the wool weavery's, drop out).
    private static List<ItemObject> TradeGoods(Workshop workshop)
    {
        List<ItemObject> goods = [];
        if (workshop.WorkshopType.IsHidden)
            return goods;
        foreach (WorkshopType.Production production in workshop.WorkshopType.Productions)
        {
            for (int i = 0; i < production.Outputs.Count; i++)
            {
                ItemCategory category = production.Outputs[i].Item1;
                if (category.IsTradeGood && MBObjectManager.Instance.GetObject<ItemObject>(category.StringId) is { Value: > 0 } good)
                    goods.Add(good);
            }
        }
        return goods;
    }

    // Capital / EventRobberRewardCapitalDivisor worth of the good, at least one.
    private static int RewardCount(Workshop shop, ItemObject good) =>
        Math.Max(1, (int)Math.Ceiling((double)shop.Capital / SubModule.Balance.EventRobberRewardCapitalDivisor / good.Value));

    // ---------- call for help (SaSConversation.TownRobbery) ----------

    private DialogFlow CreateCallForHelpDialog()
    {
        TextObject plea = new(Texts.Ids.GuardsGuardsThugsAreStealing);
        return DialogFlow.CreateDialogFlow("start", EnlistmentBehavior.LordDialogPriority)
            .NpcLine(plea)
            .Condition(() => CallForHelpOnCondition(plea))
            .Consequence(EnlistmentBehavior.ClearConversation)
            .BeginPlayerOptions()
                .PlayerOption(Texts.LeadTheWay)
                .Consequence(AcceptRobberyFight)
                .CloseDialog()
                .PlayerOption(Texts.IAmASoldierNot)
                .Consequence(RefuseHelp)
                .CloseDialog()
            .EndPlayerOptions()
            .CloseDialog();
    }

    // {ROBBER} link of the gang leader.
    private bool CallForHelpOnCondition(TextObject plea)
    {
        if (EnlistmentState.Conversation != SaSConversation.TownRobbery || _gangLeader is not { } gangLeader)
            return false;
        plea.SetTextVariable("ROBBER", gangLeader.EncyclopediaLinkWithName);
        return true;
    }

    // The fight starts once the conversation has closed and the map is free (SubModule.ExecuteActionOnMap).
    private void AcceptRobberyFight()
    {
        _partyHeroes.Clear();
        List<TroopRosterElement> members = MobileParty.MainParty.MemberRoster.GetTroopRoster();
        for (int i = 0; i < members.Count; i++)
        {
            if (members[i].Character.IsHero)
                _partyHeroes.Add(members[i].Character.HeroObject);
        }
        SubModule.ExecuteActionOnMap(StartRobberyFight);
    }

    // Refusing: relation with the shop owner and his power down, town prosperity down.
    private void RefuseHelp()
    {
        EnlistmentState.OngoingEvent = false;
        Balance b = SubModule.Balance;
        if (_shopOwner != null)
        {
            ChangeRelationAction.ApplyPlayerRelation(_shopOwner, b.EventRobberRefuseRelation, true, true);
            _shopOwner.AddPower(-b.EventRobberRefusePowerLoss);
        }
        if (_eventSettlement?.Town is { } town)
            town.Prosperity -= b.EventRobberRefuseProsperityLoss;
        SaSApiPublisher.QueueCampEvent(SaSApiPublisher.EventTownRobbery, SaSApiPublisher.OutcomeDeclined, Texts.Ids.ApiTownRobberyDeclined, _eventSettlement, _shopOwner, _gangLeader);
    }

    // ---------- alley fight ----------

    // The player's party (no lent bodyguards) against the gang leader's thugs; the alley fight runs in the town center.
    private void StartRobberyFight()
    {
        if (_eventSettlement is not { } town || _gangLeader is not { } gangLeader || town.Culture.GangleaderBodyguard is not { } thug
            || RivalGangEvent.EncounterSettlementAuxProperty is not { } encounterSettlementAux)
        {
            EnlistmentState.OngoingEvent = false;
            return;
        }
        int wallLevel = town.Town.GetWallLevel();
        MobileParty gang = CreateGangParty(town, gangLeader, thug);
        MobileParty.MainParty.IsActive = true;
        _gangParty = gang;
        EnterSettlementAction.ApplyForParty(MobileParty.MainParty, town);
        PlayerEncounter.RestartPlayerEncounter(gang.Party, PartyBase.MainParty, false);
        // Restored before EnterSettlement (see RivalGangEvent.EncounterSettlementAuxProperty).
        encounterSettlementAux.SetValue(PlayerEncounter.Current, town);
        PlayerEncounter.EnterSettlement();
        PlayerEncounter.StartBattle();
        EnlistmentState.XpDisabled = true;
        EnlistmentState.DisableProps = true;
        Location center = town.LocationComplex.GetLocationWithId(TownCenterId);
        CampaignMission.OpenAlleyFightMission(center.GetSceneName(wallLevel), wallLevel, center, MobileParty.MainParty.MemberRoster, gang.MemberRoster);
        // Placeholder under the mission; OnGameMenuOpened settles the fight when it re-opens on the map.
        GameMenu.ActivateGameMenu(RobberyAftermathMenu);
    }

    // The gang leader's thugs: EventRobberBodyguardsBase + rand(EventRobberBodyguardsRandom) bodyguard troops, inside the town.
    private static MobileParty CreateGangParty(Settlement town, Hero gangLeader, CharacterObject thug)
    {
        MobileParty gang = MobileParty.CreateParty(GangPartyId, null);
        TextObject name = new(Texts.Ids.RivalGangLeaderParty);
        name.SetTextVariable("RIVAL_GANG_LEADER", gangLeader.Name);
        gang.InitializeMobilePartyAroundPosition(new TroopRoster(gang.Party), new TroopRoster(gang.Party), town.GatePosition, SpawnRadius, MinSpawnRadius);
        gang.Party.SetCustomName(name);
        EnterSettlementAction.ApplyForParty(gang, town);
        gang.MemberRoster.AddToCounts(thug, MBRandom.RandomInt(SubModule.Balance.EventRobberBodyguardsRandom) + SubModule.Balance.EventRobberBodyguardsBase, false, 0, 0, true, -1);
        // Outlaw faction for the battle, as in RivalGangEvent.CreateGangParty.
        gang.ActualClan = BanditAmbushEvent.BanditClan(null);
        return gang;
    }

    // ---------- aftermath ----------

    private static void AddMenus(CampaignGameStarter starter) =>
        starter.AddWaitGameMenu(RobberyAftermathMenu, "", sas_robbery_aftermath_on_init, sas_robbery_aftermath_on_condition, null, sas_robbery_aftermath_on_tick, GameMenu.MenuAndOptionType.WaitMenuHideProgressAndHoursOption, GameMenu.MenuOverlayType.None, 0f, GameMenu.MenuFlags.None, null);

    // Placeholder menu: no text, no options; left as soon as it opens on the map.
    private static void sas_robbery_aftermath_on_init(MenuCallbackArgs args) { }
    private static bool sas_robbery_aftermath_on_condition(MenuCallbackArgs args) => true;
    private static void sas_robbery_aftermath_on_tick(MenuCallbackArgs args, CampaignTime dt) { }

    // The alley fight has ended and its placeholder menu re-opened on the map: settle the outcome, put the party back together, back to party_wait (paused).
    private void OnGameMenuOpened(MenuCallbackArgs args)
    {
        if (args.MenuContext.GameMenu.StringId != RobberyAftermathMenu || PlayerEncounter.Battle is not { } battle
            || Campaign.Current.GameMenuManager.NextLocation != null || GameStateManager.Current.ActiveState is not MapState)
            return;
        EnlistmentState.OngoingEvent = false;
        bool won = battle.WinningSide == battle.PlayerSide;
        EnlistmentBehavior.SettleEventBattleReputation(won, false);
        Hero? speaker = null;
        if (_eventSettlement is { } town && _shopOwner is { } shopOwner && _gangLeader is { } gangLeader)
        {
            SettleOutcome(won, town, shopOwner, gangLeader);
            speaker = shopOwner;
        }
        ReturnPartyHeroes();
        using (ScriptedBattleScope.Enter())
            PlayerEncounter.Finish(false);
        // Destroyed only now, as in RivalGangEvent.
        if (_gangParty is { IsActive: true } gang)
            DestroyPartyAction.Apply(null, gang);
        _gangParty = null;
        // The shop owner speaks after Finish and before the party leaves the town, as the employer in RivalGangEvent.OnGameMenuOpened (why there).
        if (speaker != null)
            EnlistmentBehavior.OpenMapConversation(speaker.CharacterObject, won ? CreateThanksDialog() : CreateConsolationDialog());
        PlayerEncounter.LeaveSettlement();
        EnlistmentState.DisableProps = false;
        GameMenu.ActivateGameMenu(EnlistmentBehavior.PartyWaitMenu);
        Campaign.Current.TimeControlMode = CampaignTimeControlMode.Stop;
    }

    // Won: the shop owner gains power over the gang leader and town security rises; lost: the other way round. The shop owner speaks either way (conversation, opened by OnGameMenuOpened).
    private void SettleOutcome(bool won, Settlement town, Hero shopOwner, Hero gangLeader)
    {
        float power = SubModule.Balance.EventRobberPowerChange;
        if (won)
        {
            shopOwner.AddPower(power);
            gangLeader.AddPower(-power);
            town.Town.Security += SubModule.Balance.EventRobberSecurityWin;
            EnlistmentState.Conversation = SaSConversation.TownRobberyWin;
        }
        else
        {
            shopOwner.AddPower(-power);
            gangLeader.AddPower(power);
            town.Town.Security -= SubModule.Balance.EventRobberSecurityLose;
            EnlistmentState.Conversation = SaSConversation.TownRobberyLose;
        }
        SaSApiPublisher.QueueCampEvent(SaSApiPublisher.EventTownRobbery, won ? SaSApiPublisher.OutcomeSuccess : SaSApiPublisher.OutcomeFailure,
            won ? Texts.Ids.ApiTownRobberyWon : Texts.Ids.ApiTownRobberyLost, town, shopOwner, gangLeader);
    }

    // Heroes missing from the player's party after the fight are put back; dead ones are not.
    private void ReturnPartyHeroes()
    {
        TroopRoster roster = MobileParty.MainParty.MemberRoster;
        for (int i = 0; i < _partyHeroes.Count; i++)
        {
            Hero hero = _partyHeroes[i];
            if (hero.IsAlive && !roster.Contains(hero.CharacterObject))
                roster.AddToCounts(hero.CharacterObject, 1, false, 0, 0, true, -1);
        }
    }

    // ---------- thanks (SaSConversation.TownRobberyWin) ----------

    private DialogFlow CreateThanksDialog()
    {
        TextObject thanks = new(Texts.Ids.ThankYouYouSavedMy);
        DialogFlow flow = DialogFlow.CreateDialogFlow("start", EnlistmentBehavior.LordDialogPriority)
            .NpcLine(thanks)
            .Condition(() => ThanksOnCondition(thanks))
            .Consequence(RewardHelp)
            .BeginPlayerOptions();
        flow = TraitReply(flow, Texts.Ids.IWouldnTLetSome, DefaultTraits.Honor, 1);
        flow = TraitReply(flow, Texts.Ids.ThatSortOfViolenceShouldn, DefaultTraits.Mercy, 1);
        flow = TraitReply(flow, Texts.Ids.ItAlwaysWorthwhileToHelp, DefaultTraits.Calculating, 1);
        flow = TraitReply(flow, Texts.Ids.AnOpportunityToTestMy, DefaultTraits.Valor, 1);
        flow = TraitReply(flow, Texts.Ids.MutualAidEnrichesUsAll, DefaultTraits.Generosity, 1);
        flow = TraitReply(flow, Texts.Ids.AlwaysReadyToShareMy, DefaultTraits.Honor, -1);
        flow = TraitReply(flow, Texts.Ids.TheLawlessAreAWorthy, DefaultTraits.Mercy, -1);
        flow = TraitReply(flow, Texts.Ids.TheOddsAreOnlyWorth, DefaultTraits.Calculating, -1);
        flow = TraitReply(flow, Texts.Ids.IHopeTheseGoodsAren, DefaultTraits.Valor, -1);
        flow = TraitReply(flow, Texts.Ids.ThisLlAdequatelyCoverThe, DefaultTraits.Generosity, -1);
        return flow.EndPlayerOptions().CloseDialog();
    }

    // One reply option: sign × Balance.EventRobberTraitXp trait XP, the vanilla way (level change, OnPlayerTraitChanged, log entry naming the shop owner).
    private DialogFlow TraitReply(DialogFlow flow, string text, TraitObject trait, int sign) =>
        flow.PlayerOption(new TextObject(text))
            .Consequence(() => TraitLevelingHelper.OnIssueSolvedThroughQuest(_shopOwner ?? Hero.MainHero, trait, sign * SubModule.Balance.EventRobberTraitXp))
            .CloseDialog();

    // {HERO} link and the reward picked at the start ({NUMBER} {ITEM}).
    private bool ThanksOnCondition(TextObject thanks)
    {
        if (EnlistmentState.Conversation != SaSConversation.TownRobberyWin || _rewardGood is not { } good)
            return false;
        thanks.SetTextVariable("HERO", Hero.MainHero.EncyclopediaLinkWithName);
        thanks.SetTextVariable("NUMBER", _rewardCount);
        thanks.SetTextVariable("ITEM", good.Name);
        thanks.SetTextVariable("GOLD", EnlistmentBehavior.CarverReward(EnlistmentBehavior.EventReward()));
        return true;
    }

    // Relation up with the shop owner and down with the gang leader; pay from his purse (EventReward + Carver); Trade XP for the goods' worth; the goods go into the player's inventory.
    private void RewardHelp()
    {
        EnlistmentBehavior.ClearConversation();
        if (_shopOwner != null)
            ChangeRelationAction.ApplyPlayerRelation(_shopOwner, SubModule.Balance.EventRobberRobbedRelationWin, true, true);
        if (_gangLeader != null)
            ChangeRelationAction.ApplyPlayerRelation(_gangLeader, SubModule.Balance.EventRobberRobberRelation, true, true);
        EnlistmentBehavior.TryPayCarver(_shopOwner, EnlistmentBehavior.EventReward());
        if (_rewardGood is not { } good)
            return;
        Hero.MainHero.AddSkillXp(DefaultSkills.Trade, (float)((double)_rewardCount * good.Value / SubModule.Balance.EventRobberTradeXpDivisor));
        MobileParty.MainParty.ItemRoster.AddToCounts(good, _rewardCount);
    }

    // ---------- consolation (SaSConversation.TownRobberyLose) ----------

    private DialogFlow CreateConsolationDialog()
    {
        TextObject concern = new(Texts.Ids.AreYouOkay);
        return DialogFlow.CreateDialogFlow("start", EnlistmentBehavior.LordDialogPriority)
            .NpcLine(concern)
            .Condition(() => ConsolationOnCondition(concern))
            .Consequence(ThankForTrying)
            .BeginPlayerOptions()
                .PlayerOption(Texts.IMFineIM)
                .NpcLine(Texts.DonTFeelBadThe)
                .PlayerLine(Texts.GladICouldHelp, null)
                .CloseDialog()
            .EndPlayerOptions()
            .CloseDialog();
    }

    private static bool ConsolationOnCondition(TextObject concern)
    {
        concern.SetTextVariable("HERO", Hero.MainHero.EncyclopediaLinkWithName);
        return EnlistmentState.Conversation == SaSConversation.TownRobberyLose;
    }

    // The shop owner still thinks better of the player.
    private void ThankForTrying()
    {
        EnlistmentBehavior.ClearConversation();
        if (_shopOwner != null)
            ChangeRelationAction.ApplyPlayerRelation(_shopOwner, SubModule.Balance.EventRobberRobbedRelationLose, true, true);
    }
}