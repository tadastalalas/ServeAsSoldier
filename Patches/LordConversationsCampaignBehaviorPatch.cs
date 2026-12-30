using HarmonyLib;
using ServeAsSoldier.Core;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
// ReSharper disable UnusedType.Global
// ReSharper disable UnusedMember.Local

namespace ServeAsSoldier.Patches;

// SaS-FEATURE: "Attack neutral lord" option hidden while enlisted | gate: IsEnlisted | Postfix: condition result forced false
[HarmonyPatch(typeof(LordConversationsCampaignBehavior), "conversation_lord_is_threated_neutral_on_condition")]
internal class LordConversationsCampaignBehaviorThreatedNeutralOnConditionPatch
{
	private static void Postfix(ref bool __result) => __result &= !EnlistRules.IsEnlisted;
}

// SaS-FEATURE: "Discussions" submenu hidden while enlisted | gate: IsEnlisted | Postfix: condition result forced false
[HarmonyPatch(typeof(LordConversationsCampaignBehavior), "conversation_hero_main_options_discussions")]
internal class LordConversationsCampaignBehaviorMainOptionsDiscussionsPatch
{
	private static void Postfix(ref bool __result) => __result &= !EnlistRules.IsEnlisted;
}

// SaS-FEATURE: Vanilla "hire wanderer" option hidden while enlisted (SaSConversationsBehavior's hire line replaces it: tier cap, SaS price, state-issue kit) | gate: IsEnlisted | Postfix: condition result forced false
[HarmonyPatch(typeof(LordConversationsCampaignBehavior), "conversation_hero_hire_on_condition")]
internal class LordConversationsCampaignBehaviorHeroHireOnConditionPatch
{
	private static void Postfix(ref bool __result) => __result &= !EnlistRules.IsEnlisted;
}
	
// SaS-FEATURE: "Do you have a quest" option hidden while enlisted | gate: IsEnlisted | Postfix: condition result forced false
[HarmonyPatch(typeof(LordConversationsCampaignBehavior), "conversation_hero_main_options_have_issue_on_condition")]
internal class LordConversationsCampaignBehaviorHaveIssueOnConditionPatch
{
	private static void Postfix(ref bool __result) => __result &= !EnlistRules.IsEnlisted;
}