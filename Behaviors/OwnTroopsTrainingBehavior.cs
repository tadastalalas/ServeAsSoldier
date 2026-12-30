using System.Collections.Generic;
using ServeAsSoldier.Core;
using ServeAsSoldier.Missions;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.GameMenus;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.Core;
using TaleWorlds.Localization;

namespace ServeAsSoldier.Behaviors;

// SaS-FEATURE: "Train your troops" in a town's arena menu while not enlisted: your healthy regular troops spar against you and your companions (Missions\CustomArenaBattleMissionController own-party mode: troop XP, wounds, focus points);
// the arena master's fee Balance.OwnTrainingFeeBase + Balance.OwnTrainingFeePerMan × men, paid to the town; needs Balance.OwnTrainingMinTroops men; once per Balance.ArenaTrainingCooldownDays | gate: not IsEnlisted + setting:OwnTroopsTrainingEnabled
public class OwnTroopsTrainingBehavior : CampaignBehaviorBase
{
    private const string ArenaMenu = "town_arena";
    private const string FeeVariable = "SAS_TRAINING_FEE";
    private const string CoinVariable = "SAS_COIN";

    public override void RegisterEvents() => CampaignEvents.OnSessionLaunchedEvent.AddNonSerializedListener(this, OnSessionLaunched);

    // Last training time is saved by EnlistmentBehavior (sas_own_training_time).
    public override void SyncData(IDataStore dataStore)
    {
    }

    private void OnSessionLaunched(CampaignGameStarter starter) =>
        starter.AddGameMenuOption(ArenaMenu, "sas_town_arena_train_troops", Texts.Ids.TownArenaTrainTroops, sas_town_arena_train_troops_on_condition, sas_town_arena_train_troops_on_consequence);

    private static bool sas_town_arena_train_troops_on_condition(MenuCallbackArgs args)
    {
        args.optionLeaveType = GameMenuOption.LeaveType.HostileAction;
        if (!SubModule.Settings.OwnTroopsTrainingEnabled || EnlistRules.IsEnlisted || Settlement.CurrentSettlement is not { IsTown: true })
            return false;
        int men = HealthyRegulars(MobileParty.MainParty.MemberRoster);
        int fee = Fee(men);
        MBTextManager.SetTextVariable(FeeVariable, fee);
        MBTextManager.SetTextVariable(CoinVariable, EnlistmentBehavior.CoinIcon, false);
        if (men < SubModule.Balance.OwnTrainingMinTroops)
        {
            TextObject reason = new(Texts.Ids.YouNeedAtLeastHealthy);
            reason.SetTextVariable("COUNT", SubModule.Balance.OwnTrainingMinTroops);
            Disable(args, reason);
        }
        else if (EnlistmentState.OwnTrainingTime != CampaignTime.Zero && EnlistmentState.OwnTrainingTime.ElapsedDaysUntilNow < SubModule.Balance.ArenaTrainingCooldownDays)
            Disable(args, Texts.TheMenHaveTrainedToday);
        else if (Hero.MainHero.HitPoints < CustomArenaBattleMissionController.HealthFloor(Hero.MainHero))
            Disable(args, Texts.YouAreTooBadlyHurt);
        else if (Hero.MainHero.Gold < fee)
            Disable(args, Texts.YouCannotPayTheArena);
        return true;
    }

    // The training type and the opponents' order are picked here, before the arena loads; the fee is taken only when both are chosen.
    private static void sas_town_arena_train_troops_on_consequence(MenuCallbackArgs args)
    {
        TextObject description = new(Texts.Ids.TheArenaMasterRentsYou);
        description.SetTextVariable("FEE", Fee(HealthyRegulars(MobileParty.MainParty.MemberRoster)));
        description.SetTextVariable("COIN", EnlistmentBehavior.CoinIcon);
        CustomArenaBattleMissionController.ShowTrainingInquiry(MobileParty.MainParty.MemberRoster, true, StartTraining, description.ToString());
    }

    private static void StartTraining(CustomArenaBattleMissionController.TrainingType trainingType, CustomArenaBattleMissionController.SpawnOrder spawnOrder)
    {
        if (EnlistRules.IsEnlisted || Settlement.CurrentSettlement is not { IsTown: true } town)
            return;
        TroopRoster roster = MobileParty.MainParty.MemberRoster;
        int fee = Fee(HealthyRegulars(roster));
        if (Hero.MainHero.Gold < fee)
            return;
        GiveGoldAction.ApplyForCharacterToSettlement(Hero.MainHero, town, fee);
        EnlistmentState.OwnTrainingTime = CampaignTime.Now;
        // Cleared by the controller when the mission ends.
        EnlistmentState.DisableProps = true;
        CustomArenaBattleMissionController.OpenMission(town, null, roster, trainingType, spawnOrder);
    }

    private static int Fee(int men) => SubModule.Balance.OwnTrainingFeeBase + SubModule.Balance.OwnTrainingFeePerMan * men;

    private static int HealthyRegulars(TroopRoster roster)
    {
        int count = 0;
        List<TroopRosterElement> members = roster.GetTroopRoster();
        for (int i = 0; i < members.Count; i++)
        {
            if (!members[i].Character.IsHero)
                count += members[i].Number - members[i].WoundedNumber;
        }
        return count;
    }

    private static void Disable(MenuCallbackArgs args, TextObject reason)
    {
        args.IsEnabled = false;
        args.Tooltip = reason;
    }
}
