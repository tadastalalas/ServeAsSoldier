using System;
using SandBox.Missions.MissionLogics;
using ServeAsSoldier.Compat;
using ServeAsSoldier.Core;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.ComponentInterfaces;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;
using TaleWorlds.MountAndBlade;

namespace ServeAsSoldier.Missions;

// SaS-FEATURE: Service XP for player-clan heroes' hits and kills on enemies, kill renown, SaS effects of 14 perks (renown, doubled skill XP incl. Donkey's Swiftness moving target and Perfect Technique long throw, Head Hunter bounty from the lord's clan, Long Reach kill renown, Corps-a-corps melee-on-foot service XP; each named in a chat line via PerkMessages, hit effects added up at mission end), kill pay for the player's own kills / knockouts in the lord's battles; counts the kills that earn lord / kingdom reputation in the lord's battles (the player's own; his companions' and troops' apart) and whether the player took the field; flags the player's knockout in a random-event fight; skill gains shown on the battle results panel in event fights without vanilla BattleAgentLogic (alley fights); every gain also noted in Core\BattleGains for the battle results window; clears EnlistmentState.DisableProps / XpDisabled when any mission ends | gate: IsEnlisted
internal class SoldierMission : MissionBehavior
{
    // OnCombatHit's hitPointRatio (vanilla ignores it).
    private const float HitpointRatioFactor = 0.5f;

    public override MissionBehaviorType BehaviorType => MissionBehaviorType.Other;

    // Enlisted lord while service XP is on. Campaign check: EnlistmentState is static and outlives the campaign (custom battles).
    private static Hero? ServiceXpLord => Campaign.Current != null && !EnlistmentState.XpDisabled ? EnlistRules.Lord : null;
    
    // Set only in SaS event fights whose mission has no vanilla BattleAgentLogic (alley fights): that logic is what reports skill gains to the battle results panel.
    private BattleObserverMissionLogic? _skillGainObserver;

    // Corps-a-corps bonus below 1 XP, kept for the next hit / kill of this mission.
    private float _corpsACorpsXpCarry;

    public override void AfterStart()
    {
        if (Campaign.Current == null || !EnlistRules.IsEventRunning || Mission.GetMissionBehavior<BattleAgentLogic>() != null)
            return;
        _skillGainObserver = Mission.GetMissionBehavior<BattleObserverMissionLogic>();
        if (_skillGainObserver != null)
            CampaignEvents.HeroGainedSkill.AddNonSerializedListener(this, OnHeroGainedSkill);
    }

    public override void OnRemoveBehavior()
    {
        base.OnRemoveBehavior();
        // Per-mission flags of an SaS mission start end with its mission. The map tick also clears them, but no tick runs while the camp is paused:
        // DisableProps left on made the next town mission (tavern) skip MissionAgentHandler.GetAllProps and crash in MissionLocationLogic.GetSpawnFrameOfPassage;
        // XpDisabled left on cost the service XP of the next fight.
        EnlistmentState.DisableProps = false;
        EnlistmentState.XpDisabled = false;
        if (_skillGainObserver != null && Campaign.Current != null)
            CampaignEvents.HeroGainedSkill.ClearListeners(this);
        _skillGainObserver = null;
    }

    // Mission.EndMissionInternal, while the agents still exist; OnRemoveBehavior follows later from MissionState.OnFinalize (Mission.OnMissionStateFinalize).
    protected override void OnEndMission()
    {
        base.OnEndMission();
        PerkMessages.Flush();
    }

    // Reported for the hero's own agent (its side and party), as vanilla BattleAgentLogic.EnemyHitReward does.
    private void OnHeroGainedSkill(Hero hero, SkillObject skill, int change, bool shouldNotify)
    {
        if (change <= 0 || hero == null || skill == null || _skillGainObserver?.BattleObserver is not { } observer || Mission?.Agents is not { } agents)
            return;
        CharacterObject character = hero.CharacterObject;
        for (int i = 0; i < agents.Count; i++)
        {
            Agent agent = agents[i];
            if (agent.Character != character || agent.Team == null || agent.Origin?.BattleCombatant is not PartyBase party)
                continue;
            observer.HeroSkillIncreased(agent.Team.Side, party, character, skill);
            return;
        }
    }

    public override void OnScoreHit(Agent affectedAgent, Agent affectorAgent, WeaponComponentData attackerWeapon, bool isBlocked, bool isSiegeEngineHit, in Blow blow, in AttackCollisionData collisionData, float damagedHp, float hitDistance, float shotDifficulty)
    {
        if (ServiceXpLord is null || affectedAgent?.Character is not CharacterObject victim
            || affectorAgent?.Character is not CharacterObject attacker || !IsPlayerClanHeroVsEnemy(attacker, affectedAgent, affectorAgent))
            return;
        float damage = Math.Min(blow.InflictedDamage, affectedAgent.HealthLimit);
        if (attackerWeapon != null)
        {
            if (DoubleSkillXpPerk(attacker.HeroObject, affectorAgent, affectedAgent, attackerWeapon, blow, hitDistance) is { } skillXpPerk)
            {
                GrantExtraSkillXp(affectedAgent, affectorAgent, victim, attacker, attackerWeapon, blow, damage, shotDifficulty);
                PerkMessages.AddSkillXpHit(attacker.HeroObject, skillXpPerk);
            }
            GrantHitPerkRenown(attacker.HeroObject, affectorAgent, attackerWeapon, blow);
        }
        int hitXp = (int)(VictimXp(victim) * damage / affectedAgent.HealthLimit);
        bool meleeHit = attackerWeapon != null && IsMeleeSkill(attackerWeapon.RelevantSkill);
        AddBattleServiceXp(hitXp + CorpsACorpsXp(attacker.HeroObject, affectorAgent, meleeHit, hitXp), SaSApiHooks.XpBattleHit, victim);
    }

    public override void OnAgentRemoved(Agent affectedAgent, Agent affectorAgent, AgentState agentState, KillingBlow killingBlow)
    {
        // Player himself knocked out in an event fight (not a recruit he controls): health set once the event is over (EnlistmentBehavior.ApplyEventKnockoutHealth).
        if (agentState == AgentState.Unconscious && affectedAgent is { IsMainAgent: true } && affectedAgent.Character == CharacterObject.PlayerCharacter && Campaign.Current != null && EnlistRules.IsEventRunning)
            EnlistmentState.EventKnockedOut = true;
        CountReputationKill(affectedAgent, affectorAgent, agentState);
        if (ServiceXpLord is null || affectedAgent?.Character is not CharacterObject victim
            || affectorAgent?.Character is not CharacterObject attacker || !IsPlayerClanHeroVsEnemy(attacker, affectedAgent, affectorAgent))
            return;
        GrantKillPerkRewards(attacker.HeroObject, affectorAgent, victim, killingBlow);
        // Kill pay: the player's own kill / knockout in the lord's battle (EnlistmentBehavior.Wages.cs).
        if (affectorAgent.IsMainAgent && (agentState is AgentState.Killed or AgentState.Unconscious) && EnlistRules.IsInLordBattle)
            BattleGains.AddKillPay(victim, EnlistmentBehavior.AddKillPay(victim));
        // Whole steps only: victims with LevelXp below MissionKillRenownDivisor give no renown; the player's Long Reach raises it.
        Balance b = SubModule.Balance;
        float killRenown = (LevelXp(victim) / b.MissionKillRenownDivisor) * b.MissionKillRenownPerStep;
        BattleGains.AddKillRenown(killRenown);
        if (Hero.MainHero.GetPerkValue(DefaultPerks.Throwing.LongReach))
        {
            float longReach = killRenown * (b.PerkLongReachKillRenownFactor - 1f);
            PerkMessages.AddRenown(Hero.MainHero, DefaultPerks.Throwing.LongReach, longReach);
            BattleGains.AddPerkRenown(DefaultPerks.Throwing.LongReach, longReach);
            killRenown *= b.PerkLongReachKillRenownFactor;
        }
        Clan.PlayerClan.AddRenown(killRenown, true);
        int killXp = VictimXp(victim) * b.MissionXpKillFactor;
        bool meleeKill = (killingBlow.WeaponRecordWeaponFlags & WeaponFlags.MeleeWeapon) != 0;
        AddBattleServiceXp(killXp + CorpsACorpsXp(attacker.HeroObject, affectorAgent, meleeKill, killXp), SaSApiHooks.XpBattleKill, victim);
    }

    // The player's agent took the field in the lord's battle: the win counts for his lord reputation (EnlistmentBehavior.BattleReputationFor).
    public override void OnAgentBuild(Agent agent, Banner banner)
    {
        if (Campaign.Current != null && !EnlistmentState.XpDisabled && agent.Character == CharacterObject.PlayerCharacter && EnlistRules.IsInLordBattle)
            EnlistmentState.BattleFought = true;
    }

    // Reputation (EnlistmentBehavior.Reputation.cs) counts kills / knockouts of human enemies in the lord's battle: the player's own,
    // and his party's (companions, his own troops) apart. Not tied to the service XP above (the first kill still gives XP).
    private static void CountReputationKill(Agent? victimAgent, Agent? killerAgent, AgentState state)
    {
        if (Campaign.Current == null || EnlistmentState.XpDisabled || state is not (AgentState.Killed or AgentState.Unconscious)
            || victimAgent is not { IsHuman: true } || victimAgent.Character is not CharacterObject victim || killerAgent?.Character is not CharacterObject killer
            || victimAgent.Team == null || killerAgent.Team == null || !victimAgent.IsEnemyOf(killerAgent) || !EnlistRules.IsInLordBattle)
            return;
        if (killer == CharacterObject.PlayerCharacter)
            EnlistmentBehavior.CountOwnReputationKill(victim);
        else if (killerAgent.Origin?.BattleCombatant == PartyBase.MainParty)
            EnlistmentBehavior.CountTeamReputationKill(victim);
    }

    // Player or companion hitting an enemy. Agent.IsEnemyOf, not Team.IsEnemyOf: the latter threw an NRE when punching someone in town with RBM.
    private static bool IsPlayerClanHeroVsEnemy(CharacterObject attacker, Agent victimAgent, Agent attackerAgent) =>
        attacker.IsHero && attacker.HeroObject.Clan == Clan.PlayerClan
        && victimAgent.Team != null && attackerAgent.Team != null && victimAgent.IsEnemyOf(attackerAgent);

    // Bulls Eye / Sheriff: bow / crossbow headshot; Long Shots / Steady (same-tier alternatives): crossbow hit beyond Balance.PerkLongShotsMinDistance / while mounted;
    // Donkey's Swiftness (Sheriff's alternative): crossbow hit on a target faster than PerkDonkeysSwiftnessMinTargetSpeed; Perfect Technique: throwing hit beyond PerkPerfectTechniqueMinDistance.
    // OnScoreHit may pass the missile (Arrow / Bolt) instead of the launcher; accept both. Returns the first perk that applies, null for none.
    private static PerkObject? DoubleSkillXpPerk(Hero hero, Agent attackerAgent, Agent victimAgent, WeaponComponentData weapon, in Blow blow, float hitDistance)
    {
        Balance b = SubModule.Balance;
        switch (weapon.WeaponClass)
        {
            case WeaponClass.Bow or WeaponClass.Arrow:
                return hero.GetPerkValue(DefaultPerks.Bow.BullsEye) && blow.IsHeadShot() ? DefaultPerks.Bow.BullsEye : null;
            case WeaponClass.Crossbow or WeaponClass.Bolt:
                if (hero.GetPerkValue(DefaultPerks.Crossbow.LongShots) && hitDistance > b.PerkLongShotsMinDistance)
                    return DefaultPerks.Crossbow.LongShots;
                if (hero.GetPerkValue(DefaultPerks.Crossbow.Steady) && attackerAgent.HasMount)
                    return DefaultPerks.Crossbow.Steady;
                if (hero.GetPerkValue(DefaultPerks.Crossbow.Sheriff) && blow.IsHeadShot())
                    return DefaultPerks.Crossbow.Sheriff;
                return hero.GetPerkValue(DefaultPerks.Crossbow.DonkeysSwiftness) && TargetSpeed(victimAgent) > b.PerkDonkeysSwiftnessMinTargetSpeed ? DefaultPerks.Crossbow.DonkeysSwiftness : null;
            default:
                return weapon.RelevantSkill == DefaultSkills.Throwing && hero.GetPerkValue(DefaultPerks.Throwing.PerfectTechnique) && hitDistance > b.PerkPerfectTechniqueMinDistance
                    ? DefaultPerks.Throwing.PerfectTechnique : null;
        }
    }

    // A rider moves with his horse.
    private static float TargetSpeed(Agent agent) => (agent.MountAgent ?? agent).Velocity.Length;

    // Second vanilla skill-XP grant for this hit (= doubled); isFatal as in vanilla BattleAgentLogic.EnemyHitReward.
    private static void GrantExtraSkillXp(Agent victimAgent, Agent attackerAgent, CharacterObject victim, CharacterObject attacker, WeaponComponentData weapon, in Blow blow, float damage, float shotDifficulty)
    {
        bool mounted = attackerAgent.MountAgent != null;
        SkillLevelingManager.OnCombatHit(attacker, victim, null, null, blow.MovementSpeedDamageModifier, shotDifficulty, weapon, HitpointRatioFactor * damage / victimAgent.HealthLimit, CombatXpModel.MissionTypeEnum.Battle, mounted, attackerAgent.Team == victimAgent.Team, false, damage, victimAgent.Health < 1f, false, mounted && blow.AttackType == AgentAttackType.Collision, false);
    }

    // Show of Strength: knockdown with a two-handed weapon; Phalanx: on-foot thrust knock-back with a polearm.
    private static void GrantHitPerkRenown(Hero hero, Agent attackerAgent, WeaponComponentData weapon, in Blow blow)
    {
        Balance b = SubModule.Balance;
        if (hero.GetPerkValue(DefaultPerks.TwoHanded.ShowOfStrength) && weapon.RelevantSkill == DefaultSkills.TwoHanded && (blow.BlowFlag & BlowFlags.KnockDown) != 0)
        {
            Clan.PlayerClan.AddRenown(b.PerkShowOfStrengthRenown, true);
            PerkMessages.AddRenown(hero, DefaultPerks.TwoHanded.ShowOfStrength, b.PerkShowOfStrengthRenown);
            BattleGains.AddPerkRenown(DefaultPerks.TwoHanded.ShowOfStrength, b.PerkShowOfStrengthRenown);
        }
        if (hero.GetPerkValue(DefaultPerks.Polearm.Phalanx) && weapon.RelevantSkill == DefaultSkills.Polearm && !attackerAgent.HasMount
            && (blow.BlowFlag & BlowFlags.KnockBack) != 0 && blow.StrikeType == StrikeType.Thrust)
        {
            Clan.PlayerClan.AddRenown(b.PerkPhalanxRenown, true);
            PerkMessages.AddRenown(hero, DefaultPerks.Polearm.Phalanx, b.PerkPhalanxRenown);
            BattleGains.AddPerkRenown(DefaultPerks.Polearm.Phalanx, b.PerkPhalanxRenown);
        }
    }

    // Renowned Archer / Renowned Marksmen: bow / crossbow kill; Head Hunter: enemy hero killed with a throwing weapon. A missile kill records the missile class, so accept both.
    private static void GrantKillPerkRewards(Hero hero, Agent attackerAgent, CharacterObject victim, in KillingBlow killingBlow)
    {
        Balance b = SubModule.Balance;
        WeaponClass weaponClass = (WeaponClass)killingBlow.WeaponClass;
        if (hero.GetPerkValue(DefaultPerks.TwoHanded.BaptisedInBlood) && (killingBlow.WeaponRecordWeaponFlags & WeaponFlags.MeleeWeapon) != 0
                                                                      && attackerAgent.Health < b.PerkBaptisedInBloodHealthRatio * attackerAgent.HealthLimit)
            GrantKillPerkRenown(hero, DefaultPerks.TwoHanded.BaptisedInBlood, b.PerkBaptisedInBloodRenown);
        if (hero.GetPerkValue(DefaultPerks.Bow.RenownedArcher) && weaponClass is WeaponClass.Bow or WeaponClass.Arrow)
            GrantKillPerkRenown(hero, DefaultPerks.Bow.RenownedArcher, b.PerkRenownedArcherRenown);
        if (hero.GetPerkValue(DefaultPerks.Crossbow.RenownMarksmen) && weaponClass is WeaponClass.Crossbow or WeaponClass.Bolt)
            GrantKillPerkRenown(hero, DefaultPerks.Crossbow.RenownMarksmen, b.PerkRenownMarksmenRenown);
        if (victim.IsHero && hero.GetPerkValue(DefaultPerks.Throwing.HeadHunter) && weaponClass is WeaponClass.ThrowingAxe or WeaponClass.ThrowingKnife or WeaponClass.Javelin
            && EnlistmentBehavior.TryPay(EnlistmentBehavior.LordPayer, b.PerkHeadHunterGold))
        {
            PerkMessages.ShowGold(hero, DefaultPerks.Throwing.HeadHunter, b.PerkHeadHunterGold);
            BattleGains.AddHeadHunterGold(b.PerkHeadHunterGold);
        }
    }

    private static void GrantKillPerkRenown(Hero hero, PerkObject perk, float renown)
    {
        Clan.PlayerClan.AddRenown(renown, true);
        PerkMessages.ShowRenown(hero, perk, renown);
        BattleGains.AddPerkRenown(perk, renown);
    }
    
    // Service XP for a hit / kill (reputation is apart: CountReputationKill); BattleGains gets the amount added (another mod may change it: public API ServiceXpFilter) for the battle results window.
    private static void AddBattleServiceXp(int xp, string source, CharacterObject victim) =>
        BattleGains.AddServiceXp(EnlistmentBehavior.AddServiceXp(xp, source, victim));

    // Corps-a-corps: melee hits / kills on foot give (PerkCorpsACorpsServiceXpFactor - 1) × xp extra; the part below 1 XP carries to the next one.
    private int CorpsACorpsXp(Hero hero, Agent attackerAgent, bool melee, int xp)
    {
        if (xp <= 0 || !melee || attackerAgent.HasMount || !hero.GetPerkValue(DefaultPerks.OneHanded.CorpsACorps))
            return 0;
        _corpsACorpsXpCarry += xp * (SubModule.Balance.PerkCorpsACorpsServiceXpFactor - 1f);
        int bonus = (int)_corpsACorpsXpCarry;
        _corpsACorpsXpCarry -= bonus;
        PerkMessages.AddServiceXp(hero, DefaultPerks.OneHanded.CorpsACorps, bonus);
        BattleGains.AddPerkServiceXp(DefaultPerks.OneHanded.CorpsACorps, bonus);
        return bonus;
    }

    private static bool IsMeleeSkill(SkillObject skill) =>
        skill == DefaultSkills.OneHanded || skill == DefaultSkills.TwoHanded || skill == DefaultSkills.Polearm;

    // At least 1, so tier-0 troops (villagers) still give XP.
    private static int LevelXp(CharacterObject victim) => Math.Max(victim.Level / SubModule.Balance.MissionXpLevelDivisor, 1);

    private static int VictimXp(CharacterObject victim) => victim.IsHero ? LevelXp(victim) + SubModule.Balance.MissionXpHeroBonus : LevelXp(victim);
}