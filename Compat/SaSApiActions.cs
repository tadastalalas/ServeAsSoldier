using System;
using System.Collections.Generic;
using ServeAsSoldier.Core;
using ServeAsSoldier.Diagnostics;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;

namespace ServeAsSoldier.Compat;

// SaS-FEATURE: Public API v2 actions for add-on mods: enlist the player with a lord (SaS's joining rank or a given one), end the service with an ending and gear outcome, add / remove service XP, set the rank, issue a troop's kit or one item as state issue, change lord / kingdom reputation; queries for the enlist checks, joining rank, rank XP, kit troops, state-issue items, reputation | gate: always
// Behind SaSPublicApi: every check first (a refusal id, nothing changed), then SaS's own code, the same the talks and console commands run.
// Enlist, end of service and gear changes run on the next tick once the map is free (SubModule.ExecuteActionOnMap) and are checked again then.
internal static class SaSApiActions
{
    // ---------- refusal ids (public contract, docs\PublicApi.md) ----------

    internal const string NotReady = "not_ready";
    internal const string Busy = "busy";
    internal const string Failed = "failed";
    internal const string NotEnlisted = "not_enlisted";
    internal const string AlreadyEnlisted = "already_enlisted";
    internal const string PlayerPrisoner = "player_prisoner";
    internal const string PlayerInKingdom = "player_in_kingdom";
    internal const string PlayerInBattle = "player_in_battle";
    internal const string PlayerInArmy = "player_in_army";
    internal const string LordUnavailable = "lord_unavailable";
    internal const string LordNoParty = "lord_no_party";
    internal const string LordNoKingdom = "lord_no_kingdom";
    internal const string LordAtWar = "lord_at_war";
    internal const string LordInBattle = "lord_in_battle";
    internal const string BadRank = "bad_rank";
    internal const string UnknownEnding = "unknown_ending";
    internal const string UnknownGear = "unknown_gear";
    internal const string NoKit = "no_kit";
    internal const string NoItem = "no_item";
    internal const string BadSlot = "bad_slot";
    internal const string ItemDoesNotFit = "item_does_not_fit";
    internal const string NoFaction = "no_faction";

    // ---------- gear ids (TryEndService) ----------

    internal const string GearKitReturned = "kit_returned";
    internal const string GearKitKept = "kit_kept";
    internal const string GearBaggageLost = "baggage_lost";

    // ---------- queries ----------

    // Campaign loaded and no hook running (a handler must not change SaS state while SaS decides).
    private static string? Refusal() =>
        !SaSApiPublisher.IsCampaignReady ? NotReady
        : SaSApiHooks.IsRunning ? Busy
        : null;

    private static string? EnlistedRefusal() => Refusal() ?? (EnlistRules.IsEnlisted ? null : NotEnlisted);

    // What would stop TryEnlist now; null = it would enlist. SaS's own rules without the lord's say in a talk (crime rating, relation) and without EnlistVeto.
    internal static string? CanEnlist(Hero? lord) => Refusal() ?? EnlistError(lord);

    private static string? EnlistError(Hero? lord)
    {
        if (EnlistRules.IsEnlisted)
            return AlreadyEnlisted;
        Hero player = Hero.MainHero;
        if (player.IsPrisoner)
            return PlayerPrisoner;
        if (Clan.PlayerClan.Kingdom != null)
            return PlayerInKingdom;
        MobileParty main = MobileParty.MainParty;
        if (main.MapEvent != null)
            return PlayerInBattle;
        if (main.Army != null)
            return PlayerInArmy;
        if (lord is not { IsLord: true, IsAlive: true, IsPrisoner: false } || lord == player)
            return LordUnavailable;
        if (lord.PartyBelongedTo is not { } party || party.LeaderHero != lord)
            return LordNoParty;
        if (lord.Clan is not { IsMinorFaction: false, Kingdom: not null })
            return LordNoKingdom;
        if (lord.MapFaction.IsAtWarWith(player.MapFaction))
            return LordAtWar;
        if (party.MapEvent != null)
            return LordInBattle;
        return null;
    }

    // The rank SaS would enlist at with this lord (past service, kingdom band, transfer, then JoiningRankFilter); 0 = no campaign or no lord.
    internal static int GetJoiningRank(Hero? lord) => SaSApiPublisher.IsCampaignReady && lord != null ? EnlistmentBehavior.JoiningTier(lord) : 0;

    internal static int GetRankStartXp(int rank) => EnlistmentBehavior.TierStartXp(SaSApiHooks.ClampRank(rank));

    // A copy: SaS's own list is shared.
    internal static IReadOnlyList<CharacterObject> GetKitTroops(CultureObject? culture) =>
        culture == null ? [] : new List<CharacterObject>(EnlistmentBehavior.GetTroopsList(culture));

    internal static int GetLordReputation(Hero? lord) =>
        SaSApiPublisher.IsCampaignReady && lord != null ? EnlistmentBehavior.GetLordReputation(lord) : 0;

    internal static int GetKingdomReputation(IFaction? faction) =>
        SaSApiPublisher.IsCampaignReady && faction != null ? EnlistmentBehavior.GetKingdomReputation(faction) : 0;

    // ---------- actions ----------

    // rank <= 0: SaS's joining rank (GetJoiningRank); 1..MaxTier: that rank, with the XP earned within it before when it is the rank left at with him.
    // Same code as the lord talk (term, pay, kit, troops, diplomacy, an interrupted term picked up); no EnlistVeto, no bargain.
    internal static string? TryEnlist(Hero? lord, int rank)
    {
        if ((Refusal() ?? EnlistError(lord)) is { } error)
            return error;
        if (rank > EnlistRules.MaxTier)
            return BadRank;
        Hero target = lord!;
        SubModule.ExecuteActionOnMap(() => EnlistOnMap(target, rank));
        return null;
    }

    private static void EnlistOnMap(Hero lord, int rank)
    {
        string? error = Refusal() ?? EnlistError(lord) ?? (SubModule.Enlistment == null ? NotReady : null);
        if (error != null)
        {
            SaSLogger.Warn($"Public API: TryEnlist with {lord.Name} ({lord.StringId}) cancelled: {error}.");
            return;
        }
        SubModule.Enlistment!.JoinPartyAction(lord, 0, Math.Max(0, rank));
        SaSLogger.Debug($"Public API: enlisted with {lord.Name} ({lord.StringId}) at tier {EnlistmentState.Tier}.");
    }

    // endingId: released / retired / deserted / ended (how the lord remembers it, what other mods hear); gearId "" = that ending's own (released, ended: kit
    // returned; retired: kit kept; deserted: baggage lost). No SaS reward or penalty: the caller gives its own.
    internal static string? TryEndService(string? endingId, string? gearId)
    {
        if (EnlistedRefusal() is { } error)
            return error;
        if (DefaultGear(endingId) is not { } defaultGear)
            return UnknownEnding;
        ServiceEnd? gear = string.IsNullOrEmpty(gearId) ? defaultGear : ParseGear(gearId);
        if (gear is not { } end)
            return UnknownGear;
        string reason = endingId!;
        SubModule.ExecuteActionOnMap(() => EndServiceOnMap(end, reason));
        return null;
    }

    private static void EndServiceOnMap(ServiceEnd end, string reason)
    {
        if (EnlistedRefusal() is { } error)
        {
            SaSLogger.Warn($"Public API: TryEndService ({reason}) cancelled: {error}.");
            return;
        }
        EnlistmentBehavior.LeaveService(end, reason);
        SaSLogger.Debug($"Public API: service ended ({reason}, {end}).");
    }

    private static ServiceEnd? DefaultGear(string? endingId) => endingId switch
    {
        SaSApiPublisher.EndReleased or SaSApiPublisher.EndOther => ServiceEnd.KitReturned,
        SaSApiPublisher.EndRetired => ServiceEnd.KitKept,
        SaSApiPublisher.EndDeserted => ServiceEnd.BaggageLost,
        _ => null,
    };

    private static ServiceEnd? ParseGear(string? gearId) => gearId switch
    {
        GearKitReturned => ServiceEnd.KitReturned,
        GearKitKept => ServiceEnd.KitKept,
        GearBaggageLost => ServiceEnd.BaggageLost,
        _ => null,
    };

    // amount > 0 goes through ServiceXpFilter with sourceId ("" = "api"); amount < 0 removes XP down to the rank's start at most. Rank-ups come with the daily tick.
    internal static string? AddServiceXp(int amount, string? sourceId)
    {
        if (EnlistedRefusal() is { } error)
            return error;
        if (amount > 0)
            EnlistmentBehavior.AddServiceXp(amount, string.IsNullOrEmpty(sourceId) || sourceId == SaSApiHooks.XpConsole ? SaSApiHooks.XpApi : sourceId!);
        else if (amount < 0)
            EnlistmentBehavior.RemoveServiceXp(amount == int.MinValue ? int.MaxValue : -amount);
        return null;
    }

    // As sas.tier: the rank at its starting XP, no promotion talk, a duty the rank no longer allows falls back to grunt work. The current rank: nothing changes.
    internal static string? SetRank(int rank)
    {
        if (EnlistedRefusal() is { } error)
            return error;
        if (rank < 1 || rank > EnlistRules.MaxTier)
            return BadRank;
        if (rank != EnlistmentState.Tier)
            EnlistmentBehavior.SetTier(rank);
        return null;
    }

    // The troop's battle set as the player's state-issue kit (EnlistmentBehavior.ReissueKit).
    internal static string? IssueKit(CharacterObject? troop)
    {
        if (EnlistedRefusal() is { } error)
            return error;
        if (troop?.FirstBattleEquipment == null)
            return NoKit;
        CharacterObject kitTroop = troop;
        SubModule.ExecuteActionOnMap(() =>
        {
            if (EnlistedRefusal() is { } late)
            {
                SaSLogger.Warn($"Public API: IssueKit ({kitTroop.StringId}) cancelled: {late}.");
                return;
            }
            EnlistmentBehavior.ReissueKit(kitTroop);
            SaSLogger.Debug($"Public API: kit of {kitTroop.StringId} issued.");
        });
        return null;
    }

    // One item into a battle slot as a weaponsmith hand-out (EnlistmentBehavior.IssueToCharacter): the replaced own item to the inventory, a replaced state-issue one back to the armoury.
    internal static string? IssueItem(ItemObject? item, EquipmentIndex slot)
    {
        if (EnlistedRefusal() is { } error)
            return error;
        if (item == null)
            return NoItem;
        if (slot < EquipmentIndex.WeaponItemBeginSlot || slot >= EquipmentIndex.NumEquipmentSetSlots || slot == EquipmentIndex.ExtraWeaponSlot)
            return BadSlot;
        if (!Equipment.IsItemFitsToSlot(slot, item))
            return ItemDoesNotFit;
        SubModule.ExecuteActionOnMap(() =>
        {
            if (EnlistedRefusal() is { } late)
            {
                SaSLogger.Warn($"Public API: IssueItem ({item.StringId}) cancelled: {late}.");
                return;
            }
            EnlistmentBehavior.IssueToCharacter(CharacterObject.PlayerCharacter, item, slot);
            SaSLogger.Debug($"Public API: {item.StringId} issued into {slot}.");
        });
        return null;
    }

    // Plain change within 0..ReputationMax: no perks, no relation carry, no kingdom share. Enlisted or not.
    internal static string? ChangeLordReputation(Hero? lord, int amount)
    {
        if (Refusal() is { } error)
            return error;
        if (lord is not { IsLord: true })
            return LordUnavailable;
        EnlistmentBehavior.ChangeLordReputation(lord, amount);
        return null;
    }

    internal static string? ChangeKingdomReputation(IFaction? faction, int amount)
    {
        if (Refusal() is { } error)
            return error;
        if (faction == null)
            return NoFaction;
        EnlistmentBehavior.ChangeKingdomReputation(faction, amount);
        return null;
    }
}
