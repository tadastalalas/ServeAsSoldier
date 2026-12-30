using System;
using System.Reflection;
using HarmonyLib;
using ServeAsSoldier.Diagnostics;
using TaleWorlds.CampaignSystem;

namespace ServeAsSoldier.Compat;

// SaS-FEATURE: Better Smithing Continued — smithing stamina in the lord's settlement recovers at its "Recovery rate inside towns" | gate: IsEnlisted + EnlistRules.StaySettlement (optional Better Smithing Continued, read by reflection) | Hourly: BSC sets vanilla's CraftingCampaignBehavior.GetStaminaHourlyRecoveryRate to 0 (Postfix) and recovers the main party's heroes itself (Postfix on HourlyTick) at its inside-towns multiplier only while the main party is inside a settlement, else at the outside-towns one; the hidden main party waits outside, so SaS adds the difference
internal static class BetterSmithingCompat
{
    private const string SettingsTypeName = "BetterSmithingContinued.Settings.MCMBetterSmithingSettings";
    private const string PatchesTypeName = "BetterSmithingContinued.MainFrame.Patches.CraftingCampaignBehaviorPatches";
    // MCM GlobalSettings<T>.Instance (static, on the generic base class).
    private const string InstanceName = "Instance";
    private const string InfiniteName = "InfiniteCraftingStamina";
    private const string InsideName = "CraftingStaminaRecoveryRateInsideTowns";
    private const string OutsideName = "CraftingStaminaRecoveryRateOutsideTowns";
    // BSC's own rate: vanilla's formula × multiplier, rounded (private static int (Hero, float)).
    private const string RateMethodName = "GetStaminaHourlyRecoveryRate";

    private static bool _resolved;
    private static MethodInfo? _instance;
    private static PropertyInfo? _infinite;
    private static PropertyInfo? _inside;
    private static PropertyInfo? _outside;
    private static Func<Hero, float, int>? _rate;

    // Hourly gain for a hero of the main party during the lord's settlement stay (EnlistmentBehavior.SettlementStay.cs): BSC's rate at the inside-towns multiplier
    // minus the outside-towns one it already gives the hidden main party. 0 with its unlimited stamina or without its settings instance (BSC gives none then either).
    // null = BSC not loaded, or its members not found (warned once): the vanilla rate applies.
    internal static int? SettlementStayGain(Hero hero)
    {
        if (!_resolved)
            Resolve();
        if (_rate == null || _instance == null || _infinite == null || _inside == null || _outside == null)
            return null;
        object? settings = _instance.Invoke(null, null);
        if (settings == null || _infinite.GetValue(settings) is true)
            return 0;
        float inside = (float)_inside.GetValue(settings);
        float outside = (float)_outside.GetValue(settings);
        return Math.Max(0, _rate(hero, inside) - _rate(hero, outside));
    }

    private static void Resolve()
    {
        _resolved = true;
        Type? settingsType = AccessTools.TypeByName(SettingsTypeName);
        if (settingsType == null)
        {
            SaSLogger.Debug("[Better Smithing Continued] not installed: smithing stamina in the lord's settlement at the vanilla rate.");
            return;
        }
        Type? patchesType = AccessTools.TypeByName(PatchesTypeName);
        MethodInfo? instance = AccessTools.PropertyGetter(settingsType, InstanceName);
        PropertyInfo? infinite = AccessTools.Property(settingsType, InfiniteName);
        PropertyInfo? inside = AccessTools.Property(settingsType, InsideName);
        PropertyInfo? outside = AccessTools.Property(settingsType, OutsideName);
        MethodInfo? rate = patchesType == null ? null : AccessTools.Method(patchesType, RateMethodName, [typeof(Hero), typeof(float)]);
        if (instance is not { IsStatic: true } || !settingsType.IsAssignableFrom(instance.ReturnType)
            || infinite?.PropertyType != typeof(bool) || inside?.PropertyType != typeof(float) || outside?.PropertyType != typeof(float)
            || rate is not { IsStatic: true } || rate.ReturnType != typeof(int))
        {
            SaSLogger.Warn($"[Better Smithing Continued] {SettingsTypeName}.{InstanceName} / {InfiniteName} / {InsideName} / {OutsideName} or {PatchesTypeName}.{RateMethodName}(Hero, float) "
                           + "not found: smithing stamina in the lord's settlement at the vanilla rate, which Better Smithing Continued may set to 0.");
            return;
        }
        _instance = instance;
        _infinite = infinite;
        _inside = inside;
        _outside = outside;
        _rate = AccessTools.MethodDelegate<Func<Hero, float, int>>(rate);
        SaSLogger.Debug("[Better Smithing Continued] found: smithing stamina in the lord's settlement at its inside-towns recovery rate.");
    }
}
