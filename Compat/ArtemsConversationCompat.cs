using System;
using System.Reflection;
using HarmonyLib;
using ServeAsSoldier.Core;
using ServeAsSoldier.Diagnostics;
using TaleWorlds.CampaignSystem.Conversation;

namespace ServeAsSoldier.Compat;

// SaS-FEATURE: Artem's Nostalgic Conversations — talks with people in the lord's town or castle are not moved to its outdoor scene; the game's own talk shows the keep or the streets | gate: IsEnlisted (optional Artem's Nostalgic Conversations, TryApply) | Prefix: its prefix on ConversationManager.OpenMapConversation opens the outdoor mission itself whenever Settlement.CurrentSettlement is null, so it must be skipped; with "true" the vanilla talk opens, as the mod does in settlements by default
internal static class ArtemsConversationCompat
{
    private const string PatchTypeName = "ArtemsNostalgicConversation.ConversationPatch";
    private const string PatchMethodName = "Prefix";

    internal static void TryApply(Harmony harmony)
    {
        Type? patchType = AccessTools.TypeByName(PatchTypeName);
        if (patchType == null)
        {
            SaSLogger.Debug("[Artem's Nostalgic Conversations] not installed, compat patch skipped.");
            return;
        }

        MethodInfo? target = AccessTools.DeclaredMethod(patchType, PatchMethodName, [typeof(ConversationCharacterData), typeof(ConversationCharacterData)]);
        if (target == null || target.ReturnType != typeof(bool))
        {
            SaSLogger.Warn($"[Artem's Nostalgic Conversations] {PatchTypeName}.{PatchMethodName} not found, compat patch skipped: talks in the lord's town or castle play outdoors.");
            return;
        }

        harmony.Patch(target, prefix: new HarmonyMethod(typeof(ArtemsConversationCompat), nameof(Prefix)));
        SaSLogger.Debug("[Artem's Nostalgic Conversations] compat patch applied.");
    }

    // __1: the partner (by position: parameter names of another mod).
    private static bool Prefix(ConversationCharacterData __1, ref bool __result)
    {
        if (!EnlistRules.IsEnlisted || TalkPlace.SettlementOf(__1.Character) == null)
            return true;
        __result = true;
        return false;
    }
}
