using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using System.Xml.Serialization;
using HarmonyLib;
using ServeAsSoldier;
using ServeAsSoldier.Core;
using ServeAsSoldier.Models;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.AdvancedStartOptions;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.ComponentInterfaces;
using TaleWorlds.CampaignSystem.Conversation;
using TaleWorlds.CampaignSystem.GameComponents;
using TaleWorlds.CampaignSystem.GameMenus;
using TaleWorlds.CampaignSystem.GameState;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Party.PartyComponents;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.ObjectSystem;

// A tiny campaign made of the real game objects: a kingdom with one clan (its leader and a second lord, each with a party) and the player's clan.
// The daily finances are the game's own (ClanVariablesCampaignBehavior.DailyTickClan) with SaSClanFinanceModel over DefaultClanFinanceModel.
// Only the wage of a party is set by the test (Wages): what troops cost is not what is tested here.
static class World
{
    public static Campaign C;
    public static Kingdom Realm;
    public static Clan PlayerClan, LordClan;
    public static Hero Player, Leader, Vassal;
    public static MobileParty Main, LeaderParty, VassalParty;
    public static readonly List<string> Shown = [];
    public static readonly Dictionary<MobileParty, int> Wages = [];
    public static int MenuBuilds;
    private static bool _once;
    private static int _id;
    private static ClanVariablesCampaignBehavior _finances;

    public static T Raw<T>() => (T)FormatterServices.GetUninitializedObject(typeof(T));

    public static void Set(object o, string name, object value)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly;
        for (Type t = o.GetType(); t != null; t = t.BaseType)
        {
            if ((t.GetField(name, flags) ?? t.GetField("<" + name + ">k__BackingField", flags)) is not { } field)
                continue;
            field.SetValue(o, value);
            return;
        }
        throw new Exception($"no field {name} in {o.GetType()}");
    }

    public static Balance BalanceFromXml()
    {
        using FileStream stream = File.OpenRead(Path.Combine(Program.ModFiles, "ModuleData", "SaS_Balance.xml"));
        return (Balance)new XmlSerializer(typeof(Balance)).Deserialize(stream);
    }

    private static void Once()
    {
        if (_once)
            return;
        _once = true;
        FieldInfo loaded = typeof(TaleWorlds.ModuleManager.ModuleHelper).GetField("_loadedModules", BindingFlags.Static | BindingFlags.NonPublic);
        loaded.SetValue(null, Activator.CreateInstance(loaded.FieldType));
        MBInformationManager.FiringQuickInformation += (text, a, b, c, d) => Shown.Add(text);
        // The log of a test run stays out of the mod's own files.
        ModInfo._moduleRoot = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "module");
        new Harmony("sas.tests").Patch(AccessTools.Method(typeof(DefaultPartyWageModel), nameof(DefaultPartyWageModel.GetTotalWage)),
            prefix: new HarmonyMethod(typeof(World), nameof(FixedWage)));
        // The daily tick of a clan also counts its influence, which needs quests and much more.
        new Harmony("sas.tests").Patch(AccessTools.Method(typeof(DefaultClanPoliticsModel), nameof(DefaultClanPoliticsModel.CalculateInfluenceChange)),
            prefix: new HarmonyMethod(typeof(World), nameof(Skip)));
        new Harmony("sas.tests").Patch(AccessTools.Method(typeof(MenuContext), nameof(MenuContext.Refresh)), prefix: new HarmonyMethod(typeof(World), nameof(BuildMenu)));
        // The animations of talks come from a file of the game's modules; no talk is played here.
        new Harmony("sas.tests").Patch(AccessTools.Method(typeof(TaleWorlds.ModuleManager.ModuleHelper), "GetModuleFullPath"),
            prefix: new HarmonyMethod(typeof(World), nameof(NoPath)));
        new Harmony("sas.tests").Patch(AccessTools.Method(typeof(ConversationAnimationManager), "LoadConversationAnimData"),
            prefix: new HarmonyMethod(typeof(World), nameof(Skip)));
    }

    private static bool Skip() => false;

    // MenuContext.Refresh: the screen, which asks every option anew, does not exist here.
    private static bool BuildMenu(MenuContext __instance)
    {
        MenuBuilds++;
        C.GameMenuManager.RefreshMenuOptionConditions(__instance);
        return false;
    }

    // The camp menu with the real "Ask commander for leave" option, open on the map.
    public static GameMenuOption OpenCampMenu()
    {
        GameMenu menu = new(EnlistmentBehavior.PartyWaitMenu);
        menu.AddOption("party_wait_ask_leave", new TextObject("Ask"), EnlistmentBehavior.sas_party_wait_ask_leave_on_condition, null);
        MenuContext context = Raw<MenuContext>();
        Set(context, "GameMenu", menu);
        Set(GameStateManager.Current.ActiveState, "_menuContext", context);
        MenuBuilds = 0;
        context.Refresh();
        return menu._menuItems[0];
    }

    private static bool NoPath(ref string __result)
    {
        __result = "";
        return false;
    }

    private static bool FixedWage(MobileParty mobileParty, ref ExplainedNumber __result)
    {
        __result = new ExplainedNumber(Wages.TryGetValue(mobileParty, out int wage) ? wage : 0f);
        return false;
    }

    public static void Create()
    {
        Once();
        Shown.Clear();
        Wages.Clear();
        _id = 0;
        Game game = Raw<Game>();
        Set(game, "_gameModelManagers", new Dictionary<Type, GameModelsManager>());
        Game._current = game;
        Set(game, "RandomGenerator", new MBFastRandom(7));
        MBObjectManager objects = MBObjectManager.Init();
        Set(game, "ObjectManager", objects);
        objects.RegisterType<SkillObject>("Skill", "Skills", 8u);
        objects.RegisterType<CharacterAttribute>("CharacterAttribute", "CharacterAttributes", 9u);
        objects.RegisterType<ItemObject>("Item", "Items", 4u);
        objects.RegisterType<ItemCategory>("ItemCategory", "ItemCategories", 10u);
        GameStateManager states = new(null, GameStateManager.GameStateManagerType.Game);
        states._gameStates.Add(Raw<MapState>());
        GameStateManager._current = states;
        Set(game, "GameStateManager", states);

        C = new Campaign(CampaignGameMode.Campaign, new AdvancedStartOptionsData());
        Campaign.Current = C;
        Set(C, "CurrentGame", game);
        C.CampaignObjectManager.InitializeManagerObjectLists();
        GameTextManager texts = new();
        Set(game, "GameTextManager", texts);
        GameTexts.Initialize(texts);
        AccessTools.Method(typeof(Campaign), "OnRegisterTypes").Invoke(C, [objects]);
        Set(game, "DefaultCharacterAttributes", new DefaultCharacterAttributes());
        Set(game, "DefaultSkills", new DefaultSkills());
        C.DefaultTraits = new TaleWorlds.CampaignSystem.CharacterDevelopment.DefaultTraits();
        C.DefaultPerks = new TaleWorlds.CampaignSystem.CharacterDevelopment.DefaultPerks();
        C.DefaultPolicies = new DefaultPolicies();
        C.EncyclopediaManager = new TaleWorlds.CampaignSystem.Encyclopedia.EncyclopediaManager();
        C.ConversationManager = new ConversationManager();
        CampaignGameStarter starter = new(null, C.ConversationManager);
        foreach (Type type in typeof(Campaign).Assembly.GetTypes())
        {
            if (!type.Name.StartsWith("Default") || !type.Name.EndsWith("Model") || type.IsAbstract || !typeof(GameModel).IsAssignableFrom(type) || type.GetConstructor(Type.EmptyTypes) == null)
                continue;
            try { starter.AddModel((GameModel)Activator.CreateInstance(type)); }
            catch (TargetInvocationException) { }
        }
        // As SubModule.OnGameStart does it: on top of the model that is there.
        starter.AddModel(new SaSClanFinanceModel());
        Set(C, "_gameModels", new GameModels(starter.Models));
        CampaignTime.Initialize();
        C.MapTimeTracker = new MapTimeTracker(CampaignTime.Years(1084) + CampaignTime.Days(30));
        C.CampaignEvents = new CampaignEvents();
        C.CampaignEventDispatcher = new CampaignEventDispatcher([C.CampaignEvents, C.IssueManager]);
        C.CampaignInformationManager = new CampaignInformationManager();
        Set(C, "GameMenuManager", new GameMenuManager());
        C.VisualTrackerManager = new VisualTrackerManager();
        C._towns = [];
        C._castles = [];

        PlayerClan = NewClan("player_faction", "Playerclan");
        C.PlayerDefaultFaction = PlayerClan;
        LordClan = NewClan("clan_lord", "Lordclan");
        Player = NewHero("main_hero", "Player", PlayerClan);
        game.PlayerTroop = Player.CharacterObject;
        PlayerClan._leader = Player;
        Leader = NewHero("lord_leader", "Leader", LordClan);
        LordClan._leader = Leader;
        Vassal = NewHero("lord_vassal", "Vassal", LordClan);
        Realm = new Kingdom { StringId = "realm", Name = new TextObject("Realm"), InformalName = new TextObject("Realm") };
        C.CampaignObjectManager.AddKingdom(Realm);
        // The clan is in the kingdom, its crown is elsewhere: no king's income.
        Clan crown = NewClan("clan_crown", "Crown");
        crown._leader = NewHero("lord_king", "King", crown);
        Realm._rulingClan = crown;
        Set(crown, "_kingdom", Realm);
        Set(LordClan, "_kingdom", Realm);
        Main = NewParty(PlayerClan, Player);
        C.MainParty = Main;
        LeaderParty = NewParty(LordClan, Leader);
        VassalParty = NewParty(LordClan, Vassal);
        Wages[LeaderParty] = Wages[VassalParty] = 300;

        _finances = new ClanVariablesCampaignBehavior();
        SubModule.Settings = new ServeAsSoldier.Data.Settings();
        SubModule.Balance = BalanceFromXml();
        SubModule.Enlistment = new EnlistmentBehavior();
        SubModule.Enlistment.AddDischargeLines(starter);
        C._campaignBehaviorManager = new CampaignBehaviorManager([_finances, SubModule.Enlistment]);
        C.EncyclopediaManager.CreateEncyclopediaPages();
        EnlistmentState.ResetCampaign();
    }

    private static Clan NewClan(string id, string name)
    {
        Clan clan = new() { StringId = id, Name = new TextObject(name) };
        clan.InformalName = clan.Name;
        C.CampaignObjectManager.AddClan(clan);
        return clan;
    }

    private static Hero NewHero(string id, string name, Clan clan)
    {
        CharacterObject character = new() { StringId = id };
        Set(character, "_basicName", new TextObject(name));
        Hero hero = new() { StringId = id, _characterObject = character };
        character._heroObject = hero;
        hero._name = hero._firstName = new TextObject(name);
        hero.Occupation = Occupation.Lord;
        hero._birthDay = CampaignTime.Now - CampaignTime.Years(30);
        hero._defaultAge = 30f;
        hero._battleEquipment = new Equipment();
        hero._civilianEquipment = new Equipment();
        hero._stealthEquipment = new Equipment();
        hero._heroState = Hero.CharacterStates.Active;
        hero._health = 100;
        Set(hero, "_hasMet", true);
        C.CampaignObjectManager.AddHero(hero);
        hero.Clan = clan;
        return hero;
    }

    private static MobileParty NewParty(Clan clan, Hero leader)
    {
        MobileParty party = new() { StringId = "party_" + ++_id, IsActive = true };
        LordPartyComponent component = Raw<LordPartyComponent>();
        Set(component, "_leader", leader);
        Set(component, "Owner", leader);
        Set(component, "MobileParty", party);
        party._partyComponent = component;
        party.UpdatePartyComponentFlags();
        party.ActualClan = clan;
        C.CampaignObjectManager.AddMobileParty(party);
        party.MemberRoster.AddToCounts(leader.CharacterObject, 1);
        if (!clan.WarPartyComponents.Contains(component))
            clan._warPartyComponentsCache.Add(component);
        return party;
    }

    // ---------- what a test does ----------

    // In service for 30 days, 54 days of the term left, no war, no kit.
    public static void Enlist(Hero lord, int tier = 2, int servedDays = 30)
    {
        EnlistmentState.Reset();
        EnlistmentState.Lord = lord;
        EnlistmentState.Tier = tier;
        EnlistmentState.EnlistTime = CampaignTime.Now - CampaignTime.Days(servedDays);
        EnlistmentState.TermEndTime = CampaignTime.DaysFromNow(54);
    }

    // Only the leader's party costs his clan something; the other one has all it needs.
    public static void OnlyLeaderParty()
    {
        Wages[VassalParty] = 0;
        VassalParty.PartyTradeGold = 5000;
    }

    // The clan's gold (its leader's) and what the kingdom still has to support poor clans with.
    public static void Purse(int gold, int kingdomBudget = 0)
    {
        Leader.Gold = gold;
        Realm.KingdomBudgetWallet = kingdomBudget;
    }

    // One day of the game's own clan finances. The game pays the clans at different times of the day, so either may come first.
    public static void Day(bool playerFirst = false)
    {
        C.MapTimeTracker.Tick(CampaignTime.HoursInDay * 3600f);
        Pay(playerFirst ? PlayerClan : LordClan);
        Pay(playerFirst ? LordClan : PlayerClan);
    }

    public static void Pay(Clan clan) => _finances.DailyTickClan(clan);

    public static int Forecast(Clan clan) => (int)C.Models.ClanFinanceModel.CalculateClanGoldChange(clan, true).ResultNumber;
}
