using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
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
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace ServeAsSoldier.Events;

// SaS-FEATURE: Random event — in a town the lord enters (RivalGangChance %; at least two gang leaders) one gang leader hires the player against a rival: alley fight in the town center with lent bodyguards (EventGangBodyguardsMin–Max) against the rival's gang (EventGangEnemyExtra more); win: power shift, Roguery XP, EventWonLordReputation lord reputation (+ kingdom share), pay (EventRewardWageDays × wage from the employer's purse) and relation ±EventGangRelationChange; Carver: pay and Roguery XP × PerkCarverRewardFactor; loss: power shift the other way, less Roguery XP | gate: IsEnlisted + IsEventAllowed + setting:RivalGangEnabled
internal class RivalGangEvent : CampaignBehaviorBase
{
    private const string GangWarMenu = "gang_war";
    private const string GangPartyId = "gang_party";
    private const string TownCenterId = "center";
    private const float SpawnRadius = 1f;
    private const float MinSpawnRadius = 0.5f;

    // PlayerEncounter.EncounterSettlementAux has a private setter. RestartPlayerEncounter (Finish → Start → SetupFields) leaves it null,
    // and PlayerEncounter.EnterSettlement needs it to create the LocationEncounter the alley fight runs in. Shared with TownRobberEvent.
    internal static readonly PropertyInfo? EncounterSettlementAuxProperty = AccessTools.Property(typeof(PlayerEncounter), "EncounterSettlementAux");

    // Not saved: the event runs from the offer through the alley fight without a save point.
    private Settlement? _eventSettlement;
    private Hero? _employer;
    private Hero? _rival;
    private MobileParty? _gangParty;
    // Heroes of the player's party when the fight starts.
    private readonly List<Hero> _partyHeroes = [];

    public override void RegisterEvents()
    {
        CampaignEvents.OnSessionLaunchedEvent.AddNonSerializedListener(this, AddMenus);
        CampaignEvents.GameMenuOpened.AddNonSerializedListener(this, OnGameMenuOpened);
        if (EncounterSettlementAuxProperty is not { CanWrite: true })
        {
            SaSLogger.Warn("PlayerEncounter.EncounterSettlementAux setter not found, rival gang event disabled.");
            return;
        }
        CampaignEvents.SettlementEntered.AddNonSerializedListener(this, OnSettlementEntered);
    }

    public override void SyncData(IDataStore dataStore) { }

    // ---------- trigger (town entered) ----------

        private void OnSettlementEntered(MobileParty party, Settlement settlement, Hero hero)
    {
        if (EnlistRules.Lord is not { } lord || hero != lord || StartError(settlement) != null
            || MBRandom.RandomInt(100) >= SubModule.Settings.RivalGangChance)
            return;
        if (Prepare(settlement) == null)
            Start();
    }

    // Everything but the chance roll (shared with sas.event): the setting; a town whose culture has gang bodyguards; the player is fit and an event may start (EnlistRules.IsEventAllowed).
    internal static string? StartError(Settlement settlement)
    {
        if (!SubModule.Settings.RivalGangEnabled)
            return "RivalGangEnabled is off in Settings.xml.";
        if (EncounterSettlementAuxProperty is not { CanWrite: true })
            return "PlayerEncounter.EncounterSettlementAux setter not found, event off (see the SaS log).";
        if (!EnlistRules.IsEventAllowed)
            return EnlistRules.EventOnHoldReason;
        if (Hero.MainHero.IsWounded)
            return "You are wounded.";
        if (!settlement.IsTown)
            return "The lord's party is not in a town.";
        if (settlement.Culture.GangleaderBodyguard == null)
            return "The town's culture has no gang bodyguards.";
        return null;
    }

    // Picks the employer and his rival among the town's gang leaders (at least two); nothing changes in the world.
    internal string? Prepare(Settlement town)
    {
        List<Hero> leaders = GangLeaders(town);
        if (leaders.Count < 2)
            return "The town has fewer than two gang leaders.";
        Hero employer = leaders.GetRandomElement();
        leaders.Remove(employer);
        _eventSettlement = town;
        _employer = employer;
        _rival = leaders.GetRandomElement();
        return null;
    }

    // The player's party enters the town and the employer makes his offer.
    internal void Start()
    {
        if (_eventSettlement == null || _employer == null)
            return;
        EnlistmentState.OngoingEvent = true;
        EnterSettlementAction.ApplyForParty(MobileParty.MainParty, _eventSettlement);
        EnlistmentState.Conversation = SaSConversation.GangWar;
        EnlistmentBehavior.OpenMapConversation(_employer.CharacterObject, CreateOfferDialog());
    }

    private static List<Hero> GangLeaders(Settlement town)
    {
        List<Hero> leaders = [];
        foreach (Hero notable in town.Notables)
        {
            if (notable.IsGangLeader)
                leaders.Add(notable);
        }
        return leaders;
    }

    // ---------- offer (SaSConversation.GangWar) ----------

    private DialogFlow CreateOfferDialog()
    {
        TextObject offer = new(Texts.Ids.YouWantToMakeSome);
        return DialogFlow.CreateDialogFlow("start", EnlistmentBehavior.LordDialogPriority)
            .NpcLine(offer)
            .Condition(() => OfferOnCondition(offer))
            .Consequence(EnlistmentBehavior.ClearConversation)
            .BeginPlayerOptions()
                .PlayerOption(Texts.QuickGoldYouSaySign)
                .Consequence(AcceptGangFight)
                .CloseDialog()
                .PlayerOption(Texts.IDonTWantAny)
                .Consequence(DeclineGangFight)
                .CloseDialog()
            .EndPlayerOptions()
            .CloseDialog();
    }

    // {RIVAL} link and pronoun of the rival gang leader.
    private bool OfferOnCondition(TextObject offer)
    {
        if (EnlistmentState.Conversation != SaSConversation.GangWar || _rival is not { } rival)
            return false;
        offer.SetTextVariable("RIVAL", rival.EncyclopediaLinkWithName);
        offer.SetTextVariable("GENDER_PRONOUN", rival.IsFemale ? Texts.GenderShe : Texts.GenderHe);
        return true;
    }

    // The fight starts once the conversation has closed and the map is free (SubModule.ExecuteActionOnMap).
    private void AcceptGangFight()
    {
        _partyHeroes.Clear();
        List<TroopRosterElement> members = MobileParty.MainParty.MemberRoster.GetTroopRoster();
        for (int i = 0; i < members.Count; i++)
        {
            if (members[i].Character.IsHero)
                _partyHeroes.Add(members[i].Character.HeroObject);
        }
        SubModule.ExecuteActionOnMap(StartGangFight);
    }

    private void DeclineGangFight()
    {
        EnlistmentState.OngoingEvent = false;
        SaSApiPublisher.QueueCampEvent(SaSApiPublisher.EventRivalGang, SaSApiPublisher.OutcomeDeclined, Texts.Ids.ApiRivalGangDeclined, _eventSettlement, _employer, _rival);
    }

    // ---------- alley fight ----------

    // Bodyguards of the town's culture are lent to the player against the rival's gang; the alley fight runs in the town center.
    private void StartGangFight()
    {
        if (_eventSettlement is not { } town || _rival is not { } rival || town.Culture.GangleaderBodyguard is not { } bodyguard
            || EncounterSettlementAuxProperty is not { } encounterSettlementAux)
        {
            EnlistmentState.OngoingEvent = false;
            return;
        }
        int wallLevel = town.Town.GetWallLevel();
        int bodyguards = MBRandom.RandomInt(SubModule.Balance.EventGangBodyguardsMin, SubModule.Balance.EventGangBodyguardsMax);
        MobileParty.MainParty.MemberRoster.AddToCounts(bodyguard, bodyguards, false, 0, 0, true, -1);
        MobileParty gang = CreateGangParty(town, rival, bodyguard, bodyguards + SubModule.Balance.EventGangEnemyExtra);
        _gangParty = gang;
        MobileParty.MainParty.IsActive = true;
        EnlistmentState.XpDisabled = true;
        EnlistmentState.DisableProps = true;
        PlayerEncounter.RestartPlayerEncounter(gang.Party, PartyBase.MainParty, false);
        // Restored before EnterSettlement (see EncounterSettlementAuxProperty).
        encounterSettlementAux.SetValue(PlayerEncounter.Current, town);
        PlayerEncounter.EnterSettlement();
        PlayerEncounter.StartBattle();
        Location center = town.LocationComplex.GetLocationWithId(TownCenterId);
        CampaignMission.OpenAlleyFightMission(center.GetSceneName(wallLevel), wallLevel, center, MobileParty.MainParty.MemberRoster, gang.MemberRoster);
        // Placeholder under the mission; OnGameMenuOpened settles the fight when it re-opens on the map.
        GameMenu.ActivateGameMenu(GangWarMenu);
    }

    // The rival's gang of bodyguard troops, inside the town.
    private static MobileParty CreateGangParty(Settlement town, Hero rival, CharacterObject bodyguard, int size)
    {
        MobileParty gang = MobileParty.CreateParty(GangPartyId, null);
        TextObject name = new(Texts.Ids.RivalGangLeaderParty);
        name.SetTextVariable("RIVAL_GANG_LEADER", rival.Name);
        gang.InitializeMobilePartyAroundPosition(new TroopRoster(gang.Party), new TroopRoster(gang.Party), town.GatePosition, SpawnRadius, MinSpawnRadius);
        gang.Party.SetCustomName(name);
        gang.MemberRoster.AddToCounts(bodyguard, size, false, 0, 0, true, -1);
        // Entered once, troops in: EnterSettlementAction.ApplyForParty fires the settlement-entered events on every call.
        EnterSettlementAction.ApplyForParty(gang, town);
        // Outlaw faction for the battle: MapEventEnded listeners read the enemy side's faction (a clan-less gang crashed vanilla DefaultCutscenesCampaignBehavior.OnMapEventEnd). Set after the entry, as before.
        gang.ActualClan = BanditAmbushEvent.BanditClan(null);
        return gang;
    }

    // ---------- aftermath ----------

    private static void AddMenus(CampaignGameStarter starter) =>
        starter.AddWaitGameMenu(GangWarMenu, "", sas_gang_war_on_init, sas_gang_war_on_condition, null, sas_gang_war_on_tick, GameMenu.MenuAndOptionType.WaitMenuHideProgressAndHoursOption, GameMenu.MenuOverlayType.None, 0f, GameMenu.MenuFlags.None, null);

    // Placeholder menu: no text, no options; left as soon as it opens on the map.
    private static void sas_gang_war_on_init(MenuCallbackArgs args) { }
    private static bool sas_gang_war_on_condition(MenuCallbackArgs args) => true;
    private static void sas_gang_war_on_tick(MenuCallbackArgs args, CampaignTime dt) { }

    // The alley fight has ended and its placeholder menu re-opened on the map: settle the outcome, put the party back together, back to party_wait (paused).
    private void OnGameMenuOpened(MenuCallbackArgs args)
    {
        if (args.MenuContext.GameMenu.StringId != GangWarMenu || PlayerEncounter.Battle is not { } battle
            || Campaign.Current.GameMenuManager.NextLocation != null || GameStateManager.Current.ActiveState is not MapState)
            return;
        if (_eventSettlement?.Culture.GangleaderBodyguard is { } bodyguard)
            ReturnLentBodyguards(bodyguard);
        EnlistmentState.OngoingEvent = false;
        bool won = battle.WinningSide == battle.PlayerSide;
        EnlistmentBehavior.SettleEventBattleReputation(won, false);
        Hero? payer = null;
        if (_employer is { } employer && _rival is { } rival)
        {
            SettleOutcome(won, employer, rival);
            if (won)
                payer = employer;
        }
        ReturnPartyHeroes();
        using (ScriptedBattleScope.Enter())
            PlayerEncounter.Finish(false);
        // Destroyed only now: MapEventEnded listeners read both sides while the battle is finalized. Finalizing may already have removed a defeated gang.
        if (_gangParty is { IsActive: true } gang)
            DestroyPartyAction.Apply(PartyBase.MainParty, gang);
        _gangParty = null;
        // The employer pays in person after Finish (no PlayerEncounter.LocationEncounter left) and before the party leaves the town (town backdrop kept).
        // Opened before Finish, an in-scene conversation mod (Artem's Nostalgic Conversations) built a town mission on the alley encounter that is closed here (MissionLocationLogic reads PlayerEncounter.LocationEncounter).
        if (payer != null)
            EnlistmentBehavior.OpenMapConversation(payer.CharacterObject, CreatePaymentDialog());
        PlayerEncounter.LeaveSettlement();
        EnlistmentState.DisableProps = false;
        GameMenu.ActivateGameMenu(EnlistmentBehavior.PartyWaitMenu);
        Campaign.Current.TimeControlMode = CampaignTimeControlMode.Stop;
    }

    // Every lent bodyguard still in the player's party goes back.
    private static void ReturnLentBodyguards(CharacterObject bodyguard)
    {
        TroopRoster roster = MobileParty.MainParty.MemberRoster;
        roster.AddToCounts(bodyguard, -roster.GetElementNumber(roster.FindIndexOfTroop(bodyguard)), false, 0, 0, true, -1);
    }

    // Won: the employer gains power over the rival, Roguery XP, then the employer pays (conversation, opened by OnGameMenuOpened). Lost: power the other way, less Roguery XP. Carver: Roguery XP × PerkCarverRewardFactor.
    private void SettleOutcome(bool won, Hero employer, Hero rival)
    {
        float power = SubModule.Balance.EventGangPowerChange;
        if (won)
        {
            employer.AddPower(power);
            rival.AddPower(-power);
            EnlistmentState.Conversation = SaSConversation.GangWarWin;
            AddRogueryXp(SubModule.Balance.EventGangWinRogueryXp);
        }
        else
        {
            employer.AddPower(-power);
            rival.AddPower(power);
            InformationManager.DisplayMessage(new InformationMessage(Texts.AFewOfTheMen.ToString()));
            AddRogueryXp(SubModule.Balance.EventGangLoseRogueryXp);
        }
        SaSApiPublisher.QueueCampEvent(SaSApiPublisher.EventRivalGang, won ? SaSApiPublisher.OutcomeSuccess : SaSApiPublisher.OutcomeFailure,
            won ? Texts.Ids.ApiRivalGangWon : Texts.Ids.ApiRivalGangLost, _eventSettlement, employer, rival);
    }

    private static void AddRogueryXp(float xp)
    {
        float total = Hero.MainHero.GetPerkValue(DefaultPerks.Roguery.Carver) ? xp * SubModule.Balance.PerkCarverRewardFactor : xp;
        Hero.MainHero.AddSkillXp(DefaultSkills.Roguery, total);
        PerkMessages.ShowSkillXp(Hero.MainHero, DefaultPerks.Roguery.Carver, DefaultSkills.Roguery, (int)Math.Round(total - xp));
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

    // ---------- payment (SaSConversation.GangWarWin) ----------

    private DialogFlow CreatePaymentDialog()
    {
        TextObject thanks = new(Texts.Ids.WellDoneHereIsThe);
        return DialogFlow.CreateDialogFlow("start", EnlistmentBehavior.LordDialogPriority)
            .NpcLine(thanks)
            .Condition(() => PaymentOnCondition(thanks))
            .Consequence(PayForGangFight)
            .BeginPlayerOptions()
                .PlayerOption(Texts.GladICouldHelp)
                .CloseDialog()
            .EndPlayerOptions()
            .CloseDialog();
    }

    private static bool PaymentOnCondition(TextObject thanks)
    {
        thanks.SetTextVariable("HERO", Hero.MainHero.EncyclopediaLinkWithName);
        return EnlistmentState.Conversation == SaSConversation.GangWarWin;
    }

    // Balance.EventRewardWageDays × wage (+ Carver) from the employer's purse; relation up with the employer, down with the rival.
    private void PayForGangFight()
    {
        EnlistmentBehavior.ClearConversation();
        EnlistmentBehavior.TryPayCarver(_employer, EnlistmentBehavior.EventReward());
        if (_employer != null)
            ChangeRelationAction.ApplyPlayerRelation(_employer, SubModule.Balance.EventGangRelationChange, true, true);
        if (_rival != null)
            ChangeRelationAction.ApplyPlayerRelation(_rival, -SubModule.Balance.EventGangRelationChange, true, true);
    }
}