using HarmonyLib;
using ServeAsSoldier.Core;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.GameComponents;
// ReSharper disable UnusedType.Global
// ReSharper disable UnusedMember.Local

namespace ServeAsSoldier.Patches;

// SaS-FEATURE: Enlisted officer gets a maximal "sergeant score" (DefaultEncounterModel.GetLeadingScore: out-ranks heroes who are neither king nor army leader) | gate: IsEnlisted && IsOfficer | Postfix: original is side-effect free; we override the result for Hero.MainHero only
[HarmonyPatch(typeof(DefaultEncounterModel), nameof(DefaultEncounterModel.GetCharacterSergeantScore))]
internal class DefaultEncounterModelPatch
{
    private const int EnlistedPlayerSergeantScore = 1_000_000;

    private static void Postfix(Hero hero, ref int __result)
    {
        if (hero == null || hero != Hero.MainHero || !EnlistRules.IsEnlisted || !EnlistRules.IsOfficer) return;
        __result = EnlistedPlayerSergeantScore;
    }
}