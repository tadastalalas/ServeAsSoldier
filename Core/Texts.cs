using TaleWorlds.Localization;

namespace ServeAsSoldier.Core;

// All user-facing strings of the mod. English rows: _Module\ModuleData\Languages\std_module_strings_xml.xml (same ids).
// Texts.X: shared TextObject, only for text without {VARS}. Text with {VARS}: new TextObject(Texts.Ids.X), never SetTextVariable on a shared Texts.X.
// {=!} carriers have no translation: the shown text is set through their variable.
internal static class Texts
{
    #region Settings (MCM)
    public static readonly TextObject ModName = new(Ids.ModName);
    #endregion

    #region Shared
    public static readonly TextObject TheMenHaveTrainedToday = new(Ids.TheMenHaveTrainedToday);
    public static readonly TextObject YouAreTooBadlyHurt = new(Ids.YouAreTooBadlyHurt);
    public static readonly TextObject LordEnlistLater = new(Ids.LordEnlistLater);
    public static readonly TextObject GenderShe = new(Ids.GenderShe);
    public static readonly TextObject GenderHe = new(Ids.GenderHe);
    public static readonly TextObject TonightTheFirstRoundIs = new(Ids.TonightTheFirstRoundIs);
    public static readonly TextObject Continue = new(Ids.Continue);
    public static readonly TextObject GladICouldHelp = new(Ids.GladICouldHelp);
    public static readonly TextObject TrainWithTroops = new(Ids.TrainWithTroops);
    public static readonly TextObject TrainRecruitsMission = new(Ids.TrainRecruitsMission);
    #endregion

    #region Enlist and leave service
    public static readonly TextObject YourBelongingsGoToThe = new(Ids.YourBelongingsGoToThe);
    public static readonly TextObject TheBelongingsYouLeftWith = new(Ids.TheBelongingsYouLeftWith);
    public static readonly TextObject MyLordIAskTo = new(Ids.MyLordIAskTo);
    public static readonly TextObject AskLeaveUnpaid = new(Ids.AskLeaveUnpaid);
    public static readonly TextObject VeryWellGoWithMy = new(Ids.VeryWellGoWithMy);
    public static readonly TextObject VeryWellYouHaveServed = new(Ids.VeryWellYouHaveServed);
    public static readonly TextObject AnOathIsAnOath = new(Ids.AnOathIsAnOath);
    public static readonly TextObject BoastsDoNotSettleAccounts = new(Ids.BoastsDoNotSettleAccounts);
    public static readonly TextObject AndIfINeedYour = new(Ids.AndIfINeedYour);
    public static readonly TextObject PromisesAreCheap = new(Ids.PromisesAreCheap);
    public static readonly TextObject IWillReEnlist = new(Ids.IWillReEnlist);
    public static readonly TextObject IWillSignOnAgain = new(Ids.IWillSignOnAgain);
    public static readonly TextObject ReenlistRetire = new(Ids.ReenlistRetire);
    public static readonly TextObject DoNotTakeTooLong = new(Ids.DoNotTakeTooLong);
    public static readonly TextObject EnlistTroopsTaken = new(Ids.EnlistTroopsTaken);
    #endregion

    #region Lord dialogs
    public static readonly TextObject OkayYouCanDoThat = new(Ids.OkayYouCanDoThat);
    public static readonly TextObject TheNobleHasNoParty = new(Ids.TheNobleHasNoParty);
    public static readonly TextObject LordEnlistWelcome = new(Ids.LordEnlistWelcome);
    public static readonly TextObject TheNobleDoesNotLead = new(Ids.TheNobleDoesNotLead);
    public static readonly TextObject CanTEnlistWithMercenary = new(Ids.CanTEnlistWithMercenary);
    public static readonly TextObject TheNobleDoesNotBelong = new(Ids.TheNobleDoesNotBelong);
    public static readonly TextObject IWouldRatherStayHere = new(Ids.IWouldRatherStayHere);
    public static readonly TextObject MyPlaceIsAsA = new(Ids.MyPlaceIsAsA);
    public static readonly TextObject TalkToMeAgainIf = new(Ids.TalkToMeAgainIf);
    public static readonly TextObject ItWouldBeAnHonor = new(Ids.ItWouldBeAnHonor);
    public static readonly TextObject CaptureRewardPromotion = new(Ids.CaptureRewardPromotion);
    public static readonly TextObject IWillContinueInMy = new(Ids.IWillContinueInMy);
    public static readonly TextObject NoNeedToWasteMy = new(Ids.NoNeedToWasteMy);
    public static readonly TextObject DutyNeedsRelationOrCharm = new(Ids.DutyNeedsRelationOrCharm);
    public static readonly TextObject RealEffectScout = new(Ids.RealEffectScout);
    public static readonly TextObject RealEffectQuartermaster = new(Ids.RealEffectQuartermaster);
    public static readonly TextObject RealEffectSurgeon = new(Ids.RealEffectSurgeon);
    public static readonly TextObject RealEffectEngineer = new(Ids.RealEffectEngineer);
    public static readonly TextObject RealEffectFirstMate = new(Ids.RealEffectFirstMate);
    public static readonly TextObject RealEffectNavigator = new(Ids.RealEffectNavigator);
    public static readonly TextObject RealEffectSergeant = new(Ids.RealEffectSergeant);
    public static readonly TextObject SoldierSpeakQuickly = new(Ids.SoldierSpeakQuickly);
    public static readonly TextObject QuietForNowUseIt = new(Ids.QuietForNowUseIt);
    public static readonly TextObject TheWallsWillFallIt = new(Ids.TheWallsWillFallIt);
    public static readonly TextObject YouHaveServedWellI = new(Ids.YouHaveServedWellI);
    public static readonly TextObject YouDoYourDutyLittle = new(Ids.YouDoYourDutyLittle);
    public static readonly TextObject TheLatrinesWillNotDig = new(Ids.TheLatrinesWillNotDig);
    public static readonly TextObject KeepYourEyesOnThe = new(Ids.KeepYourEyesOnThe);
    public static readonly TextObject TheMenFightOnTheir = new(Ids.TheMenFightOnTheir);
    public static readonly TextObject ThereAreWoundedInThe = new(Ids.ThereAreWoundedInThe);
    public static readonly TextObject LookOverTheSiegeGear = new(Ids.LookOverTheSiegeGear);
    public static readonly TextObject CountTheStoresAndThe = new(Ids.CountTheStoresAndThe);
    public static readonly TextObject TakeYourRidersAheadAnd = new(Ids.TakeYourRidersAheadAnd);
    public static readonly TextObject CheckTheRiggingAndThe = new(Ids.CheckTheRiggingAndThe);
    public static readonly TextObject PlotUsACourseI = new(Ids.PlotUsACourseI);
    public static readonly TextObject DrillTheNewMenI = new(Ids.DrillTheNewMenI);
    public static readonly TextObject JoinMeInTheTent = new(Ids.JoinMeInTheTent);
    public static readonly TextObject HalfTheSpearsInThis = new(Ids.HalfTheSpearsInThis);
    public static readonly TextObject FindMeWhatWeAre = new(Ids.FindMeWhatWeAre);
    public static readonly TextObject ThereAreVillageHeadmenTo = new(Ids.ThereAreVillageHeadmenTo);
    public static readonly TextObject KeepYourWaresFairI = new(Ids.KeepYourWaresFairI);
    public static readonly TextObject FindSomethingUsefulToDo = new(Ids.FindSomethingUsefulToDo);
    #endregion

    #region Pay bargain
    public static readonly TextObject MyOfficersAreAlreadyPaid = new(Ids.MyOfficersAreAlreadyPaid);
    public static readonly TextObject EveryVeteranInMyRanks = new(Ids.EveryVeteranInMyRanks);
    public static readonly TextObject YouHaveNotBledFor = new(Ids.YouHaveNotBledFor);
    public static readonly TextObject WordsIHaveHeardThem = new(Ids.WordsIHaveHeardThem);
    public static readonly TextObject MyCoffersAreThinnerThan = new(Ids.MyCoffersAreThinnerThan);
    public static readonly TextObject IKeepCarefulAccountsShow = new(Ids.IKeepCarefulAccountsShow);
    public static readonly TextObject WarEatsGoldFasterThan = new(Ids.WarEatsGoldFasterThan);
    public static readonly TextObject ThatDoesNotFillMy = new(Ids.ThatDoesNotFillMy);
    public static readonly TextObject WhateverIPayYouI = new(Ids.WhateverIPayYouI);
    public static readonly TextObject RaiseYourPayAndHalf = new(Ids.RaiseYourPayAndHalf);
    public static readonly TextObject NoIWillNotSet = new(Ids.NoIWillNotSet);
    public static readonly TextObject SomeoneOfYourStandingIn = new(Ids.SomeoneOfYourStandingIn);
    public static readonly TextObject IHaveHeardOfYou = new(Ids.IHaveHeardOfYou);
    public static readonly TextObject AnotherMouthToFeedYou = new(Ids.AnotherMouthToFeedYou);
    public static readonly TextObject StandYourGroundWhenThe = new(Ids.StandYourGroundWhenThe);
    public static readonly TextObject IDonTNeedHeroes = new(Ids.IDonTNeedHeroes);
    public static readonly TextObject ILookAfterMyMen = new(Ids.ILookAfterMyMen);
    public static readonly TextObject EveryDenarIPayYou = new(Ids.EveryDenarIPayYou);
    public static readonly TextObject SwearThatYouWillNever = new(Ids.SwearThatYouWillNever);
    public static readonly TextObject IDonTCareWhat = new(Ids.IDonTCareWhat);
    public static readonly TextObject WeDoNotLeaveOur = new(Ids.WeDoNotLeaveOur);
    public static readonly TextObject DesertersHangRememberThatAnd = new(Ids.DesertersHangRememberThatAnd);
    public static readonly TextObject IKeepCarefulAccountsYou = new(Ids.IKeepCarefulAccountsYou);
    public static readonly TextObject EnoughTalkTheMarchWon = new(Ids.EnoughTalkTheMarchWon);
    public static readonly TextObject IValueYouButMy = new(Ids.IValueYouButMy);
    public static readonly TextObject NoStandardPayIsWhat = new(Ids.NoStandardPayIsWhat);
    public static readonly TextObject DonTPushYourLuck = new(Ids.DonTPushYourLuck);
    #endregion

    #region Returning to a lord
    public static readonly TextObject ReturnRetired = new(Ids.ReturnRetired);
    public static readonly TextObject ReturnReleased = new(Ids.ReturnReleased);
    public static readonly TextObject ReturnDesertedMerciful = new(Ids.ReturnDesertedMerciful);
    public static readonly TextObject ReturnDesertedHarsh = new(Ids.ReturnDesertedHarsh);
    public static readonly TextObject ReturnJailed = new(Ids.ReturnJailed);
    public static readonly TextObject ReturnDefected = new(Ids.ReturnDefected);
    public static readonly TextObject ReturnLordCaptured = new(Ids.ReturnLordCaptured);
    public static readonly TextObject ReturnPlayerCaptured = new(Ids.ReturnPlayerCaptured);
    public static readonly TextObject ReturnOther = new(Ids.ReturnOther);
    public static readonly TextObject ReturnSoon = new(Ids.ReturnSoon);
    public static readonly TextObject ReturnLongAway = new(Ids.ReturnLongAway);
    public static readonly TextObject ProbationNoPlea = new(Ids.ProbationNoPlea);
    #endregion

    #region Persuasion
    public static readonly TextObject PersuasionBlocked = new(Ids.PersuasionBlocked);
    public static readonly TextObject HaNowThatIsAn = new(Ids.HaNowThatIsAn);
    public static readonly TextObject HmThereIsSomethingIn = new(Ids.HmThereIsSomethingIn);
    public static readonly TextObject SilenceDoYouTakeMe = new(Ids.SilenceDoYouTakeMe);
    public static readonly TextObject EnoughIHaveHeardAll = new(Ids.EnoughIHaveHeardAll);
    public static readonly TextObject YouTestMyPatienceEnough = new(Ids.YouTestMyPatienceEnough);
    #endregion

    #region Camp menu (party_wait)
    public static readonly TextObject PauseEnteringTown = new(Ids.PauseEnteringTown);
    public static readonly TextObject Yes = new(Ids.Yes);
    public static readonly TextObject No = new(Ids.No);
    public static readonly TextObject PartyObjective = new(Ids.PartyObjective);
    public static readonly TextObject ArmyObjective = new(Ids.ArmyObjective);
    public static readonly TextObject EnlistmentTime = new(Ids.EnlistmentTime);
    public static readonly TextObject DaysInService = new(Ids.DaysInService);
    public static readonly TextObject Rank = new(Ids.Rank);
    public static readonly TextObject Formation = new(Ids.Formation);
    public static readonly TextObject Experience = new(Ids.Experience);
    public static readonly TextObject Duty = new(Ids.Duty);
    public static readonly TextObject FormationHorseArcher = new(Ids.FormationHorseArcher);
    public static readonly TextObject FormationCavalry = new(Ids.FormationCavalry);
    public static readonly TextObject FormationRanged = new(Ids.FormationRanged);
    public static readonly TextObject FormationInfantry = new(Ids.FormationInfantry);
    public static readonly TextObject TheEnemyLordHatesYou = new(Ids.TheEnemyLordHatesYou);
    public static readonly TextObject ThisWillHarmYourRelations = new(Ids.ThisWillHarmYourRelations);
    public static readonly TextObject CanOnlyServeLordsPart = new(Ids.CanOnlyServeLordsPart);
    public static readonly TextObject Holding = new(Ids.Holding);
    public static readonly TextObject UnknownBehavior = new(Ids.UnknownBehavior);
    public static readonly TextObject Travelling = new(Ids.Travelling);
    public static readonly TextObject Patrolling = new(Ids.Patrolling);
    public static readonly TextObject GatheringArmy = new(Ids.GatheringArmy);
    public static readonly TextObject TravellingToASettlement = new(Ids.TravellingToASettlement);
    public static readonly TextObject PartyWaitLeave = new(Ids.PartyWaitLeave);
    public static readonly TextObject HighestRankReached = new(Ids.HighestRankReached);
    public static readonly TextObject TermOfServiceCompleted = new(Ids.TermOfServiceCompleted);
    public static readonly TextObject Reputation = new(Ids.Reputation);
    public static readonly TextObject OtherKingdoms = new(Ids.OtherKingdoms);
    public static readonly TextObject IfYouEnlistAgainYour = new(Ids.IfYouEnlistAgainYour);
    public static readonly TextObject TournamentDaytimeOnly = new(Ids.TournamentDaytimeOnly);
    public static readonly TextObject NotWhileUnderSiege = new(Ids.NotWhileUnderSiege);
    #endregion

    #region Reputation
    public static readonly TextObject ReputationUnknown = new(Ids.ReputationUnknown);
    public static readonly TextObject ReputationKnown = new(Ids.ReputationKnown);
    public static readonly TextObject ReputationTrusted = new(Ids.ReputationTrusted);
    public static readonly TextObject ReputationValued = new(Ids.ReputationValued);
    public static readonly TextObject ReputationFavoured = new(Ids.ReputationFavoured);
    public static readonly TextObject ResultRepYourKills = new(Ids.ResultRepYourKills);
    public static readonly TextObject ResultRepEnemyLords = new(Ids.ResultRepEnemyLords);
    public static readonly TextObject ResultRepYourMen = new(Ids.ResultRepYourMen);
    public static readonly TextObject ResultRepBattleWon = new(Ids.ResultRepBattleWon);
    public static readonly TextObject ResultRepStrongerEnemy = new(Ids.ResultRepStrongerEnemy);
    public static readonly TextObject ResultRepSiegeWon = new(Ids.ResultRepSiegeWon);
    #endregion

    #region Reform party
    public static readonly TextObject ReformPartyWon = new(Ids.ReformPartyWon);
    public static readonly TextObject ReformBlockedDeserter = new(Ids.ReformBlockedDeserter);
    public static readonly TextObject ReformBlockedCannotLead = new(Ids.ReformBlockedCannotLead);
    public static readonly TextObject ReformReactionBlunder = new(Ids.ReformReactionBlunder);
    public static readonly TextObject ReformObjectionShame = new(Ids.ReformObjectionShame);
    public static readonly TextObject ReformFailShame = new(Ids.ReformFailShame);
    public static readonly TextObject ReformObjectionCost = new(Ids.ReformObjectionCost);
    public static readonly TextObject ReformFailCost = new(Ids.ReformFailCost);
    public static readonly TextObject ReformObjectionTrust = new(Ids.ReformObjectionTrust);
    public static readonly TextObject ReformFailTrust = new(Ids.ReformFailTrust);
    #endregion

    #region Service ticks
    public static readonly TextObject EnlistmentCancelledDueToLord = new(Ids.EnlistmentCancelledDueToLord);
    #endregion

    #region Ranks, XP and duties
    public static readonly TextObject Private = new(Ids.Private);
    public static readonly TextObject Soldier = new(Ids.Soldier);
    public static readonly TextObject Corporal = new(Ids.Corporal);
    public static readonly TextObject Sergeant = new(Ids.Sergeant);
    public static readonly TextObject Veteran = new(Ids.Veteran);
    public static readonly TextObject Captain = new(Ids.Captain);
    public static readonly TextObject Champion = new(Ids.Champion);
    public static readonly TextObject AllowedAtYourRank = new(Ids.AllowedAtYourRank);
    public static readonly TextObject UnlockedByLaterRanks = new(Ids.UnlockedByLaterRanks);
    public static readonly TextObject WageAndKitADaily = new(Ids.WageAndKitADaily);
    public static readonly TextObject TownVisitsLeaveTheCamp = new(Ids.TownVisitsLeaveTheCamp);
    public static readonly TextObject BaitRunsRideOutAlone = new(Ids.BaitRunsRideOutAlone);
    public static readonly TextObject VillagerRaidsLeadTheLord = new(Ids.VillagerRaidsLeadTheLord);
    public static readonly TextObject CaravanRaidsLeadTheLord = new(Ids.CaravanRaidsLeadTheLord);
    public static readonly TextObject SergeantDutyDrillTheLord = new(Ids.SergeantDutyDrillTheLord);
    public static readonly TextObject StrategistDutyDailyTacticsXP = new(Ids.StrategistDutyDailyTacticsXP);
    public static readonly TextObject OfficerCommandAFormationAnd = new(Ids.OfficerCommandAFormationAnd);
    public static readonly TextObject BaggageTakeYourOwn = new(Ids.BaggageTakeYourOwn);
    public static readonly TextObject ChampionTheWeaponsmithGearOf = new(Ids.ChampionTheWeaponsmithGearOf);
    public static readonly TextObject SuchNewsUsuallyComesFrom = new(Ids.SuchNewsUsuallyComesFrom);
    public static readonly TextObject ItIsAnHonorMy = new(Ids.ItIsAnHonorMy);
    public static readonly TextObject IWillNotLetYou = new(Ids.IWillNotLetYou);
    public static readonly TextObject ThereIsNoOneIn = new(Ids.ThereIsNoOneIn);
    public static readonly TextObject YouHaveProvenYourselfAgain = new(Ids.YouHaveProvenYourselfAgain);
    public static readonly TextObject YouVeStoodYourGround = new(Ids.YouVeStoodYourGround);
    public static readonly TextObject TheMenSpeakWellOf = new(Ids.TheMenSpeakWellOf);
    public static readonly TextObject YouHaveBledForThis = new(Ids.YouHaveBledForThis);
    public static readonly TextObject TheYoungerSoldiersLookTo = new(Ids.TheYoungerSoldiersLookTo);
    public static readonly TextObject ThankYouIWillNot = new(Ids.ThankYouIWillNot);
    public static readonly TextObject WordCameDownFromThe = new(Ids.WordCameDownFromThe);
    public static readonly TextObject WellLookAtYouThe = new(Ids.WellLookAtYouThe);
    public static readonly TextObject IRememberWhenYouCouldn = new(Ids.IRememberWhenYouCouldn);
    public static readonly TextObject TheYoungerOnesAlreadyLook = new(Ids.TheYoungerOnesAlreadyLook);
    public static readonly TextObject AndOneMoreThingYou = new(Ids.AndOneMoreThingYou);
    public static readonly TextObject YouHaveAlsoEarnedMy = new(Ids.YouHaveAlsoEarnedMy);
    public static readonly TextObject AndIfYouVeA = new(Ids.AndIfYouVeA);
    public static readonly TextObject YouMayAlsoRideOut = new(Ids.YouMayAlsoRideOut);
    public static readonly TextObject AndTheLordTrustsYou = new(Ids.AndTheLordTrustsYou);
    public static readonly TextObject IAlsoTrustYouWith = new(Ids.IAlsoTrustYouWith);
    public static readonly TextObject EnemyCaravansTooNowWhen = new(Ids.EnemyCaravansTooNowWhen);
    public static readonly TextObject YouMayNowLeadMy = new(Ids.YouMayNowLeadMy);
    public static readonly TextObject TheLordAlsoSaysYou = new(Ids.TheLordAlsoSaysYou);
    public static readonly TextObject IfThereIsABlade = new(Ids.IfThereIsABlade);
    public static readonly TextObject AndYouMayKeepAnother = new(Ids.AndYouMayKeepAnother);
    public static readonly TextObject YouMayAlsoKeepAnother = new(Ids.YouMayAlsoKeepAnother);
    public static readonly TextObject YouCanAskTheLord = new(Ids.YouCanAskTheLord);
    public static readonly TextObject YouMayNowAskMe = new(Ids.YouMayNowAskMe);
    public static readonly TextObject TheLordMayEvenWant = new(Ids.TheLordMayEvenWant);
    public static readonly TextObject IfYouHaveAHead = new(Ids.IfYouHaveAHead);
    public static readonly TextObject HearMeWellForThis = new(Ids.HearMeWellForThis);
    public static readonly TextObject YouMayAlsoRecruitMen = new(Ids.YouMayAlsoRecruitMen);
    public static readonly TextObject GruntWorkHaulingDiggingAnd = new(Ids.GruntWorkHaulingDiggingAnd);
    public static readonly TextObject GuardDutyYouStandWatch = new(Ids.GuardDutyYouStandWatch);
    public static readonly TextObject CookYouFeedTheCamp = new(Ids.CookYouFeedTheCamp);
    public static readonly TextObject SurgeonYouTendTheParty = new(Ids.SurgeonYouTendTheParty);
    public static readonly TextObject EngineerThePartyReliesOn = new(Ids.EngineerThePartyReliesOn);
    public static readonly TextObject QuartermasterYouKeepTheParty = new(Ids.QuartermasterYouKeepTheParty);
    public static readonly TextObject ScoutYouLeadTheScouting = new(Ids.ScoutYouLeadTheScouting);
    public static readonly TextObject SergeantYouDrillTheMen = new(Ids.SergeantYouDrillTheMen);
    public static readonly TextObject StrategistYouSpendYourDays = new(Ids.StrategistYouSpendYourDays);
    public static readonly TextObject ArtisanYouWorkWithThe = new(Ids.ArtisanYouWorkWithThe);
    public static readonly TextObject ProvisionerYouKnowABuyer = new(Ids.ProvisionerYouKnowABuyer);
    public static readonly TextObject DiplomatYouSpeakForThe = new(Ids.DiplomatYouSpeakForThe);
    public static readonly TextObject SuttlerWithAFewPack = new(Ids.SuttlerWithAFewPack);
    public static readonly TextObject FirstMateYouKeepThe = new(Ids.FirstMateYouKeepThe);
    public static readonly TextObject NavigatorYouChartTheCourse = new(Ids.NavigatorYouChartTheCourse);
    public static readonly TextObject NoDutyYouPassThe = new(Ids.NoDutyYouPassThe);
    #endregion

    #region Wages
    public static readonly TextObject IOnlyDidMyDuty = new(Ids.IOnlyDidMyDuty);
    public static readonly TextObject KillPayUnpaidUnderstand = new(Ids.KillPayUnpaidUnderstand);
    #endregion

    #region Gear and weaponsmith
    public static readonly TextObject ForYouTheFinestThe = new(Ids.ForYouTheFinestThe);
    public static readonly TextObject CommanderTheBetterPiecesAre = new(Ids.CommanderTheBetterPiecesAre);
    public static readonly TextObject AnotherFreshOneTakeWhat = new(Ids.AnotherFreshOneTakeWhat);
    public static readonly TextObject StillInOnePieceI = new(Ids.StillInOnePieceI);
    public static readonly TextObject AVeteranKitForA = new(Ids.AVeteranKitForA);
    public static readonly TextObject WeaponsmithBaggageAll = new(Ids.WeaponsmithBaggageAll);
    public static readonly TextObject WeaponsmithBaggageIssueStays = new(Ids.WeaponsmithBaggageIssueStays);
    #endregion

    #region Desertion
    public static readonly TextObject HearMeOutMyLord = new(Ids.HearMeOutMyLord);
    public static readonly TextObject IHaveNoExcuseMy = new(Ids.IHaveNoExcuseMy);
    public static readonly TextObject IForgaveYouOnceI = new(Ids.IForgaveYouOnceI);
    public static readonly TextObject ThreeRoundsOfArgumentHis = new(Ids.ThreeRoundsOfArgumentHis);
    public static readonly TextObject InMyCampDesertersHang = new(Ids.InMyCampDesertersHang);
    public static readonly TextObject ITakeNoJoyIn = new(Ids.ITakeNoJoyIn);
    public static readonly TextObject YouSworeAnOathUnder = new(Ids.YouSworeAnOathUnder);
    public static readonly TextObject ThatChangesNothing = new(Ids.ThatChangesNothing);
    public static readonly TextObject IfILetThisPass = new(Ids.IfILetThisPass);
    public static readonly TextObject TheMenWouldSeeOnly = new(Ids.TheMenWouldSeeOnly);
    public static readonly TextObject AndWhyShouldIEver = new(Ids.AndWhyShouldIEver);
    public static readonly TextObject TrustIsEarnedNotBegged = new(Ids.TrustIsEarnedNotBegged);
    public static readonly TextObject TheGatesAreShut = new(Ids.TheGatesAreShut);
    #endregion

    #region Cavalry sortie
    public static readonly TextObject CavalryDetachment = new(Ids.CavalryDetachment);
    #endregion

    #region Bait run
    public static readonly TextObject TheBanditsDidNotFall = new(Ids.TheBanditsDidNotFall);
    public static readonly TextObject YouTookSomeMinorInjuries = new(Ids.YouTookSomeMinorInjuries);
    #endregion

    #region Wanderer conversations
    public static readonly TextObject BodyHead = new(Ids.BodyHead);
    public static readonly TextObject BodyArm = new(Ids.BodyArm);
    public static readonly TextObject BodyNeck = new(Ids.BodyNeck);
    public static readonly TextObject BodyChest = new(Ids.BodyChest);
    public static readonly TextObject BodyLeg = new(Ids.BodyLeg);
    public static readonly TextObject BodyFoot = new(Ids.BodyFoot);
    public static readonly TextObject BodyHand = new(Ids.BodyHand);
    public static readonly TextObject BodyBack = new(Ids.BodyBack);
    #endregion

    #region Perks
    public static readonly TextObject PerkBowHeadshotXp = new(Ids.PerkBowHeadshotXp);
    public static readonly TextObject PerkMountedCrossbowXp = new(Ids.PerkMountedCrossbowXp);
    public static readonly TextObject PerkCrossbowHeadshotXp = new(Ids.PerkCrossbowHeadshotXp);
    #endregion

    #region Starting options
    public static readonly TextObject StartingAllegiance = new(Ids.StartingAllegiance);
    public static readonly TextObject WhileWarRagedOnIn = new(Ids.WhileWarRagedOnIn);
    public static readonly TextObject StartingExperience = new(Ids.StartingExperience);
    public static readonly TextObject ThroughBattleYouDistinguishedYourself = new(Ids.ThroughBattleYouDistinguishedYourself);
    #endregion

    #region Own troops training
    public static readonly TextObject YouCannotPayTheArena = new(Ids.YouCannotPayTheArena);
    #endregion

    #region Event: bandit ambush
    public static readonly TextObject SoundTheAlarmWeAre = new(Ids.SoundTheAlarmWeAre);
    public static readonly TextObject WhereDidTheyComeFrom = new(Ids.WhereDidTheyComeFrom);
    public static readonly TextObject BanditAmbushParty = new(Ids.BanditAmbushParty);
    #endregion

    #region Event: extortion by deserters
    public static readonly TextObject MenWeWillBeStaying = new(Ids.MenWeWillBeStaying);
    public static readonly TextObject DesertersParty = new(Ids.DesertersParty);
    public static readonly TextObject ThankYouSoMuchFor = new(Ids.ThankYouSoMuchFor);
    #endregion

    #region Event: illegal poachers
    public static readonly TextObject MenReadyYourWeaponsI = new(Ids.MenReadyYourWeaponsI);
    public static readonly TextObject TimeToTeachThoseBastards = new(Ids.TimeToTeachThoseBastards);
    public static readonly TextObject PoachersParty = new(Ids.PoachersParty);
    #endregion

    #region Event: rival gang
    public static readonly TextObject QuickGoldYouSaySign = new(Ids.QuickGoldYouSaySign);
    public static readonly TextObject IDonTWantAny = new(Ids.IDonTWantAny);
    public static readonly TextObject AFewOfTheMen = new(Ids.AFewOfTheMen);
    #endregion

    #region Event: town robber
    public static readonly TextObject LeadTheWay = new(Ids.LeadTheWay);
    public static readonly TextObject IAmASoldierNot = new(Ids.IAmASoldierNot);
    public static readonly TextObject IMFineIM = new(Ids.IMFineIM);
    public static readonly TextObject DonTFeelBadThe = new(Ids.DonTFeelBadThe);
    #endregion

    #region Event: train troops
    public static readonly TextObject OfCourseMyLord = new(Ids.OfCourseMyLord);
    public static readonly TextObject ICanTTurnA = new(Ids.ICanTTurnA);
    public static readonly TextObject JustDoingMyJob = new(Ids.JustDoingMyJob);
    public static readonly TextObject IAmSorryMyLord = new(Ids.IAmSorryMyLord);
    #endregion

    #region Arena: train with troops
    public static readonly TextObject TrainingMelee = new(Ids.TrainingMelee);
    public static readonly TextObject TrainingBow = new(Ids.TrainingBow);
    public static readonly TextObject TrainingCrossbow = new(Ids.TrainingCrossbow);
    public static readonly TextObject TrainingCavalry = new(Ids.TrainingCavalry);
    public static readonly TextObject TrainingThrowing = new(Ids.TrainingThrowing);
    public static readonly TextObject YouWinIGiveUp = new(Ids.YouWinIGiveUp);
    public static readonly TextObject OuchThatReallyHurtI = new(Ids.OuchThatReallyHurtI);
    public static readonly TextObject YouJustGotLuckyI = new(Ids.YouJustGotLuckyI);
    public static readonly TextObject IAmGoingToBe = new(Ids.IAmGoingToBe);
    public static readonly TextObject WellFoughtFriend = new(Ids.WellFoughtFriend);
    public static readonly TextObject IShouldnTHaveAgreed = new(Ids.IShouldnTHaveAgreed);
    public static readonly TextObject AhhhIThinkThatBroke = new(Ids.AhhhIThinkThatBroke);
    public static readonly TextObject IDidnTExpectTraining = new(Ids.IDidnTExpectTraining);
    public static readonly TextObject NoFairYouCheated = new(Ids.NoFairYouCheated);
    public static readonly TextObject IYield = new(Ids.IYield);
    public static readonly TextObject SelectTrainingType = new(Ids.SelectTrainingType);
    public static readonly TextObject SelectOpponentOrder = new(Ids.SelectOpponentOrder);
    public static readonly TextObject OrderXpNote = new(Ids.OrderXpNote);
    public static readonly TextObject OrderWeakestFirst = new(Ids.OrderWeakestFirst);
    public static readonly TextObject OrderFromMyRank = new(Ids.OrderFromMyRank);
    public static readonly TextObject OrderStrongestFirst = new(Ids.OrderStrongestFirst);
    public static readonly TextObject OrderLadder = new(Ids.OrderLadder);
    public static readonly TextObject OrderMixed = new(Ids.OrderMixed);
    public static readonly TextObject OrderGreenOnly = new(Ids.OrderGreenOnly);
    public static readonly TextObject OrderWeakestFirstHint = new(Ids.OrderWeakestFirstHint);
    public static readonly TextObject OrderFromMyRankHint = new(Ids.OrderFromMyRankHint);
    public static readonly TextObject OrderStrongestFirstHint = new(Ids.OrderStrongestFirstHint);
    public static readonly TextObject OrderLadderHint = new(Ids.OrderLadderHint);
    public static readonly TextObject OrderMixedHint = new(Ids.OrderMixedHint);
    public static readonly TextObject OrderHeroesLast = new(Ids.OrderHeroesLast);
    public static readonly TextObject OrderHeroesFirst = new(Ids.OrderHeroesFirst);
    public static readonly TextObject IShouldStopBeforeI = new(Ids.IShouldStopBeforeI);
    public static readonly TextObject DoYouWantToEnd = new(Ids.DoYouWantToEnd);
    public static readonly TextObject TheMenNeedTimeTo = new(Ids.TheMenNeedTimeTo);
    #endregion

    #region Arena: recruit training
    public static readonly TextObject TrainingCompleted = new(Ids.TrainingCompleted);
    public static readonly TextObject LeaveArena = new(Ids.LeaveArena);
    public static readonly TextObject LeavingBeforeTrainingIsComplete = new(Ids.LeavingBeforeTrainingIsComplete);
    public static readonly TextObject IMHereToTeach = new(Ids.IMHereToTeach);
    #endregion

    #region Healing
    public static readonly TextObject ServingAsSoldierBase = new(Ids.ServingAsSoldierBase);
    public static readonly TextObject MedicineSkill = new(Ids.MedicineSkill);
    public static readonly TextObject InSettlement = new(Ids.InSettlement);
    #endregion

    #region Party roles
    public static readonly TextObject RoleScout = new(Ids.RoleScout);
    public static readonly TextObject RoleQuartermaster = new(Ids.RoleQuartermaster);
    public static readonly TextObject RoleSurgeon = new(Ids.RoleSurgeon);
    public static readonly TextObject RoleEngineer = new(Ids.RoleEngineer);
    public static readonly TextObject RoleFirstMate = new(Ids.RoleFirstMate);
    public static readonly TextObject RoleNavigator = new(Ids.RoleNavigator);
    #endregion

    #region Patches
    public static readonly TextObject YouCannotRetreatFromThis = new(Ids.YouCannotRetreatFromThis);
    public static readonly TextObject ClassInfantry = new(Ids.ClassInfantry);
    public static readonly TextObject ClassArchers = new(Ids.ClassArchers);
    public static readonly TextObject ClassCavalry = new(Ids.ClassCavalry);
    public static readonly TextObject ClassHorseArchers = new(Ids.ClassHorseArchers);
    public static readonly TextObject ClassSkirmishers = new(Ids.ClassSkirmishers);
    public static readonly TextObject ClassHeavyInfantry = new(Ids.ClassHeavyInfantry);
    public static readonly TextObject ClassLightCavalry = new(Ids.ClassLightCavalry);
    public static readonly TextObject ClassHeavyCavalry = new(Ids.ClassHeavyCavalry);
    public static readonly TextObject SoldierWage = new(Ids.SoldierWage);
    public static readonly TextObject NegotiatedPay = new(Ids.NegotiatedPay);
    public static readonly TextObject EnlistedSoldierWages = new(Ids.EnlistedSoldierWages);
    public static readonly TextObject MainPartyFoodShare = new(Ids.MainPartyFoodShare);
    public static readonly TextObject VanillaPartySpeed = new(Ids.VanillaPartySpeed);
    public static readonly TextObject VanillaTroopsInArmy = new(Ids.VanillaTroopsInArmy);
    public static readonly TextObject VanillaTotal = new(Ids.VanillaTotal);
    public static readonly TextObject VanillaNoShips = new(Ids.VanillaNoShips);
    public static readonly TextObject VanillaFleetCondition = new(Ids.VanillaFleetCondition);
    #endregion

    #region Equipment selector
    public static readonly TextObject CardType = new(Ids.CardType);
    public static readonly TextObject CardSpeed = new(Ids.CardSpeed);
    public static readonly TextObject CardDamage = new(Ids.CardDamage);
    public static readonly TextObject CardAccuracy = new(Ids.CardAccuracy);
    public static readonly TextObject CardStackAmount = new(Ids.CardStackAmount);
    public static readonly TextObject CardCulture = new(Ids.CardCulture);
    public static readonly TextObject CardNoCulture = new(Ids.CardNoCulture);
    public static readonly TextObject CardSelect = new(Ids.CardSelect);
    public static readonly TextObject CardPreview = new(Ids.CardPreview);
    public static readonly TextObject CardRequires = new(Ids.CardRequires);
    public static readonly TextObject CardMountTier = new(Ids.CardMountTier);
    public static readonly TextObject CardChargeDamage = new(Ids.CardChargeDamage);
    public static readonly TextObject CardManeuver = new(Ids.CardManeuver);
    public static readonly TextObject CardMountType = new(Ids.CardMountType);
    public static readonly TextObject CardClass = new(Ids.CardClass);
    public static readonly TextObject CardWeaponTier = new(Ids.CardWeaponTier);
    public static readonly TextObject CardSwingSpeed = new(Ids.CardSwingSpeed);
    public static readonly TextObject CardLength = new(Ids.CardLength);
    public static readonly TextObject CardHandling = new(Ids.CardHandling);
    public static readonly TextObject CardWeaponLength = new(Ids.CardWeaponLength);
    public static readonly TextObject CardAmmoLimit = new(Ids.CardAmmoLimit);
    public static readonly TextObject CardArmorTier = new(Ids.CardArmorTier);
    public static readonly TextObject CardHorseArmor = new(Ids.CardHorseArmor);
    public static readonly TextObject CardArmArmor = new(Ids.CardArmArmor);
    public static readonly TextObject SelectEquipment = new(Ids.SelectEquipment);
    public static readonly TextObject SwitchCharacter = new(Ids.SwitchCharacter);
    public static readonly TextObject CopyEquipment = new(Ids.CopyEquipment);
    public static readonly TextObject SelectCharacterSToEquip = new(Ids.SelectCharacterSToEquip);
    public static readonly TextObject SelectorContinue = new(Ids.SelectorContinue);
    #endregion

    #region Training HUD
    public static readonly TextObject PressUToSwitchCharacters = new(Ids.PressUToSwitchCharacters);
    public static readonly TextObject PressHToToggleAuto = new(Ids.PressHToToggleAuto);
    public static readonly TextObject AutoTrainIsOnPress = new(Ids.AutoTrainIsOnPress);
    public static readonly TextObject PressTabToEndThe = new(Ids.PressTabToEndThe);
    #endregion

    #region Recruit training HUD
    public static readonly TextObject WinBoutsWithYourRecruits = new(Ids.WinBoutsWithYourRecruits);
    public static readonly TextObject TrainingCompletePressTabTo = new(Ids.TrainingCompletePressTabTo);
    public static readonly TextObject AllRecruitsAreDownPress = new(Ids.AllRecruitsAreDownPress);
    public static readonly TextObject PressTabToLeaveThe = new(Ids.PressTabToLeaveThe);
    #endregion

    internal static class Ids
    {
        #region Settings (MCM)
        public const string ModName = "{=FLT0000870}Serve as Soldier";
        public const string GroupNewGame = "{=FLT0000871}New game";
        public const string AllegianceAndExperienceScreensEnabledSetting = "{=FLT0000872}Allegiance and Experience screens";
        public const string AllegianceAndExperienceScreensEnabledHint = "{=FLT0000873}Character creation ends with two more screens: pick a kingdom and one of its troops to start with matching skills, reputation and renown. You are not enlisted yet, talk to a lord to enlist. Off = you start as in the base game. [Default: enabled]";
        public const string GroupRanks = "{=FLT0000874}Ranks";
        public const string DailyXPSetting = "{=FLT0000875}Daily XP";
        public const string DailyXPHint = "{=FLT0000876}Service XP you get every day while you serve. Service XP raises your rank. [Default: 32]";
        public const string Level1XPSetting = "{=FLT0000877}XP for rank 2";
        public const string Level1XPHint = "{=FLT0000878}You reach rank 2 once you have more service XP than this. Keep it higher than the number for the rank before. [Default: 1840]";
        public const string Level2XPSetting = "{=FLT0000879}XP for rank 3";
        public const string Level2XPHint = "{=FLT0000880}You reach rank 3 once you have more service XP than this. Keep it higher than the number for the rank before. [Default: 3750]";
        public const string Level3XPSetting = "{=FLT0000881}XP for rank 4";
        public const string Level3XPHint = "{=FLT0000882}You reach rank 4 once you have more service XP than this. Keep it higher than the number for the rank before. [Default: 6230]";
        public const string Level4XPSetting = "{=FLT0000883}XP for rank 5";
        public const string Level4XPHint = "{=FLT0000884}You reach rank 5 once you have more service XP than this. Keep it higher than the number for the rank before. [Default: 9870]";
        public const string Level5XPSetting = "{=FLT0000885}XP for rank 6";
        public const string Level5XPHint = "{=FLT0000886}You reach rank 6 once you have more service XP than this. Keep it higher than the number for the rank before. [Default: 14780]";
        public const string Level6XPSetting = "{=FLT0000887}XP for rank 7";
        public const string Level6XPHint = "{=FLT0000888}You reach rank 7 once you have more service XP than this. Keep it higher than the number for the rank before. [Default: 20940]";
        public const string VassalageOfferEnabledSetting = "{=FLT0000889}Vassalage offer";
        public const string VassalageOfferEnabledHint = "{=FLT0000890}At the highest rank, valued by the kingdom and favoured by your lord, the ruler offers you vassalage. Off = the ruler never makes the offer and you can serve on as long as you like. An offer already made stays open. [Default: enabled]";
        public const string GroupRandomEvents = "{=FLT0000891}Random events";
        public const string BanditAmbushEnabledSetting = "{=FLT0000892}Bandit ambush";
        public const string BanditAmbushEnabledHint = "{=FLT0000893}Bandits can ambush your lord's party on the march. [Default: enabled]";
        public const string BanditAmbushChanceSetting = "{=FLT0000894}Bandit ambush: 1 in N per hour";
        public const string BanditAmbushChanceHint = "{=FLT0000895}Chance every hour while your lord is on the march. 2500 = 1 in 2500. A higher number makes it rarer. [Default: 2500]";
        public const string RivalGangEnabledSetting = "{=FLT0000896}Rival gang";
        public const string RivalGangEnabledHint = "{=FLT0000897}A gang leader can ask for your help against a rival gang when your lord enters a town. [Default: enabled]";
        public const string RivalGangChanceSetting = "{=FLT0000898}Rival gang: chance (%)";
        public const string RivalGangChanceHint = "{=FLT0000899}Chance each time your lord enters a town. [Default: 5]";
        public const string TownRobberEnabledSetting = "{=FLT0000900}Town robber";
        public const string TownRobberEnabledHint = "{=FLT0000901}A shop owner can call for help against a gang leader's thugs when your lord enters a town. [Default: enabled]";
        public const string TownRobberChanceSetting = "{=FLT0000902}Town robber: chance (%)";
        public const string TownRobberChanceHint = "{=FLT0000903}Chance each time your lord enters a town. [Default: 5]";
        public const string ExtortionByDesertersEnabledSetting = "{=FLT0000904}Extortion by deserters";
        public const string ExtortionByDesertersEnabledHint = "{=FLT0000905}Deserters can threaten a village your lord enters. Your lord's party waits for them there, and you fight in its ranks. [Default: enabled]";
        public const string ExtortionByDesertersChanceSetting = "{=FLT0000906}Extortion by deserters: chance (%)";
        public const string ExtortionByDesertersChanceHint = "{=FLT0000907}Chance each time your lord enters a village. [Default: 5]";
        public const string IllegalPoachersEnabledSetting = "{=FLT0000908}Illegal poachers";
        public const string IllegalPoachersEnabledHint = "{=FLT0000909}Poachers can turn up in a village your lord enters, and you fight them beside your lord's men. [Default: enabled]";
        public const string IllegalPoachersChanceSetting = "{=FLT0000910}Illegal poachers: chance (%)";
        public const string IllegalPoachersChanceHint = "{=FLT0000911}Chance each time your lord enters a village. [Default: 2]";
        public const string TrainTroopsEnabledSetting = "{=FLT0000912}Train the recruits";
        public const string TrainTroopsEnabledHint = "{=FLT0000913}You can be told to train the recruits when your lord enters a town. [Default: enabled]";
        public const string TrainTroopsChanceSetting = "{=FLT0000914}Train the recruits: chance (%)";
        public const string TrainTroopsChanceHint = "{=FLT0000915}Chance each time your lord enters a town with enough healthy recruits in the party. [Default: 5]";
        public const string AbandonedOrphanEnabledSetting = "{=FLT0000916}Abandoned orphan";
        public const string AbandonedOrphanEnabledHint = "{=FLT0000917}You can find an orphan after your lord's side has raided a village. [Default: enabled]";
        public const string AbandonedOrphanChanceSetting = "{=FLT0000918}Abandoned orphan: chance (%)";
        public const string AbandonedOrphanChanceHint = "{=FLT0000919}Chance each time your lord's side completes a raid on a village. [Default: 10]";
        public const string AllowEventBattleSkipSetting = "{=FLT0000920}Retreat from random event battles";
        public const string AllowEventBattleSkipHint = "{=FLT0000921}You can retreat from the battles of random events. [Default: enabled]";
        public const string GroupBattlesAndGear = "{=FLT0000922}Battles and gear";
        public const string LordBattleRenownEnabledSetting = "{=FLT0000923}Renown and influence from your lord's battles";
        public const string LordBattleRenownEnabledHint = "{=FLT0000924}You also get the renown and influence the base game gives for a won battle of your lord. The mod's own renown for your kills is always yours. [Default: disabled]";
        public const string EventBattleRenownEnabledSetting = "{=FLT0000925}Renown and influence from your own fights";
        public const string EventBattleRenownEnabledHint = "{=FLT0000926}The same for your own fights: cavalry raids and the fights of some random events (town robber, rival gang, illegal poachers). [Default: disabled]";
        public const string AllowMultipleShieldsSetting = "{=FLT0000927}Several shields from the weaponsmith";
        public const string AllowMultipleShieldsHint = "{=FLT0000928}You can take a shield for every weapon slot. Off = one shield per character as in the base game, a new shield replaces the one worn. [Default: disabled]";
        public const string GroupOther = "{=FLT0000929}Other";
        public const string OwnTroopsTrainingEnabledSetting = "{=FLT0000930}Train your troops (while not enlisted)";
        public const string OwnTroopsTrainingEnabledHint = "{=FLT0000931}The arena menu of towns has \"Train your troops\": your own troops spar with you for a fee to the arena master. [Default: enabled]";
        public const string ShowPerkMessagesSetting = "{=FLT0000932}Perk messages";
        public const string ShowPerkMessagesHint = "{=FLT0000933}A chat line names the perk each time one of its Serve as Soldier effects is applied. Frequent battle effects are added up into one line per perk when the battle ends. [Default: enabled]";
        public const string GroupTechnicalSettings = "{=FLT0000934}Technical settings";
        public const string TimeTraceLogSetting = "{=FLT0000935}Time trace log";
        public const string TimeTraceLogHint = "{=FLT0000936}Writes every time change, menu and battle end while enlisted to the log file. Large log, only for reports about time or pause problems (English only). [Default: disabled]";
        public const string LoggingEnabledSetting = "{=FLT0000937}Logging for debugging";
        public const string LoggingEnabledHint = "{=FLT0000938}Logging for debugging (English only). Turn it on before you repeat a problem you want to report. [Default: disabled]";
        #endregion

        #region Shared
        public const string TheMenHaveTrainedToday = "{=FLT0000469}The men have trained today already. Come back tomorrow.";
        public const string YouAreTooBadlyHurt = "{=FLT0000470}You are too badly hurt to train.";
        public const string NotPossibleAtSea = "{=FLT0000570}Not possible at sea.";
        public const string LordEnlistLater = "{=FLT0000425}Let me think on it, my lord.";
        public const string LordEnlistStandardPay = "{=FLT0000534}Then standard pay it is.";
        public const string GenderShe = "{=FLT0000357}She";
        public const string GenderHe = "{=FLT0000358}He";
        public const string TonightTheFirstRoundIs = "{=FLT0000467}Tonight, the first round is on me.";
        public const string Continue = "{=FLT0000077}Continue";
        public const string RivalGangLeaderParty = "{=FLT0000162}{RIVAL_GANG_LEADER}'s Party";
        public const string GladICouldHelp = "{=FLT0000159}Glad I could help.";
        public const string TrainWithTroops = "{=FLT0000267}Train with troops";
        public const string TrainRecruitsMission = "{=FLT0000269}Train recruits mission";
        #endregion

        #region Enlist and leave service
        public const string YourBelongingsGoToThe = "{=FLT0000685}Your belongings go to the baggage train for safekeeping. You get them back when your lord lets you go; they are lost if your service ends any other way.";
        public const string TheBelongingsYouLeftWith = "{=FLT0000733}The belongings you left with the baggage train are lost.";
        public const string HasEnlistedAtTierDue = "{=FLT0000026}{HERO} has enlisted at tier {TIER} due to high reputation with the {FACTION}";
        public const string EnlistedAtPastRank = "{=FLT0000830}{HERO} has enlisted at tier {TIER}, the rank last held in {LORD}'s service.";
        public const string EnlistedBelowPastRank = "{=FLT0000831}{HERO} has enlisted at tier {TIER}, one rank below the last held in {LORD}'s service: the way it ended is not forgotten.";
        public const string EnlistedByTransfer = "{=FLT0000862}{HERO} has enlisted at tier {TIER}, on the strength of the service under {OLD_LORD}.";
        public const string EnlistTroopsTaken = "{=FLT0000828}Your men will fall in with mine. Below an officer's rank, you lead no troops of your own.";
        public const string PardonTroopsTaken = "{=FLT0000829}Below an officer's rank you lead no troops of your own: your men now serve in {LORD}'s party.";
        public const string YouWishedToSpeakWith = "{=FLT0000539}You wished to speak with me, {HERO}?";
        public const string YouOnlyJustTookMy = "{=FLT0000541}You only just took my coin, and already you want to leave? You signed on for {TERM} days. Back to your post, soldier.";
        public const string YouSworeToServeUntil = "{=FLT0000542}You swore to serve until your term is up, {DAYS} more days. If you want out early, pay back what your keep and training have cost me: {AMOUNT}{COIN}.";
        public const string ICanIllSpareAn = "{=FLT0000543}I can ill spare an officer with {DAYS} days of the term still to serve. You have earned the right to ask, so go if you must, but I will not forget it.";
        public const string MyLordIAskTo = "{=FLT0000540}My lord, I ask to be released from your service.";
        public const string AskLeaveUnpaid = "{=FLT0000867}My coffers are empty, and you have gone without your pay. I cannot hold you to your oath when I have not kept my own word. Go, if you wish. You owe me nothing.[if:convo_grave]";
        public const string AskLeavePay = "{=FLT0000544}Here is the coin. Release me.";
        public const string AskLeaveGo = "{=FLT0000546}Thank you, my lord. I will go.";
        public const string AskLeavePlea = "{=FLT0000631}Hear me out, my lord. There is a better way to part.";
        public const string AskLeaveServe = "{=FLT0000545}Then I will serve out my term.";
        public const string AskLeaveStay = "{=FLT0000547}On second thought, I will stay.";
        public const string DischargePleaLost = "{=FLT0000632}My answer stands. The terms are as I told you.[if:convo_grave]";
        public const string DischargePleaBlunder = "{=FLT0000633}Enough! Back to your post, and do not trouble me with this again for {DAYS} days.[if:convo_stern]";
        public const string DischargePleaHintRelation = "{=FLT0000634}Three rounds of argument. Win, and you leave with his good will instead of {RELATION} relation. Once per term; a blunder costs {BLUNDER} relation and bars you from asking for {DAYS} days.";
        public const string DischargePleaHintPayment = "{=FLT0000635}Three rounds of argument. Win, and you leave without paying. Once per term; a blunder costs {BLUNDER} relation and bars you from asking for {DAYS} days.";
        public const string VeryWellGoWithMy = "{=FLT0000636}Very well. Go with my blessing, and remember this house kindly when you have men of your own.[if:convo_calm_friendly]";
        public const string VeryWellYouHaveServed = "{=FLT0000637}Very well. You have served me honestly. Go, and keep your coin.[if:convo_calm_friendly]";
        public const string AnOfficerWhoLeavesIn = "{=FLT0000638}An officer who leaves in the middle of a campaign unsettles the whole camp. The men will ask why.[if:convo_thinking]";
        public const string YouSignedOnForMore = "{=FLT0000639}You signed on for {DAYS} more days. A soldier keeps his word, or he is no soldier at all.[if:convo_thinking]";
        public const string AnOathIsAnOath = "{=FLT0000640}An oath is an oath.";
        public const string IHaveKeptMyWord = "{=FLT0000641}I have kept my word every day I served. I ask you to release me from it, not to let me break it.";
        public const string WordCameFromHomeMy = "{=FLT0000642}Word came from home, my lord. My family needs me. I would not ask otherwise.";
        public const string MyPlaceWillBeFilled = "{=FLT0000643}My place will be filled before nightfall. I have trained the men who will step into it.";
        public const string ISpentYearsMakingAn = "{=FLT0000644}I spent years making an officer of you. Who repays that?[if:convo_grave]";
        public const string YourKeepAndYourTraining = "{=FLT0000645}Your keep and your training have cost me {AMOUNT}{COIN}. Who repays that if you walk away?[if:convo_grave]";
        public const string BoastsDoNotSettleAccounts = "{=FLT0000646}Boasts do not settle accounts.";
        public const string CountThePlunderIBrought = "{=FLT0000647}Count the plunder I brought in and the ransoms I won you. That debt is paid, and then some.";
        public const string AGenerousLordIsRemembered = "{=FLT0000648}A generous lord is remembered by every man he lets go in peace. Men will flock to such a banner.";
        public const string EveryBattleIFoughtFor = "{=FLT0000649}Every battle I fought for you paid that debt in blood.";
        public const string AndIfINeedYour = "{=FLT0000650}And if I need your sword again?[if:convo_thinking]";
        public const string PromisesAreCheap = "{=FLT0000651}Promises are cheap.";
        public const string ThenSendWordAndI = "{=FLT0000652}Then send word and I will come. You have my oath on it.";
        public const string ThenYouWillFindMe = "{=FLT0000653}Then you will find me ready, with men of my own behind me.";
        public const string IWillSpeakWellOf = "{=FLT0000654}I will speak well of you in every tavern from here to the coast. Good soldiers will seek out your banner.";
        public const string YouDoNotHave = "{=FLT0000548}You do not have {AMOUNT}{COIN}.";
        public const string YourTermOfDaysIs = "{=FLT0000001}{HERO}, your term of {TERM} days is served. You may retire with honor and keep your gear, but I have need of good soldiers. Sign on for another term and I will pay you {AMOUNT} {COIN}.";
        public const string IWillReEnlist = "{=FLT0000002}I will re-enlist.";
        public const string IWillSignOnAgain = "{=FLT0000536}I will sign on again, if my pay goes up.";
        public const string ReenlistRetire = "{=FLT0000003}I will retire.";
        public const string DoNotTakeTooLong = "{=FLT0000426}Do not take too long. I will ask again in a few days.";
        #endregion

        #region Lord dialogs
        public const string OkayYouCanDoThat = "{=FLT0000052}Okay, you can do that.";
        public const string StandardPayAtYourRank = "{=FLT0000524}Standard pay at your rank is {WAGE}{COIN} a day, for a term of {TERM} days.";
        public const string LordEnlist = "{=FLT0000015}I want to serve in your warband as a soldier.";
        public const string LordEnlistRefuseCrime = "{=FLT0000016}There is no way I would let a wanted criminal like you join my ranks.";
        public const string LordEnlistRefuseRelation = "{=FLT0000017}I don't want you in my warband. You and I don't get along.";
        public const string LordEnlistAgree = "{=FLT0000525}Agreed. I am ready to serve.";
        public const string LordEnlistBargain = "{=FLT0000526}Standard pay? I am worth more than that.";
        public const string LordEnlistWalkAway = "{=FLT0000535}Then I will find another lord.";
        public const string LordEnlistWelcome = "{=FLT0000527}Then welcome to my warband. Fall in with the others.";
        public const string TheNobleHasNoParty = "{=FLT0000329}The noble has no party to join.";
        public const string TheNobleDoesNotLead = "{=FLT0000330}The noble does not lead the party.";
        public const string CanTEnlistWithMercenary = "{=FLT0000331}Can't enlist with mercenary clan.";
        public const string TheNobleDoesNotBelong = "{=FLT0000332}The noble does not belong to a kingdom.";
        public const string VassalOffer = "{=FLT0000018}About that lordship you offered me...";
        public const string VassalOfferFief = "{=FLT0000005}I will grant you the settlement of {FIEF} as your personal fief as a reward for your service.";
        public const string VassalNoFiefTooFew = "{=FLT0000786}I cannot give you a castle. My clan holds too few, and I will not strip my own kin of the walls that shelter them.";
        public const string VassalNoFiefNotNow = "{=FLT0000787}I cannot give you a castle today. The castles my clan could spare are my seat, under siege, already promised, or awaiting the council's judgement.";
        // Vanilla lines (LordConversationsCampaignBehavior): the game's own translations apply.
        public const string VassalOathAsk = "{=2c7dIRla}You are known as a brave {?PLAYER.GENDER}warrior{?}warrior{\\?} and a fine leader of men, {PLAYER.NAME}. I shall be pleased to accept your sword into my service, if you are ready to swear homage to me.";
        public const string VassalOathWiseThing = "{=dT3cdDSg}You have done a wise thing, {PLAYER.NAME}. Serve me well and I promise, you will rise high.";
        public const string VassalOathRepeat = "{=54PbMkNw}Good. Then repeat the words of the oath with me: {OATH_LINE_1}";
        public const string VassalRelayThanks = "{=W7C30eri}Thank you, {?CONVERSATION_NPC.GENDER}madame{?}sir{\\?}. It was an honour to serve you..";
        public const string VassalRelayFarewell = "{=ZMbvMK6K}Farewell then, {PLAYER.NAME}, and good luck go with you.";
        public const string IReceivedAMessageFrom = "{=FLT0000010}{HERO}, I received a message from {KING}, the leader of our kingdom.  {KING_GENDER_PRONOUN} would like to speak with you personally about offering you a lordship in our kingdom.  You have the permission to leave my warband.";
        public const string IWouldRatherStayHere = "{=FLT0000011}I would rather stay here.";
        public const string YouHaveShownYourselfTo = "{=FLT0000004}{HERO}, you have shown yourself to be a warrior with no equal.  Hundreds of my enemies have died by your hands.  I need people like you in my kingdom.  I am willing to make you a vassal of my realm.  I will give you a generous bonus if you agree.";
        public const string IWillGrantYouA = "{=FLT0000009}I will grant you a sum of {AMOUNT} {COIN} as a reward for your service.";
        public const string MyPlaceIsAsA = "{=FLT0000006}My place is as a soldier on the battlefield.";
        public const string TalkToMeAgainIf = "{=FLT0000007}Talk to me again if you change your mind.";
        public const string ItWouldBeAnHonor = "{=FLT0000008}It would be an honor to serve you my liege.";
        public const string YouHaveDoneWellIn = "{=FLT0000281}{HERO}, you have done well in capturing the enemy!  Surely this calls for a reward.  What do you desire?";
        public const string CaptureRewardGold = "{=FLT0000282}Gold{COIN}, please.";
        public const string CaptureRewardPromotion = "{=FLT0000283}A promotion would be nice.";
        public const string EnlistmentXpGained = "{=FLT0000284}{AMOUNT} enlistment Xp gained";
        public const string IHeardYouAreNot = "{=FLT0000050}{HERO}, I heard you are not happy with your current assignment.  What would you rather do instead?";
        public const string IWantToLeadThe = "{=FLT0000063}[Role] I want to lead the scouting expeditions.";
        public const string IWantToManageLogistics = "{=FLT0000065}[Role] I want to manage logistics.";
        public const string IWantToTakeCare = "{=FLT0000069}[Role] I want to take care of the wounded.";
        public const string IWantToBuildWar = "{=FLT0000067}[Role] I want to build war machines.";
        public const string IWantToKeepThe = "{=FLT0000443}[Role] I want to keep the ships and their crews in order.";
        public const string IWantToChartThe = "{=FLT0000444}[Role] I want to chart the course at sea.";
        public const string IWantToDrillThe = "{=FLT0000057}[Role] I want to drill the troops.";
        public const string IWantToDoManual = "{=FLT0000053}[Training] I want to do manual labor.";
        public const string IWantToDoGuard = "{=FLT0000054}[Training] I want to do guard duty.";
        public const string IWantToPrepareThe = "{=FLT0000055}[Training] I want to prepare the meals.";
        public const string IWantToWorkWith = "{=FLT0000291}[Training] I want to work with the smiths.";
        public const string IWantToMakeSure = "{=FLT0000292}[Training] I want to make sure the men have everything they need.";
        public const string IWantToTradeWith = "{=FLT0000297}[Training] I want to trade with the soldiers.";
        public const string IWantToDiscussWar = "{=FLT0000071}[Training] I want to discuss war strategies.";
        public const string IWouldLikeToSpeak = "{=FLT0000293}[Training] I would like to speak on the lord's behalf.";
        public const string IWillContinueInMy = "{=FLT0000298}I will continue in my current role.";
        public const string NoNeedToWasteMy = "{=FLT0000299}No need to waste my time then.";
        public const string DutyNeedsSkill = "{=FLT0000455}Needs {SKILL} {VALUE}.";
        public const string DutyNeedsRelation = "{=FLT0000456}Needs relation {VALUE} with your lord.";
        public const string DutyNeedsRelationOrCharm = "{=FLT0000457}Needs more relation with your lord or more Charm.";
        public const string DutyNeedsTier = "{=FLT0000454}Needs tier {TIER}.";
        public const string DutySkillComparison = "{=FLT0000453}Your {SKILL}: {PLAYER_SKILL}. {LORD}: {LORD_SKILL}.";
        public const string RealEffectScout = "{=FLT0000445}Real effect: the lord's party travels, spots enemies and reads tracks with your Scouting and Scout perks.";
        public const string RealEffectQuartermaster = "{=FLT0000446}Real effect: the lord's party uses your Steward and Quartermaster perks for food use, troop wages and battle morale.";
        public const string RealEffectSurgeon = "{=FLT0000447}Real effect: the lord's party uses your Medicine and Surgeon perks, so more of its troops are wounded instead of killed.";
        public const string RealEffectEngineer = "{=FLT0000448}Real effect: the lord's party uses your Engineering and Engineer perks to build siege engines and wage sieges.";
        public const string RealEffectFirstMate = "{=FLT0000449}Real effect: the lord's ships use your Boatswain and First Mate perks. Boatswain XP from ship damage and repairs.";
        public const string RealEffectNavigator = "{=FLT0000450}Real effect: the lord's party uses your Shipmaster and Navigator perks at sea. Shipmaster XP while sailing.";
        public const string RealEffectSergeant = "{=FLT0000451}Real effect: the lord's troops get daily XP from your drills. Daily Leadership XP for you.";
        public const string TrainingOnlyEffect = "{=FLT0000452}Training only, no effect on the party: daily {SKILL} XP.";
        public const string LordTalkCampaign = "{=FLT0000397}How goes the campaign, my lord?";
        public const string LordTalkStanding = "{=FLT0000398}How do I stand with you, my lord?";
        public const string LordTalkOrders = "{=FLT0000399}Any orders for me, my lord?";
        public const string AhWalkWithMe = "{=FLT0000402}Ah, {HERO}. Walk with me.";
        public const string SoldierSpeakQuickly = "{=FLT0000400}Soldier. Speak quickly.";
        public const string WhatIsIt = "{=FLT0000401}{HERO}. What is it?";
        public const string QuietForNowUseIt = "{=FLT0000406}Quiet, for now. Use it to train.";
        public const string TheWallsWillFallIt = "{=FLT0000405}The walls will fall. It is only a matter of time and blood.";
        public const string WeMarchWithArmyStay = "{=FLT0000404}We march with {ARMY_LEADER}'s army. Stay close to the banner.";
        public const string WeAreAtWarWith = "{=FLT0000403}We are at war with {ENEMIES}. Keep your blade sharp.";
        public const string YouAreOneOfMy = "{=FLT0000409}You are one of my best, {HERO}. Do not think I have forgotten it.";
        public const string YouHaveServedWellI = "{=FLT0000408}You have served well. I have noticed.";
        public const string YouDoYourDutyLittle = "{=FLT0000407}You do your duty. Little more, as yet.";
        public const string TheLatrinesWillNotDig = "{=FLT0000411}The latrines will not dig themselves, and the palisade needs stakes. Get to it.";
        public const string KeepYourEyesOnThe = "{=FLT0000412}Keep your eyes on the road tonight. I do not want to wake up to enemy riders in the camp.";
        public const string TheMenFightOnTheir = "{=FLT0000413}The men fight on their stomachs. Make sure they have something hot tonight.";
        public const string ThereAreWoundedInThe = "{=FLT0000415}There are wounded in the tents. See to them before the fever does.";
        public const string LookOverTheSiegeGear = "{=FLT0000416}Look over the siege gear and the carts. I want everything ready to move.";
        public const string CountTheStoresAndThe = "{=FLT0000417}Count the stores and the pay chests. I want no surprises when the men ask for their coin.";
        public const string TakeYourRidersAheadAnd = "{=FLT0000418}Take your riders ahead and find me the enemy before he finds us.";
        public const string CheckTheRiggingAndThe = "{=FLT0000441}Check the rigging and the hulls before we sail. I want no leaks at sea.";
        public const string PlotUsACourseI = "{=FLT0000442}Plot us a course. I want to make landfall before the weather turns.";
        public const string DrillTheNewMenI = "{=FLT0000410}Drill the new men; I want them ready before the next fight.";
        public const string JoinMeInTheTent = "{=FLT0000419}Join me in the tent tonight. I want your thoughts on our next move.";
        public const string HalfTheSpearsInThis = "{=FLT0000420}Half the spears in this camp are cracked. Get the smiths working.";
        public const string FindMeWhatWeAre = "{=FLT0000421}Find me what we are missing, and don't tell me where it came from.";
        public const string ThereAreVillageHeadmenTo = "{=FLT0000422}There are village headmen to speak with. Remind them whose banner protects them.";
        public const string KeepYourWaresFairI = "{=FLT0000423}Keep your wares fair. I will not have my soldiers fleeced in my own camp.";
        public const string FindSomethingUsefulToDo = "{=FLT0000424}Find something useful to do, or I will find it for you.";
        #endregion

        #region Pay bargain
        public const string EnoughYouHaggleLikeA = "{=FLT0000604}Enough! You haggle like a fishwife at market. Standard pay, and count yourself lucky I still offer it.[if:convo_stern]";
        public const string ThreeRoundsOfArgumentThe = "{=FLT0000605}Three rounds of argument. The better they go, the bigger the raise ({MIN}–{MAX}%). Not convinced: {FAIL} relation; a blunder: {BLUNDER}.";
        public const string MyOfficersAreAlreadyPaid = "{=FLT0000606}My officers are already paid better than most knights' sons. What more could you want?[if:convo_thinking]";
        public const string EveryVeteranInMyRanks = "{=FLT0000607}Every veteran in my ranks swears he is worth twice his pay. Why are you any different?[if:convo_thinking]";
        public const string YouHaveNotBledFor = "{=FLT0000608}You have not bled for me yet. Why should I pay you more than the next farm boy who wanders into camp?[if:convo_thinking]";
        public const string WordsIHaveHeardThem = "{=FLT0000609}Words. I have heard them all before.";
        public const string AskYourSergeantsWhoHeld = "{=FLT0000610}Ask your sergeants who held the line when it wavered. I fight where the fighting is thickest.";
        public const string TheMenListenToMe = "{=FLT0000611}The men listen to me. Pay me well, and they will see that good service is rewarded.";
        public const string ALordWhoRewardsHis = "{=FLT0000612}A lord who rewards his best soldiers never lacks for them. Men talk around the campfires, my lord.";
        public const string MyCoffersAreThinnerThan = "{=FLT0000613}My coffers are thinner than you think. Every denar I spend on you is one I cannot spend on bread for the men.[if:convo_grave]";
        public const string IKeepCarefulAccountsShow = "{=FLT0000614}I keep careful accounts. Show me how this raise pays for itself.[if:convo_thinking]";
        public const string WarEatsGoldFasterThan = "{=FLT0000615}War eats gold faster than it eats men. Why should I spend more of it on you?[if:convo_thinking]";
        public const string ThatDoesNotFillMy = "{=FLT0000616}That does not fill my coffers.";
        public const string AFewDenarsMoreFor = "{=FLT0000617}A few denars more for me cost far less than training a man to take my place.";
        public const string PayMeWhatIAm = "{=FLT0000618}Pay me what I am worth, and I will earn it back twice over in plunder and ransoms.";
        public const string OtherLordsHaveMadeMe = "{=FLT0000619}Other lords have made me offers, my lord. I would rather stay under your banner, if you make it worth my while.";
        public const string WhateverIPayYouI = "{=FLT0000620}Whatever I pay you, I must pay every man of your rank. I will not play favourites.[if:convo_thinking]";
        public const string RaiseYourPayAndHalf = "{=FLT0000621}Raise your pay, and half the camp will be at my tent by morning with their hands out.[if:convo_thinking]";
        public const string NoIWillNotSet = "{=FLT0000622}No. I will not set that example.";
        public const string ThenLetThemEarnIt = "{=FLT0000623}Then let them earn it as I have. A raise for the best will make the rest fight harder.";
        public const string CallItPayForMy = "{=FLT0000624}Call it pay for my rank, not a favour. Your books stay clean, and the men see a rule, not a gift.";
        public const string ThenLetItStayBetween = "{=FLT0000625}Then let it stay between us. You have my word I will not boast of it.";
        public const string SomeoneOfYourStandingIn = "{=FLT0000513}Someone of your standing, in my ranks? I would be a fool to refuse. My men could learn a great deal from you.";
        public const string IHaveHeardOfYou = "{=FLT0000512}I have heard of you. A soldier who can hold the line is worth his bread. I can use you.";
        public const string AnotherMouthToFeedYou = "{=FLT0000511}Another mouth to feed. You will march at the back, dig the latrines and do as you are told. Live long enough and you might even learn something.";
        public const string StandYourGroundWhenThe = "{=FLT0000514}Stand your ground when the arrows fly and you will do well under my banner.";
        public const string IDonTNeedHeroes = "{=FLT0000515}I don't need heroes. I need soldiers who live long enough to collect their pay.";
        public const string ILookAfterMyMen = "{=FLT0000516}I look after my men. Serve me well and you will never go hungry.";
        public const string EveryDenarIPayYou = "{=FLT0000517}Every denar I pay you is a denar I don't spend on swords. Earn it.";
        public const string SwearThatYouWillNever = "{=FLT0000518}Swear that you will never desert me, and I will take your word for it.";
        public const string IDonTCareWhat = "{=FLT0000519}I don't care what you did before. Just don't steal from me.";
        public const string WeDoNotLeaveOur = "{=FLT0000520}We do not leave our wounded behind. Remember that, and your comrades will remember you.";
        public const string DesertersHangRememberThatAnd = "{=FLT0000521}Deserters hang. Remember that and we will get along.";
        public const string IKeepCarefulAccountsYou = "{=FLT0000522}I keep careful accounts. You will be paid exactly what we agree, not a denar more.";
        public const string EnoughTalkTheMarchWon = "{=FLT0000523}Enough talk. The march won't wait for us.";
        public const string IValueYouButMy = "{=FLT0000533}I value you, but my coffers have limits. Standard pay, take it or leave it.";
        public const string NoStandardPayIsWhat = "{=FLT0000532}No. Standard pay is what every soldier of your rank gets. Take it or leave it.";
        public const string DonTPushYourLuck = "{=FLT0000531}Don't push your luck, recruit. Standard pay, take it or leave it.";
        public const string ForSomeoneOfYourStanding = "{=FLT0000530}For someone of your standing I can find {RAISE}{COIN} more a day, until your term is up.";
        public const string GoodSoldiersAreHardTo = "{=FLT0000529}Good soldiers are hard to find. {RAISE}{COIN} more a day, until your term is up.";
        public const string HaBoldWordsFromA = "{=FLT0000528}Ha! Bold words from a recruit. Fine, {RAISE}{COIN} more a day until your term is up. Make sure you are worth it.";
        #endregion

        #region Returning to a lord
        public const string ReturnRetired = "{=FLT0000751}You served out your term with honor. I will gladly have you back.";
        public const string ReturnReleased = "{=FLT0000752}I let you go once. So life outside the ranks did not suit you?";
        public const string ReturnDesertedMerciful = "{=FLT0000753}You ran from my camp in the night. I will give you one more chance, and only one.";
        public const string ReturnDesertedHarsh = "{=FLT0000754}You ran from my camp in the night. I should hang you, but I am short of spears. Put one foot wrong and you will wish I had.";
        public const string ReturnJailed = "{=FLT0000755}The last time you tried to leave my service, my men dragged you back in chains. Do not make me regret this.";
        public const string ReturnDefected = "{=FLT0000756}You went over to my enemies in the middle of a battle. I should hang you for it. One step out of line, and I will.";
        public const string ReturnLordCaptured = "{=FLT0000757}When I was taken captive, my men scattered, and you with them. It is good to see a familiar face.";
        public const string ReturnPlayerCaptured = "{=FLT0000758}We thought you dead, or sold to the slavers. It is good to see you alive.";
        public const string ReturnOther = "{=FLT0000759}We parted ways last time. It is good to see you again.";
        public const string ReturnSoon = "{=FLT0000760}You were not gone long.";
        public const string ReturnLongAway = "{=FLT0000761}It has been a long while.";
        public const string ReturnRankKept = "{=FLT0000762}You keep your old rank of {RANK}.";
        public const string ReturnRankLost = "{=FLT0000763}Your old rank of {OLD_RANK} is gone. You start again with the rank of {RANK}.";
        public const string ProbationNoPlea = "{=FLT0000764}I took you back once, against my better judgment. There will be no second chance. Take this one away!";
        public const string DesertNoHearing = "{=FLT0000765}If you are caught, {LORD} will not hear you out: you go straight to the cells.";
        public const string ResumeTermsDaysLeft = "{=FLT0000863}Your term goes on where it stopped: {DAYS} days of it are left, at {WAGE}{COIN} a day.";
        public const string ResumeTermsServed = "{=FLT0000864}Your term was served before we were parted, so we will speak of what comes next. Until then, {WAGE}{COIN} a day.";
        public const string ResumedTerm = "{=FLT0000865}{HERO} is back in {LORD}'s service. The term goes on where it stopped; the days away do not count.";
        #endregion

        #region Persuasion
        public const string PersuasionGiveUp = "{=FLT0000597}I have nothing more to say, my lord.";
        public const string PersuasionOptionLine = "{=bSo9hKwr}{PERSUASION_OPTION_LINE} {SUCCESS_CHANCE}";
        public const string PersuasionBlocked = "{=9ACJsI6S}Blocked";
        public const string HaNowThatIsAn = "{=FLT0000598}Ha! Now that is an argument I cannot easily brush aside.[if:convo_calm_friendly]";
        public const string HmThereIsSomethingIn = "{=FLT0000599}Hm. There is something in that.[if:convo_thinking]";
        public const string SilenceDoYouTakeMe = "{=FLT0000600}Silence! Do you take me for a fool?[if:convo_stern]";
        public const string EnoughIHaveHeardAll = "{=FLT0000601}Enough! I have heard all I care to hear.[if:convo_stern]";
        public const string YouTestMyPatienceEnough = "{=FLT0000602}You test my patience. Enough of this haggling![if:convo_stern]";
        public const string PersuasionRefusal = "{=FLT0000603}No. {FAIL_LINE}[if:convo_grave]";
        #endregion

        #region Camp menu (party_wait)
        public const string PauseEnteringTown = "{=FLT0000314}Pause Entering Town : ";
        public const string Yes = "{=FLT0000047}Yes";
        public const string No = "{=FLT0000048}No";
        public const string PartyObjective = "{=FLT0000101}Party Objective";
        public const string ArmyObjective = "{=FLT0000102}Army Objective";
        public const string EnlistmentTime = "{=FLT0000103}Enlistment Time";
        public const string DaysInService = "{=FLT0000461}Days in Service";
        public const string Rank = "{=FLT0000479}Rank";
        public const string Formation = "{=FLT0000105}Formation";
        public const string Experience = "{=FLT0000107}Experience";
        public const string Duty = "{=FLT0000109}Duty";
        public const string FormationHorseArcher = "{=FLT0000097}Horse Archer";
        public const string FormationCavalry = "{=FLT0000098}Cavalry";
        public const string FormationRanged = "{=FLT0000099}Ranged";
        public const string FormationInfantry = "{=FLT0000100}Infantry";
        public const string JoinEncounterWait = "{=FLT0000219}Wait in reserve";
        public const string EncounterDefect = "{=FLT0000231}Defect to other side";
        public const string TheEnemyLordHatesYou = "{=FLT0000690}The enemy lord hates you";
        public const string ThisWillHarmYourRelations = "{=FLT0000691}This will harm your relations with your current lord and faction";
        public const string CanOnlyServeLordsPart = "{=FLT0000232}Can only serve lords part of a kingdom";
        public const string Holding = "{=FLT0000079}Holding";
        public const string Engaging = "{=FLT0000080}Engaging {TARGET_PARTY}";
        public const string Chasing = "{=FLT0000081}Chasing {TARGET_PARTY}";
        public const string RunningFromToSettlement = "{=FLT0000083}Running from {TARGET_PARTY} to settlement";
        public const string Defending = "{=FLT0000084}Defending {TARGET_SETTLEMENT}";
        public const string Raiding = "{=FLT0000085}Raiding {TARGET_SETTLEMENT}";
        public const string Besieging = "{=FLT0000086}Besieging {TARGET_SETTLEMENT}";
        public const string Attacking = "{=FLT0000094}Attacking {TARGET_SETTLEMENT}";
        public const string Following = "{=FLT0000095}Following {TARGET_PARTY}";
        public const string UnknownBehavior = "{=FLT0000096}Unknown Behavior";
        public const string PatrollingAround = "{=FLT0000087}Patrolling around {TARGET_SETTLEMENT}";
        public const string Travelling = "{=FLT0000089}Travelling";
        public const string Patrolling = "{=FLT0000088}Patrolling";
        public const string GatheringArmy = "{=FLT0000090}Gathering Army";
        public const string RunningTo = "{=FLT0000091}Running to {TARGET_PARTY}";
        public const string TravellingTo = "{=FLT0000092}Travelling to {TARGET_PARTY}";
        public const string TravellingToASettlement = "{=FLT0000093}Travelling to a settlement";
        public const string RunningFrom = "{=FLT0000082}Running from {TARGET_PARTY}";
        public const string PartyLeader = "{=FLT0000359}Party Leader: {PARTY_LEADER}{newline}{PARTY_TEXT}";
        public const string PartyWaitAskAssignment = "{=FLT0000037}Ask for a different assignment";
        public const string PartyWaitTalkTo = "{=yYTotiqW}Talk\u00a0to...";
        public const string PartyWaitChangeEquipment = "{=FLT0000027}Visit Weaponsmith";
        public const string PartyWaitVisitSettlement = "{=FLT0000427}Visit {SAS_SETTLEMENT}";
        public const string PartyWaitTrain = "{=FLT0000028}Train with the troops";
        public const string PartyWaitTournament = "{=FLT0000034}Participate in tournament";
        public const string TournamentDaytimeOnly = "{=FLT0000861}Tournament fights are held only in daytime.";
        public const string NotWhileUnderSiege = "{=FLT0000866}Not while the town is under siege.";
        public const string PartyWaitBanditAttack = "{=FLT0000038}Ride out as bait for bandits";
        public const string PartyWaitVillagerAttack = "{=FLT0000184}Attack enemy villagers";
        public const string PartyWaitCaravanAttack = "{=FLT0000188}Attack the enemy caravan";
        public const string PartyWaitGivePrisoners = "{=FLT0000280}Hand over prisoners";
        public const string PartyWaitServiceRecord = "{=FLT0000549}Service record";
        public const string PartyWaitAskLeave = "{=FLT0000036}Ask commander for leave";
        public const string PartyWaitLeave = "{=FLT0000044}Abandon Party";
        public const string NotEnoughMenOrUninjured = "{=FLT0000029}Not enough men or uninjured men in lord's party";
        public const string LeaveCampTierTooLow = "{=FLT0000428}Only soldiers of tier {TIER} or higher may leave the camp.";
        public const string UnpaidLeaveHint = "{=FLT0000868}Days without pay from {LORD}'s clan: {DAYS}. You may leave now without a payment or a loss of relation.";
        public const string WillNotHearAnotherRequest = "{=FLT0000676}{LORD} will not hear another request to leave for {DAYS} more days.";
        public const string YouNeedToBeMounted = "{=FLT0000040}You need to be mounted to do this";
        public const string YouAreWounded = "{=FLT0000041}You are wounded";
        public const string ThereIsNowhereToRun = "{=FLT0000558}There is nowhere to run at sea.";
        public const string YouMeanToSlipOut = "{=FLT0000560}You mean to slip out of camp unseen. If {LORD}'s sentries catch you, you will answer to him for it. Go through with it?";
        public const string PartyWaitTalkToOtherMembers = "{=yYTotiqW}Talk to...";
        public const string YouAreWaitingInReserve = "{=FLT0000220}You are waiting in reserve";
        public const string BattleWaitBack = "{=FLT0000222}Rejoin the battle";
        public const string HighestRankReached = "{=FLT0000551}Highest rank reached";
        public const string TermOfServiceCompleted = "{=FLT0000553}Term of service: completed";
        public const string Reputation = "{=FLT0000554}Reputation";
        public const string OtherKingdoms = "{=FLT0000555}Other kingdoms";
        public const string IfYouEnlistAgainYour = "{=FLT0000556}If you enlist again with this lord, you start at the rank you last held with him, or higher if your reputation with the kingdom earns it. Leaving as a deserter costs a rank.";
        public const string ServiceRecordBack = "{=FLT0000049}Back";
        public const string NextRankXPToGo = "{=FLT0000550}Next rank: {RANK}, {XP} XP to go";
        public const string NextRankXPAndTrust = "{=FLT0000824}Next rank: {RANK}, {XP} XP to go and {BAND} reputation with {LORD}";
        public const string TermOfServiceDaysLeft = "{=FLT0000552}Term of service: {DAYS} days left";
        public const string AtReputationWithItsRuler = "{=FLT0000557}At the highest rank, {VALUED} with {KINGDOM} and {FAVOURED} with {LORD}, its ruler will offer you vassalage.";
        public const string ReputationLine = "{=FLT0000816}{NAME}: {AMOUNT} / {MAX} ({BAND})";
        public const string ReputationUnknown = "{=FLT0000811}Unknown";
        public const string ReputationKnown = "{=FLT0000812}Known";
        public const string ReputationTrusted = "{=FLT0000813}Trusted";
        public const string ReputationValued = "{=FLT0000814}Valued";
        public const string ReputationFavoured = "{=FLT0000815}Favoured";
        public const string ReturnToCamp = "{=FLT0000360}Return to camp";
        #endregion

        #region Service ticks
        public const string EnlistmentCancelledDueToLord = "{=FLT0000692}Enlistment cancelled due to lord's clan abandoning kingdom";
        public const string YouAreBackToGrunt = "{=FLT0000438}{REASON} You are back to grunt work.";
        public const string ClanCannotPayYourWages = "{=FLT0000459}{LORD}'s clan cannot pay your wages.";
        public const string UnpaidMayLeave = "{=FLT0000869}{LORD}'s clan still cannot pay your wages. Ask for leave, and you may go freely.";
        public const string HasBeenPromotedToTier = "{=FLT0000000}{HERO} has been promoted to tier {TIER}";
        #endregion

        #region Ranks, XP and duties
        public const string DutyFocusPointGained = "{=FLT0000223}One focus point gained in {SKILL} from daily assignment";
        public const string DutyAttributePointGained = "{=FLT0000224}One attribute point gained in {ATTRIBUTE} from daily assignment";
        public const string Private = "{=FLT0000472}Private";
        public const string Soldier = "{=FLT0000473}Soldier";
        public const string Corporal = "{=FLT0000474}Corporal";
        public const string Sergeant = "{=FLT0000475}Sergeant";
        public const string Veteran = "{=FLT0000476}Veteran";
        public const string Captain = "{=FLT0000477}Captain";
        public const string Champion = "{=FLT0000478}Champion";
        public const string AllowedAtYourRank = "{=FLT0000482}Allowed at your rank";
        public const string UnlockedByLaterRanks = "{=FLT0000483}Unlocked by later ranks";
        public const string RankTitleWithTier = "{=FLT0000480}{ICON}[Tier {TIER}] {RANK}";
        public const string WageAndKitADaily = "{=FLT0000485}Wage and kit: a daily wage that rises with each rank, and the weaponsmith's gear of troops up to your tier.";
        public const string TownVisitsLeaveTheCamp = "{=FLT0000486}Settlement visits: leave the camp to visit the lord's town, castle or village.";
        public const string BaitRunsRideOutAlone = "{=FLT0000580}Bait runs: ride out alone to lure nearby bandits back into the lord's army.";
        public const string VillagerRaidsLeadTheLord = "{=FLT0000591}Villager raids: lead the lord's horsemen against enemy villagers on the road.";
        public const string CaravanRaidsLeadTheLord = "{=FLT0000592}Caravan raids: lead the lord's horsemen against enemy caravans.";
        public const string CompanionsKeepUpToCompanions = "{=FLT0000487}Companions: keep up to {COUNT} companions in the lord's party, paid from your own purse.";
        public const string SergeantDutyDrillTheLord = "{=FLT0000488}Sergeant duty: drill the lord's troops (their daily XP, your Leadership XP). Needs Leadership and the lord's trust.";
        public const string StrategistDutyDailyTacticsXP = "{=FLT0000489}Strategist duty: daily Tactics XP. Needs Tactics and the lord's trust.";
        public const string OfficerCommandAFormationAnd = "{=FLT0000490}Officer: command a formation and choose it before battle, take a ship's helm, recruit troops in towns and villages, ask for the Diplomat duty, and keep your clan's full number of companions.";
        public const string BaggageTakeYourOwn = "{=FLT0000810}Baggage: take your own belongings back from the baggage train at the weaponsmith.";
        public const string ChampionTheWeaponsmithGearOf = "{=FLT0000491}Champion: the weaponsmith's gear of every troop and of the lord's nobles.";
        public const string RankWithText = "{=FLT0000484}{RANK}: {TEXT}";
        public const string SuchNewsUsuallyComesFrom = "{=FLT0000498}Such news usually comes from a soldier of higher rank, but right now there is no one in my party above you. So I am making an exception and telling you myself.";
        public const string ItIsAnHonorMy = "{=FLT0000014}It is an honor, my lord.";
        public const string IWillNotLetYou = "{=FLT0000396}I will not let you down.";
        public const string ThereIsNoOneIn = "{=FLT0000395}There is no one in this company I trust more. You will stand at my side as my champion. Take the finest gear the smiths have; you have earned it many times over.";
        public const string YouHaveProvenYourselfAgain = "{=FLT0000193}You have proven yourself again and again, on every field and in every camp. From this day you are an officer of my company.";
        public const string YouVeStoodYourGround = "{=FLT0000392}You've stood your ground in the line and haven't run yet. That's more than most recruits manage. You're no longer a raw levy. See the smiths for better gear.";
        public const string TheMenSpeakWellOf = "{=FLT0000013}The men speak well of you, and so do my sergeants. You've earned a better place in the ranks. Visit my bladesmith and armourer for your new kit.";
        public const string YouHaveBledForThis = "{=FLT0000393}You have bled for this banner more than once. From today, you are one of my seasoned soldiers. The smiths will see you properly equipped.";
        public const string TheYoungerSoldiersLookTo = "{=FLT0000394}The younger soldiers look to you when the line wavers. I am making you a veteran of this company. Go to the smiths; your gear should match your standing.";
        public const string ThankYouIWillNot = "{=FLT0000497}Thank you. I will not let you down.";
        public const string WordCameDownFromThe = "{=FLT0000493}Word came down from the lord's tent. You held the line and you didn't run, and that's more than most recruits manage. From today you're no raw levy. Go see the smiths; you've earned better than rags.";
        public const string WellLookAtYouThe = "{=FLT0000494}Well, look at you. The men speak well of you, and so do I. The order has been given: you move up in the ranks. Get to the bladesmith and the armourer for your new kit, and don't let it go to your head.";
        public const string IRememberWhenYouCouldn = "{=FLT0000495}I remember when you couldn't hold a shield straight. Now you've bled for this banner more than once, and from today you stand with the seasoned soldiers. The smiths will see you properly equipped. Make me proud.";
        public const string TheYoungerOnesAlreadyLook = "{=FLT0000496}The younger ones already look to you when the line wavers. I've seen it, and so has the lord. You are a veteran of this company now. Get to the smiths; your gear should match your standing. One day you may outrank me yet.";
        public const string AndOneMoreThingYou = "{=FLT0000501}And one more thing: you've earned the right to leave camp. When the lord's party stops at a town, castle or village, you may go in on your own. Just be back before the march.";
        public const string YouHaveAlsoEarnedMy = "{=FLT0000502}You have also earned my trust to leave the camp. When we stop at a town, castle or village, you may visit it on your own. Be back before we march.";
        public const string AndIfYouVeA = "{=FLT0000581}And if you've a fast horse and a steady nerve, you can ride out as bait now. Show yourself to the bandits nearby, let them chase you back, and the lord's men do the rest.";
        public const string YouMayAlsoRideOut = "{=FLT0000582}You may also ride out as bait. When bandits lurk nearby, show yourself, let them chase you back to us, and my men will finish them.";
        public const string AndTheLordTrustsYou = "{=FLT0000593}And the lord trusts you with the horsemen now. When enemy villagers are on the road nearby, you can lead a few riders out to take them.";
        public const string IAlsoTrustYouWith = "{=FLT0000594}I also trust you with my horsemen now. When enemy villagers pass nearby, take some riders and fall on them.";
        public const string EnemyCaravansTooNowWhen = "{=FLT0000595}Enemy caravans too, now. When one passes nearby, you can lead the lord's horsemen against it.";
        public const string YouMayNowLeadMy = "{=FLT0000596}You may now lead my horsemen against enemy caravans as well, when one passes nearby.";
        public const string TheLordAlsoSaysYou = "{=FLT0000503}The lord also says you may bring a trusted blade of your own into the ranks. A companion, mind you, paid from your own purse, not the lord's.";
        public const string IfThereIsABlade = "{=FLT0000504}If there is a blade you trust, you may bring a companion of your own into my ranks. Their pay comes from your own purse.";
        public const string AndYouMayKeepAnother = "{=FLT0000505}And you may keep another companion at your side, on your own coin as before.";
        public const string YouMayAlsoKeepAnother = "{=FLT0000506}You may also keep another companion at your side, paid from your own purse as before.";
        public const string YouCanAskTheLord = "{=FLT0000507}You can ask the lord for sergeant's duty now: drilling the new men. You'll need a firm voice and the lord's trust, but the recruits could use someone like you.";
        public const string YouMayNowAskMe = "{=FLT0000508}You may now ask me for sergeant's duty and drill the new men. Show me you can lead them, and I will trust you with it.";
        public const string TheLordMayEvenWant = "{=FLT0000509}The lord may even want you near the war table now, as a strategist, if your head for tactics is good enough.";
        public const string IfYouHaveAHead = "{=FLT0000510}If you have a head for tactics, you may now ask to serve as one of my strategists.";
        public const string HearMeWellForThis = "{=FLT0000499}Hear me well, for this matters more than any blade. An officer does not only follow the banner, an officer leads under it. In battle you will command a formation of your own and choose your place before the fight, and at sea you may take a ship's helm. The lives of the men under you are in your hands now. Do not spend them cheaply.";
        public const string YouMayAlsoRecruitMen = "{=FLT0000500}You may also recruit men in towns and villages, ask me for a diplomat's duty, and gather a full retinue of companions and kin. Their pay comes from your own purse.";
        public const string GruntWorkHaulingDiggingAnd = "{=FLT0000110}Grunt work: hauling, digging and every job nobody else wants.{newline}Daily XP: Athletics, a little Engineering.";
        public const string GuardDutyYouStandWatch = "{=FLT0000111}Guard duty: you stand watch and carry the scouts' reports to the officers.{newline}Daily XP: Scouting, a little Tactics.";
        public const string CookYouFeedTheCamp = "{=FLT0000112}Cook: you feed the camp with whatever the wagons hold.{newline}Daily XP: Steward, a little Medicine.";
        public const string SurgeonYouTendTheParty = "{=FLT0000114}Surgeon: you tend the party's wounded.{newline}Daily XP: Medicine, plus the Medicine XP the lord earns.";
        public const string EngineerThePartyReliesOn = "{=FLT0000115}Engineer: the party relies on your siegecraft for its war machines.{newline}Daily XP: Engineering, plus the Engineering XP the lord earns.";
        public const string QuartermasterYouKeepTheParty = "{=FLT0000116}Quartermaster: you keep the party supplied and the troops paid on time.{newline}Daily XP: Steward, plus the Steward XP the lord earns.";
        public const string ScoutYouLeadTheScouting = "{=FLT0000117}Scout: you lead the scouting parties, looking for enemies and safe passages.{newline}XP: the Scouting XP the lord earns.";
        public const string SergeantYouDrillTheMen = "{=FLT0000118}Sergeant: you drill the men and keep them in line.{newline}Daily XP: Leadership; the lord's troops gain XP every day.";
        public const string StrategistYouSpendYourDays = "{=FLT0000119}Strategist: you spend your days in the commander's tent planning the war.{newline}Daily XP: Tactics, plus the Tactics XP the lord earns.";
        public const string ArtisanYouWorkWithThe = "{=FLT0000300}Artisan: you work with the smiths to arm the soldiers and keep their gear in repair.{newline}Daily XP: Smithing, a little Trade.";
        public const string ProvisionerYouKnowABuyer = "{=FLT0000301}Provisioner: you know a buyer for anything, and someone who has what the men need.{newline}Daily XP: Roguery, a little Charm.";
        public const string DiplomatYouSpeakForThe = "{=FLT0000302}Diplomat: you speak for the lord with village elders, merchants and guard captains.{newline}Daily XP: a little Charm, Leadership, Steward, Trade and Tactics.";
        public const string SuttlerWithAFewPack = "{=FLT0000303}Suttler: with a few pack animals you buy the soldiers' surplus and sell them what they lack.{newline}Daily XP: Trade, a little Steward.";
        public const string FirstMateYouKeepThe = "{=FLT0000439}First mate: you keep the crew in order and the hulls patched.{newline}XP: Boatswain, from ship damage and repairs.";
        public const string NavigatorYouChartTheCourse = "{=FLT0000440}Navigator: you chart the course and read the winds.{newline}XP: Shipmaster, while sailing.";
        public const string NoDutyYouPassThe = "{=FLT0000120}No duty: you pass the idle hours drinking, gambling and chatting with the men.";
        #endregion

        #region Wages
        public const string CannotPayYouTheDenars = "{=FLT0000460}{PAYER} cannot pay you the {AMOUNT} denars you are owed.";
        public const string DenarsForThisKillKills = "{=FLT0000462}+{GOLD} denars for this kill. Kills: {KILLS}, owed after a victory: {TOTAL} denars.";
        public const string TheBattleIsLostNobody = "{=FLT0000463}The battle is lost. Nobody pays for the {KILLS} enemies you brought down.";
        public const string IWatchedYouCutThrough = "{=FLT0000464}{HERO}, I watched you cut through their ranks: {KILLS} of them fell by your hand. I am proud to have you under my banner. Take these {GOLD}{COIN}; you have earned every coin.";
        public const string OfTheEnemyFellBy = "{=FLT0000465}{HERO}! {KILLS} of the enemy fell by your hand today. {LORD} saw it himself and he is proud of you. He sent me with your share: {GOLD}{COIN}. You earned every coin.";
        public const string IOnlyDidMyDuty = "{=FLT0000466}I only did my duty.";
        public const string KillPayUnpaidOfficer = "{=FLT0000825}{HERO}, {KILLS} of the enemy fell by your hand, and I owe you {GOLD}{COIN} for it. My coffers are empty; I cannot pay you. I will not forget it: you have my thanks, and my word that your name stands high with me.";
        public const string KillPayUnpaidSoldier = "{=FLT0000826}{HERO}! {KILLS} of the enemy fell by your hand today. {LORD} saw it himself. Your share would be {GOLD}{COIN}, but his coffers are empty. He sends his thanks instead, and he will not forget it.";
        public const string KillPayUnpaidUnderstand = "{=FLT0000827}I understand. Times are hard.";
        public const string AddsDenarsToYourPay = "{=FLT0000471}{LORD} adds {GOLD} denars to your pay for this fight.";
        #endregion

        #region Gear and weaponsmith
        public const string WeaponsmithWeapon1 = "{=FLT0000337}A new weapon (slot 1, available: {WEAPON_1_COUNT})";
        public const string WeaponsmithWeapon2 = "{=FLT0000338}A new weapon (slot 2, available: {WEAPON_2_COUNT})";
        public const string WeaponsmithWeapon3 = "{=FLT0000339}A new weapon (slot 3, available: {WEAPON_3_COUNT})";
        public const string WeaponsmithWeapon4 = "{=FLT0000340}A new weapon (slot 4, available: {WEAPON_4_COUNT})";
        public const string WeaponsmithHelmet = "{=FLT0000341}A new helmet (available: {HELMET_COUNT})";
        public const string WeaponsmithCape = "{=FLT0000342}A new cape (available: {CAPE_COUNT})";
        public const string WeaponsmithBody = "{=FLT0000343}A new body armour (available: {BODY_COUNT})";
        public const string WeaponsmithGloves = "{=FLT0000344}New gloves (available: {GLOVES_COUNT})";
        public const string WeaponsmithBoots = "{=FLT0000345}New boots (available: {BOOTS_COUNT})";
        public const string WeaponsmithHorse = "{=FLT0000346}A new horse (available: {HORSE_COUNT})";
        public const string WeaponsmithHarness = "{=FLT0000347}A new horse harness (available: {HARNESS_COUNT})";
        public const string WeaponsmithNeverMind = "{=FLT0000348}Never mind";
        public const string WeaponsmithGive = "{=FLT0000349}Here you go!";
        public const string WeaponsmithMore = "{=FLT0000350}I need something else.";
        public const string WeaponsmithAskMore = "{=FLT0000351}What else do you need?";
        public const string WeaponsmithDone = "{=FLT0000352}That's all, thank you.";
        public const string ForYouTheFinestThe = "{=FLT0000391}For you, the finest the lord's coffers can buy. Name it.";
        public const string CommanderTheBetterPiecesAre = "{=FLT0000390}Commander. The better pieces are set aside for you and your retinue. What will it be?";
        public const string AnotherFreshOneTakeWhat = "{=FLT0000387}Another fresh one. Take what fits and don't lose it. What do you need?";
        public const string StillInOnePieceI = "{=FLT0000388}Still in one piece, I see. Your kit has seen some use. What do you need?";
        public const string AVeteranKitForA = "{=FLT0000389}A veteran's kit for a veteran. What can I get you?";
        public const string WeaponsmithBaggage = "{=FLT0000807}I'd like my belongings back from the baggage train.";
        public const string WeaponsmithBaggageAll = "{=FLT0000808}An officer's privilege. Here's everything of yours from the wagons.";
        public const string WeaponsmithBaggageIssueStays = "{=FLT0000809}An officer's privilege. Here's everything of yours from the wagons. The army's issue stays with the train until your service ends.";
        #endregion

        #region Desertion
        public const string SlipOutOfCampChance = "{=FLT0000559}Slip out of {LORD}'s camp. Chance to get away unseen: {CHANCE}%. Caught or not, the {FACTION} will brand you a deserter.";
        public const string YouSlippedOutOfCamp = "{=FLT0000561}You slipped out of camp unseen. The {FACTION} will remember you as a deserter.";
        public const string MySentriesDraggedYouBack = "{=FLT0000562}{HERO}. My sentries dragged you back before you were out of sight of the camp. What do you have to say for yourself?";
        public const string HearMeOutMyLord = "{=FLT0000655}Hear me out, my lord. I beg you.";
        public const string IHaveNoExcuseMy = "{=FLT0000563}I have no excuse, my lord.";
        public const string IForgaveYouOnceI = "{=FLT0000566}I forgave you once. I will not forgive you twice. Take this one away!";
        public const string DesertionPleaPardonLenient = "{=FLT0000656}You speak well, and I find that I believe you. You lose your rank, but you keep your hide and your purse. Do not make me regret this.[if:convo_calm_friendly]";
        public const string DesertionPleaPardon = "{=FLT0000564}Every man stumbles once. You will take the lash, pay for your folly and lose your rank, and then you will serve. Do not make me regret this.";
        public const string DesertionPleaJail = "{=FLT0000565}Better armies than mine hang their deserters. Count yourself lucky you will only rot in chains. Take this one away!";
        public const string DesertionPleaBlunder = "{=FLT0000657}Lies and excuses, on top of desertion? I have heard enough. Take this one away![if:convo_stern]";
        public const string ThreeRoundsOfArgumentHis = "{=FLT0000658}Three rounds of argument; his Mercy and your standing with him weigh in. Win, and he pardons you with the lash, a fine and one rank down; argue brilliantly, and only the rank. Fail, and it is the cells.";
        public const string InMyCampDesertersHang = "{=FLT0000659}In my camp, deserters hang from the nearest tree. Give me one reason the rope should wait.[if:convo_stern]";
        public const string ITakeNoJoyIn = "{=FLT0000660}I take no joy in punishing my own men. But you swore an oath under my banner and broke it in the night. Why?[if:convo_grave]";
        public const string YouSworeAnOathUnder = "{=FLT0000661}You swore an oath under my banner and broke it in the night. Why?[if:convo_grave]";
        public const string ThatChangesNothing = "{=FLT0000662}That changes nothing.";
        public const string IHaveNoExcuseFear = "{=FLT0000663}I have no excuse, my lord. Fear got the better of me for one night, and I am ashamed of it.";
        public const string IWasNotRunningMy = "{=FLT0000664}I was not running, my lord. I rode out to scout the road and lost my way in the dark.";
        public const string AskTheMenHowI = "{=FLT0000665}Ask the men how I fought at your side. One bad night does not undo all of that.";
        public const string IfILetThisPass = "{=FLT0000666}If I let this pass, half the camp will be gone by the next new moon. What would you have me tell them?[if:convo_thinking]";
        public const string TheMenWouldSeeOnly = "{=FLT0000667}The men would see only weakness.";
        public const string TellThemYouPunishedMe = "{=FLT0000668}Tell them you punished me, and spared me. They will see justice and mercy both, and follow you the more for it.";
        public const string YouAreShortOfTrained = "{=FLT0000669}You are short of trained men. The rope costs you a soldier; the lash costs you nothing.";
        public const string AHangedManFightsFor = "{=FLT0000670}A hanged man fights for no one, my lord. Let me pay my debt with my sword.";
        public const string AndWhyShouldIEver = "{=FLT0000671}And why should I ever trust you again?[if:convo_thinking]";
        public const string TrustIsEarnedNotBegged = "{=FLT0000672}Trust is earned, not begged for.";
        public const string BecauseIGiveYouMy = "{=FLT0000673}Because I give you my word, here, before your men. Break me yourself if I ever break it again.";
        public const string PutMeInTheFront = "{=FLT0000674}Put me in the front rank at the next battle. If I flinch, you may hang me with your own hands.";
        public const string BecauseIKnowWhoElse = "{=FLT0000675}Because I know who else in this camp means to run. Spare me, and you will have their names.";
        public const string YouTookTheLashAnd = "{=FLT0000567}You took the lash and lost {HP} hit points.";
        public const string YouPaidAFineOf = "{=FLT0000568}You paid a fine of {AMOUNT}{COIN}.";
        public const string YouWereDemotedTo = "{=FLT0000569}You were demoted to {RANK}.";
        public const string FleeBattleTooltip = "{=FLT0000856}Flee the battle and desert {LORD}. In the chaos no one will stop you. You keep your kit, your baggage is lost, and the {FACTION} will brand you a deserter.";
        public const string FleeBattleConfirm = "{=FLT0000857}You mean to flee the battle and leave {LORD}'s service. No one will stop you, but {LORD} and the {FACTION} will remember you as a deserter. Go through with it?";
        public const string YouFledTheBattle = "{=FLT0000858}You fled the battle. The {FACTION} will remember you as a deserter.";
        public const string TheGatesAreShut = "{=FLT0000859}The gates are shut behind the sally. There is no way out but through the enemy.";
        #endregion

        #region Cavalry sortie
        public const string YouRideOutWithOf = "{=FLT0000583}You ride out with {RIDERS} of {LORD}'s horsemen to attack the {TARGET}.";
        public const string YouRideBackToParty = "{=FLT0000584}You ride back to {LORD}'s party with the horsemen.";
        public const string SortieCallOff = "{=FLT0000585}Call off the sortie";
        public const string NoVillagersNearbyToRaid = "{=FLT0000306}No villagers nearby to raid.";
        public const string NoCaravansNearbyToRaid = "{=FLT0000307}No caravans nearby to raid.";
        public const string NotPossibleWhilePartyIs = "{=FLT0000589}Not possible while {LORD}'s party is in a settlement.";
        public const string CavalryIsNotStrongEnough = "{=FLT0000328}{LORD}'s cavalry is not strong enough: strength {STRENGTH}, needed {NEED}.";
        public const string SortieTierTooLow = "{=FLT0000590}Only soldiers of tier {TIER} or higher are trusted to lead the cavalry on such a raid.";
        public const string RaidVillagersHint = "{=FLT0000185}Lead {RIDERS} of {LORD}'s horsemen against the nearest enemy villagers ({TARGET}, {MEN} men). You ride out together, attack them, and ride back to {LORD}'s party after the fight.{newline}Cavalry strength: {STRENGTH} (villagers need {NEED}).";
        public const string RaidCaravanHint = "{=FLT0000189}Lead {RIDERS} of {LORD}'s horsemen against the nearest enemy caravan ({TARGET}, {MEN} men). You ride out together, attack it, and ride back to {LORD}'s party after the fight.{newline}Cavalry strength: {STRENGTH} (a caravan needs {NEED}).";
        public const string TheVillagersManagedToEscape = "{=FLT0000186}The villagers managed to escape";
        public const string TheCaravanManagedToEscape = "{=FLT0000190}The caravan managed to escape";
        public const string CavalryDetachment = "{=FLT0000187}Cavalry Detachment";
        public const string PartyIsInABattle = "{=FLT0000587}{LORD}'s party is in a battle. You call off the sortie and ride back with the horsemen.";
        public const string TheHorsemenRejoinedParty = "{=FLT0000588}The horsemen rejoined {LORD}'s party.";
        public const string YouCalledOffTheSortie = "{=FLT0000586}You called off the sortie. The horsemen ride back with you to {LORD}'s party.";
        #endregion

        #region Bait run
        public const string YouRideOutAloneToward = "{=FLT0000571}You ride out alone toward the {BANDITS} to bait them into chasing you.";
        public const string TheTookTheBaitYou = "{=FLT0000572}The {BANDITS} took the bait! You ride back to {LORD}'s party with them on your heels.";
        public const string BaitRunGiveUp = "{=FLT0000576}Give up and ride back";
        public const string NoBanditsNearby = "{=FLT0000305}No bandits nearby.";
        public const string BaitRunTierTooLow = "{=FLT0000579}Only soldiers of tier {TIER} or higher are trusted to ride out as bait.";
        public const string TheBanditsDidNotFall = "{=FLT0000042}The bandits did not fall for your trap.";
        public const string RideOutAloneToThe = "{=FLT0000039}Ride out alone to the nearest bandits ({BANDITS}) and let them chase you back to {LORD}'s party, where the army fights them.{newline}Chance of injury: {CHANCE}% (lower with more Tactics and closer bandits).{newline}If they catch you on the way back, you get hurt worse.{newline}Gain: Tactics experience.";
        public const string TheTookTheBaitAnd = "{=FLT0000573}The {BANDITS} took the bait and are chasing you.";
        public const string YouGaveUpAndRode = "{=FLT0000577}You gave up and rode back to {LORD}'s party.";
        public const string TheGaveUpTheChase = "{=FLT0000578}The {BANDITS} gave up the chase. You rode back to {LORD}'s party.";
        public const string TheCaughtUpWithYou = "{=FLT0000575}The {BANDITS} caught up with you. You broke free and made it back to {LORD}'s party, but lost {HP} hit points.";
        public const string YouLedTheStraightInto = "{=FLT0000574}You led the {BANDITS} straight into {LORD}'s party.";
        public const string YouTookSomeMinorInjuries = "{=FLT0000043}You took some minor injuries while being chased by bandits.";
        #endregion

        #region Wanderer conversations
        public const string BodyHead = "{=FLT0000247}head";
        public const string BodyArm = "{=FLT0000248}arm";
        public const string BodyNeck = "{=FLT0000249}neck";
        public const string BodyChest = "{=FLT0000250}chest";
        public const string BodyLeg = "{=FLT0000251}leg";
        public const string BodyFoot = "{=FLT0000252}foot";
        public const string BodyHand = "{=FLT0000253}hand";
        public const string BodyBack = "{=FLT0000254}back";
        public const string HireWanderer = "{=FLT0000234}I can use someone like you in my retinue.";
        public const string BuyOutWanderer = "{=FLT0000860}{?SAS_PATRON.GENDER}Lady{?}Lord{\\?} {SAS_PATRON.NAME} pays for your sword. What would it take to buy out your contract?";
        public const string CompanionHireResponseA = "{=FLT0000235}Sorry, but I am happy with serving lord {LORD}.";
        public const string CompanionHireResponseB = "{=FLT0000236}Sorry, but you and I simply don't get along.";
        public const string CompanionHireResponseC = "{=FLT0000237}Sure, but I don't come cheap.  I need enough gold to pay off current enlistment contract with {LORD} and I want a bit extra leftover for myself.  In total, I need {GOLD}{COIN}.";
        public const string CompanionHireResponseD = "{=FLT0000238}Sure, but I don't come cheap.  In total, I need {GOLD}{COIN}.";
        public const string HireWanderer2ResponseA = "{=EiFPu9Np}Right... {GOLD_AMOUNT} Here you are.";
        public const string HireWanderer2ResponseB = "{=65UMAav2}I can't afford that just now.";
        public const string WandererTavernDrinks = "{=FLT0000239}Let's go for a round of drinks at the tavern!  I will pay!";
        public const string WandererTavernDrinksResponseA = "{=FLT0000240}What exactly are you planning?  Are you trying to slip some poison in to my drink or steal my coin purse when I am passed out.  I can tell you are up to no good.  Now if you don't have anything else to say, get out of my sight.";
        public const string WandererTavernDrinksResponseB = "{=FLT0000241}I appreciate the offer, but if I drink anymore the commander will have my hide.";
        public const string WandererTavernDrinksResponseD = "{=FLT0000243}Thank you captain, but if I drink anymore, I won't be able to complete my duties.";
        public const string WandererTavernDrinksResponseC = "{=FLT0000242}It has been ages since I gotten a decent drink!  Let's go!";
        public const string WandererSurgeon = "{=FLT0000244}You seem injured.  Let me bandage your wounds.  I am the camp surgeon after all.";
        public const string WandererSurgeonResponseA = "{=FLT0000245}You worthless layabout!  Where were you when - Never mind.  Hurry up and get it done already!";
        public const string WandererSurgeonResponseB = "{=FLT0000246}Can you take a look at my {BODY_PART}?  It is in a lot of pain.";
        public const string PrisonerHire = "{=FLT0000275}How would you like to work for me instead?  Maybe this bag of {GOLD}{COIN} will persuade you?";
        public const string PrisonerHireResponseA = "{=FLT0000276}How can I say no to such a generous offer.  You have yourself a deal!";
        public const string PrisonerHireResponseB = "{=FLT0000277}You can not buy my loyalty with gold!";
        #endregion

        #region Reform party
        public const string ReformPartyStart = "{=FLT0000353}My lord, your banner belongs in the field, not on a wall. Raise your men again, and I will march under you.";
        public const string ReformPartyWon = "{=FLT0000354}Very well. I will raise my banner again, and you will march under it.[if:convo_calm_friendly]";
        public const string ReformPartyHint = "{=FLT0000832}Three rounds of argument. Win, and he raises a new party and you enlist with him. Lose, and he will not hear it again for {DAYS} days; a blunder also costs {BLUNDER} relation.";
        public const string ReformBlockedDeserter = "{=FLT0000833}He has not forgotten how your last service with him ended.";
        public const string ReformBlockedTrust = "{=FLT0000834}He would stake a new party only on a man he trusts: {BAND} reputation ({NEEDED}) with him. Yours: {AMOUNT}.";
        public const string ReformBlockedRefused = "{=FLT0000835}He refused you not long ago. Ask again in {DAYS} days.";
        public const string ReformBlockedPartyLimit = "{=FLT0000836}{CLAN} already leads as many parties as it can ({LIMIT}).";
        public const string ReformBlockedCannotLead = "{=FLT0000837}He cannot lead a party at the moment.";
        public const string ReformPartyLost = "{=FLT0000838}No. I will not raise a party on words alone.[if:convo_grave]";
        public const string ReformPartyBlunder = "{=FLT0000839}Enough! You forget your place. Leave me.[if:convo_stern]";
        public const string ReformReactionBlunder = "{=FLT0000840}You dare lecture me about my own banner?[if:convo_stern]";
        public const string ReformObjectionShame = "{=FLT0000841}My last campaign ended badly, and the men who followed me paid for it. Why should I lead again?";
        public const string ReformFailShame = "{=FLT0000842}Words do not bring back the dead.";
        public const string ReformObjectionCost = "{=FLT0000843}A new party costs gold: men, horses, food and wages. Gold I may not have.";
        public const string ReformFailCost = "{=FLT0000844}Fine words do not fill a war chest.";
        public const string ReformObjectionTrust = "{=FLT0000845}And why should I trust you to stand by me this time?";
        public const string ReformFailTrust = "{=FLT0000846}I have heard such promises before.";
        public const string ReformArgumentStandAgain = "{=FLT0000847}A lord who hides behind walls is forgotten. Stand again, and the men will follow.";
        public const string ReformArgumentOath = "{=FLT0000848}You swore to defend this realm. That oath did not end with one lost battle.";
        public const string ReformArgumentLesson = "{=FLT0000849}We know now how they fight. Next time we choose the ground.";
        public const string ReformArgumentPlunder = "{=FLT0000850}A party in the field pays for itself: loot, ransoms and the ruler's favour.";
        public const string ReformArgumentPayWell = "{=FLT0000851}Men remember a lord who paid them well. They will come back to your banner.";
        public const string ReformArgumentRivals = "{=FLT0000852}While you sit here, your rivals take the fiefs and the glory that should be yours.";
        public const string ReformArgumentKeptFaith = "{=FLT0000853}I served you faithfully before. I will do so again.";
        public const string ReformArgumentFirstDay = "{=FLT0000854}I will be the first in the line and the last to leave the field.";
        public const string ReformArgumentKnowYourMen = "{=FLT0000855}I know your ways and your men. You will not start from nothing.";
        #endregion

        #region Perks
        public const string PerkTournamentXp = "{=FLT0000205}Serve As Soldier : Winning tournaments while enlisted grants {PERCENT}% more Xp for promotions.";
        public const string PerkDamageXpFactor = "{=FLT0000206}Serve As Soldier : Damage is multiplied by {FACTOR} when calculating skill Xp gains during training.";
        public const string PerkTwoHandedKnockDownRenown = "{=FLT0000207}Serve As Soldier : Knock downs with two-handed weapons in battle grant {RENOWN} renown.";
        public const string PerkLowHpMeleeKillRenown = "{=FLT0000208}Serve As Soldier : Melee kills in battle while below {PERCENT}% HP grant {RENOWN} renown.";
        public const string PerkPolearmKnockBackRenown = "{=FLT0000209}Serve As Soldier : Knock backs with polearm thrusts in battle while on foot grant {RENOWN} renown.";
        public const string PerkWagesIncreased = "{=FLT0000210}Serve As Soldier : Wages earned increased by {PERCENT}%.";
        public const string PerkBowKillRenown = "{=FLT0000211}Serve As Soldier : Kills with a bow in battle grant {RENOWN} renown.";
        public const string PerkBowHeadshotXp = "{=FLT0000212}Serve As Soldier : Headshots with a bow in battle grant doubled skill Xp.";
        public const string PerkLongCrossbowShotXp = "{=FLT0000213}Serve As Soldier : Crossbow shots in battle that hit from over {DISTANCE} meters away grant doubled skill Xp.";
        public const string PerkMountedCrossbowXp = "{=FLT0000214}Serve As Soldier : Crossbow shots in battle while mounted grant doubled skill Xp.";
        public const string PerkThrowingHeroKill = "{=FLT0000215}Serve As Soldier : Killing an enemy hero with a throwing weapon in battle earns a {GOLD} gold bounty from your lord's clan.";
        public const string PerkThrowingTrainingKillRenown = "{=FLT0000216}Serve As Soldier : Kills with throwing weapons during training grant {RENOWN} renown.";
        public const string PerkLordReputationFactor = "{=FLT0000374}Serve As Soldier : Lord reputation earned in battle while enlisted is multiplied by {FACTOR}.";
        public const string PerkCrossbowHeadshotXp = "{=FLT0000375}Serve As Soldier : Headshots with a crossbow in battle grant doubled skill Xp.";
        public const string PerkCrossbowKillRenown = "{=FLT0000376}Serve As Soldier : Kills with a crossbow in battle grant {RENOWN} renown.";
        public const string PerkKillRenownIncreased = "{=FLT0000377}Serve As Soldier : Renown from kills in battle while enlisted increased by {PERCENT}%.";
        public const string PerkExtraServiceXp = "{=FLT0000378}Serve As Soldier : Grants {XP} extra service Xp per day while enlisted.";
        public const string PerkSergeantDutyTroopXp = "{=FLT0000379}Serve As Soldier : On Sergeant duty, the lord's troops get {XP} more Xp per day.";
        public const string PerkLordTroopsXp = "{=FLT0000380}Serve As Soldier : The lord's troops get {XP} Xp per day while you are enlisted.";
        public const string PerkLordTroopsUpToTierXp = "{=FLT0000381}Serve As Soldier : The lord's troops up to tier {TIER} get {XP} Xp per day while you are enlisted.";
        public const string PerkArmyDailyChance = "{=FLT0000382}Serve As Soldier : While the lord's party is in an army, {PERCENT}% daily chance of +1 relation with a random lord of that army.";
        public const string PerkSameGenderReputation = "{=FLT0000383}Serve As Soldier : Reputation earned with a lord of your gender while enlisted increased by {PERCENT}%.";
        public const string PerkOppositeGenderReputation = "{=FLT0000384}Serve As Soldier : Reputation earned with a lord of the opposite gender while enlisted increased by {PERCENT}%.";
        public const string PerkPrisonerGold = "{=FLT0000385}Serve As Soldier : Gold for handing enemy hero prisoners to your lord increased by {PERCENT}%.";
        public const string PerkSortieReward = "{=FLT0000386}Serve As Soldier : Defeating villagers or a caravan in a cavalry sortie grants you {PERCENT}% of the value they carried.";
        public const string PerkMeleeOnFootServiceXp = "{=FLT0000775}Serve As Soldier : Melee hits and kills in battle while on foot grant {PERCENT}% more service Xp.";
        public const string PerkMovingTargetCrossbowXp = "{=FLT0000776}Serve As Soldier : Crossbow hits in battle on an enemy moving faster than {SPEED} meters per second grant doubled skill Xp.";
        public const string PerkRecruitTrainingProgress = "{=FLT0000777}Serve As Soldier : In the recruit training event, your side's hits and kills give {PERCENT}% more training progress.";
        public const string PerkLongThrowXp = "{=FLT0000778}Serve As Soldier : Throwing weapon hits in battle from over {DISTANCE} meters away grant doubled skill Xp.";
        public const string PerkEasierArguments = "{=FLT0000779}Serve As Soldier : Your arguments in the pay bargain, desertion plea and discharge plea are easier.";
        public const string PerkSergeantDutyVeteranXp = "{=FLT0000780}Serve As Soldier : On Sergeant duty, the lord's troops of tier {TIER} and above get {XP} more Xp per day.";
        public const string PerkVillageNotableRelation = "{=FLT0000781}Serve As Soldier : Beating the deserters or the poachers in a village grants +{RELATION} relation with a notable there.";
        public const string PerkAlleyFightReward = "{=FLT0000782}Serve As Soldier : Gold from the town robber and rival gang events and Roguery Xp from the rival gang event increased by {PERCENT}%.";
        public const string PerkMessageOtherHero = "{=FLT0000766}{PERK} ({HERO})";
        public const string PerkMessageTimes = "{=FLT0000767}{PERK} ×{COUNT}";
        public const string PerkMessageRenown = "{=FLT0000768}{PERK}: +{AMOUNT} renown";
        public const string PerkMessageGold = "{=FLT0000769}{PERK}: +{AMOUNT} gold";
        public const string PerkMessageServiceXp = "{=FLT0000770}{PERK}: +{AMOUNT} service Xp";
        public const string PerkMessageLordReputation = "{=FLT0000771}{PERK}: +{AMOUNT} reputation with {LORD}";
        public const string PerkMessageRelation = "{=FLT0000772}{PERK}: +{AMOUNT} relation with {LORD}";
        public const string PerkMessageTroopXp = "{=FLT0000773}{PERK}: +{AMOUNT} Xp for {LORD}'s troops";
        public const string PerkMessageSkillXpHits = "{=FLT0000774}{PERK}: extra skill Xp (hits: {COUNT})";
        public const string PerkMessageSkillXp = "{=FLT0000783}{PERK}: +{AMOUNT} {SKILL} Xp";
        public const string PerkMessageTrainingProgress = "{=FLT0000784}{PERK}: +{AMOUNT} training progress";
        public const string PerkMessageEasierArguments = "{=FLT0000785}{PERK}: your arguments are easier";
        #endregion

        #region Starting options
        public const string StartingAllegiance = "{=FLT0000285}Allegiance";
        public const string WhileWarRagedOnIn = "{=FLT0000286}While war raged across the land, you fought for the forces of";
        public const string YouFoughtInTheService = "{=FLT0000287}You fought in the service of {LEADER} and the lords of the {KINGDOM}";
        public const string StartingExperience = "{=FLT0000288}Experience";
        public const string ThroughBattleYouDistinguishedYourself = "{=FLT0000289}Through battle you distinguished yourself and got promoted to the rank of";
        public const string YourSkillsWillBeBoosted = "{=FLT0000290}Your skills will be boosted to the following: One Handed : {ONEHANDED}, Two Handed : {TWOHANDED}, Polearm : {POLEARM}, Bow : {BOW}, Crossbow : {CROSSBOW}, Throwing : {THROWING}, Riding : {RIDING}, Athletics : {ATHLETICS}.  You will also be able to immediately enlist with your selected kingdom at tier {TIER}";
        #endregion

        #region Own troops training
        public const string TownArenaTrainTroops = "{=FLT0000686}Train your troops ({SAS_TRAINING_FEE}{SAS_COIN})";
        public const string YouNeedAtLeastHealthy = "{=FLT0000687}You need at least {COUNT} healthy troops to train.";
        public const string YouCannotPayTheArena = "{=FLT0000688}You cannot pay the arena master's fee.";
        public const string TheArenaMasterRentsYou = "{=FLT0000689}The arena master rents you the sands and a rack of blunted practice weapons for {FEE}{COIN}. Your men face you and your companions, the greenest first. Every man knocked out is wounded.";
        #endregion

        #region Event: abandoned orphan
        public const string AbandonedOrphanIntro = "{=FLT0000175}As you walk through the ravaged village, you notice one house in particular that is covered in blood.  As you walk closer the stench of death hits your nostrils.  It becomes clear to you what happened here.  The stubborn yet foolish family of this house decided to stay behind and defend what little they owned.  The looting soldiers of your army had little patience for those that resisted and cut down the family where they stood.";
        public const string AbandonedOrphanCries = "{=FLT0000176}Suddenly the sound of cries and screams catches your attention.  Someone is still inside.  As you go in to investigate, you quickly find the source of the noise.  It is a child, barely older than an infant.  The soldiers that came by earlier either didn't notice or didn't have the heart to kill the child.  You realize that with all the villagers driven away, it might be days or even weeks before anyone returns and you are not sure what will happen to the child by then.";
        public const string AbandonedOrphanTakeChild = "{=FLT0000177}Take the child with you.";
        public const string AbandonedOrphanLeave = "{=FLT0000178}Leave.";
        public const string AdoptedAChildNamed = "{=FLT0000179}{HERO} adopted a child named {CHILD}.";
        #endregion

        #region Event: bandit ambush
        public const string SoundTheAlarmWeAre = "{=FLT0000172}Sound the alarm!  We are under attack!  To arms, men!  [ib:aggressive][if:convo_furious][rf:very_negative_hi, rb:very_negative]";
        public const string WhereDidTheyComeFrom = "{=FLT0000173}Where did they come from?";
        public const string BanditAmbushParty = "{=FLT0000174}Bandit Ambush Party";
        #endregion

        #region Event: extortion by deserters
        public const string MenWeWillBeStaying = "{=FLT0000171}Men!  We will be staying in this village for a while.  The locals have told me a band of army deserters have been extorting the villagers.  We will hide in the houses and ambush the brigands when they show up again.";
        public const string DesertersParty = "{=zT2b0v8y}Deserters Party";
        public const string ThankYouSoMuchFor = "{=FLT0000170}Thank you so much for protecting our village! Please, take this. It is all we could gather.[rf:very_positive_hi, rb:very_positive]";
        #endregion

        #region Event: illegal poachers
        public const string MenReadyYourWeaponsI = "{=FLT0000168}Men!  Ready your weapons!  I warned these poacher scum never to come back here again!  [rf:very_negative_hi, rb:very_negative]";
        public const string TimeToTeachThoseBastards = "{=FLT0000169}Time to teach those bastards a lesson!";
        public const string PoachersParty = "{=WQa1R55u}Poachers Party";
        #endregion

        #region Event: rival gang
        public const string YouWantToMakeSome = "{=FLT0000165}You want to make some quick gold?  I got a problem with an upstart by the name of {RIVAL}.  {GENDER_PRONOUN} has been bothering shop owners under our protection, demanding money and making threats. Let me tell you something - those shop owners are my cows, and no one else gets to milk them.  Me and my boys are eager to teach them a lesson but I figure some extra muscle wouldn't hurt.";
        public const string QuickGoldYouSaySign = "{=FLT0000166}Quick gold you say, sign me up!";
        public const string IDonTWantAny = "{=FLT0000167}I don't want any part in this.";
        public const string AFewOfTheMen = "{=FLT0000163}A few of the men from your party found your body and brought it back to the camp.";
        public const string WellDoneHereIsThe = "{=FLT0000164}Well done {HERO}, here is the money I promised you![rf:very_positive_hi, rb:very_positive]";
        #endregion

        #region Event: town robber
        public const string GuardsGuardsThugsAreStealing = "{=FLT0000160}Guards! Guards!  {ROBBER}'s thugs are stealing all of the goods from my shop!  Come quick before they get away![rf:very_negative_hi, rb:very_negative]";
        public const string LeadTheWay = "{=FLT0000327}Lead the way!";
        public const string IAmASoldierNot = "{=FLT0000161}I am a soldier, not a guard!  This is none of my business!";
        public const string ThankYouYouSavedMy = "{=FLT0000155}Thank you {HERO}, You saved my business! Take these {NUMBER} {ITEM} and {GOLD} denars as thanks![rf:very_positive_hi, rb:very_positive]";
        public const string IWouldnTLetSome = "{=FLT0000315}I wouldn't let some scoundrels have the run of an honest merchant.";
        public const string ThatSortOfViolenceShouldn = "{=FLT0000316}That sort of violence shouldn't fall on anyone's head.";
        public const string ItAlwaysWorthwhileToHelp = "{=FLT0000317}It's always worthwhile to help out a well connected merchant.";
        public const string AnOpportunityToTestMy = "{=FLT0000318}An opportunity to test my mettle against adversity? Wouldn't miss it.";
        public const string MutualAidEnrichesUsAll = "{=FLT0000319}Mutual aid enriches us all.";
        public const string AlwaysReadyToShareMy = "{=FLT0000320}Always ready to share my gift for peace.";
        public const string TheLawlessAreAWorthy = "{=FLT0000321}The lawless are a worthy target for my blade.";
        public const string TheOddsAreOnlyWorth = "{=FLT0000322}The odds are only worth knowing after the dust settles.";
        public const string IHopeTheseGoodsAren = "{=FLT0000323}I hope these goods aren't damaged from the brawl.";
        public const string ThisLlAdequatelyCoverThe = "{=FLT0000324}This'll adequately cover the risk I took.";
        public const string AreYouOkay = "{=FLT0000156}{HERO} are you okay?[rf:unsure_hi, rb:unsure]";
        public const string IMFineIM = "{=FLT0000157}I'm fine. I'm sorry I let the thugs escape.";
        public const string DonTFeelBadThe = "{=FLT0000158}Don't feel bad, the thugs had you outnumbered.  You had no chance against that many.  The commotion from that fight drew the attention of every guard in town.  The thugs had to flee so fast that they weren't able to take any of my merchandise with them.";
        #endregion

        #region Event: train troops
        public const string IHaveATaskFor = "{=FLT0000152}{HERO} I have a task for you!  I have a bunch of new recruits that won't be of much use in a battle.  I need you to train them and get them caught up to the rest of the army.  You can make use of the sparring equipment at the arena to train. [rf:very_positive_ag, rb:very_positive]";
        public const string OfCourseMyLord = "{=FLT0000153}Of course my lord!";
        public const string ICanTTurnA = "{=FLT0000154}I can't turn a bunch of peasants into soldiers overnight, only the trials of many battles can do that.";
        public const string YouHaveDoneWellThe = "{=FLT0000148}{HERO}, You have done well, the recruits can actually hold their own now. [rf:very_positive_hi, rb:very_positive]";
        public const string JustDoingMyJob = "{=FLT0000149}Just doing my job!";
        public const string IExpectedBetterFromYou = "{=FLT0000150}{HERO} I expected better from you! [rf:very_positive_ag, rb:very_positive]";
        public const string IAmSorryMyLord = "{=FLT0000151}I am sorry my lord.";
        #endregion

        #region Arena: train with troops
        public const string TrainingMelee = "{=FLT0000180}Melee";
        public const string TrainingBow = "{=FLT0000355}Bow";
        public const string TrainingCrossbow = "{=FLT0000356}Crossbow";
        public const string TrainingCavalry = "{=FLT0000182}Cavalry";
        public const string TrainingThrowing = "{=FLT0000204}Throwing";
        public const string YouWinIGiveUp = "{=FLT0000130}You win, I give up!";
        public const string OuchThatReallyHurtI = "{=FLT0000131}Ouch that really hurt, I'm done!";
        public const string YouJustGotLuckyI = "{=FLT0000132}You just got lucky, I will beat you next time!";
        public const string IAmGoingToBe = "{=FLT0000133}I am going to be sore in the morning!";
        public const string WellFoughtFriend = "{=FLT0000134}Well fought, friend!";
        public const string IShouldnTHaveAgreed = "{=FLT0000135}I shouldn't have agreed to this!";
        public const string AhhhIThinkThatBroke = "{=FLT0000136}Ahhh! I think that broke a bone!";
        public const string IDidnTExpectTraining = "{=FLT0000137}I didn't expect training weapons to hurt this much!";
        public const string NoFairYouCheated = "{=FLT0000138}No fair, you cheated!";
        public const string IYield = "{=FLT0000139}I yield!";
        public const string SelectTrainingType = "{=FLT0000183}Select training type";
        public const string SelectOpponentOrder = "{=FLT0000734}Select opponent order";
        public const string OrderXpNote = "{=FLT0000735}The stronger the opponent you beat, the more service XP you earn.";
        public const string OrderWeakestFirst = "{=FLT0000736}Weakest first";
        public const string OrderFromMyRank = "{=FLT0000737}From my rank";
        public const string OrderStrongestFirst = "{=FLT0000738}Strongest first";
        public const string OrderLadder = "{=FLT0000739}Ladder";
        public const string OrderMixed = "{=FLT0000740}Mixed";
        public const string OrderGreenOnly = "{=FLT0000741}Green troops only";
        public const string OrderWeakestFirstHint = "{=FLT0000742}The lowest tier first, then tier by tier upward.";
        public const string OrderFromMyRankHint = "{=FLT0000743}Troops of your rank's tier first, then the higher tiers, then the lower ones from the strongest down.";
        public const string OrderStrongestFirstHint = "{=FLT0000744}The highest tier first, then tier by tier downward.";
        public const string OrderLadderHint = "{=FLT0000745}One man of each tier from the lowest up, then again from the bottom.";
        public const string OrderMixedHint = "{=FLT0000746}Troops of all tiers in random order.";
        public const string OrderGreenOnlyHint = "{=FLT0000747}Only troops up to tier {TIER}, no heroes.";
        public const string OrderNoGreenTroops = "{=FLT0000748}No healthy troops up to tier {TIER}.";
        public const string OrderHeroesLast = "{=FLT0000749}The party's other heroes follow, the lord comes last.";
        public const string OrderHeroesFirst = "{=FLT0000750}The lord and the party's other heroes come before them.";
        public const string IShouldStopBeforeI = "{=FLT0000129}I should stop before I seriously injure myself";
        public const string DoYouWantToEnd = "{=FLT0000268}Do you want to end your training?";
        public const string TheMenNeedTimeTo = "{=FLT0000128}The men need time to rest and recover.  There is no one left to fight";
        public const string PlayingAs = "{=FLT0000226}Playing as {CHARACTER}";
        public const string TrainingFocusPointGained = "{=FLT0000217}One focus point gained in {SKILL} from training.";
        public const string TrainingAttributePointGained = "{=FLT0000218}One attribute point gained in {ATTRIBUTE} from training.";
        public const string DenarsForThisBoutBouts = "{=FLT0000468}+{GOLD} denars for this bout. Bouts won: {KILLS}, paid when the training ends: {TOTAL} denars.";
        public const string ArenaOpponentsDefeated = "{=FLT0000228}Opponents defeated : {KILLS}";
        #endregion

        #region Arena: recruit training
        public const string TrainingCompleted = "{=FLT0000125}Training Completed";
        public const string LeaveArena = "{=FLT0000270}Leave Arena?";
        public const string LeavingBeforeTrainingIsComplete = "{=FLT0000271}Leaving before training is complete will cause you fail the mission.{newline}Leave Arena?";
        public const string IMHereToTeach = "{=FLT0000121}I'm here to teach you miserable maggots how to fight, so you better listen up and do everything I say!";
        #endregion

        #region Healing
        public const string ServingAsSoldierBase = "{=FLT0000191}Serving As Soldier Base";
        public const string MedicineSkill = "{=FLT0000192}Medicine Skill";
        public const string InSettlement = "{=M0Gpl0dH}In Settlement";
        #endregion

        #region Party roles
        public const string RoleScout = "{=FLT0000429}scout";
        public const string RoleQuartermaster = "{=FLT0000430}quartermaster";
        public const string RoleSurgeon = "{=FLT0000431}surgeon";
        public const string RoleEngineer = "{=FLT0000432}engineer";
        public const string RoleFirstMate = "{=FLT0000433}first mate";
        public const string RoleNavigator = "{=FLT0000434}navigator";
        public const string ThisPartyNeedsNo = "{=FLT0000437}This party needs no {ROLE}.";
        public const string AlreadyServesAsTheParty = "{=FLT0000435}{HOLDER} already serves as the party's {ROLE}.";
        public const string IsABetterThanYou = "{=FLT0000436}{LORD} is a better {ROLE} than you ({SKILL} {LORD_SKILL} against your {PLAYER_SKILL}).";
        #endregion

        #region Patches
        public const string YouCannotRetreatFromThis = "{=FLT0000333}You cannot retreat from this battle.";
        public const string ClassInfantry = "{=FLT0000140}Infantry";
        public const string ClassArchers = "{=FLT0000141}Archers";
        public const string ClassCavalry = "{=FLT0000142}Cavalry";
        public const string ClassHorseArchers = "{=FLT0000143}Horse archers";
        public const string ClassSkirmishers = "{=FLT0000144}Skirmishers";
        public const string ClassHeavyInfantry = "{=FLT0000145}Heavy infantry";
        public const string ClassLightCavalry = "{=FLT0000146}Light cavalry";
        public const string ClassHeavyCavalry = "{=FLT0000147}Heavy cavalry";
        public const string SoldierWage = "{=FLT0000312}Soldier's Wage";
        public const string NegotiatedPay = "{=FLT0000538}Negotiated pay";
        public const string EnlistedSoldierWages = "{=FLT0000458}Enlisted soldier's wages";
        public const string HasMadePeaceWith = "{=FLT0000335}{SERVING_KINGDOM} has made peace with {OTHER_KINGDOM}.";
        public const string HasDeclaredWarOn = "{=FLT0000334}{ENEMY_KINGDOM} has declared war on {SERVING_KINGDOM}.";
        public const string MainPartyFoodShare = "{=FLT0000806}Your men";
        // Vanilla texts of private CampaignUIHelper / NavalMapInfoVM members, rebuilt for the lord's party (map bar, army panel).
        public const string VanillaPartySpeed = "{=zWaVxD6T}Party Speed";
        public const string VanillaTroopsInArmy = "{=DRJOxrRF}Troops in Army";
        public const string VanillaTotal = "{=kWVbHPtT}Total";
        public const string VanillaPartySize = "{=Dqydb21E} {PARTY_SIZE}";
        public const string VanillaNoShips = "{=lb2hbQyx}You don't have any ships";
        public const string VanillaFleetCondition = "{=oTM78wf6}Fleet Condition";
        #endregion

        #region Battle results window
        public const string ResultRenown = "{=FLT0000788}Renown from your service: +{AMOUNT}";
        public const string ResultYourKills = "{=FLT0000789}Kills by you and your companions";
        public const string ResultServiceXp = "{=FLT0000791}Service XP: +{XP}";
        public const string ResultHitsAndKills = "{=FLT0000792}Hits and kills";
        public const string ResultReputation = "{=FLT0000795}Reputation with {NAME}: +{AMOUNT}";
        public const string ResultKillPayWon = "{=FLT0000796}Kill pay: {GOLD} denars for {KILLS} kills, paid after the battle";
        public const string ResultKillPayLost = "{=FLT0000797}Kill pay forfeited: {GOLD} denars for {KILLS} kills, the battle is lost";
        public const string ResultKillPayPending = "{=FLT0000798}Kill pay: {GOLD} denars for {KILLS} kills, paid only if {LORD}'s side wins";
        public const string ResultHeroesSlain = "{=FLT0000799}Heroes slain with thrown weapons";
        public const string ResultPaidBy = "{=FLT0000800}Paid by";
        public const string ResultKnowHow = "{=FLT0000801}{PERK}: +{GOLD} denars from the loot, paid after the battle";
        public const string ResultValueCarried = "{=FLT0000802}Value they carried";
        public const string ResultYourShare = "{=FLT0000803}Your share";
        public const string ResultSpoilsGoToLord = "{=FLT0000804}The spoils go to {LORD}.";
        public const string ResultSpoilsDetail = "{=FLT0000805}The plunder gold, goods, prisoners and freed troops all go to {LORD}'s party.";
        public const string ResultRepYourKills = "{=FLT0000817}Your kills";
        public const string ResultRepEnemyLords = "{=FLT0000818}Enemy lords you struck down";
        public const string ResultRepYourMen = "{=FLT0000819}Kills by your companions and troops";
        public const string ResultRepBattleWon = "{=FLT0000820}Battle won";
        public const string ResultRepStrongerEnemy = "{=FLT0000821}Against a stronger enemy";
        public const string ResultRepSiegeWon = "{=FLT0000822}Siege assault won";
        public const string ResultRepKingdomShare = "{=FLT0000823}Your service ({PERCENT}% share)";
        // Vanilla SPScoreboardVM._lootStr, found and replaced in the results list.
        public const string VanillaLootShare = "{=xu5NA6AW}You earned {A0}% of the loot.";
        // Vanilla SPScoreboardVM._moraleStr, found and removed from the results list.
        public const string VanillaMoraleGained = "{=WAKz9xX8}You gained {A0} morale.";
        #endregion

        #region Equipment selector
        public const string CardType = "{=08abd5af7774d311cadc3ed900b47754}Type: ";
        public const string CardSpeed = "{=74dc1908cb0b990e80fb977b5a0ef10d}Speed: ";
        public const string CardDamage = "{=c9c5dfed2ca6bcb7a73d905004c97b23}Damage: ";
        public const string CardAccuracy = "{=5dec16fa0be433ade3c4cb0074ef366d}Accuracy: ";
        public const string CardStackAmount = "{=05fdfc6e238429753ef282f2ce97c1f8}Stack Amount: ";
        public const string CardCulture = "{=FLT0000367}Culture: ";
        public const string CardNoCulture = "{=FLT0000368}No Culture";
        public const string CardSelect = "{=FLT0000365}Select";
        public const string CardPreview = "{=FLT0000366}Preview";
        public const string CardRequires = "{=154a34f8caccfc833238cc89d38861e8}Requires: ";
        public const string CardMountTier = "{=mountTier}Mount Tier: ";
        public const string CardChargeDamage = "{=c7638a0869219ae845de0f660fd57a9d}Charge Damage: ";
        public const string CardManeuver = "{=3025020b83b218707499f0de3135ed0a}Maneuver: ";
        public const string CardMountType = "{=9sxECG6e}Mount Type: ";
        public const string CardClass = "{=8cad4a279770f269c4bb0dc7a357ee1e}Class: ";
        public const string CardWeaponTier = "{=weaponTier}Weapon Tier: ";
        public const string CardSwingSpeed = "{=345a87fcc69f626ae3916939ef2fc135}Swing Speed: ";
        public const string CardLength = "{=XUtiwiYP}Length: ";
        public const string CardHandling = "{=ca8b1e8956057b831dfc665f54bae4b0}Handling: ";
        public const string CardWeaponLength = "{=5fa36d2798479803b4518a64beb4d732}Weapon Length: ";
        public const string CardAmmoLimit = "{=6adabc1f82216992571c3e22abc164d7}Ammo Limit: ";
        public const string CardArmorTier = "{=armorTier}Armor Tier: ";
        public const string CardHorseArmor = "{=305cf7f98458b22e9af72b60a131714f}Horse Armor: ";
        public const string CardArmArmor = "{=cf61cce254c7dca65be9bebac7fb9bf5}Arm Armor: ";
        public const string SelectEquipment = "{=FLT0000362}Select Equipment";
        public const string SwitchCharacter = "{=FLT0000363}Switch Character";
        public const string CopyEquipment = "{=FLT0000364}Copy Equipment";
        public const string SelectCharacterSToEquip = "{=FLT0000369}Select character(s) to equip with the gear";
        public const string GiveTheSameGearAs = "{=FLT0000370}Give {NAME} the same gear as ";
        public const string SelectorContinue = "{=FLT0000373}Continue";
        public const string CharacterGear = "{=FLT0000371}{NAME}'s Gear";
        public const string IsNotAvailableInThe = "{=FLT0000372}{ITEM} is not available in the armoury";
        #endregion

        #region Training HUD
        public const string PressUToSwitchCharacters = "{=FLT0000225}Press U to switch characters";
        public const string PressHToToggleAuto = "{=FLT0000227}Press H to toggle auto-train";
        public const string AutoTrainIsOnPress = "{=FLT0000693}Auto-train is on. Press H to take control.";
        public const string PressTabToEndThe = "{=FLT0000694}Press Tab to end the training";
        public const string OpponentsDefeatedByYourHand = "{=FLT0000695}Opponents defeated: {KILLS} (by your hand: {OWN})";
        public const string OpponentsLeft = "{=FLT0000696}Opponents left: {LEFT}";
        public const string GoldEarnedDenarsPaidWhen = "{=FLT0000697}Gold earned: {GOLD} denars (paid when the training ends)";
        public const string ServiceXP = "{=FLT0000698}Service XP: {XP} / {MAX}";
        public const string ExtraLordReputation = "{=FLT0000699}Extra lord reputation: +{REPUTATION} / +{MAX}";
        #endregion

        #region Recruit training HUD
        public const string WinBoutsWithYourRecruits = "{=FLT0000681}Win bouts with your recruits to fill the training. The mission fails if every recruit is knocked out first.";
        public const string TrainingCompletePressTabTo = "{=FLT0000682}Training complete. Press Tab to report to your lord.";
        public const string AllRecruitsAreDownPress = "{=FLT0000683}All recruits are down. Press Tab to leave the arena.";
        public const string PressTabToLeaveThe = "{=FLT0000684}Press Tab to leave the arena (leaving now fails the mission)";
        public const string Recruits = "{=FLT0000677}Recruits: {RECRUIT}";
        public const string TrainingProgress = "{=FLT0000678}Training progress: {PROGRESS} / {GOAL}";
        public const string RecruitsLeft = "{=FLT0000679}Recruits left: {LEFT}";
        public const string RecruitOpponentsDefeated = "{=FLT0000680}Opponents defeated: {KILLS}";
        #endregion

        #region Public API (event summaries for other mods)
        public const string ApiEnlisted = "{=FLT0000700}{PLAYER} enlisted in {LORD}'s party as a {RANK}.";
        public const string ApiPromoted = "{=FLT0000701}{PLAYER} was promoted to {RANK} in {LORD}'s party.";
        public const string ApiDemoted = "{=FLT0000702}{PLAYER} was demoted to {RANK} in {LORD}'s party.";
        public const string ApiDutyChanged = "{=FLT0000703}{PLAYER} took up a new duty in {LORD}'s party.";
        public const string ApiDefected = "{=FLT0000704}{PLAYER} abandoned {OLD_LORD} in battle and went over to {LORD}.";
        public const string ApiEndRetired = "{=FLT0000705}{PLAYER} retired honourably from {LORD}'s service as a {RANK} after {DAYS} days.";
        public const string ApiEndDeserted = "{=FLT0000706}{PLAYER} deserted {LORD}'s party after {DAYS} days of service.";
        public const string ApiEndJailedForDesertion = "{=FLT0000707}{PLAYER} tried to desert {LORD}'s party and ended up in prison.";
        public const string ApiEndReleased = "{=FLT0000708}{LORD} released {PLAYER} from service before the term was over.";
        public const string ApiEndVassalage = "{=FLT0000709}{PLAYER} left the ranks of {LORD}'s party to become a vassal of {FACTION}.";
        public const string ApiEndLeftForVassalage = "{=FLT0000710}{PLAYER} left {LORD}'s party to answer the offer of vassalage from the ruler of {FACTION}.";
        public const string ApiEndLordDied = "{=FLT0000711}{PLAYER}'s service ended with the death of {LORD}.";
        public const string ApiEndLordCaptured = "{=FLT0000712}{PLAYER}'s service ended with the capture of {LORD}.";
        public const string ApiEndPlayerCaptured = "{=FLT0000713}{PLAYER} was taken prisoner, which ended the service in {LORD}'s party.";
        public const string ApiEndLordLeftKingdom = "{=FLT0000714}{PLAYER}'s service ended when {LORD}'s clan left its kingdom.";
        public const string ApiEndOther = "{=FLT0000715}{PLAYER}'s service in {LORD}'s party ended after {DAYS} days.";
        public const string ApiBanditAmbushWon = "{=FLT0000716}{PLAYER} helped {LORD}'s party beat off a bandit ambush.";
        public const string ApiBanditAmbushLost = "{=FLT0000717}{PLAYER} fought in a bandit ambush on {LORD}'s party, and the bandits won.";
        public const string ApiPoachersWon = "{=FLT0000718}{PLAYER} helped {LORD} drive the poachers out of {SETTLEMENT}.";
        public const string ApiPoachersLost = "{=FLT0000719}The poachers in {SETTLEMENT} beat {LORD}'s men and {PLAYER}.";
        public const string ApiExtortionWon = "{=FLT0000720}{PLAYER} helped {LORD}'s party destroy the deserters who were extorting {SETTLEMENT}.";
        public const string ApiExtortionLost = "{=FLT0000721}The deserters extorting {SETTLEMENT} defeated {LORD}'s party and {PLAYER}.";
        public const string ApiRivalGangWon = "{=FLT0000722}{PLAYER} won an alley fight in {SETTLEMENT} for {HERO} against {RIVAL}'s gang.";
        public const string ApiRivalGangLost = "{=FLT0000723}{PLAYER} lost an alley fight in {SETTLEMENT} for {HERO} against {RIVAL}'s gang.";
        public const string ApiRivalGangDeclined = "{=FLT0000724}{PLAYER} turned down {HERO}'s offer to fight {RIVAL}'s gang in {SETTLEMENT}.";
        public const string ApiTownRobberyWon = "{=FLT0000725}{PLAYER} drove {RIVAL}'s thugs out of {HERO}'s shop in {SETTLEMENT}.";
        public const string ApiTownRobberyLost = "{=FLT0000726}{RIVAL}'s thugs beat {PLAYER} and robbed {HERO}'s shop in {SETTLEMENT}.";
        public const string ApiTownRobberyDeclined = "{=FLT0000727}{PLAYER} refused to help {HERO} against {RIVAL}'s thugs in {SETTLEMENT}.";
        public const string ApiTrainRecruitsWon = "{=FLT0000728}{PLAYER} trained {LORD}'s recruits in the arena of {SETTLEMENT}.";
        public const string ApiTrainRecruitsLost = "{=FLT0000729}{PLAYER} failed to train {LORD}'s recruits in the arena of {SETTLEMENT}.";
        public const string ApiTrainRecruitsDeclined = "{=FLT0000730}{PLAYER} refused {LORD}'s order to train the recruits in {SETTLEMENT}.";
        public const string ApiOrphanTaken = "{=FLT0000731}{PLAYER} took in {CHILD}, an orphan found in the raided village of {SETTLEMENT}.";
        public const string ApiOrphanLeft = "{=FLT0000732}{PLAYER} left an orphan behind in the raided village of {SETTLEMENT}.";
        #endregion

        #region No translation (variable carriers)
        public const string RawBaitText = "{=!}{SAS_BAIT_TEXT}";
        public const string RawSortieText = "{=!}{SAS_SORTIE_TEXT}";
        public const string RawEnlistGreeting = "{=!}{SAS_ENLIST_GREETING}";
        public const string RawEnlistPersonality = "{=!}{SAS_ENLIST_PERSONALITY}";
        public const string RawEnlistTerms = "{=!}{SAS_ENLIST_TERMS}";
        public const string RawBargainReply = "{=!}{SAS_BARGAIN_REPLY}";
        public const string RawEffectDetail = "{=!}{EFFECT} {DETAIL}";
        public const string RawTwoSentences = "{=!}{FIRST} {SECOND}";
        public const string RawLordGreeting = "{=!}{SAS_LORD_GREETING}";
        public const string RawLordCampaign = "{=!}{SAS_LORD_CAMPAIGN}";
        public const string RawLordStanding = "{=!}{SAS_LORD_STANDING}";
        public const string RawLordOrders = "{=!}{SAS_LORD_ORDERS}";
        public const string RawDischargeReply = "{=!}{SAS_DISCHARGE_REPLY}";
        public const string RawEnlistWelcome = "{=!}{SAS_ENLIST_WELCOME}";
        public const string RawReformReply = "{=!}{SAS_REFORM_REPLY}";
        public const string NoTranslation = "{=!}";
        public const string RawWeaponsmithGreeting = "{=!}{SAS_WEAPONSMITH_GREETING}";
        public const string RawWeaponsmithBaggageReply = "{=!}{SAS_WEAPONSMITH_BAGGAGE_REPLY}";
        public const string RawPauseLabelValue = "{=!}{SAS_PAUSE_LABEL}{SAS_PAUSE_VALUE}";
        public const string RawCharName = "{=!}{CHAR_NAME}";
        public const string RawServiceRecord = "{=!}{SAS_SERVICE_RECORD}";
        public const string RawPersuasionObjection = "{=!}{SAS_PERSUASION_OBJECTION}";
        public const string RawPersuasionReaction = "{=!}{SAS_PERSUASION_REACTION}";
        public const string RawNameCount = "{=!}{NAME} ({COUNT})";
        public const string RawPercent = "{=!}{AMOUNT}%";
        // Reason given by another mod through the public API (EnlistVeto, PromotionVeto), already localized by it.
        public const string RawApiReason = "{=!}{REASON}";
        #endregion
    }
}
