using HarmonyLib;
using ServeAsSoldier.Core;
using TaleWorlds.CampaignSystem.CampaignBehaviors.CommentBehaviors;
// ReSharper disable UnusedType.Global
// ReSharper disable UnusedMember.Local

namespace ServeAsSoldier.Patches;

// SaS-FEATURE: No war popup / chat-log line for SaS's own diplomacy sync below OfficerTier | gate: IsDiplomacySyncNoticeHidden (IsEnlisted + !IsOfficer while the sync runs) | Prefix: the log entry and the popup are made in this one listener; skipping it is the only way to drop both
// Private method by name, checked against 1.5.7.
[HarmonyPatch(typeof(CommentOnDeclareWarBehavior), "OnWarDeclared")]
internal class CommentOnDeclareWarBehaviorPatch
{
    private static bool Prefix() => !EnlistRules.IsDiplomacySyncNoticeHidden;
}