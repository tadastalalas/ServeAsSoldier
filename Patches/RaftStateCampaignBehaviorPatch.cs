using System;
using System.Reflection;
using HarmonyLib;
using ServeAsSoldier.Core;
using ServeAsSoldier.Diagnostics;
using TaleWorlds.CampaignSystem.Party;

namespace ServeAsSoldier.Patches;

// SaS-FEATURE: No NavalDLC raft menu ("no seaworthy ship … nearest shore") after the lord's naval battles: the main party is never rafted while the lord's party carries it | gate: IsEnlisted (optional NavalDLC, TryApply) | Postfix: vanilla's stranded check matches the shipless main party SaS activates for the lord's battles
internal static class RaftStateCampaignBehaviorPatch
{
    private const string BehaviorTypeName = "NavalDLC.CampaignBehaviors.RaftStateCampaignBehavior";
    private const string MethodName = "ShouldActivateRaftStateForMobileParty";

    internal static void TryApply(Harmony harmony)
    {
        Type behaviorType = AccessTools.TypeByName(BehaviorTypeName);
        if (behaviorType == null)
        {
            SaSLogger.Debug("[NavalDLC] not installed, raft state patch skipped.");
            return;
        }

        MethodBase target = AccessTools.Method(behaviorType, MethodName, [typeof(MobileParty)]);
        if (target == null)
        {
            SaSLogger.Warn($"[NavalDLC] RaftStateCampaignBehavior.{MethodName}(MobileParty) not found, patch skipped.");
            return;
        }

        harmony.Patch(target, postfix: new HarmonyMethod(typeof(RaftStateCampaignBehaviorPatch), nameof(Postfix)));
        SaSLogger.Debug("[NavalDLC] raft state patch applied.");
    }

    // Shared by OnMapEventEnded / OnPartyLeftArmy / OnShipDestroyed; FollowLord puts the main party back on the lord every tick.
    // Lord dead, captured or party-less: the service ends next tick, so vanilla rafts the party as before.
    // Parameter name must match vanilla exactly (Harmony binds by name).
    private static void Postfix(MobileParty mobileParty, ref bool __result)
    {
        if (__result && mobileParty is { IsMainParty: true } && EnlistRules.Lord is { IsAlive: true, PartyBelongedTo: not null })
            __result = false;
    }
}