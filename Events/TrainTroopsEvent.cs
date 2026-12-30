using System;
using System.Collections.Generic;
using SandBox;
using SandBox.Missions.MissionLogics;
using SandBox.Missions.MissionLogics.Arena;
using ServeAsSoldier.Compat;
using ServeAsSoldier.Core;
using ServeAsSoldier.Missions;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Engine;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade;
using TaleWorlds.MountAndBlade.Source.Missions;
using TaleWorlds.MountAndBlade.Source.Missions.Handlers;

namespace ServeAsSoldier.Events;

// SaS-FEATURE: Lord's "train the recruits" task: entering a town (TrainTroopsChance %) with ArenaTrainingRecruits healthy recruits, the lord sends the player to drill them in the arena; success → relation + TrainingLordReputation lord reputation (+ kingdom share) + EventRewardWageDays × wage from the lord's clan, failure or refusal → relation loss | gate: IsEnlisted + IsEventAllowed + setting:TrainTroopsEnabled
internal class TrainTroopsEvent : CampaignBehaviorBase
{
    private const string ArenaSceneId = "arena";
    private const string ArenaMissionName = "ArenaDuelMission";

    // Set when the player leaves the training arena; handled once the map is free (SubModule.ExecuteActionOnMap).
    private static bool? _trainingResult;
    private static readonly Action OpenResultOnMapAction = OpenResultOnMap;

    public override void RegisterEvents() =>
        CampaignEvents.SettlementEntered.AddNonSerializedListener(this, OnSettlementEntered);

    public override void SyncData(IDataStore dataStore) { }

    internal static void ReportTrainingResult(bool success)
    {
        _trainingResult = success;
        SubModule.ExecuteActionOnMap(OpenResultOnMapAction);
    }

    private void OnSettlementEntered(MobileParty mobileParty, Settlement settlement, Hero hero)
    {
        if (EnlistRules.Lord is not { PartyBelongedTo: { } lordParty } lord || hero != lord || StartError(lord, lordParty, settlement) != null
            || MBRandom.RandomInt(100) >= SubModule.Settings.TrainTroopsChance)
            return;
        Start(lord);
    }

    // Everything but the chance roll (shared with sas.event): the setting; a town; the player fit; an event allowed (EnlistRules.IsEventAllowed); enough healthy recruits.
    internal static string? StartError(Hero lord, MobileParty lordParty, Settlement settlement)
    {
        if (!SubModule.Settings.TrainTroopsEnabled)
            return "TrainTroopsEnabled is off in Settings.xml.";
        if (!settlement.IsTown)
            return "The lord's party is not in a town.";
        if (Hero.MainHero.IsWounded)
            return "You are wounded.";
        if (!EnlistRules.IsEventAllowed)
            return EnlistRules.EventOnHoldReason;
        if (!HasHealthyRecruits(lordParty, lord.Culture.BasicTroop))
            return "The lord's party has too few healthy recruits (ArenaTrainingRecruits).";
        return null;
    }

    // The lord gives the task; the arena opens once the conversation has closed.
    internal static void Start(Hero lord)
    {
        EnlistmentState.OngoingEvent = true;
        EnlistmentState.Conversation = SaSConversation.TrainTroops;
        EnlistmentBehavior.OpenLordConversation(lord, CreateTaskDialog());
    }

    // Runs on the application tick once the arena mission is gone (SubModule.ExecuteActionOnMap). CampaignEvents.TickEvent does not fire while the map is paused,
    // so the lord only spoke after the player unpaused.
    private static void OpenResultOnMap()
    {
        if (_trainingResult is not { } success)
            return;
        _trainingResult = null;
        if (!EnlistRules.IsEnlisted)
            return;
        EnlistmentState.OngoingEvent = false;
        OpenResultConversation(success);
    }

    // ---------- task (SaSConversation.TrainTroops) ----------

    private static DialogFlow CreateTaskDialog()
    {
        TextObject intro = new(Texts.Ids.IHaveATaskFor);
        return DialogFlow.CreateDialogFlow("start", EnlistmentBehavior.LordDialogPriority)
            .NpcLine(intro)
            .Condition(() => EnlistmentBehavior.LordConversationOnCondition(intro, SaSConversation.TrainTroops))
            .Consequence(EnlistmentBehavior.ClearConversation)
            .BeginPlayerOptions()
                .PlayerOption(Texts.OfCourseMyLord)
                .Consequence(AcceptTask)
                .CloseDialog()
                .PlayerOption(Texts.ICanTTurnA)
                .Consequence(RefuseTask)
                .CloseDialog()
            .EndPlayerOptions()
            .CloseDialog();
    }

    // The arena opens once the conversation has closed and, with an in-scene conversation mod, its talk mission has ended (SubModule.ExecuteActionOnMap).
    private static void AcceptTask() => SubModule.ExecuteActionOnMap(StartTrainingMission);

    private static void RefuseTask()
    {
        EnlistmentState.OngoingEvent = false;
        if (EnlistRules.Lord is { } lord)
            ChangeRelationAction.ApplyPlayerRelation(lord, SubModule.Balance.EventTrainingRefuseRelation);
        QueueApiEvent(SaSApiPublisher.OutcomeDeclined, Texts.Ids.ApiTrainRecruitsDeclined);
    }

    // Public API: the town the task was given in (the arena town once the player has trained there).
    private static void QueueApiEvent(string outcomeId, string textId) =>
        SaSApiPublisher.QueueCampEvent(SaSApiPublisher.EventTrainRecruits, outcomeId, textId, EnlistRules.Lord?.CurrentSettlement ?? MobileParty.MainParty.LastVisitedSettlement);

    // Launched like "Train with the troops" (sas_party_wait_train_on_consequence); the task lapses if the lord has left the town.
    private static void StartTrainingMission()
    {
        if (EnlistRules.Lord is not { CurrentSettlement: { IsTown: true } town, PartyBelongedTo: { } lordParty } lord)
        {
            EnlistmentState.OngoingEvent = false;
            return;
        }
        // A town event's alley fight can leave its encounter behind (GetAlley crash). Finish it first.
        if (PlayerEncounter.Current != null)
            PlayerEncounter.Finish(true);
        EnterSettlementAction.ApplyForParty(MobileParty.MainParty, town);
        MobileParty.MainParty.IsActive = true;
        EnlistmentState.XpDisabled = true;
        EnlistmentState.DisableProps = true;
        string scene = town.LocationComplex.GetScene(ArenaSceneId, town.Town.GetWallLevel());
        MissionState.OpenNew(ArenaMissionName, SandBoxMissions.CreateSandBoxMissionInitializerRecord(scene, "", false, DecalAtlasGroup.Town), _ => CreateTrainingMissionBehaviors(lord, lordParty.MemberRoster), true, true);
    }

    private static MissionBehavior[] CreateTrainingMissionBehaviors(Hero lord, TroopRoster roster) =>
    [
        new MissionOptionsComponent(),
        new CustomArenaTrainingMissionController(lord, roster),
        new MissionFacialAnimationHandler(),
        new MissionAgentPanicHandler(),
        new AgentHumanAILogic(),
        new ArenaAgentStateDeciderLogic(),
        new CampaignMissionComponent(),
        new MissionAgentHandler(),
    ];

    // ---------- result (SaSConversation.TrainingSuccess / TrainingFail) ----------

    private static void OpenResultConversation(bool success)
    {
        if (EnlistRules.Lord is not { } lord)
            return;
        EnlistmentState.Conversation = success ? SaSConversation.TrainingSuccess : SaSConversation.TrainingFail;
        EnlistmentBehavior.OpenLordConversation(lord, success ? CreateSuccessDialog() : CreateFailDialog());
    }

    private static DialogFlow CreateSuccessDialog()
    {
        TextObject intro = new(Texts.Ids.YouHaveDoneWellThe);
        return DialogFlow.CreateDialogFlow("start", EnlistmentBehavior.LordDialogPriority)
            .NpcLine(intro)
            .Condition(() => EnlistmentBehavior.LordConversationOnCondition(intro, SaSConversation.TrainingSuccess))
            .Consequence(RewardTraining)
            .BeginPlayerOptions()
                .PlayerOption(Texts.JustDoingMyJob)
                .CloseDialog()
            .EndPlayerOptions()
            .CloseDialog();
    }

    private static DialogFlow CreateFailDialog()
    {
        TextObject intro = new(Texts.Ids.IExpectedBetterFromYou);
        return DialogFlow.CreateDialogFlow("start", EnlistmentBehavior.LordDialogPriority)
            .NpcLine(intro)
            .Condition(() => EnlistmentBehavior.LordConversationOnCondition(intro, SaSConversation.TrainingFail))
            .Consequence(PunishFailedTraining)
            .BeginPlayerOptions()
                .PlayerOption(Texts.IAmSorryMyLord)
                .CloseDialog()
            .EndPlayerOptions()
            .CloseDialog();
    }

    // Lord relation, Balance.TrainingLordReputation (kingdom: its share at the player's rank); EventRewardWageDays × wage from his clan.
    private static void RewardTraining()
    {
        EnlistmentBehavior.ClearConversation();
        if (EnlistRules.Lord is not { } lord)
            return;
        ChangeRelationAction.ApplyPlayerRelation(lord, SubModule.Balance.EventTrainingSuccessRelation);
        EnlistmentBehavior.GainServiceReputation(lord, SubModule.Balance.TrainingLordReputation);
        EnlistmentBehavior.TryPay(EnlistmentBehavior.LordPayer, EnlistmentBehavior.EventReward());
        QueueApiEvent(SaSApiPublisher.OutcomeSuccess, Texts.Ids.ApiTrainRecruitsWon);
    }

    private static void PunishFailedTraining()
    {
        EnlistmentBehavior.ClearConversation();
        if (EnlistRules.Lord is { } lord)
            ChangeRelationAction.ApplyPlayerRelation(lord, SubModule.Balance.EventTrainingFailRelation);
        QueueApiEvent(SaSApiPublisher.OutcomeFailure, Texts.Ids.ApiTrainRecruitsLost);
    }

    // The arena sends ArenaTrainingRecruits recruits (the lord's culture BasicTroop) and wounds the ones knocked out.
    private static bool HasHealthyRecruits(MobileParty lordParty, CharacterObject recruit)
    {
        List<TroopRosterElement> members = lordParty.MemberRoster.GetTroopRoster();
        for (int i = 0; i < members.Count; i++)
        {
            if (members[i].Character == recruit)
                return members[i].Number - members[i].WoundedNumber >= SubModule.Balance.ArenaTrainingRecruits;
        }
        return false;
    }
}