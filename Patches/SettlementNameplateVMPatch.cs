using System;
using HarmonyLib;
using SandBox.ViewModelCollection.Nameplate;
using ServeAsSoldier.Core;

// ReSharper disable UnusedType.Global
// ReSharper disable UnusedMember.Local

namespace ServeAsSoldier.Patches;

// SaS-FEATURE: Lord's destination settlement is tracked on the map (previous destination untracked) | gate: IsEnlisted | Postfix: Track/Untrack are private, called after vanilla rebinds IsTracked so our value wins
[HarmonyPatch(typeof(SettlementNameplateVM), nameof(SettlementNameplateVM.RefreshBindValues))]
internal class SettlementNameplateVMPatch
{
    private static readonly Action<SettlementNameplateVM> Track =
        AccessTools.MethodDelegate<Action<SettlementNameplateVM>>(AccessTools.Method(typeof(SettlementNameplateVM), "Track"));

    private static readonly Action<SettlementNameplateVM> Untrack =
        AccessTools.MethodDelegate<Action<SettlementNameplateVM>>(AccessTools.Method(typeof(SettlementNameplateVM), "Untrack"));
    
    private static void Postfix(SettlementNameplateVM __instance)
    {
        if (!EnlistRules.IsEnlisted || __instance?.Settlement == null) return;
        if (__instance.Settlement == EnlistmentState.TrackedSettlement) Track?.Invoke(__instance);
        else if (__instance.Settlement == EnlistmentState.UntrackedSettlement) Untrack?.Invoke(__instance);
    }
}