using System;
using System.Linq.Expressions;
using System.Reflection;
using HarmonyLib;
using ServeAsSoldier.Diagnostics;
// ReSharper disable UnusedMember.Local
// ReSharper disable InconsistentNaming

namespace ServeAsSoldier.Patches;

// SaS-FEATURE: Naval battles below officer tier: the player's ship never keeps the player controller, so his movement never steers it | gate: IsEnlisted && !IsOfficer (optional NavalDLC, TryApply) | Postfix: vanilla UpdateController keeps a Player controller from deployment (it only replaces a missing one) and gives one to a player pilot; SetController itself must stay vanilla because UpdateController casts to PlayerShipController right after requesting Player
internal static class MissionShipPatch
{
    private const string MissionShipTypeName = "NavalDLC.Missions.Objects.MissionShip";

    private static Func<object, bool> _isPlayerControlled;
    private static Action<object> _setAiController;

    internal static void TryApply(Harmony harmony)
    {
        Type shipType = AccessTools.TypeByName(MissionShipTypeName);
        if (shipType == null)
        {
            SaSLogger.Debug("[NavalDLC] not installed, ship controller patch skipped.");
            return;
        }

        MethodInfo target = AccessTools.Method(shipType, "UpdateController", Type.EmptyTypes);
        MethodInfo isPlayerControlled = AccessTools.PropertyGetter(shipType, "IsPlayerControlled");
        MethodInfo setController = AccessTools.Method(shipType, "SetController");
        Type controllerType = setController?.GetParameters() is { Length: 2 } parameters ? parameters[0].ParameterType : null;
        if (target == null || isPlayerControlled == null || controllerType is not { IsEnum: true } || !Enum.IsDefined(controllerType, "AI"))
        {
            SaSLogger.Warn("[NavalDLC] MissionShip.UpdateController / IsPlayerControlled / SetController(ShipControllerType, bool) not found, patch skipped.");
            return;
        }

        // Compiled once: NavalDLC is not referenced, and plain reflection calls would allocate every frame.
        ParameterExpression ship = Expression.Parameter(typeof(object), "ship");
        UnaryExpression typedShip = Expression.Convert(ship, shipType);
        _isPlayerControlled = Expression.Lambda<Func<object, bool>>(Expression.Call(typedShip, isPlayerControlled), ship).Compile();
        _setAiController = Expression.Lambda<Action<object>>(
            Expression.Call(typedShip, setController, Expression.Constant(Enum.Parse(controllerType, "AI"), controllerType), Expression.Constant(true)),
            ship).Compile();

        harmony.Patch(target, postfix: new HarmonyMethod(typeof(MissionShipPatch), nameof(Postfix)));
        SaSLogger.Debug("[NavalDLC] ship controller patch applied.");
    }

    // Hot path: every frame per ship.
    private static void Postfix(object __instance)
    {
        if (__instance != null && AssignPlayerRoleInTeamMissionControllerAfterStartPatch.IsCommonSoldier && _isPlayerControlled(__instance))
            _setAiController(__instance);
    }
}