using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using ServeAsSoldier.Core;
using ServeAsSoldier.Diagnostics;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
// ReSharper disable UnusedType.Global
// ReSharper disable UnusedMember.Local

namespace ServeAsSoldier.Patches;

// SaS-FEATURE: No vanilla vassal/mercenary offers while enlisted — offers pending at enlist are cancelled, no new ones are rolled (SaS has its own reputation-based vassal promotion) | gate: IsEnlisted | Prefix: the whole daily roll must be skipped; there is no result to post-process
[HarmonyPatch(typeof(VassalAndMercenaryOfferCampaignBehavior), "DailyTick")]
internal class VassalAndMercenaryOfferCampaignBehaviorPatch
{
    // Private offer state, names checked against 1.5.7: the pending mercenary offer and the vassal offers by kingdom.
    private static readonly FieldInfo? MercenaryOfferField = AccessTools.Field(typeof(VassalAndMercenaryOfferCampaignBehavior), "_currentMercenaryOffer");
    private static readonly FieldInfo? VassalOffersField = AccessTools.Field(typeof(VassalAndMercenaryOfferCampaignBehavior), "_vassalOffers");

    private static bool Prefix() => !EnlistRules.IsEnlisted;

    // From EnlistmentBehavior.JoinPartyAction (next tick). The Prefix also stops the 2-day expiry, so an offer made before enlisting could otherwise be accepted during service.
    internal static void CancelPendingOffers()
    {
        if (Campaign.Current?.GetCampaignBehavior<VassalAndMercenaryOfferCampaignBehavior>() is not { } behavior)
            return;
        if (MercenaryOfferField == null || VassalOffersField == null)
        {
            SaSLogger.Warn("VassalAndMercenaryOfferCampaignBehavior._currentMercenaryOffer / _vassalOffers not found; vanilla offers pending at enlist stay open.");
            return;
        }
        List<Kingdom> kingdoms = [];
        if (MercenaryOfferField.GetValue(behavior) is Tuple<Kingdom, CampaignTime> { Item1: { } mercenaryKingdom })
            kingdoms.Add(mercenaryKingdom);
        if (VassalOffersField.GetValue(behavior) is Dictionary<Kingdom, CampaignTime> vassalOffers)
            kingdoms.AddRange(vassalOffers.Keys);
        // Copied first: cancelling removes the offers from vanilla's collections.
        for (int i = 0; i < kingdoms.Count; i++)
            behavior.CancelVassalOrMercenaryServiceOffer(kingdoms[i]);
    }
}