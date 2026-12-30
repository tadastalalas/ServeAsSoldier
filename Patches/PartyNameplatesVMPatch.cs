using HarmonyLib;
using SandBox.ViewModelCollection.Nameplate;
using ServeAsSoldier.Core;

// ReSharper disable UnusedType.Global
// ReSharper disable UnusedMember.Local

namespace ServeAsSoldier.Patches;

// SaS-FEATURE: Hide the player's own party nameplate on the map while enlisted (player travels inside the lord's party), shown during a bait run | gate: IsEnlisted && !IsBaitRunning | Postfix: vanilla re-creates PlayerNameplate on visibility change; we clear it after Update so the rest of the method still runs
[HarmonyPatch(typeof(PartyNameplatesVM), nameof(PartyNameplatesVM.Update))]
internal class PartyNameplatesVMPatch
{
    private static void Postfix(PartyNameplatesVM __instance)
    {
        if (!EnlistRules.IsEnlisted || EnlistRules.IsBaitRunning || __instance?.PlayerNameplate == null) return;
        __instance.PlayerNameplate.Clear();
        __instance.PlayerNameplate = null;
    }
}