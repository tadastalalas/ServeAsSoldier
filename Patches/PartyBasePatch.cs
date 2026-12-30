using System;
using HarmonyLib;
using ServeAsSoldier.Core;
using TaleWorlds.CampaignSystem.Party;

// ReSharper disable UnusedType.Global
// ReSharper disable UnusedMember.Local
// ReSharper disable InconsistentNaming

namespace ServeAsSoldier.Patches;

// SaS-FEATURE: The enlisted player and his companions wear the lord's team colors in battle (vanilla player team takes the main party's clan colors) | gate: IsEnlisted | Postfix: getter is side-effect free and not saved; result overridden for the main party only
[HarmonyPatch(typeof(PartyBase), nameof(PartyBase.PrimaryColorPair), MethodType.Getter)]
internal class PartyBasePrimaryColorPairPatch
{
    private static void Postfix(PartyBase __instance, ref Tuple<uint, uint> __result)
    {
        if (EnlistRules.IsEnlisted && __instance != null && __instance == PartyBase.MainParty && EnlistRules.LordParty?.Party is { } lordParty)
            __result = lordParty.PrimaryColorPair;
    }
}