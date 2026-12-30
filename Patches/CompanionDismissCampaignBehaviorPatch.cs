using System.Reflection;
using HarmonyLib;
using SandBox;
using SandBox.Conversation;
using SandBox.Missions.AgentBehaviors;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.Settlements.Locations;

namespace ServeAsSoldier.Patches;

// SaS-FEATURE: Firing a companion inside a settlement with no active conversation no longer crashes | gate: always | Prefix: replaces vanilla OnCompanionRemoved (copy + null guard); the original's NRE path must not run
// Replaces SandBox.CampaignBehaviors.CompanionDismissCampaignBehavior.OnCompanionRemoved (internal class → TypeByName).
// Identical to vanilla 1.5.7 except for the OneToOneConversationAgent null guard:
// vanilla NREs when a companion is fired inside a settlement with no active conversation.
[HarmonyPatch]
internal class CompanionDismissCampaignBehaviorPatch
{
    private static MethodBase TargetMethod() =>
        AccessTools.Method(AccessTools.TypeByName("SandBox.CampaignBehaviors.CompanionDismissCampaignBehavior"), "OnCompanionRemoved");

    private static bool Prefix(Hero companion, RemoveCompanionAction.RemoveCompanionDetail detail)
    {
        if (companion == null)
            return false;

        LocationComplex.Current?.RemoveCharacterIfExists(companion);
        PlayerEncounter.LocationEncounter?.RemoveAccompanyingCharacter(companion);

        if (detail != RemoveCompanionAction.RemoveCompanionDetail.Fire || Hero.MainHero?.CurrentSettlement == null)
            return false;

        AgentNavigator navigator = ConversationMission.OneToOneConversationAgent?.GetComponent<CampaignAgentComponent>()?.AgentNavigator;
        if (navigator?.GetActiveBehavior() is FollowAgentBehavior)
            navigator.GetBehaviorGroup<DailyBehaviorGroup>()?.RemoveBehavior<FollowAgentBehavior>();

        return false;
    }
}