using HarmonyLib;
using ServeAsSoldier.Core;
using ServeAsSoldier.Diagnostics;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.Party;
// ReSharper disable UnusedType.Global
// ReSharper disable UnusedMember.Local
// ReSharper disable InconsistentNaming

namespace ServeAsSoldier.Patches;

// SaS-FEATURE: No crash on the "settlement taken" menu when the besieging army's leader died in the won siege assault | gate: IsEnlisted | Prefix: the two sub-menus this init switches to read _besiegerParty.CurrentSettlement with no null check, so the menu must be skipped
// Vanilla bug (1.5.7): the leader is killed when the battle ends, his army is dissolved, so the player enters the settlement alone and the leader's party never does.
// Fragile: string-named private method and private field; re-verify against dnSpy on every game update.
[HarmonyPatch(typeof(SiegeAftermathCampaignBehavior), "menu_settlement_taken_on_init")]
internal class SiegeAftermathCampaignBehaviorPatch
{
    // Skipped: the empty menu stays for one frame; EnlistmentBehavior.Tick then ends the service (lord dead) or opens party_wait, and closes the settlement encounter.
    private static bool Prefix(MobileParty ____besiegerParty)
    {
        if (!EnlistRules.IsEnlisted || ____besiegerParty == MobileParty.MainParty || ____besiegerParty?.CurrentSettlement != null)
            return true;

        SaSLogger.Warn($"Settlement taken menu skipped: besieger {____besiegerParty?.Name} (active {____besiegerParty?.IsActive}, leader {____besiegerParty?.LeaderHero?.Name}) is not inside a settlement;"
                       + $" lord {EnlistRules.Lord?.Name} (alive {EnlistRules.Lord?.IsAlive}).");
        return false;
    }
}