using HarmonyLib;
using ServeAsSoldier.Core;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade.Source.Missions.Handlers;
// ReSharper disable UnusedType.Global
// ReSharper disable UnusedMember.Local

namespace ServeAsSoldier.Patches;

// SaS-FEATURE: Retreat/surrender blocked in scripted event battles | gate: IsEnlisted + EnlistmentState.NoRetreat + setting:AllowEventBattleSkip (off) | Prefix: vanilla pauses the engine and opens the retreat inquiry inside the method, so it must be skipped
[HarmonyPatch(typeof(BasicMissionHandler), nameof(BasicMissionHandler.CreateWarningWidgetForResult))]
internal class BasicMissionHandlerPatch
{
    private static bool Prefix()
    {
        if (!EnlistRules.IsEnlisted || !EnlistmentState.NoRetreat || SubModule.Settings.AllowEventBattleSkip)
            return true;

        InformationManager.DisplayMessage(new InformationMessage(Texts.YouCannotRetreatFromThis.ToString()));
        return false;
    }
}