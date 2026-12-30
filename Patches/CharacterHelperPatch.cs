using HarmonyLib;
using Helpers;
using SandBox.Conversation.MissionLogics;
using ServeAsSoldier.Core;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.MountAndBlade;
// ReSharper disable UnusedType.Global
// ReSharper disable UnusedMember.Local

namespace ServeAsSoldier.Patches;

// SaS-FEATURE: In an SaS talk at sea the lord (any hero partner) stands on the player's deck in his land pose, not holding a rope across to another ship | gate: IsEnlisted | Prefix: vanilla gives the "naval" idle to every agent whose own party is at sea and not the main party, and the lord's agent belongs to his party (SimpleAgentOrigin.Party = PartyBelongedTo); the party is dropped for a same-ship talk (partner's ConversationCharacterData.Party null, EnlistmentBehavior.OpenConversation), the only use of it in the method
[HarmonyPatch(typeof(CharacterHelper), nameof(CharacterHelper.GetStandingBodyIdle))]
internal class CharacterHelperShipTalkPosePatch
{
    private static void Prefix(ref PartyBase? party)
    {
        if (party?.MobileParty is { IsCurrentlyAtSea: true } && EnlistRules.IsEnlisted
            && Mission.Current?.GetMissionBehavior<ConversationMissionLogic>() is { OtherSideConversationData.Party: null })
            party = null;
    }
}

// SaS-FEATURE: The soldier bringing a promotion stands wounded (weary) by his troop's wounded share, else in a proud stance | gate: IsEnlisted | Postfix: vanilla gives every regular the "normal" idle and the weary pose only to wounded heroes; the result is only replaced for the promotion speaker
[HarmonyPatch(typeof(CharacterHelper), nameof(CharacterHelper.GetStandingBodyIdle))]
internal class CharacterHelperPatch
{
    private static void Postfix(CharacterObject character, ref string __result)
    {
        if (character == null) return;
        if (EnlistRules.PromotionSpeakerPose(character) is { } pose) __result = pose;
    }
}