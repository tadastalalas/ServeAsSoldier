using HarmonyLib;
using ServeAsSoldier.Core;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
// ReSharper disable UnusedType.Global
// ReSharper disable UnusedMember.Local

namespace ServeAsSoldier.Patches;

// SaS-FEATURE: Player's clan banner shows as the lord's clan banner (shields, party icon, nameplate, UI) while enlisted | gate: IsEnlisted | Postfix: getter is side-effect free; result overridden for the player's clan only, _banner never written
[HarmonyPatch(typeof(Clan), nameof(Clan.Banner), MethodType.Getter)]
internal class ClanPatch
{
    private static void Postfix(Clan __instance, ref Banner __result)
    {
        if (!EnlistRules.IsEnlisted || __instance == null || __instance != Hero.MainHero?.Clan) return;
        __result = EnlistRules.Lord?.ClanBanner ?? __result;
    }
}