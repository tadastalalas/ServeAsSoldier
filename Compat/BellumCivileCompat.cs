using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using ServeAsSoldier.Diagnostics;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Settlements;

namespace ServeAsSoldier.Compat;

// SaS-FEATURE: Bellum Civile vassalage castle — only a clean crown barony is offered (the king's clan holds it de jure and de facto, no other clan's active claim, no Bellum fief vote or allocation pending); the gift passes as a completed crown allocation, so the player gets the legal title and the king's clan keeps no claim | gate: always (optional Bellum Civile, TryInit)
// Reflection by name: Bellum has no public "crown grants a barony" API. Members from Bellum dnSpy (FeudalTitleBehavior, FiefDeliberationBehavior, FeudalTitleRecord, FeudalClaimRecord).
internal static class BellumCivileCompat
{
    private const string LogTag = "[BellumCivile]";
    private const string TitleBehaviorTypeName = "BellumCivile.Behaviors.FeudalTitleBehavior";
    private const string DeliberationBehaviorTypeName = "BellumCivile.Behaviors.FiefDeliberationBehavior";
    private const string TitleRecordTypeName = "BellumCivile.FeudalTitleRecord";
    private const string ClaimRecordTypeName = "BellumCivile.FeudalClaimRecord";

    // Title id → clan id. FeudalTitleBehavior.OnSettlementOwnerChanged reads it through ConsumeAllocationCustody: a custodian equal to the
    // previous holder means "allocation completed without custodian claim" instead of RegisterDisplacedLegalOwnerClaimIfNeeded.
    private const string CustodianFieldName = "_allocationCustodianByTitle";

    private static bool _ready;
    private static MethodInfo? _getTitleBehavior;
    private static MethodInfo? _getDeliberationBehavior;
    private static MethodInfo? _tryGetBarony;
    private static MethodInfo? _getActiveClaims;
    private static MethodInfo? _hasPendingFiefVote;
    private static FieldInfo? _custodianField;
    private static PropertyInfo? _titleId;
    private static PropertyInfo? _titleIsActive;
    private static PropertyInfo? _deJureHolder;
    private static PropertyInfo? _deFactoHolder;
    private static PropertyInfo? _claimantClanId;
    private static PropertyInfo? _claimTargetTitleId;

    internal static void TryInit()
    {
        Type? titleBehaviorType = AccessTools.TypeByName(TitleBehaviorTypeName);
        if (titleBehaviorType == null)
        {
            SaSLogger.Debug($"{LogTag} not installed, castle grant uses vanilla rules.");
            return;
        }

        Type? deliberationBehaviorType = AccessTools.TypeByName(DeliberationBehaviorTypeName);
        Type? titleRecordType = AccessTools.TypeByName(TitleRecordTypeName);
        Type? claimRecordType = AccessTools.TypeByName(ClaimRecordTypeName);
        _getTitleBehavior = BehaviorGetter(titleBehaviorType);
        _getDeliberationBehavior = BehaviorGetter(deliberationBehaviorType);
        _tryGetBarony = titleRecordType == null ? null : AccessTools.Method(titleBehaviorType, "TryGetBarony", [typeof(Settlement), titleRecordType.MakeByRefType()]);
        _getActiveClaims = AccessTools.Method(titleBehaviorType, "GetActiveClaims", Type.EmptyTypes);
        _hasPendingFiefVote = deliberationBehaviorType == null ? null : AccessTools.Method(deliberationBehaviorType, "HasPendingFiefVoteForSettlement", [typeof(Kingdom), typeof(Settlement)]);
        _titleId = titleRecordType == null ? null : AccessTools.Property(titleRecordType, "TitleId");
        _titleIsActive = titleRecordType == null ? null : AccessTools.Property(titleRecordType, "IsActive");
        _deJureHolder = titleRecordType == null ? null : AccessTools.Property(titleRecordType, "DeJureHolderClanId");
        _deFactoHolder = titleRecordType == null ? null : AccessTools.Property(titleRecordType, "DeFactoHolderClanId");
        _claimantClanId = claimRecordType == null ? null : AccessTools.Property(claimRecordType, "ClaimantClanId");
        _claimTargetTitleId = claimRecordType == null ? null : AccessTools.Property(claimRecordType, "TargetTitleId");
        _custodianField = AccessTools.Field(titleBehaviorType, CustodianFieldName);

        _ready = _getTitleBehavior != null && _getDeliberationBehavior != null && _tryGetBarony?.ReturnType == typeof(bool)
            && _getActiveClaims != null && _hasPendingFiefVote?.ReturnType == typeof(bool)
            && _titleId != null && _titleIsActive != null && _deJureHolder != null && _deFactoHolder != null
            && _claimantClanId != null && _claimTargetTitleId != null;
        if (!_ready)
        {
            SaSLogger.Warn($"{LogTag} title / claim / fief-vote members not found, castle grant uses vanilla rules (Bellum may keep a claim for the king's clan).");
            return;
        }
        if (_custodianField == null)
            SaSLogger.Warn($"{LogTag} {TitleBehaviorTypeName}.{CustodianFieldName} not found, the king's clan keeps a claim on a granted castle.");
        SaSLogger.Debug($"{LogTag} compat ready.");
    }

    // True without Bellum (vanilla rules decide). With Bellum: an active barony held de jure and de facto by the crown clan,
    // no active claim by another clan, no Bellum fief vote and no allocation pending for it.
    internal static bool IsCleanCrownBarony(Settlement castle, Clan crown)
    {
        if (!_ready || Invoke(_getTitleBehavior) is not { } behavior)
            return true;
        if (!TryGetBarony(behavior, castle, out object? title) || title == null)
            return false;
        string? titleId = _titleId!.GetValue(title) as string;
        if (string.IsNullOrEmpty(titleId) || _titleIsActive!.GetValue(title) is not true
            || _deJureHolder!.GetValue(title) as string != crown.StringId || _deFactoHolder!.GetValue(title) as string != crown.StringId)
            return false;
        if (HasClaimBy(behavior, titleId!, crown.StringId, false))
            return false;
        if (Custodians(behavior)?.ContainsKey(titleId!) == true)
            return false;
        return crown.Kingdom == null || Invoke(_getDeliberationBehavior) is not { } deliberation
            || _hasPendingFiefVote!.Invoke(deliberation, [crown.Kingdom, castle]) is not true;
    }

    // Vanilla gift; with Bellum the crown clan is booked as the castle's allocation custodian for the duration of the gift.
    internal static void GiftCastle(Settlement castle, Hero newOwner)
    {
        string crownId = castle.OwnerClan?.StringId ?? string.Empty;
        object? behavior = _ready ? Invoke(_getTitleBehavior) : null;
        string? titleId = behavior != null && TryGetBarony(behavior, castle, out object? title) && title != null ? _titleId!.GetValue(title) as string : null;
        IDictionary<string, string>? custodians = behavior != null ? Custodians(behavior) : null;
        if (behavior == null || string.IsNullOrEmpty(titleId) || custodians == null || crownId.Length == 0)
        {
            ChangeOwnerOfSettlementAction.ApplyByGift(castle, newOwner);
            if (behavior != null)
                LogGrant(behavior, castle, titleId, crownId, newOwner.Clan);
            return;
        }

        custodians[titleId!] = crownId;
        try
        {
            ChangeOwnerOfSettlementAction.ApplyByGift(castle, newOwner);
        }
        finally
        {
            // Bellum removes it when the transfer runs through ConsumeAllocationCustody; never leave ours behind.
            if (custodians.TryGetValue(titleId!, out string? left) && left == crownId)
                custodians.Remove(titleId!);
        }
        LogGrant(behavior, castle, titleId, crownId, newOwner.Clan);
    }

    private static void LogGrant(object behavior, Settlement castle, string? titleId, string crownId, Clan? recipient)
    {
        string deJure = TryGetBarony(behavior, castle, out object? title) && title != null ? _deJureHolder!.GetValue(title) as string ?? "" : "";
        bool crownClaim = !string.IsNullOrEmpty(titleId) && HasClaimBy(behavior, titleId!, crownId, true);
        string line = $"{LogTag} castle {castle.StringId} ({titleId}) granted by {crownId} to {recipient?.StringId}: de jure holder {deJure}, crown claim kept {crownClaim}.";
        if (deJure != recipient?.StringId || crownClaim)
            SaSLogger.Warn(line);
        else
            SaSLogger.Debug(line);
    }

    // matchClan true: a claim by clanId; false: a claim by any other clan.
    private static bool HasClaimBy(object behavior, string titleId, string clanId, bool matchClan)
    {
        if (_getActiveClaims!.Invoke(behavior, null) is not IEnumerable claims)
            return false;
        foreach (object? claim in claims)
        {
            if (claim == null || _claimTargetTitleId!.GetValue(claim) as string != titleId)
                continue;
            if ((_claimantClanId!.GetValue(claim) as string == clanId) == matchClan)
                return true;
        }
        return false;
    }

    private static bool TryGetBarony(object behavior, Settlement settlement, out object? title)
    {
        object?[] args = [settlement, null];
        bool found = _tryGetBarony!.Invoke(behavior, args) is true;
        title = found ? args[1] : null;
        return found;
    }

    private static IDictionary<string, string>? Custodians(object behavior) =>
        _custodianField?.GetValue(behavior) as IDictionary<string, string>;

    private static object? Invoke(MethodInfo? getter) => Campaign.Current == null ? null : getter?.Invoke(null, null);

    private static MethodInfo? BehaviorGetter(Type? behaviorType) =>
        behaviorType != null && typeof(CampaignBehaviorBase).IsAssignableFrom(behaviorType)
            ? AccessTools.Method(typeof(BellumCivileCompat), nameof(GetBehavior)).MakeGenericMethod(behaviorType)
            : null;

    private static T? GetBehavior<T>() where T : CampaignBehaviorBase => Campaign.Current?.GetCampaignBehavior<T>();
}
