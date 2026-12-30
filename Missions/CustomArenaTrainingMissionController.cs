using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using ServeAsSoldier.Core;
using ServeAsSoldier.Events;
using ServeAsSoldier.UI;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.AgentOrigins;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.ComponentInterfaces;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade;
using TaleWorlds.ObjectSystem;

namespace ServeAsSoldier.Missions;

// SaS-FEATURE: Recruit-training arena mission (TrainTroopsEvent): the player controls the lord's recruits one at a time (first one in at mission start) against his party's healthy regulars, each sent in once, until Balance.ArenaTrainingGoal — troop XP and wounds, Leadership XP; Peasant Leader: more progress per hit / kill; training kits via Missions\TrainingKits (RBM Combat → SaS training bows first; a kit with an item not loaded → the other list's variant, none → own weapons); on-screen panel UI\SaSRecruitTrainingHudVM | gate: IsEnlisted
internal class CustomArenaTrainingMissionController : MissionLogic
{
    private const string SpawnPointTag = "sp_arena";
    // Same hit-point ratio as SoldierMission.
    private const float HitpointRatioFactor = 0.5f;

    private const string WoodenSword = "wooden_sword_t1";
    private const string WoodenGreatsword = "wooden_2hsword_t1";
    private const string PracticeSpear = "practice_spear_t1";
    private const string PeasantMaul = "peasant_maul_t1_2";
    private const string KiteShield = "bound_horsemans_kite_shield";
    private const string TrainingBow = "training_bow";
    private const string TrainingLongbow = "training_longbow";
    private const string BluntArrows = "blunt_arrows";
    private const string BluntJavelin = "western_javelin_1_t2_blunt";
    // SaS_Training_Equipment.xml items: first choice when RBM Combat is loaded, else the fallback for a missing vanilla item (overhauls).
    private const string RbmTrainingBow = "sas_training_bow";
    private const string RbmTrainingArrows = "sas_training_arrows";

    // Weapon slots 0–3 per kit, null = empty slot; every fighter gets a random one. RbmKits[i] is the same variant as VanillaKits[i]: a variant with an item not loaded takes the other list's (TrainingKits), neither = own weapons.
    private static readonly string?[][] VanillaKits =
    [
        [WoodenSword, null, null, KiteShield],
        [null, WoodenGreatsword, null, null],
        [null, null, PracticeSpear, null],
        [TrainingBow, BluntArrows, WoodenSword, null],
        [TrainingLongbow, BluntArrows, WoodenSword, null],
        [BluntJavelin, BluntJavelin, WoodenSword, null],
        [null, null, PeasantMaul, null],
        [null, null, PracticeSpear, KiteShield],
    ];
    
    private static readonly string?[][] RbmKits =
    [
        [WoodenSword, null, null, KiteShield],
        [null, WoodenGreatsword, null, null],
        [null, null, PracticeSpear, null],
        [RbmTrainingBow, RbmTrainingArrows, WoodenSword, null],
        [RbmTrainingBow, RbmTrainingArrows, WoodenSword, null],
        [BluntJavelin, BluntJavelin, WoodenSword, null],
        [null, null, PeasantMaul, null],
        [null, null, PracticeSpear, KiteShield],
    ];

    private static readonly TextObject TrainingCompletedText = Texts.TrainingCompleted;

    private readonly CharacterObject _recruit;
    private readonly TroopRoster _lordRoster;
    // Healthy regular troops of the lord's party not yet sent in (parallel lists); the recruits' share is kept out.
    private readonly List<CharacterObject> _opponents = [];
    private readonly List<int> _opponentsHealthy = [];
    // Loaded kit variants (TrainingKits); empty = own weapons.
    private readonly string?[][] _kits;
    private readonly Dictionary<Agent, CharacterObject> _agentCharacters = new();
    private List<MatrixFrame> _spawnFrames = [];
    private Team _playerTeam = null!;
    private Team _enemyTeam = null!;
    private TrainingHudLayer<SaSRecruitTrainingHudVM>? _hud;
    // HUD refreshed on the next tick (team counts are final by then).
    private bool _hudDirty;
    private bool _recruitPending;
    private bool _opponentPending;
    private int _opponentsDefeated;
    private int _progress;
    // Recruits not yet sent in; -1 once the last one is knocked out.
    private int _recruitsLeft = SubModule.Balance.ArenaTrainingRecruits;

    internal CustomArenaTrainingMissionController(Hero lord, TroopRoster lordRoster)
    {
        _recruit = lord.Culture.BasicTroop;
        _lordRoster = lordRoster;
        List<string> missing = [];
        _kits = Harmony.HasAnyPatches(CustomArenaBattleMissionController.RbmCombatHarmonyId)
            ? TrainingKits.ReadyVariants(missing, RbmKits, VanillaKits)
            : TrainingKits.ReadyVariants(missing, VanillaKits, RbmKits);
        TrainingKits.WarnMissing(missing, "Recruit training");
        List<TroopRosterElement> members = lordRoster.GetTroopRoster();
        for (int i = 0; i < members.Count; i++)
        {
            CharacterObject troop = members[i].Character;
            int healthy = members[i].Number - members[i].WoundedNumber - (troop == _recruit ? _recruitsLeft : 0);
            if (!troop.IsHero && healthy > 0)
            {
                _opponents.Add(troop);
                _opponentsHealthy.Add(healthy);
            }
        }
    }

    private bool IsTrainingDone => _progress >= SubModule.Balance.ArenaTrainingGoal;

    private bool AllRecruitsDown => _recruitsLeft < 0;

    public override void AfterStart()
    {
        Mission.SetMissionMode(MissionMode.Battle, true);
        InitializeMissionTeams();
        _spawnFrames = Mission.Scene.FindEntitiesWithTag(SpawnPointTag).Select(entity => Upright(entity.GetGlobalFrame())).ToList();
        SpawnRecruit();
        SpawnOpponent();
        ShowIntro();
        _hud = TrainingHudLayer<SaSRecruitTrainingHudVM>.Open(SaSRecruitTrainingHudVM.MovieName, new SaSRecruitTrainingHudVM(_recruit.Name));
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
        // Spawned here, not in OnAgentRemoved: by now the knocked-out fighter has left the team lists and stopped being the main agent.
        if (_recruitPending)
        {
            _recruitPending = false;
            SpawnRecruit();
        }
        if (_opponentPending)
        {
            _opponentPending = false;
            SpawnOpponent();
        }
        if (_hudDirty)
        {
            _hudDirty = false;
            RefreshHud();
        }
    }

    public override void OnScoreHit(Agent affectedAgent, Agent affectorAgent, WeaponComponentData attackerWeapon, bool isBlocked, bool isSiegeEngineHit, in Blow blow, in AttackCollisionData collisionData, float damagedHp, float hitDistance, float shotDifficulty)
    {
        if (affectedAgent?.Character is not CharacterObject victim || affectorAgent?.Character is not CharacterObject attacker)
            return;
        AddLordTroopXp(CharacterOf(affectorAgent), SubModule.Balance.ArenaTroopXpPerHit);
        if (affectorAgent.Team == _playerTeam)
            AddTrainingProgress(PeasantLeaderProgress(SubModule.Balance.ArenaTrainingProgressPerHit), SubModule.Balance.ArenaTrainingHitLeadershipXp + Hero.MainHero.GetSkillValue(DefaultSkills.Leadership));
        GrantCombatXp(affectedAgent, affectorAgent, victim, attacker, attackerWeapon, blow, shotDifficulty);
    }

    public override void OnAgentRemoved(Agent affectedAgent, Agent affectorAgent, AgentState agentState, KillingBlow killingBlow)
    {
        if (CharacterOf(affectedAgent) is not { } defeated)
            return;
        _hudDirty = true;
        WoundLordTroop(defeated);
        if (affectedAgent.Team == _enemyTeam)
            _opponentsDefeated++;
        if (affectorAgent?.Team == _playerTeam)
            AddTrainingProgress(PeasantLeaderProgress(SubModule.Balance.ArenaTrainingProgressPerKill), SubModule.Balance.ArenaTrainingKillLeadershipXp + SubModule.Balance.ArenaTrainingKillLeadershipSkillFactor * Hero.MainHero.GetSkillValue(DefaultSkills.Leadership));
        AddLordTroopXp(CharacterOf(affectorAgent), SubModule.Balance.ArenaTroopXpPerKill);
        if (IsTrainingDone)
            return;
        if (affectedAgent.Team == _playerTeam)
            _recruitPending = true;
        else
            _opponentPending = true;
    }

    public override InquiryData OnEndMissionRequest(out bool canPlayerLeave)
    {
        canPlayerLeave = true;
        TextObject question = IsTrainingDone || AllRecruitsDown
            ? Texts.LeaveArena
            : Texts.LeavingBeforeTrainingIsComplete;
        return new InquiryData(
            Texts.TrainRecruitsMission.ToString(),
            question.ToString(),
            true, true,
            GameTexts.FindText("str_ok", null).ToString(),
            GameTexts.FindText("str_cancel", null).ToString(),
            LeaveArena, null, "", 0f, null, null, null);
    }

    // TrainTroopsEvent reads the result on the next campaign tick.
    private void LeaveArena()
    {
        TrainTroopsEvent.ReportTrainingResult(IsTrainingDone);
        Mission.EndMission();
    }

    // The objective is shown on the HUD panel.
    private static void ShowIntro() =>
        MBInformationManager.AddQuickInformation(Texts.IMHereToTeach, 0, CharacterObject.PlayerCharacter, null, "");

    // Recruits in the player's faction colours, opponents in white; both under the player's clan banner.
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

    // One recruit at a time, ArenaTrainingRecruits in total.
    private void SpawnRecruit()
    {
        if (_recruitsLeft <= 0)
        {
            _recruitsLeft--;
            return;
        }
        _agentCharacters.Add(SpawnAgent(_recruit, _playerTeam), _recruit);
        _recruitsLeft--;
    }

    private void SpawnOpponent()
    {
        if (_opponents.Count == 0)
            return;
        int index = MBRandom.RandomInt(_opponents.Count);
        CharacterObject troop = _opponents[index];
        if (--_opponentsHealthy[index] == 0)
        {
            _opponents.RemoveAt(index);
            _opponentsHealthy.RemoveAt(index);
        }
        _agentCharacters.Add(SpawnAgent(troop, _enemyTeam), troop);
    }

    // Battle kit (armour kept) with a random training-weapon kit, on foot; the player's side is player-controlled.
    private Agent SpawnAgent(CharacterObject character, Team team)
    {
        MatrixFrame frame = _spawnFrames.GetRandomElement();
        Vec2 direction = frame.rotation.f.AsVec2.Normalized();
        AgentBuildData data = new AgentBuildData(character)
            .BodyProperties(character.GetBodyPropertiesMax())
            .Team(team)
            .InitialPosition(in frame.origin)
            .InitialDirection(in direction)
            .NoHorses(true)
            .Equipment(CreateTrainingEquipment(character.FirstBattleEquipment))
            .TroopOrigin(new SimpleAgentOrigin(character, -1, null, default(UniqueTroopDescriptor)));
        Agent agent = Mission.SpawnAgent(data, false);
        agent.FadeIn();
        if (team == _playerTeam)
        {
            // The camera follows the main agent; without one it sits at the scene origin.
            agent.Controller = AgentControllerType.Player;
            Mission.MainAgent = agent;
        }
        if (agent.IsAIControlled)
            agent.SetWatchState(Agent.WatchState.Alarmed);
        agent.Health = character.HitPoints;
        agent.BaseHealthLimit = character.MaxHitPoints();
        agent.HealthLimit = character.MaxHitPoints();
        agent.Defensiveness = 1f;
        return agent;
    }

    private Equipment CreateTrainingEquipment(Equipment source)
    {
        Equipment equipment = new();
        equipment.FillFrom(source, true);
        TrainingKits.Apply(equipment, TrainingKits.Random(_kits));
        return equipment;
    }

    // Player's recruit scored: training progress and Leadership XP for the player; completion is announced once.
    private void AddTrainingProgress(int progress, int leadershipXp)
    {
        bool wasDone = IsTrainingDone;
        _progress += progress;
        _hudDirty = true;
        Hero.MainHero.AddSkillXp(DefaultSkills.Leadership, leadershipXp);
        if (!wasDone && IsTrainingDone)
            MBInformationManager.AddQuickInformation(TrainingCompletedText, 0, null, null, "");
    }

    // The player's Peasant Leader: progress × Balance.PerkPeasantLeaderTrainingProgressFactor; the bonus is added up in one chat line at mission end.
    private static int PeasantLeaderProgress(int progress)
    {
        if (!Hero.MainHero.GetPerkValue(DefaultPerks.Crossbow.PeasantLeader))
            return progress;
        int bonus = (int)Math.Round(progress * (SubModule.Balance.PerkPeasantLeaderTrainingProgressFactor - 1f));
        PerkMessages.AddTrainingProgress(DefaultPerks.Crossbow.PeasantLeader, bonus);
        return progress + bonus;
    }

    // Recruits still to fight, the one in the arena included.
    private void RefreshHud() =>
        _hud?.Vm.Refresh(Math.Min(_progress, SubModule.Balance.ArenaTrainingGoal), SubModule.Balance.ArenaTrainingGoal, Math.Max(_recruitsLeft, 0) + _playerTeam.ActiveAgents.Count, _opponentsDefeated, IsTrainingDone, AllRecruitsDown);

    // Vanilla combat skill XP as in a field battle; damage capped at the victim's max HP.
    private static void GrantCombatXp(Agent victimAgent, Agent attackerAgent, CharacterObject victim, CharacterObject attacker, WeaponComponentData? attackerWeapon, in Blow blow, float shotDifficulty)
    {
        if (victimAgent.Origin == null || attackerAgent.Origin == null)
            return;
        float damage = Math.Min(blow.InflictedDamage, victimAgent.HealthLimit);
        bool mounted = attackerAgent.MountAgent != null;
        SkillLevelingManager.OnCombatHit(attacker, victim, null, null, blow.MovementSpeedDamageModifier, shotDifficulty, attackerWeapon, HitpointRatioFactor * (damage / victimAgent.HealthLimit), CombatXpModel.MissionTypeEnum.Battle, mounted, attackerAgent.Team == victimAgent.Team, false, damage, victimAgent.Health < 1f, false, mounted && blow.AttackType == AgentAttackType.Collision, false);
    }

    // Skips troops the lord's party does not have (the recruit type may be missing).
    private void WoundLordTroop(CharacterObject troop)
    {
        if (_lordRoster.FindIndexOfTroop(troop) != -1)
            _lordRoster.WoundTroop(troop, 1, default(UniqueTroopDescriptor));
    }

    private void AddLordTroopXp(CharacterObject? troop, int xp)
    {
        if (troop == null)
            return;
        int index = _lordRoster.FindIndexOfTroop(troop);
        if (index != -1)
            _lordRoster.SetElementXp(index, _lordRoster.GetElementXp(index) + xp);
    }

    // Character this controller spawned the agent as; null for unknown or missing agents.
    private CharacterObject? CharacterOf(Agent? agent) =>
        agent != null && _agentCharacters.TryGetValue(agent, out CharacterObject? character) ? character : null;
}