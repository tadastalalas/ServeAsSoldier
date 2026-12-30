using HarmonyLib;
using TaleWorlds.CampaignSystem.GameComponents;
using TaleWorlds.CampaignSystem.Party;
// ReSharper disable UnusedType.Global
// ReSharper disable UnusedMember.Local

namespace ServeAsSoldier.Patches;

// SaS-FEATURE: Army influence cost NRE guard for leaderless/clanless parties (returns int.MaxValue) | gate: always | Prefix: vanilla dereferences LeaderHero/Clan unconditionally, so it must be skipped
[HarmonyPatch(typeof(DefaultArmyManagementCalculationModel), nameof(DefaultArmyManagementCalculationModel.CalculatePartyInfluenceCost))]
internal class DefaultArmyManagementCalculationModelPatch
{
    private static bool Prefix(MobileParty armyLeaderParty, MobileParty party, ref int __result)
    {
        if (armyLeaderParty?.LeaderHero?.Clan != null && party?.LeaderHero?.Clan != null)
            return true;

        __result = int.MaxValue;
        return false;
    }
}