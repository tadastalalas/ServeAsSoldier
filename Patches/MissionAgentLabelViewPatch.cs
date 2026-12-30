using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using ServeAsSoldier.Diagnostics;
using TaleWorlds.Engine;
using TaleWorlds.MountAndBlade.View.MissionViews;
// ReSharper disable UnusedType.Global
// ReSharper disable UnusedMember.Local

namespace ServeAsSoldier.Patches;

// SaS-FEATURE: No crash when two soldiers with the same not-yet-drawn banner get head labels in one spawn batch (naval deployment, banner mods) | gate: always | Transpiler: only the _labelMaterials.Add is swapped for the indexer; a Finalizer would leave the agent without a label mesh
[HarmonyPatch(typeof(MissionAgentLabelView), "InitAgentLabel")]
internal class MissionAgentLabelViewPatch
{
    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        MethodInfo add = AccessTools.Method(typeof(Dictionary<Texture, Material>), nameof(Dictionary<Texture, Material>.Add));
        MethodInfo setItem = AccessTools.PropertySetter(typeof(Dictionary<Texture, Material>), "Item");

        List<CodeInstruction> codes = [.. instructions];
        int replaced = 0;

        // The texture-cache lookup and the Add use different GetTableauTextureSmall results; the second may already be cached.
        for (int i = 0; i < codes.Count; i++)
        {
            if (!codes[i].Calls(add))
                continue;

            codes[i].operand = setItem;
            replaced++;
        }

        if (replaced != 1)
            SaSLogger.Warn($"MissionAgentLabelView.InitAgentLabel: expected 1 _labelMaterials.Add site, patched {replaced}. Verify IL against current game version.");

        return codes;
    }
}