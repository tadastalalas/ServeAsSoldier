using TaleWorlds.CampaignSystem.Conversation.Persuasion;

namespace ServeAsSoldier.Core;

// Gameplay tunables. Loaded from _Module\ModuleData\SaS_Balance.xml via XmlSerializer (SubModule.Balance), then the player's own numbers on top (PersonalBalance).
// Defaults = pre-1.4.7.0 hardcoded values; a missing .xml element keeps the default.
// Field order and sections = SaS_Balance.xml (formulas are explained there for players); keep both in step.
public class Balance
{
    // Ranks & privileges
    public int OfficerTier = 6;
    public int MaxTier = 7;
    public int VisitSettlementMinTier = 3;
    // party_wait "Ride out as bait for bandits" from this tier (greyed below).
    public int BaitMinTier = 3;
    // party_wait "Attack enemy villagers" / "Attack the enemy caravan" from these tiers (greyed below).
    public int CavalryVillagerMinTier = 4;
    public int CavalryCaravanMinTier = 5;
    // Companions while enlisted below OfficerTier: (tier - CompanionMinTier + 1) * CompanionsPerTier (tier 4 = 1, tier 5 = 2); from OfficerTier the clan's normal limit.
    public int CompanionMinTier = 4;
    public int CompanionsPerTier = 1;

    // Enlisting
    public float EnlistMaxCrimeRating = 30f;
    public int EnlistMinRelation = -10;
    public int EnlistPromotionRelationPerTier = 2;
    // Returning to a lord served before: his greeting notes a time away under ReturnShortAbsenceDays or of ReturnLongAbsenceDays and more;
    // after retiring from his service the enlist talk offers one pay bargain again, from ReturnBargainMinDays after retiring.
    public int ReturnShortAbsenceDays = 7;
    public int ReturnLongAbsenceDays = 84;
    public int ReturnBargainMinDays = 30;
    // Joining a lord again at the rank left at with him (not after a desertion, jail or defection), or by a transfer that lost no rank: this percent of the
    // XP earned within that rank comes back (EnlistmentBehavior.JoiningXp; 0..100).
    public int ReturnXpKeptPercent = 100;
    // Service ended without the player's choice (EnlistmentBehavior.Resume.cs). Lord captured, player captured or lord without a party: enlisting with that
    // lord again within ResumeServiceDays picks up the same term; only days on which the player is free and the lord leads a party in a kingdom count.
    // Any of those, the lord's death or his leaving the kingdom: within ResumeServiceDays of days the player is free, another lord of that kingdom takes him
    // at the rank left at minus TransferRankLoss (at least 1; an officer rank only with that lord's Trusted reputation). ResumeServiceDays 0 = both off.
    public int ResumeServiceDays = 30;
    public int TransferRankLoss = 1;
    // Allegiance and Experience screens (character creation)
    public int StartRenownAboveTier = 4;
    public int StartRenownPerTier = 50;

    // Pay: daily wage = tier × WagePerTier; also the unit of SaS rewards (re-enlist, events, kill pay).
    public int WagePerTier = 12;
    // Kill pay (lord's battles, the player's own kills / knockouts; paid after a won battle by the lord's clan)
    public int KillGoldPerTier = 12;
    public int KillGoldStep = 4;
    public int KillGoldHeroFactor = 3;
    // From this many kills the pay comes in a talk with lord reputation (also when his clan cannot pay); fewer: paid at once, no reputation.
    public int KillPayConversationMinKills = 10;
    // Pay bargaining (first enlistment with a lord, every re-enlistment): persuasion talk (goal, difficulty); raise in percent of the tier's base wage.
    public int BargainVeteranMinTier = 3;
    public float BargainPersuasionGoal = 2f;
    public PersuasionDifficulty BargainPersuasionDifficulty = PersuasionDifficulty.Medium;
    // Lord's clan leader below this gold: the purse objection pleads empty coffers.
    public int BargainPoorPurseGold = 20000;
    public int BargainRaiseMinPercent = 5;
    public int BargainRaiseMaxPercent = 8;
    public int BargainOfficerRaiseMinPercent = 8;
    public int BargainOfficerRaiseMaxPercent = 12;
    public int BargainRaiseMinGold = 2;
    public int BargainFailRelation = -2;
    public int BargainBlunderRelation = -5;

    // Persuasion talks (pay bargain, desertion plea, discharge plea): progress per argument result; a won talk gives skill XP per landed argument =
    // XpCoefficient (× |strength| for arguments harder than Normal, × CriticalXpFactor for a critical success), as vanilla's lord defection talk.
    public float PersuasionSuccessValue = 1f;
    public float PersuasionCriticalSuccessValue = 2f;
    public float PersuasionFailValue = 0f;
    public float PersuasionCriticalFailValue = 2f;
    public int PersuasionXpCoefficient = 50;
    public int PersuasionCriticalXpFactor = 2;

    // Mission XP (SoldierMission)
    public int MissionXpLevelDivisor = 3;
    public int MissionXpHeroBonus = 5;
    public int MissionXpKillFactor = 3;
    public int MissionKillRenownDivisor = 2;
    public float MissionKillRenownPerStep = 0.1f;

    // Skill XP factors (HeroDeveloper.AddSkillXp); 1 = vanilla
    public float XpLordFactor = 1f;
    public float XpForeignWandererFactor = 1f;
    public float XpPlayerClanWandererFactor = 1f;
    public float XpEnlistedFactor = 1f;

    // Duties: requirements, focus
    public int DutySergeantMinTier = 4;
    public int DutyStrategistMinTier = 5;
    public int DutyCommandMinSkill = 75;
    public int DutyCommandMinRelation = 10;
    public int DutyDiplomatCharmDivisor = 3;
    public int DutyDiplomatApprovalScore = 110;
    public int DutyFocusChancePercent = 1;
    public int DutyDiplomatFocusChancePercent = 5;
    public int DutySergeantTroopXp = 50;
    // Duties: daily skill XP
    public float DutyGruntAthleticsXp = 100f;
    public float DutyGruntEngineeringXp = 5f;
    public float DutyGuardScoutingXp = 100f;
    public float DutyGuardTacticsXp = 10f;
    public float DutyCookStewardXp = 100f;
    public float DutyCookMedicineXp = 10f;
    public float DutyArtisanCraftingXp = 100f;
    public float DutyArtisanTradeXp = 10f;
    public float DutyProvisionerRogueryXp = 100f;
    public float DutyProvisionerCharmXp = 5f;
    public float DutyDiplomatCharmXp = 25f;
    public float DutyDiplomatLeadershipXp = 20f;
    public float DutyDiplomatStewardXp = 20f;
    public float DutyDiplomatTradeXp = 10f;
    public float DutyDiplomatTacticsXp = 15f;
    public float DutySuttlerTradeXp = 100f;
    public float DutySuttlerStewardXp = 10f;
    public float DutySurgeonMedicineXp = 50f;
    public float DutyEngineerEngineeringXp = 100f;
    public float DutyQuartermasterStewardXp = 50f;
    public float DutySergeantLeadershipXp = 100f;
    public float DutyStrategistTacticsXp = 100f;

    // Healing: hourly (EnlistmentBehavior.Heal), daily model (SaSPartyHealingModel)
    public int HealMedicinePerPoint = 100;
    public int HealBonusChancePercent = 20;
    public int HealSettlementFactor = 3;
    public int HealWoundedTroopChancePercent = 10;
    public float HealDailyBase = 24f;
    public float HealMedicineSkillDivisor = 100f;
    public float HealSettlementBonusFactor = 2f;
    public float HealVillageMaxDistanceSquared = 2f;

    // Lord's settlement stay (EnlistmentBehavior.SettlementStay): smithing stamina an hour, only when the game's own rate cannot be read.
    public int CraftingStaminaHourlyFallback = 5;

    // Bait run (map distances): bandits take the bait within LureDistance of the player, catch him within CatchDistance, he is back within ArriveDistance of the lord; move orders re-issued after RetargetDistance (also cavalry sorties); called off after MaxHours; caught = InjuryMin + rand(InjuryRandom) HP.
    public float BaitLureDistance = 1f;
    public float BaitCatchDistance = 0.3f;
    public float BaitArriveDistance = 0.5f;
    public float BaitRetargetDistance = 0.2f;
    public float BaitMaxHours = 8f;
    public int BaitCaughtInjuryMin = 15;
    public int BaitCaughtInjuryRandom = 15;
    // Bait run, bandits led back: Tactics roll vs. distance, injury, Tactics XP.
    public float ChaseDistancePenalty = 5f;
    public int ChaseRollMax = 100;
    public int ChaseInjuryMin = 5;
    public int ChaseInjuryRandom = 15;
    public float ChaseTacticsXp = 200f;

    // Cavalry sorties: detachment strength gates
    public int CavalryEliteMinTier = 6;
    public int CavalryVillagerMinStrength = 24;
    public int CavalryCaravanMinStrength = 40;
    // Sortie (map distances): attack order within EngageDistance of the target; back within ArriveDistance of the lord; ride out and ride back each end after MaxHours. Move orders re-issued after BaitRetargetDistance.
    public float CavalrySortieMaxHours = 6f;
    public float CavalrySortieEngageDistance = 1f;
    public float CavalrySortieArriveDistance = 0.5f;

    // Arena: tournament, "Train with the troops" (CustomArenaBattleMissionController)
    public int TournamentWinXp = 200;
    public int ArenaTrainingMinHealthyTroops = 11;
    public float ArenaTrainingCooldownDays = 1f;
    public float ArenaMinHealthRatio = 0.25f;
    public int ArenaWaveTeamDivisor = 2;
    public int ArenaWaveKillsPerExtraEnemy = 10;
    public int ArenaGreenMaxTier = 2;
    public int ArenaXpPerKill = 14;
    public int ArenaXpPerKillStep = 8;
    public int ArenaXpReferenceTier = 3;
    public int ArenaXpHeroTier = 6;
    public int ArenaXpLordTier = 7;
    public int ArenaMaxServiceXp = 1000;
    public int ArenaMaxLordReputation = 5;
    public float ArenaGoldGrowth = 1.06f;
    public int ArenaKillBonusInterval = 10;
    // Lord's troops' roster XP (hit / knockout also in recruit training)
    public int ArenaTroopXpPerHit = 100;
    public int ArenaTroopXpPerKill = 100;
    public int ArenaTroopXpPerDefeat = 20;
    public int ArenaFocusRollMax = 250;
    public int ArenaFocusBowWins = 5;
    public int ArenaFocusAthleticsRollMax = 500;
    // "Train your troops" (not enlisted, town arena menu; also once per ArenaTrainingCooldownDays): needs OwnTrainingMinTroops healthy regular troops;
    // the arena master's fee = OwnTrainingFeeBase + OwnTrainingFeePerMan × healthy regular troops.
    public int OwnTrainingMinTroops = 5;
    public int OwnTrainingFeeBase = 100;
    public int OwnTrainingFeePerMan = 5;

    // In the lord's battles: defect
    public int DefectMinEnemyRelation = -10;
    public int DefectRelationPenalty = -25;

    // Leaving service: terms / retirement
    public int RetireTermDays = 84;
    public int RetireAskAgainDays = 7;
    public int RetireBonusWageDays = 50;
    public int RetireRelationGain = 20;
    // Ask for leave (mid-term discharge): refused before MinServiceDays; below OfficerTier buy-out = term days left × wage × BuyoutWagePercent / 100, paid to the lord; officers leave for a relation loss.
    public int LeaveMinServiceDays = 14;
    public int LeaveBuyoutWagePercent = 50;
    public int LeaveOfficerRelationPenalty = -10;
    // Days in a row without the soldier's wage after which the lord lets him go for free (no MinServiceDays, buy-out or relation loss); 0 = never.
    public int LeaveUnpaidDays = 3;
    // Discharge plea (persuasion talk, once per term): won = leave without buy-out / relation loss; a blunder costs BlunderRelation and bars asking for LockDays.
    public float LeavePleaGoal = 2f;
    public PersuasionDifficulty LeavePleaDifficulty = PersuasionDifficulty.MediumHard;
    public int LeavePleaBlunderRelation = -5;
    public int LeavePleaLockDays = 7;
    // Desertion (party_wait "Abandon Party"): escape chance % = BaseChance + Roguery × RogueryFactor + Scouting × ScoutingFactor (+ Riding × RidingFactor when mounted) (+ NightBonus) − CampPenalty (lord in a settlement or besieging) − ArmyPenalty − (tier − 1) × TierPenalty, kept within Min/MaxChance.
    public int DesertBaseChance = 30;
    public float DesertRogueryFactor = 0.15f;
    public float DesertScoutingFactor = 0.1f;
    public float DesertRidingFactor = 0.05f;
    public int DesertNightBonus = 15;
    public int DesertCampPenalty = 20;
    public int DesertArmyPenalty = 10;
    public int DesertTierPenalty = 3;
    public int DesertMinChance = 5;
    public int DesertMaxChance = 90;
    // Caught a first time: the player pleads (persuasion talk; goal, difficulty): won = FlogHp hit points (never below 1), a fine of FineWageDays × wage (at most the player's gold), kill pay lost, DesertPardonLordReputation lord reputation, one rank down (a critical success: the reputation and the rank only); lost = jail.
    public float DesertPleaGoal = 2f;
    public PersuasionDifficulty DesertPleaDifficulty = PersuasionDifficulty.Medium;
    public int DesertFlogHp = 40;
    public int DesertFineWageDays = 5;
    // Deserter's penalties (escaped or jailed; reputation: DesertKingdomReputation); deserting within EarlyDays of enlisting costs EarlyLordRelation more with the lord.
    public float AbandonCrimeRating = 55f;
    public int AbandonClanLeaderRelation = -20;
    public int DesertEarlyDays = 7;
    public int DesertEarlyLordRelation = -10;
    // Not enlisted, at sea (NavalDLC): a main party rafted with no raft menu open for this many real seconds gets its raft set up again, so NavalDLC reopens its menu.
    public float RaftRescueSeconds = 2f;

    // The lord's rewards: vassalage (castle the king's clan can spare, else gold), prisoner hand-over
    // Castles the king's clan keeps after granting one as the vassalage reward; with fewer spare castles the reward is gold.
    public int VassalFiefKingKeepsCastles = 1;
    // Gold instead of a castle: VassalRewardBaseGold + VassalRewardGoldPerDay × days served + VassalRewardKingGoldPercent of the king's gold,
    // at least VassalRewardMinGold (no upper limit), then at most VassalRewardMaxKingGoldPercent of the king's gold.
    public int VassalRewardBaseGold = 25000;
    public int VassalRewardGoldPerDay = 150;
    public int VassalRewardKingGoldPercent = 3;
    public int VassalRewardMinGold = 40000;
    public int VassalRewardMaxKingGoldPercent = 50;
    public int PrisonerHandoverGoldDivisor = 2;
    public int PrisonerHandoverXpDivisor = 5;

    // Lord and kingdom reputation (EnlistmentBehavior.Reputation.cs): 0..ReputationMax each, apart from service XP. Bands from their floors: Unknown 0, Known, Trusted, Valued, Favoured.
    // Saves before 1.5.7.7 kept reputation on the service XP scale: read once × ReputationMax / ReputationLegacyScale.
    public int ReputationMax = 1000;
    public int ReputationKnown = 100;
    public int ReputationTrusted = 250;
    public int ReputationValued = 500;
    public int ReputationFavoured = 750;
    public int ReputationLegacyScale = 28400;
    // Kingdom share of a gain with the served lord that has no kingdom amount of its own: none below KingdomReputationMinTier, then KingdomSharePercent,
    // from OfficerTier KingdomShareOfficerPercent. KingdomReputationMinTier also gates the fixed kingdom gains of battles, sieges and terms.
    public int KingdomReputationMinTier = 4;
    public int KingdomSharePercent = 25;
    public int KingdomShareOfficerPercent = 50;
    // Every RelationCarryStep reputation gained with the served lord = +RelationCarryGain relation with him (outside missions).
    public int RelationCarryStep = 100;
    public int RelationCarryGain = 2;
    // Own kills in the lord's battle count from a victim of min(rank, KillRepTierCap) - KillRepTierMargin and any enemy lord. The first counting kill gives nothing;
    // every KillRepEvery-th one KillRepGain; each after the first: + min(gap - KillRepBonusMinGap + 1, KillRepBonusMax) for a regular KillRepBonusMinGap+ ranks above the player.
    public int KillRepTierCap = 6;
    public int KillRepTierMargin = 1;
    public int KillRepEvery = 2;
    public int KillRepGain = 2;
    public int KillRepBonusMinGap = 2;
    public int KillRepBonusMax = 4;
    // End of the lord's battle: each enemy lord slain by the player; every TeamKillsStep counting kills of his companions and troops;
    // the battle won after fighting in it (+ Stronger against a stronger side); a siege assault won by the lord's side as attacker.
    public int HeroKillLordReputation = 15;
    public int HeroKillKingdomReputation = 10;
    public int TeamKillsStep = 10;
    public int TeamKillsLordReputation = 2;
    public int TeamKillsKingdomReputation = 1;
    public int BattleWonLordReputation = 3;
    public int BattleStrongerLordReputation = 3;
    public int SiegeWonKingdomReputation = 10;
    // Kill pay talk (KillPayConversationMinKills+ kills): KillPayLordReputation per full KillPayConversationMinKills kills; the lord cannot pay:
    // gold forgiven, lord reputation × KillPayUnpaidReputationFactor, + KillPayUnpaidRelation relation.
    public int KillPayLordReputation = 5;
    public int KillPayUnpaidReputationFactor = 2;
    public int KillPayUnpaidRelation = 3;
    // Term served (re-enlist or retire); promotion to OfficerTier; retirement (on top of the term); tournament won while enlisted (+ lord when he is in that town).
    public int TermLordReputation = 25;
    public int TermKingdomReputation = 10;
    public int OfficerPromotionKingdomReputation = 25;
    public int RetireLordReputation = 50;
    public int RetireKingdomReputation = 25;
    public int TournamentKingdomReputation = 15;
    public int TournamentLordReputation = 5;
    // Random events: a fight won (not the orphan); a fight left (event battle skip); recruit training passed; each enemy lord handed over as a prisoner.
    public int EventWonLordReputation = 5;
    public int EventRetreatLordReputation = -5;
    public int TrainingLordReputation = 10;
    public int NoblePrisonerKingdomReputation = 5;
    // Penalties: pardoned deserter; escaped or jailed deserter (lord reputation → 0, kingdom −); defection: lord → 0, kingdom down to the floor of the band below.
    public int DesertPardonLordReputation = -25;
    public int DesertKingdomReputation = -250;

    // Reform party (EnlistmentBehavior.Reform.cs): a lord served before (not as a deserter) at Trusted+ lord reputation, without a party and sitting in a settlement,
    // is talked into raising one again (persuasion talk), clan party limit permitting. Won: re-enlist at the old rank + ReformLordReputation
    // (+ ReformKingdomReputation from KingdomReputationMinTier); lost: no new ask for ReformRefusedDays; blunder: ReformBlunderRelation too.
    public float ReformGoal = 2f;
    public PersuasionDifficulty ReformDifficulty = PersuasionDifficulty.Medium;
    public int ReformRefusedDays = 7;
    public int ReformBlunderRelation = -5;
    public int ReformLordReputation = 10;
    public int ReformKingdomReputation = 5;

    // Wanderers (SaSConversationsBehavior): hiring, drinks, surgeon
    public int HireLoyalRelation = 50;
    public int HireMinRelation = -10;
    public int HireCostPerLevelInParty = 1000;
    public int HireCostPerLevelFree = 300;
    public float HireGearValueFactor = 1f;
    public float HireLordRelationFactor = 0.01f;
    public int PrisonerHireLoyalRelation = 50;
    public int DrinksCost = 100;
    public int DrinksMinRelation = -10;
    public float DrinksCooldownDays = 3f;
    public int SurgeonMedicineXpPerHp = 3;
    public int SurgeonRudeMaxRelation = 10;

    // Perks (SaS effects; the perk texts show these numbers)
    public float PerkDuelistTournamentXpFactor = 1.5f;
    public float PerkTrainerDamageFactor = 2f;
    public float PerkShowOfStrengthRenown = 0.3f;
    public float PerkBaptisedInBloodRenown = 0.5f;
    public float PerkBaptisedInBloodHealthRatio = 0.5f;
    public float PerkPhalanxRenown = 0.2f;
    public float PerkRenownedArcherRenown = 0.2f;
    public float PerkRenownMarksmenRenown = 0.2f;
    public float PerkSlingingCompetitionsRenown = 0.2f;
    public float PerkLongShotsMinDistance = 50f;
    public float PerkDonkeysSwiftnessMinTargetSpeed = 3f;
    public float PerkPerfectTechniqueMinDistance = 20f;
    public int PerkHeadHunterGold = 1000;
    public float PerkStandardBearerWageFactor = 1.2f;
    public float PerkCamaraderieLordReputationFactor = 2f;
    public float PerkLongReachKillRenownFactor = 1.2f;
    public float PerkCorpsACorpsServiceXpFactor = 1.2f;
    public float PerkPeasantLeaderTrainingProgressFactor = 1.3f;
    public int PerkMilitaryTraditionDailyXp = 10;
    public int PerkDrillSergeantTroopXp = 25;
    public int PerkSevenVeteransTroopXp = 35;
    public int PerkSevenVeteransMinTier = 4;
    public int PerkCombatTipsTroopXp = 10;
    public int PerkRaiseTheMeekTroopXp = 20;
    public int PerkRaiseTheMeekMaxTier = 2;
    public int PerkParadeChancePercent = 10;
    public float PerkYoungAndRespectfulReputationFactor = 1.2f;
    public float PerkInBloomReputationFactor = 1.2f;
    public float PerkRansomBrokerGoldFactor = 1.25f;
    public int PerkKnowHowLootSharePercent = 5;
    public int PerkPublicSpeakerArgumentSteps = 1;
    public int PerkInBestLightNotableRelation = 5;
    public float PerkCarverRewardFactor = 1.25f;

    // Random events: all events
    public float EventSiegeQuietHours = 24f;
    public int EventRewardWageDays = 20;
    // Player knocked out in an event fight: health set to this fraction of max once the event is over.
    public float EventKnockoutHealthRatio = 0.25f;
    // Bandit ambush
    public int EventAmbushMinHealthyTroops = 50;
    public float EventAmbushRansackerFactor = 0.25f;
    public float EventAmbushPillagerFactor = 0.25f;
    public float EventAmbushLooterFactor = 0.75f;
    // Extortion by deserters
    public float EventExtortionMinPartySizeRatio = 0.8f;
    public float EventExtortionStrengthMin = 0.6f;
    public float EventExtortionStrengthMax = 0.8f;
    public float EventExtortionMaxHours = 168f;
    public int EventExtortionStuckHours = 12;
    public float EventExtortionProgressDistance = 0.1f;
    public int EventExtortionNotableLordRelation = 20;
    public int EventExtortionPlayerRelation = 5;
    // Illegal poachers
    public int EventPoachersPartyDivisor = 2;
    public int EventPoachersMaxCount = 50;
    // Rival gang
    public int EventGangBodyguardsMin = 14;
    public int EventGangBodyguardsMax = 17;
    public int EventGangEnemyExtra = 3;
    public float EventGangPowerChange = 20f;
    public float EventGangWinRogueryXp = 500f;
    public float EventGangLoseRogueryXp = 200f;
    public int EventGangRelationChange = 10;
    // Town robber
    public int EventRobberBodyguardsBase = 3;
    public int EventRobberBodyguardsRandom = 5;
    public float EventRobberPowerChange = 10f;
    public float EventRobberSecurityWin = 10f;
    public float EventRobberSecurityLose = 2f;
    public int EventRobberRobbedRelationWin = 10;
    public int EventRobberRobberRelation = -5;
    public int EventRobberRobbedRelationLose = 5;
    public int EventRobberRewardCapitalDivisor = 100;
    public int EventRobberTradeXpDivisor = 4;
    public int EventRobberRefuseRelation = -1;
    public float EventRobberRefusePowerLoss = 5f;
    public float EventRobberRefuseProsperityLoss = 10f;
    public int EventRobberTraitXp = 50;
    // Recruit training (TrainTroopsEvent + CustomArenaTrainingMissionController)
    public int ArenaTrainingRecruits = 5;
    public int ArenaTrainingGoal = 1500;
    public int ArenaTrainingProgressPerHit = 10;
    public int ArenaTrainingProgressPerKill = 40;
    public int ArenaTrainingHitLeadershipXp = 20;
    public int ArenaTrainingKillLeadershipXp = 50;
    public int ArenaTrainingKillLeadershipSkillFactor = 3;
    public int EventTrainingSuccessRelation = 10;
    public int EventTrainingFailRelation = -5;
    public int EventTrainingRefuseRelation = -1;
    // Abandoned orphan
    public int EventOrphanFemaleChancePercent = 50;
    public int EventOrphanChildAgeMax = 3;
    public int EventOrphanMotherAgeMin = 20;
    public int EventOrphanMotherAgeMax = 30;
    public int EventOrphanFatherAgeGapMax = 3;

    // UI
    public int UiLayerPriority = 1001;
    public int UiTrainingHudLayerOrder = 10;
    // Most service XP the console commands sas.add_xp and sas.remove_xp take at once.
    public int ConsoleMaxXp = 27310;
}
