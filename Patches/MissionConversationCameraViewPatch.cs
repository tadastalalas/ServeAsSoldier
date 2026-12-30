using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using SandBox.View.Missions;
using ServeAsSoldier.Diagnostics;
using TaleWorlds.MountAndBlade;
// ReSharper disable UnusedType.Global
// ReSharper disable UnusedMember.Local

namespace ServeAsSoldier.Patches;

// SaS-FEATURE: Conversation camera null-safety when the player agent is gone (post-battle in-mission talks) | gate: always | Transpiler: only the two Agent.Main.GetLookAgent() sites are made null-safe; a Prefix-skip would also drop NPC look updates, a Finalizer would leave state half-applied
[HarmonyPatch(typeof(MissionConversationCameraView), "UpdateAgentLooksForConversation")]
internal class MissionConversationCameraViewUpdateAgentLooksForConversationPatch
{
	private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
	{
		MethodInfo getMain = AccessTools.PropertyGetter(typeof(Agent), nameof(Agent.Main));
		MethodInfo getLookAgent = AccessTools.Method(typeof(Agent), nameof(Agent.GetLookAgent));
		MethodInfo helper = AccessTools.Method(typeof(MissionConversationCameraViewUpdateAgentLooksForConversationPatch), nameof(SafeGetMainLookAgent));

		List<CodeInstruction> codes = [.. instructions];
		int replaced = 0;

		// Fuse `call Agent.get_Main(); callvirt Agent.GetLookAgent()` into `call SafeGetMainLookAgent()`.
		for (int i = 0; i < codes.Count - 1; i++)
		{
			if (!codes[i].Calls(getMain) || !codes[i + 1].Calls(getLookAgent))
				continue;

			codes[i] = new CodeInstruction(OpCodes.Call, helper).WithLabels(codes[i].labels).WithBlocks(codes[i].blocks);
			codes.RemoveAt(i + 1);
			replaced++;
		}

		if (replaced != 2)
			SaSLogger.Warn($"MissionConversationCameraView.UpdateAgentLooksForConversation: expected 2 Agent.Main.GetLookAgent() sites, patched {replaced}. Verify IL against current game version.");

		return codes;
	}

	private static Agent SafeGetMainLookAgent() => Agent.Main?.GetLookAgent();
}

// SaS-FEATURE: Skip player-relative conversation camera framing when the player agent is gone | gate: always | Prefix: every branch dereferences Agent.Main, so the method must not run at all
[HarmonyPatch(typeof(MissionConversationCameraView), "SetFocusedObjectForCameraFocus")]
internal class MissionConversationCameraViewSetFocusedObjectForCameraFocusPatch
{
	private static bool Prefix() => Agent.Main != null;
}