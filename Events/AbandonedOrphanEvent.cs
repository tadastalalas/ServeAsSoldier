using Helpers;
using ServeAsSoldier.Compat;
using ServeAsSoldier.Core;
using ServeAsSoldier.Diagnostics;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.GameMenus;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Localization;

namespace ServeAsSoldier.Events;

// SaS-FEATURE: Random event — after the lord's side completes a raid on a village (AbandonedOrphanChance %), the player finds an orphan there: take the child (adopted into the player's clan, born in that village) or leave | gate: IsEnlisted + IsEventAllowed + setting:AbandonedOrphanEnabled
internal class AbandonedOrphanEvent : CampaignBehaviorBase
{
    private const string FoundMenu = "abandoned_orphan";
    private const string ChildMenu = "abandoned_orphan_2";
    private const int AdoptedToastExtraMs = 5000;

    // Not saved: the event only spans its two menus. Null after loading a save made in them: the settlement nearest the player stands in.
    // EnlistmentState.OngoingEvent is not set: the menus can be saved, and nothing would clear the flag after a load.
    private Settlement? _village;

    public override void RegisterEvents()
    {
        CampaignEvents.OnSessionLaunchedEvent.AddNonSerializedListener(this, AddMenus);
        CampaignEvents.RaidCompletedEvent.AddNonSerializedListener(this, OnRaidCompleted);
    }

    public override void SyncData(IDataStore dataStore) { }

    // EnlistmentBehavior.FollowLord leaves these menus open instead of forcing party_wait.
    internal static bool IsEventMenu(string? menuId) => menuId is FoundMenu or ChildMenu;

    // ---------- trigger (raid completed) ----------

    // Fires while vanilla finalizes the raid; the menus open on the next tick, outside it.
    private void OnRaidCompleted(BattleSideEnum winnerSide, RaidEventComponent raid)
    {
        if (winnerSide != BattleSideEnum.Attacker || EnlistRules.LordParty is not { } lordParty
            || lordParty.MapEvent is not { IsRaid: true } mapEvent || lordParty.Party.Side != BattleSideEnum.Attacker
            || mapEvent.MapEventSettlement is not { IsVillage: true } village
            || MBRandom.RandomInt(100) >= SubModule.Settings.AbandonedOrphanChance)
            return;
        SubModule.ExecuteActionOnNextTick(() => TryStart(village));
    }

    private void TryStart(Settlement village)
    {
        if (StartError(village) == null)
            Start(village);
    }

    // Everything but the chance roll (shared with sas.event): enlisted; the setting; an event may start (EnlistRules.IsEventAllowed); a village; the player not in an encounter.
    internal static string? StartError(Settlement village)
    {
        if (!EnlistRules.IsEnlisted)
            return "Not enlisted.";
        if (!SubModule.Settings.AbandonedOrphanEnabled)
            return "AbandonedOrphanEnabled is off in Settings.xml.";
        if (!EnlistRules.IsEventAllowed)
            return EnlistRules.EventOnHoldReason;
        if (!village.IsVillage)
            return "Not a village.";
        if (PlayerEncounter.Current != null)
            return "You are in an encounter.";
        return null;
    }

    internal void Start(Settlement village)
    {
        _village = village;
        GameMenu.ActivateGameMenu(FoundMenu);
    }

    // ---------- menus ----------

    private void AddMenus(CampaignGameStarter starter)
    {
        starter.AddGameMenu(FoundMenu, Texts.Ids.AbandonedOrphanIntro, TextMenuOnInit, GameMenu.MenuOverlayType.None, GameMenu.MenuFlags.None, null);
        starter.AddGameMenuOption(FoundMenu, "abandoned_orphan_continue", Texts.Ids.Continue, sas_abandoned_orphan_continue_on_condition, sas_abandoned_orphan_continue_on_consequence, true);

        starter.AddGameMenu(ChildMenu, Texts.Ids.AbandonedOrphanCries, TextMenuOnInit, GameMenu.MenuOverlayType.None, GameMenu.MenuFlags.None, null);
        starter.AddGameMenuOption(ChildMenu, "abandoned_orphan_a", Texts.Ids.AbandonedOrphanTakeChild, sas_abandoned_orphan_a_on_condition, sas_abandoned_orphan_a_on_consequence, true);
        starter.AddGameMenuOption(ChildMenu, "abandoned_orphan_b", Texts.Ids.AbandonedOrphanLeave, sas_abandoned_orphan_b_on_condition, sas_abandoned_orphan_b_on_consequence, true);
    }

    // Both menus only show their text.
    private static void TextMenuOnInit(MenuCallbackArgs args) { }

    private static bool sas_abandoned_orphan_continue_on_condition(MenuCallbackArgs args) => EnlistmentBehavior.AlwaysShown(args, GameMenuOption.LeaveType.Continue);
    private static void sas_abandoned_orphan_continue_on_consequence(MenuCallbackArgs args) => GameMenu.SwitchToMenu(ChildMenu);

    // a = take the child, b = leave it.
    private static bool sas_abandoned_orphan_a_on_condition(MenuCallbackArgs args) => EnlistmentBehavior.AlwaysShown(args, GameMenuOption.LeaveType.ShowMercy);

    private void sas_abandoned_orphan_a_on_consequence(MenuCallbackArgs args)
    {
        AdoptOrphan(_village ?? SettlementHelper.FindNearestSettlementToMobileParty(MobileParty.MainParty, MobileParty.NavigationType.All, null));
        Finish(args);
    }

    private static bool sas_abandoned_orphan_b_on_condition(MenuCallbackArgs args) => EnlistmentBehavior.AlwaysShown(args, GameMenuOption.LeaveType.Leave);
    private void sas_abandoned_orphan_b_on_consequence(MenuCallbackArgs args)
    {
        SaSApiPublisher.QueueCampEvent(SaSApiPublisher.EventAbandonedOrphan, SaSApiPublisher.OutcomeDeclined, Texts.Ids.ApiOrphanLeft,
            _village ?? SettlementHelper.FindNearestSettlementToMobileParty(MobileParty.MainParty, MobileParty.NavigationType.All, null));
        Finish(args);
    }

    private void Finish(MenuCallbackArgs args)
    {
        _village = null;
        EnlistmentBehavior.ReturnToPartyWait(args);
    }

    // Born in the raided village and adopted into the player's clan as a lord; its peasant parents are created dead.
    private static void AdoptOrphan(Settlement? birthplace)
    {
        if (birthplace == null)
        {
            SaSLogger.Warn("Abandoned orphan: no birthplace found, child not adopted.");
            return;
        }
        CultureObject culture = birthplace.Culture;
        CharacterObject template = MBRandom.RandomInt(100) < SubModule.Balance.EventOrphanFemaleChancePercent ? culture.VillagerFemaleChild : culture.VillagerMaleChild;
        Hero child = HeroCreator.CreateSpecialHero(template, birthplace, null, Hero.MainHero.Clan, MBRandom.RandomInt(0, SubModule.Balance.EventOrphanChildAgeMax));
        int motherAge = MBRandom.RandomInt(SubModule.Balance.EventOrphanMotherAgeMin, SubModule.Balance.EventOrphanMotherAgeMax);
        int fatherAge = motherAge + MBRandom.RandomInt(0, SubModule.Balance.EventOrphanFatherAgeGapMax);
        Hero mother = HeroCreator.CreateSpecialHero(culture.VillageWoman, null, null, null, motherAge);
        Hero father = HeroCreator.CreateSpecialHero(culture.Villager, null, null, null, fatherAge);
        mother.Spouse = father;
        mother.ChangeState(Hero.CharacterStates.Dead);
        father.ChangeState(Hero.CharacterStates.Dead);
        child.ChangeState(Hero.CharacterStates.Active);
        child.Mother = mother;
        child.Father = father;
        child.SetNewOccupation(Occupation.Lord);
        AdoptHeroAction.Apply(child);
        SaSLogger.Debug($"Abandoned orphan: adopted {child.Name} ({child.StringId}), born in {birthplace.Name}.");

        TextObject text = new(Texts.Ids.AdoptedAChildNamed);
        text.SetTextVariable("HERO", Hero.MainHero.Name);
        text.SetTextVariable("CHILD", child.Name);
        MBInformationManager.AddQuickInformation(text, AdoptedToastExtraMs, CharacterObject.PlayerCharacter, null, "");

        TextObject summary = SaSApiPublisher.Summary(Texts.Ids.ApiOrphanTaken, birthplace);
        summary.SetTextVariable("CHILD", child.Name);
        SaSApiPublisher.QueueEvent(SaSApiPublisher.EventAbandonedOrphan, SaSApiPublisher.OutcomeAccepted, summary, child);
    }
}