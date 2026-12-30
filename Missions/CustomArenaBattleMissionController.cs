using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using SandBox;
using SandBox.Missions.MissionLogics;
using SandBox.Missions.MissionLogics.Arena;
using ServeAsSoldier.Compat;
using ServeAsSoldier.Core;
using ServeAsSoldier.UI;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.AgentOrigins;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.ComponentInterfaces;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Engine;
using TaleWorlds.InputSystem;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade;
using TaleWorlds.MountAndBlade.Source.Missions;
using TaleWorlds.MountAndBlade.Source.Missions.Handlers;
using TaleWorlds.ObjectSystem;

namespace ServeAsSoldier.Missions;

// SaS-FEATURE: "Train with the troops" arena sparring (type picked in party_wait before the arena loads; once per Balance.ArenaTrainingCooldownDays; heroes never left below Balance.ArenaMinHealthRatio HP): you and your companions fight waves of the lord's healthy troops with training weapons — in the order picked in a second table after the type (SpawnOrder: weakest first, from my rank, strongest first, ladder, mixed, green troops only up to Balance.ArenaGreenMaxTier) (troop XP per hit / knockout and Balance.ArenaTroopXpPerDefeat for being knocked out, wounds; service XP per opponent scaled by his tier / Balance.ArenaXpReferenceTier, up to Balance.ArenaMaxServiceXp, lord reputation +1 per opponent up to Balance.ArenaMaxLordReputation; gold for kills by the fighter you control (auto-train too) paid on leaving by the lord's clan; rare focus points); training kits via Missions\TrainingKits (bow / crossbow: SaS training items first under RBM Combat, else vanilla, then the other; a kit with an item not loaded is skipped, none left → own weapons / horse); on-screen panel UI\TrainingHudLayer.
// Own-party mode (lord null, Behaviors\OwnTroopsTrainingBehavior): the same sparring against the player's own healthy troops in the picked order (no "from my rank"), no heroes; no service XP, reputation or gold | gate: IsEnlisted (own party: not IsEnlisted)
internal class CustomArenaBattleMissionController : MissionLogic
{
    // Same order as TrainingTypeNames.
    internal enum TrainingType { Melee, Bow, Crossbow, Cavalry, Throwing }
    // Same order as SpawnOrderNames; SpawnOrderHints covers all but GreenOnly (its hint carries the tier).
    internal enum SpawnOrder { WeakestFirst, FromMyRank, StrongestFirst, Ladder, Mixed, GreenOnly }

    private const string SpawnPointTag = "sp_arena";
    internal const string RbmCombatHarmonyId = "com.rbmcombat";
    private const string CheerSound = "event:/mission/ambient/detail/arena/cheer_big";
    private const InputKey SwitchAgentKey = InputKey.U;
    private const InputKey AutoTrainKey = InputKey.H;
    private const int KillBonusToastExtraMs = 1000;
    // Horses must not be knocked out.
    private const float UnkillableMountHealth = 1e9f;
    // Same hit-point ratio as SoldierMission.
    private const float HitpointRatioFactor = 0.5f;

    private const string WoodenSword = "wooden_sword_t1";
    private const string WoodenGreatsword = "wooden_2hsword_t1";
    private const string PracticeSpear = "practice_spear_t1";
    private const string PeasantMaul = "peasant_maul_t1_2";
    private const string KiteShield = "bound_horsemans_kite_shield";
    private const string BluntJavelin = "western_javelin_1_t2_blunt";
    private const string TrainingHorse = "battania_horse";
    private const string TrainingSaddle = "saddle_of_aeneas";

    // Weapon slots 0–3 per kit, null = empty slot. A kit with an item not loaded is skipped (TrainingKits); none left = own weapons.
    private static readonly string?[] PlayerMeleeWeapons = [WoodenSword, WoodenGreatsword, PracticeSpear, KiteShield];
    private static readonly string?[] PlayerCavalryWeapons = [null, WoodenSword, PracticeSpear, KiteShield];
    private static readonly string?[] ThrowingWeapons = [BluntJavelin, null, null, null];
    private static readonly string?[] HorseKit = [TrainingHorse, TrainingSaddle];
    private static readonly string?[] VanillaBowWeapons = ["training_bow", "blunt_arrows", null, null];
    private static readonly string?[] VanillaCrossbowWeapons = ["crossbow_a", "tournament_bolts", null, null];
    // SaS_Training_Equipment.xml items: first choice when RBM Combat is loaded, else the fallback for a missing vanilla kit (overhauls).
    private static readonly string?[] RbmBowWeapons = ["sas_training_bow", "sas_training_arrows", null, null];
    private static readonly string?[] RbmCrossbowWeapons = ["sas_training_crossbow", "sas_training_bolts", null, null];
    private static readonly string?[][] MeleeWeapons =
    [
        [WoodenSword, null, null, KiteShield],
        [null, WoodenGreatsword, null, null],
        [null, null, PracticeSpear, null],
        [null, null, PeasantMaul, null],
        [null, null, PracticeSpear, KiteShield],
    ];
    private static readonly string?[][] CavalryWeapons =
    [
        [null, null, PracticeSpear, KiteShield],
        [null, null, PracticeSpear, null],
        [null, WoodenSword, null, KiteShield],
    ];

    private static readonly TextObject[] TrainingTypeNames =
    [
        Texts.TrainingMelee,
        Texts.TrainingBow,
        Texts.TrainingCrossbow,
        Texts.TrainingCavalry,
        Texts.TrainingThrowing,
    ];

    private static readonly TextObject[] SpawnOrderNames =
    [
        Texts.OrderWeakestFirst,
        Texts.OrderFromMyRank,
        Texts.OrderStrongestFirst,
        Texts.OrderLadder,
        Texts.OrderMixed,
        Texts.OrderGreenOnly,
    ];

    private static readonly TextObject[] SpawnOrderHints =
    [
        Texts.OrderWeakestFirstHint,
        Texts.OrderFromMyRankHint,
        Texts.OrderStrongestFirstHint,
        Texts.OrderLadderHint,
        Texts.OrderMixedHint,
    ];

    private static readonly TextObject[] DefeatedLines =
    [
        Texts.YouWinIGiveUp,
        Texts.OuchThatReallyHurtI,
        Texts.YouJustGotLuckyI,
        Texts.IAmGoingToBe,
        Texts.WellFoughtFriend,
        Texts.IShouldnTHaveAgreed,
        Texts.AhhhIThinkThatBroke,
        Texts.IDidnTExpectTraining,
        Texts.NoFairYouCheated,
        Texts.IYield,
    ];

    // null = own-party training: the opponents are the player's own troops.
    private readonly Hero? _lord;
    private readonly TroopRoster _roster;
    private readonly TrainingType _trainingType;
    private readonly bool _refillsAmmo;
    // The opponents' healthy men in spawn order (BuildOpponentQueue); _nextOpponent = first one not sent in yet.
    private readonly List<CharacterObject> _opponents;
    private readonly Dictionary<Agent, CharacterObject> _agentCharacters = new();
    // Loaded kits for the picked training type (TrainingKits): the player's full set (null = a random variant) and everyone's variants (empty = own weapons).
    private readonly string?[]? _playerKit;
    private readonly string?[][] _kits;
    private readonly bool _horseReady;
    private List<MatrixFrame> _spawnFrames = [];
    private Team _playerTeam = null!;
    private Team _enemyTeam = null!;
    private Agent? _playerAgent;
    private TrainingHudLayer<SaSTrainingHudVM>? _hud;
    // Set by events, read on the next tick (team counts are final by then).
    private bool _hudDirty;
    private bool _isFastForwarding;
    // Set by OnOpponentDefeated, spawned on the next tick.
    private bool _spawnPending;
    private bool _switchKeyHeld;
    private bool _autoTrainKeyHeld;
    private int _nextOpponent;
    private int _opponentsInArena;
    private int _killCount;
    // Opponents beaten by the fighter you control (auto-train too); also the growth step of the training gold.
    private int _ownKills;
    private int _trainingGold;
    private int _serviceXp;
    private int _lordReputation;

    // lord null = own-party training against roster (the main party's).
    private CustomArenaBattleMissionController(Hero? lord, TroopRoster roster, TrainingType trainingType, SpawnOrder spawnOrder)
    {
        _lord = lord;
        _roster = roster;
        _trainingType = trainingType;
        _refillsAmmo = trainingType is TrainingType.Bow or TrainingType.Crossbow or TrainingType.Throwing;
        _opponents = BuildOpponentQueue(roster, lord, spawnOrder, EnlistmentState.Tier);
        List<string> missing = [];
        switch (trainingType)
        {
            case TrainingType.Melee:
                _playerKit = TrainingKits.FirstReady(missing, PlayerMeleeWeapons);
                _kits = TrainingKits.ReadyVariants(missing, MeleeWeapons);
                break;
            case TrainingType.Cavalry:
                _playerKit = TrainingKits.FirstReady(missing, PlayerCavalryWeapons);
                _kits = TrainingKits.ReadyVariants(missing, CavalryWeapons);
                _horseReady = TrainingKits.FirstReady(missing, HorseKit) != null;
                break;
            case TrainingType.Bow:
            case TrainingType.Crossbow:
                bool rbmCombat = Harmony.HasAnyPatches(RbmCombatHarmonyId);
                string?[] vanillaKit = trainingType == TrainingType.Bow ? VanillaBowWeapons : VanillaCrossbowWeapons;
                string?[] sasKit = trainingType == TrainingType.Bow ? RbmBowWeapons : RbmCrossbowWeapons;
                _playerKit = rbmCombat ? TrainingKits.FirstReady(missing, sasKit, vanillaKit) : TrainingKits.FirstReady(missing, vanillaKit, sasKit);
                _kits = _playerKit == null ? [] : [_playerKit];
                break;
            default:
                _playerKit = TrainingKits.FirstReady(missing, ThrowingWeapons);
                _kits = _playerKit == null ? [] : [_playerKit];
                break;
        }
        TrainingKits.WarnMissing(missing, $"Train with the troops ({trainingType})");
    }

    // Opens the town's arena for a training session; the caller has the main party in the town.
    internal static void OpenMission(Settlement town, Hero? lord, TroopRoster roster, TrainingType trainingType, SpawnOrder spawnOrder)
    {
        string scene = town.LocationComplex.GetScene("arena", town.Town.GetWallLevel());
        MissionState.OpenNew("ArenaDuelMission", SandBoxMissions.CreateSandBoxMissionInitializerRecord(scene, "", false, DecalAtlasGroup.Town), _ => CreateMissionBehaviors(lord, roster, trainingType, spawnOrder), true, true);
    }

    private static MissionBehavior[] CreateMissionBehaviors(Hero? lord, TroopRoster roster, TrainingType trainingType, SpawnOrder spawnOrder) =>
    [
        new MissionOptionsComponent(),
        new CustomArenaBattleMissionController(lord, roster, trainingType, spawnOrder),
        new MissionFacialAnimationHandler(),
        new MissionAgentPanicHandler(),
        new AgentHumanAILogic(),
        new ArenaAgentStateDeciderLogic(),
        new CampaignMissionComponent(),
        new MissionAgentHandler(),
    ];

    // Two tables shown from the menu before the arena loads, so the mission opens straight on the player's fighter: the training type, then the opponents' order.
    // roster: the opponents' party. ownParty: own-party training (no "From my rank", no hero lines in the hints). description: text above the choices.
    internal static void ShowTrainingInquiry(TroopRoster roster, bool ownParty, Action<TrainingType, SpawnOrder> onSelected, string description = "")
    {
        List<InquiryElement> options = new(TrainingTypeNames.Length);
        for (int i = 0; i < TrainingTypeNames.Length; i++)
            options.Add(new InquiryElement((TrainingType)i, TrainingTypeNames[i].ToString(), null, true, null));
        MBInformationManager.ShowMultiSelectionInquiry(new MultiSelectionInquiryData(
            Texts.SelectTrainingType.ToString(), description, options, true, 1, 1,
            Texts.Continue.ToString(), GameTexts.FindText("str_cancel", null).ToString(),
            selected => OnTrainingTypeSelected(selected, roster, ownParty, onSelected, description), _ => { }, "", false), false, false);
    }

    private static void OnTrainingTypeSelected(List<InquiryElement> selected, TroopRoster roster, bool ownParty, Action<TrainingType, SpawnOrder> onSelected, string description)
    {
        if (selected is not { Count: > 0 })
            return;
        InformationManager.HideInquiry();
        TrainingType trainingType = (TrainingType)selected[0].Identifier;
        // Next tick: the first table has closed by then.
        SubModule.ExecuteActionOnNextTick(() => ShowSpawnOrderInquiry(trainingType, roster, ownParty, onSelected, description));
    }

    // "Green troops only" is greyed out when the party has no healthy troop that low. Enlisted: the text above the choices is the service XP note.
    private static void ShowSpawnOrderInquiry(TrainingType trainingType, TroopRoster roster, bool ownParty, Action<TrainingType, SpawnOrder> onSelected, string description)
    {
        bool hasGreenTroops = HasGreenTroops(roster);
        List<InquiryElement> options = new(SpawnOrderNames.Length);
        for (int i = 0; i < SpawnOrderNames.Length; i++)
        {
            SpawnOrder order = (SpawnOrder)i;
            if (ownParty && order == SpawnOrder.FromMyRank)
                continue;
            options.Add(new InquiryElement(order, SpawnOrderNames[i].ToString(), null, order != SpawnOrder.GreenOnly || hasGreenTroops, SpawnOrderHint(order, ownParty, hasGreenTroops)));
        }
        MBInformationManager.ShowMultiSelectionInquiry(new MultiSelectionInquiryData(
            Texts.SelectOpponentOrder.ToString(), ownParty ? description : Texts.OrderXpNote.ToString(), options, true, 1, 1,
            Texts.Continue.ToString(), GameTexts.FindText("str_cancel", null).ToString(),
            selected => OnSpawnOrderSelected(selected, trainingType, onSelected), _ => { }, "", false), false, false);
    }

    private static void OnSpawnOrderSelected(List<InquiryElement> selected, TrainingType trainingType, Action<TrainingType, SpawnOrder> onSelected)
    {
        if (selected is not { Count: > 0 })
            return;
        InformationManager.HideInquiry();
        onSelected(trainingType, (SpawnOrder)selected[0].Identifier);
    }

    // Enlisted: the hint also says where the lord and the party's other heroes come in ("Green troops only" has none).
    private static string SpawnOrderHint(SpawnOrder order, bool ownParty, bool hasGreenTroops)
    {
        if (order == SpawnOrder.GreenOnly)
        {
            TextObject greenHint = new(hasGreenTroops ? Texts.Ids.OrderGreenOnlyHint : Texts.Ids.OrderNoGreenTroops);
            greenHint.SetTextVariable("TIER", SubModule.Balance.ArenaGreenMaxTier);
            return greenHint.ToString();
        }
        string hint = SpawnOrderHints[(int)order].ToString();
        if (ownParty)
            return hint;
        return hint + " " + (order == SpawnOrder.StrongestFirst ? Texts.OrderHeroesFirst : Texts.OrderHeroesLast);
    }

    private static bool HasGreenTroops(TroopRoster roster)
    {
        List<TroopRosterElement> members = roster.GetTroopRoster();
        for (int i = 0; i < members.Count; i++)
        {
            if (!members[i].Character.IsHero && members[i].Number > members[i].WoundedNumber && members[i].Character.Tier <= SubModule.Balance.ArenaGreenMaxTier)
                return true;
        }
        return false;
    }

    public override void AfterStart()
    {
        Mission.SetMissionMode(MissionMode.Battle, true);
        InitializeMissionTeams();
        _spawnFrames = Mission.Scene.FindEntitiesWithTag(SpawnPointTag).Select(entity => Upright(entity.GetGlobalFrame())).ToList();
        SpawnPlayerSide();
        SpawnEnemies();
        _hud = TrainingHudLayer<SaSTrainingHudVM>.Open(SaSTrainingHudVM.MovieName, new SaSTrainingHudVM(TrainingTypeNames[(int)_trainingType], _lord != null));
        _hudDirty = true;
    }

    public override void OnRemoveBehavior()
    {
        base.OnRemoveBehavior();
        _hud?.Close();
        _hud = null;
    }

    // Only the player ends the session (OnEndMissionRequest).
    public override bool MissionEnded(ref MissionResult missionResult) => false;

    public override void OnMissionTick(float dt)
    {
        // Spawned here, not in OnAgentRemoved: by now the knocked-out fighter has left the team lists.
        if (_spawnPending)
        {
            _spawnPending = false;
            SpawnEnemies();
        }
        if (_isFastForwarding && (IsArenaEmpty || _playerTeam.ActiveAgents.Count == 0))
            StopAutoTrain();
        bool switchPressed = KeyPressedOnce(SwitchAgentKey, ref _switchKeyHeld);
        bool autoTrainPressed = KeyPressedOnce(AutoTrainKey, ref _autoTrainKeyHeld);
        if (_playerAgent is { } current)
        {
            if (autoTrainPressed)
            {
                if (_isFastForwarding)
                    StopAutoTrain();
                else if (_opponentsInArena > 0 && _playerTeam.ActiveAgents.Count > 0)
                    StartAutoTrain(current);
            }
            else if (switchPressed && !_isFastForwarding && CanSwitchAgent())
                SwitchAgent(current);
        }
        if (_hudDirty)
        {
            _hudDirty = false;
            RefreshHud();
        }
        if (_refillsAmmo)
            RefillAmmo();
    }

    public override void OnScoreHit(Agent affectedAgent, Agent affectorAgent, WeaponComponentData attackerWeapon, bool isBlocked, bool isSiegeEngineHit, in Blow blow, in AttackCollisionData collisionData, float damagedHp, float hitDistance, float shotDifficulty)
    {
        if (affectedAgent?.Character is not CharacterObject victimCharacter || affectorAgent?.Character is not CharacterObject attackerCharacter)
            return;
        CharacterObject? attacker = CharacterOf(affectorAgent);
        AddTroopXp(attacker, SubModule.Balance.ArenaTroopXpPerHit);
        if (CharacterOf(affectedAgent) is { IsHero: true } victim)
            SyncTrainingHitPoints(victim.HeroObject, affectedAgent.Health);
        if (attacker is { IsHero: true } && attackerWeapon != null)
            RollTrainingFocus(attacker.HeroObject, affectorAgent, attackerWeapon);
        GrantCombatXp(affectedAgent, affectorAgent, victimCharacter, attackerCharacter, attackerWeapon, blow, shotDifficulty);
    }

    public override void OnAgentRemoved(Agent affectedAgent, Agent affectorAgent, AgentState agentState, KillingBlow killingBlow)
    {
        _hudDirty = true;
        if (CharacterOf(affectedAgent) is { } defeated)
        {
            if (defeated == CharacterObject.PlayerCharacter)
            {
                MBInformationManager.AddQuickInformation(Texts.IShouldStopBeforeI, 0, CharacterObject.PlayerCharacter, null, "");
                return;
            }
            if (!_isFastForwarding)
                AnnounceDefeat(defeated);
            if (defeated.IsHero)
                SyncTrainingHitPoints(defeated.HeroObject, 0f);
            else
            {
                _roster.WoundTroop(defeated, 1, default(UniqueTroopDescriptor));
                // Losing a bout is experience too.
                AddTroopXp(defeated, SubModule.Balance.ArenaTroopXpPerDefeat);
            }
        }
        CharacterObject? killer = CharacterOf(affectorAgent);
        AddTroopXp(killer, SubModule.Balance.ArenaTroopXpPerKill);
        if (affectedAgent != null && affectedAgent.Team != _playerTeam)
            OnOpponentDefeated(CharacterOf(affectedAgent), affectorAgent, killer, killingBlow);
    }

    public override InquiryData OnEndMissionRequest(out bool canPlayerLeave)
    {
        canPlayerLeave = true;
        return new InquiryData(
            Texts.TrainWithTroops.ToString(),
            Texts.DoYouWantToEnd.ToString(),
            true, true,
            GameTexts.FindText("str_ok", null).ToString(),
            GameTexts.FindText("str_cancel", null).ToString(),
            EndTraining, null, "", 0f, null, null, null);
    }

    // Spawn order of the regular troops (random order inside a tier):
    //   WeakestFirst   lowest tier up
    //   FromMyRank     the player's rank tier upward, then the tiers below it highest first
    //   StrongestFirst the lord, the party's other heroes, then highest tier down
    //   Ladder         one man per tier from the lowest up, again and again
    //   Mixed          random
    //   GreenOnly      lowest tier up to Balance.ArenaGreenMaxTier, no heroes, no lord
    // All but StrongestFirst and GreenOnly: the other heroes of the lord's party after the troops, the lord last.
    // Own-party training (lord null): no heroes, the player and companions fight on the player's side.
    private static List<CharacterObject> BuildOpponentQueue(TroopRoster roster, Hero? lord, SpawnOrder order, int playerTier)
    {
        List<CharacterObject> troops = [];
        List<CharacterObject> heroes = [];
        CharacterObject? lordCharacter = null;
        int minTier = int.MaxValue;
        int maxTier = int.MinValue;
        List<TroopRosterElement> members = roster.GetTroopRoster();
        for (int i = 0; i < members.Count; i++)
        {
            CharacterObject character = members[i].Character;
            int healthy = members[i].Number - members[i].WoundedNumber;
            if (healthy <= 0)
                continue;
            if (character.IsHero)
            {
                if (lord == null)
                    continue;
                if (character.HeroObject == lord)
                    lordCharacter = character;
                else
                    heroes.Add(character);
            }
            else
            {
                for (int n = 0; n < healthy; n++)
                    troops.Add(character);
                minTier = Math.Min(minTier, character.Tier);
                maxTier = Math.Max(maxTier, character.Tier);
            }
        }
        Shuffle(troops);
        Shuffle(heroes);
        List<CharacterObject> queue = new(troops.Count + heroes.Count + 1);
        switch (order)
        {
            case SpawnOrder.FromMyRank:
                AddTiersUp(queue, troops, playerTier, maxTier);
                AddTiersDown(queue, troops, Math.Min(playerTier - 1, maxTier), minTier);
                break;
            case SpawnOrder.StrongestFirst:
                if (lordCharacter != null)
                    queue.Add(lordCharacter);
                queue.AddRange(heroes);
                AddTiersDown(queue, troops, maxTier, minTier);
                return queue;
            case SpawnOrder.Ladder:
                AddLadder(queue, troops, minTier, maxTier);
                break;
            case SpawnOrder.Mixed:
                queue.AddRange(troops);
                break;
            case SpawnOrder.GreenOnly:
                AddTiersUp(queue, troops, minTier, Math.Min(maxTier, SubModule.Balance.ArenaGreenMaxTier));
                return queue;
            default:
                AddTiersUp(queue, troops, minTier, maxTier);
                break;
        }
        queue.AddRange(heroes);
        if (lordCharacter != null)
            queue.Add(lordCharacter);
        return queue;
    }

    private static void AddTiersUp(List<CharacterObject> queue, List<CharacterObject> troops, int fromTier, int toTier)
    {
        for (int tier = fromTier; tier <= toTier; tier++)
            AddTier(queue, troops, tier);
    }

    private static void AddTiersDown(List<CharacterObject> queue, List<CharacterObject> troops, int fromTier, int toTier)
    {
        for (int tier = fromTier; tier >= toTier; tier--)
            AddTier(queue, troops, tier);
    }

    // One man of each tier from the lowest up, then again from the bottom until nobody is left; a tier that has run out is skipped.
    private static void AddLadder(List<CharacterObject> queue, List<CharacterObject> troops, int minTier, int maxTier)
    {
        bool[] taken = new bool[troops.Count];
        int left = troops.Count;
        while (left > 0)
        {
            for (int tier = minTier; tier <= maxTier; tier++)
            {
                for (int i = 0; i < troops.Count; i++)
                {
                    if (taken[i] || troops[i].Tier != tier)
                        continue;
                    taken[i] = true;
                    queue.Add(troops[i]);
                    left--;
                    break;
                }
            }
        }
    }

    private static void AddTier(List<CharacterObject> queue, List<CharacterObject> troops, int tier)
    {
        for (int i = 0; i < troops.Count; i++)
        {
            if (troops[i].Tier == tier)
                queue.Add(troops[i]);
        }
    }

    private static void Shuffle(List<CharacterObject> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = MBRandom.RandomInt(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    // Player side in the player's faction colours, opponents in white; both under the player's clan banner.
    private void InitializeMissionTeams()
    {
        Hero player = Hero.MainHero;
        Mission.Teams.Add(BattleSideEnum.Defender, player.MapFaction.Color, player.MapFaction.Color2, player.ClanBanner, true, false, true);
        Mission.Teams.Add(BattleSideEnum.Attacker, uint.MaxValue, uint.MaxValue, player.ClanBanner, true, false, true);
        Mission.PlayerTeam = Mission.Teams.Defender;
        Mission.Teams[0].SetIsEnemyOf(Mission.Teams[1], true);
        _playerTeam = Mission.PlayerTeam;
        _enemyTeam = Mission.Teams[1];
    }

    // Spawn frames look along their forward axis and stay upright.
    private static MatrixFrame Upright(MatrixFrame frame)
    {
        frame.rotation.OrthonormalizeAccordingToForwardAndKeepUpAsZAxis();
        return frame;
    }

    // Player and every unwounded hero of the main party start together at one random spawn point.
    private void SpawnPlayerSide()
    {
        MatrixFrame frame = _spawnFrames.GetRandomElement();
        _playerAgent = SpawnAgent(CharacterObject.PlayerCharacter, frame, _playerTeam);
        _agentCharacters.Add(_playerAgent, CharacterObject.PlayerCharacter);
        List<TroopRosterElement> members = MobileParty.MainParty.MemberRoster.GetTroopRoster();
        for (int i = 0; i < members.Count; i++)
        {
            CharacterObject member = members[i].Character;
            if (member.IsHero && !member.HeroObject.IsWounded && member.HeroObject != Hero.MainHero)
                _agentCharacters.Add(SpawnAgent(member, frame, _playerTeam), member);
        }
    }

    // Opponents in the arena = your side / ArenaWaveTeamDivisor + defeated / ArenaWaveKillsPerExtraEnemy + 1, taken in queue order while it lasts.
    // Counted with _opponentsInArena: a knocked-out fighter is still in his team's list while OnAgentRemoved runs.
    private void SpawnEnemies()
    {
        int teamDivisor = SubModule.Balance.ArenaWaveTeamDivisor;
        int killsPerExtraEnemy = SubModule.Balance.ArenaWaveKillsPerExtraEnemy;
        int limit = _playerTeam.ActiveAgents.Count / teamDivisor + _killCount / killsPerExtraEnemy;
        while (_nextOpponent < _opponents.Count && _opponentsInArena <= limit)
        {
            CharacterObject troop = _opponents[_nextOpponent++];
            Agent agent = SpawnAgent(troop, _spawnFrames.GetRandomElement(), _enemyTeam);
            agent.Defensiveness = 1f;
            _agentCharacters.Add(agent, troop);
            _opponentsInArena++;
        }
        if (IsArenaEmpty)
            MBInformationManager.AddQuickInformation(Texts.TheMenNeedTimeTo, 0, ToastCharacter, null, "");
    }

    private Agent SpawnAgent(CharacterObject character, MatrixFrame frame, Team team)
    {
        bool isPlayer = character == CharacterObject.PlayerCharacter;
        Vec2 direction = frame.rotation.f.AsVec2.Normalized();
        AgentBuildData data = new AgentBuildData(character)
            .BodyProperties(character.GetBodyPropertiesMax())
            .Team(team)
            .InitialPosition(in frame.origin)
            .InitialDirection(in direction)
            .NoHorses(false)
            .Equipment(CreateTrainingEquipment(character.FirstBattleEquipment, isPlayer))
            .TroopOrigin(new SimpleAgentOrigin(character, -1, null, default(UniqueTroopDescriptor)));
        Agent agent = Mission.SpawnAgent(data, false);
        agent.FadeIn();
        if (isPlayer)
            agent.Controller = AgentControllerType.Player;
        if (agent.IsAIControlled)
            agent.SetWatchState(Agent.WatchState.Alarmed);
        agent.Health = character.HitPoints;
        agent.BaseHealthLimit = character.MaxHitPoints();
        agent.HealthLimit = character.MaxHitPoints();
        if (agent.MountAgent != null)
            agent.MountAgent.Health = UnkillableMountHealth;
        return agent;
    }

    // Battle kit (armour kept) with the discipline's training weapons; the player gets the full set, everyone else a random variant.
    private Equipment CreateTrainingEquipment(Equipment source, bool fullSet)
    {
        Equipment equipment = new();
        equipment.FillFrom(source, true);
        TrainingKits.Apply(equipment, fullSet && _playerKit != null ? _playerKit : TrainingKits.Random(_kits));
        if (_trainingType != TrainingType.Cavalry)
            equipment[EquipmentIndex.Horse] = TrainingKits.Element(null);
        else if (_horseReady)
        {
            equipment[EquipmentIndex.Horse] = TrainingKits.Element(TrainingHorse);
            equipment[EquipmentIndex.HorseHarness] = TrainingKits.Element(TrainingSaddle);
        }
        // Cavalry without the training horse: own horse and harness stay.
        return equipment;
    }

    // U works with another fighter on your side, or with any one left once yours is knocked out.
    private bool CanSwitchAgent()
    {
        int allies = _playerTeam.ActiveAgents.Count;
        return allies > 1 || (allies > 0 && _playerAgent?.IsActive() != true);
    }

    // U: control passes to the next fighter of the player's side.
    private Agent SwitchAgent(Agent current)
    {
        int count = _playerTeam.ActiveAgents.Count;
        int index = 0;
        for (int i = 0; i < count; i++)
        {
            if (_playerTeam.ActiveAgents[i] == current)
                index = i;
        }
        Agent next = _playerTeam.ActiveAgents[(index + 1) % count];
        current.Controller = AgentControllerType.AI;
        current.SetWatchState(Agent.WatchState.Alarmed);
        next.Controller = AgentControllerType.Player;
        Mission.MainAgent = next;
        _playerAgent = next;
        _hudDirty = true;
        TextObject message = new(Texts.Ids.PlayingAs);
        message.SetTextVariable("CHARACTER", next.Character.GetName());
        InformationManager.DisplayMessage(new InformationMessage(message.ToString()));
        return next;
    }

    // H: the AI takes over your fighter and the mission fast-forwards.
    private void StartAutoTrain(Agent current)
    {
        if (current.IsActive())
        {
            current.Controller = AgentControllerType.AI;
            current.SetWatchState(Agent.WatchState.Alarmed);
        }
        SetFastForward(true);
    }

    // H again, nobody left to fight or your whole side down: fast-forward ends and you control your fighter again (another one of your side if he is down).
    private void StopAutoTrain()
    {
        SetFastForward(false);
        Agent? next = _playerAgent;
        if (next == null || !next.IsActive())
            next = _playerTeam.ActiveAgents.Count > 0 ? _playerTeam.ActiveAgents.GetRandomElement() : null;
        if (next == null)
            return;
        next.Controller = AgentControllerType.Player;
        Mission.MainAgent = next;
        _playerAgent = next;
    }

    private void SetFastForward(bool on)
    {
        _isFastForwarding = on;
        Mission.SetFastForwardingFromUI(on);
        _hudDirty = true;
    }

    private bool IsArenaEmpty => _opponentsInArena == 0 && _nextOpponent >= _opponents.Count;

    // Counts a press once even when the mission ticks several times in one frame (fast-forward).
    private static bool KeyPressedOnce(InputKey key, ref bool held)
    {
        bool down = Input.IsKeyDown(key);
        bool pressed = down && !held;
        held = down;
        return pressed;
    }

    // Ranged disciplines never run dry: arrow, bolt and javelin stacks are topped up every frame.
    private void RefillAmmo()
    {
        for (int i = 0; i < Mission.Agents.Count; i++)
        {
            Agent agent = Mission.Agents[i];
            if (!agent.IsHuman)
                continue;
            for (EquipmentIndex slot = EquipmentIndex.WeaponItemBeginSlot; slot < EquipmentIndex.NumAllWeaponSlots; slot++)
            {
                MissionWeapon weapon = agent.Equipment[slot];
                if (!weapon.IsEmpty && IsRefilledAmmo(weapon.Item.PrimaryWeapon.WeaponClass))
                    agent.SetWeaponAmountInSlot(slot, weapon.ModifiedMaxAmount, true);
            }
        }
    }

    private static bool IsRefilledAmmo(WeaponClass weaponClass) => weaponClass is WeaponClass.Javelin or WeaponClass.Bolt or WeaponClass.Arrow;

    // Weapon skill on 1 roll in ArenaFocusRollMax (bows: ArenaFocusBowWins), else Riding (mounted) / Athletics on 1 in
    // ArenaFocusAthleticsRollMax — that one announced only for the player's clan.
    private static void RollTrainingFocus(Hero hero, Agent attackerAgent, WeaponComponentData weapon)
    {
        int roll = MBRandom.RandomInt(SubModule.Balance.ArenaFocusRollMax);
        if (roll == 0 || (weapon.WeaponClass == WeaponClass.Bow && roll < SubModule.Balance.ArenaFocusBowWins))
        {
            if (weapon.RelevantSkill != null)
                GrantTrainingFocus(hero, weapon.RelevantSkill, true);
        }
        else if (MBRandom.RandomInt(SubModule.Balance.ArenaFocusAthleticsRollMax) == 0)
            GrantTrainingFocus(hero, attackerAgent.HasMount ? DefaultSkills.Riding : DefaultSkills.Athletics, hero.Clan == Clan.PlayerClan);
    }

    private static void GrantTrainingFocus(Hero hero, SkillObject skill, bool notify) =>
        EnlistmentBehavior.GrantFocusOrAttribute(hero, skill,
            new TextObject(Texts.Ids.TrainingFocusPointGained),
            new TextObject(Texts.Ids.TrainingAttributePointGained),
            notify);

    // Vanilla combat skill XP as in a field battle; damage capped at the victim's max HP, doubled by the player's Trainer perk.
    // Vanilla gives that skill XP to hero attackers only and nothing on a team hit (DefaultSkillLevelingManager.OnCombatHit), so only those hits by the player's clan are named.
    private static void GrantCombatXp(Agent victimAgent, Agent attackerAgent, CharacterObject victim, CharacterObject attacker, WeaponComponentData? attackerWeapon, in Blow blow, float shotDifficulty)
    {
        if (victimAgent.Origin == null || attackerAgent.Origin == null)
            return;
        float damage = Math.Min(blow.InflictedDamage, victimAgent.HealthLimit);
        bool trainer = Hero.MainHero.GetPerkValue(DefaultPerks.OneHanded.Trainer);
        float xpDamage = trainer ? SubModule.Balance.PerkTrainerDamageFactor * damage : damage;
        bool mounted = attackerAgent.MountAgent != null;
        bool teamHit = attackerAgent.Team == victimAgent.Team;
        SkillLevelingManager.OnCombatHit(attacker, victim, null, null, blow.MovementSpeedDamageModifier, shotDifficulty, attackerWeapon, HitpointRatioFactor * (damage / victimAgent.HealthLimit), CombatXpModel.MissionTypeEnum.Battle, mounted, teamHit, false, xpDamage, victimAgent.Health < 1f, false, mounted && blow.AttackType == AgentAttackType.Collision, false);
        if (trainer && damage > 0f && !teamHit && attacker.IsHero && attacker.HeroObject.Clan == Clan.PlayerClan)
            PerkMessages.AddSkillXpHit(Hero.MainHero, DefaultPerks.OneHanded.Trainer);
    }

    // Per opponent beaten (any fighter of your side, auto-train too): service XP (ArenaXpPerKill + ArenaXpPerKillStep × opponents beaten before) × XpTierFactor,
    // at most ArenaMaxServiceXp per session; lord reputation +1, at most ArenaMaxLordReputation. A kill by the fighter you control earns gold (auto-train too).
    // Own-party training: none of these, only the tallies. The arena refills next tick.
    private void OnOpponentDefeated(CharacterObject? defeated, Agent? killerAgent, CharacterObject? killer, in KillingBlow killingBlow)
    {
        if (defeated != null)
            _opponentsInArena--;
        if (killer?.HeroObject?.GetPerkValue(DefaultPerks.Throwing.SlingingCompetitions) == true && IsThrowingWeapon(killingBlow.WeaponClass))
        {
            Clan.PlayerClan.AddRenown(SubModule.Balance.PerkSlingingCompetitionsRenown, true);
            PerkMessages.ShowRenown(killer.HeroObject, DefaultPerks.Throwing.SlingingCompetitions, SubModule.Balance.PerkSlingingCompetitionsRenown);
        }
        if (_lord != null)
            AddServiceRewards(_lord, defeated);
        _killCount++;
        if (killerAgent != null && killerAgent == _playerAgent && defeated != null)
        {
            if (_lord != null)
                AddTrainingGold(defeated);
            _ownKills++;
        }
        if (_killCount % SubModule.Balance.ArenaKillBonusInterval == 0)
            AnnounceKillCount();
        _spawnPending = true;
    }

    private void AddServiceRewards(Hero lord, CharacterObject? defeated)
    {
        int baseXp = SubModule.Balance.ArenaXpPerKill + SubModule.Balance.ArenaXpPerKillStep * _killCount;
        int xp = Math.Min((int)Math.Round(baseXp * XpTierFactor(lord, defeated)), SubModule.Balance.ArenaMaxServiceXp - _serviceXp);
        if (xp > 0)
        {
            EnlistmentBehavior.AddServiceXp(xp, SaSApiHooks.XpArena, defeated);
            _serviceXp += xp;
        }
        if (_lordReputation < SubModule.Balance.ArenaMaxLordReputation)
        {
            EnlistmentBehavior.ChangeLordReputation(lord, 1);
            _lordReputation++;
        }
    }

    // Service XP weight of a beaten opponent: max(tier, 1) / ArenaXpReferenceTier; the party's heroes count as ArenaXpHeroTier, the lord as ArenaXpLordTier.
    private static float XpTierFactor(Hero lord, CharacterObject? defeated)
    {
        if (defeated == null)
            return 1f;
        int tier = !defeated.IsHero ? Math.Max(defeated.Tier, 1) : defeated.HeroObject == lord ? SubModule.Balance.ArenaXpLordTier : SubModule.Balance.ArenaXpHeroTier;
        return (float)tier / Math.Max(SubModule.Balance.ArenaXpReferenceTier, 1);
    }

    private static bool IsThrowingWeapon(int weaponClass) => (WeaponClass)weaponClass is WeaponClass.ThrowingAxe or WeaponClass.ThrowingKnife or WeaponClass.Javelin;

    // max(tier, 1) × KillGoldPerTier × ArenaGoldGrowth ^ (the player's earlier paid kills); paid in EndTraining.
    private void AddTrainingGold(CharacterObject defeated)
    {
        int gold = (int)(Math.Max(defeated.Tier, 1) * SubModule.Balance.KillGoldPerTier * Math.Pow(SubModule.Balance.ArenaGoldGrowth, _ownKills));
        _trainingGold += gold;
        TextObject text = new(Texts.Ids.DenarsForThisBoutBouts);
        text.SetTextVariable("GOLD", gold);
        text.SetTextVariable("KILLS", _ownKills + 1);
        text.SetTextVariable("TOTAL", _trainingGold);
        InformationManager.DisplayMessage(new InformationMessage(text.ToString(), Colors.Yellow));
    }

    private void AnnounceKillCount()
    {
        TextObject message = new(Texts.Ids.ArenaOpponentsDefeated);
        message.SetTextVariable("KILLS", _killCount.ToString());
        MBInformationManager.AddQuickInformation(message, KillBonusToastExtraMs, ToastCharacter, null, "");
    }

    // Speaker of the session toasts: the lord, or the player in own-party training.
    private CharacterObject ToastCharacter => _lord?.CharacterObject ?? CharacterObject.PlayerCharacter;

    // Lowest HP training may leave a hero at (the menu also needs the player at or above it to start).
    internal static int HealthFloor(Hero hero) => (int)Math.Ceiling(hero.MaxHitPoints * SubModule.Balance.ArenaMinHealthRatio);

    // Campaign HP follows the fighter's health, never below HealthFloor (and never raised for one who started below it).
    private static void SyncTrainingHitPoints(Hero hero, float agentHealth) =>
        hero.HitPoints = Math.Max((int)agentHealth, Math.Min(HealthFloor(hero), hero.HitPoints));

    // The only way out (OnEndMissionRequest): training gold is paid by the lord's clan, nothing if it cannot pay all.
    private void EndTraining()
    {
        if (_trainingGold > 0 && _lord != null)
            EnlistmentBehavior.TryPay(EnlistmentBehavior.LordPayer, _trainingGold);
        _trainingGold = 0;
        Mission.EndMission();
    }

    // Crowd cheer and a random yield line from the knocked-out fighter.
    private static void AnnounceDefeat(CharacterObject defeated)
    {
        SoundEvent.PlaySound2D(SoundEvent.GetEventIdFromString(CheerSound));
        MBInformationManager.AddQuickInformation(DefeatedLines[MBRandom.RandomInt(DefeatedLines.Length)], 0, defeated, null, "");
    }

    // Roster XP for a sparring troop of the opponents' party (lord's party: the player and companions are not in it; own party: heroes skipped).
    private void AddTroopXp(CharacterObject? troop, int xp)
    {
        if (troop == null || (_lord == null && troop.IsHero))
            return;
        int index = _roster.FindIndexOfTroop(troop);
        if (index != -1)
            _roster.SetElementXp(index, _roster.GetElementXp(index) + xp);
    }

    private void RefreshHud() =>
        _hud?.Vm.Refresh(_killCount, _ownKills, _opponents.Count - _nextOpponent + _opponentsInArena, _trainingGold, _serviceXp, _lordReputation, _isFastForwarding, CanSwitchAgent());

    // Character this controller spawned the agent as; null for unknown or missing agents.
    private CharacterObject? CharacterOf(Agent? agent) =>
        agent != null && _agentCharacters.TryGetValue(agent, out CharacterObject? character) ? character : null;
}