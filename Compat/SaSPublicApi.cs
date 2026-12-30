using System;
using System.Collections.Generic;
using System.Text;
using ServeAsSoldier.Core;
using ServeAsSoldier.Diagnostics;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;

namespace ServeAsSoldier.Compat;

// SaS-FEATURE: Public API for other mods: Bandit Militias Redux leaves the bait-run bandits alone; AI dialogue / journal mods read the service state (rank, duty, lord, host party) and get state-change and service-event notifications (enlist, rank, duty, how service ended, camp event outcomes); v2 for add-on mods: actions (enlist, end service, XP, rank, kit, items, reputation, SaSApiActions) and hooks into SaS decisions (SaSApiHooks) | gate: always
// Read by other mods through reflection: AccessTools.TypeByName("ServeAsSoldier.Compat.SaSPublicApi"). Never rename or change a signature; no overloads, no optional parameters (GetMethod by name).
// Contract (docs\PublicApi.md): ApiVersion rises when members are added, members are never renamed or removed; queries and actions never throw; events are not saved and
// fire on the main thread after the change is complete, each listener isolated; hooks run inside SaS's code, a throwing handler is logged and dropped.
public static class SaSPublicApi
{
    // 1: state queries, StateChanged, ServiceEvent. 2: actions, more queries, hooks, StartingChoiceMade, snapshot RankStartXp.
    public const int ApiVersion = 2;

    // True only for the bandit party SaS controls: during a bait run, then while it attacks the lord until the battle starts.
    public static bool IsPartyReserved(MobileParty party) => EnlistmentBehavior.IsBaitReserved(party);

    // Cheap, safe every frame. False outside a loaded campaign.
    public static bool IsPlayerEnlisted => SaSApiPublisher.IsCampaignReady && EnlistRules.IsEnlisted;
    public static Hero? CurrentLord => SaSApiPublisher.IsCampaignReady ? EnlistRules.Lord : null;
    // The lord's party the hidden player travels inside; null when not enlisted.
    public static MobileParty? HostParty => SaSApiPublisher.IsCampaignReady ? EnlistRules.LordParty : null;

    // Null when not enlisted (or no campaign loaded).
    public static SaSServiceSnapshot? GetSnapshot()
    {
        try
        {
            return SaSApiPublisher.IsCampaignReady ? SaSApiPublisher.CreateSnapshot() : null;
        }
        catch (Exception ex)
        {
            // Contract: queries never throw into the caller.
            SaSLogger.Error("Public API: GetSnapshot failed.", ex);
            return null;
        }
    }

    // Enlisted, rank, duty, lord, reserve, term served or host-party change; also once after a game is loaded (rebuild from GetSnapshot). Not raised for XP or wage changes.
    public static event Action? StateChanged;

    // (eventId, outcomeId, summary, heroes): ids in docs\PublicApi.md; summary is one localized sentence; heroes are everyone involved, the lord first.
    public static event Action<string, string, string, IReadOnlyList<Hero>>? ServiceEvent;

    // ---------- v2: queries (never throw; 0 / null / empty when not applicable) ----------

    // Null: TryEnlist(lord, 0) would enlist now; else its refusal id. The lord's say in a talk (crime rating, relation) and EnlistVeto are not part of it.
    public static string? CanEnlist(Hero lord) => Query(nameof(CanEnlist), () => SaSApiActions.CanEnlist(lord), SaSApiActions.Failed);

    // Rank SaS gives on enlisting with this lord (past service, kingdom reputation, transfer, then JoiningRankFilter); 0 when no campaign is loaded.
    public static int GetJoiningRank(Hero lord) => Query(nameof(GetJoiningRank), () => SaSApiActions.GetJoiningRank(lord), 0);

    // Service XP at which the rank (clamped to 1..MaxRank) starts; promotion to rank + 1 once Xp passes GetRankStartXp(rank + 1) - 1.
    public static int GetRankStartXp(int rank) => Query(nameof(GetRankStartXp), () => SaSApiActions.GetRankStartXp(rank), 0);

    // The culture's troops SaS draws kits and the weaponsmith's stock from, in its order (basic and elite trees, SaS_Additional_Troops.xml roots, upgrades). A copy.
    public static IReadOnlyList<CharacterObject> GetKitTroops(CultureObject culture) =>
        Query<IReadOnlyList<CharacterObject>>(nameof(GetKitTroops), () => SaSApiActions.GetKitTroops(culture), []);

    // Item handed out by SaS (its "State Issued" modifier): SaS takes it back when the kit is handed in.
    public static bool IsStateIssue(EquipmentElement element) => Query(nameof(IsStateIssue), () => EnlistmentBehavior.IsStateIssue(element), false);

    // Reputation 0..MaxReputation with a lord / a kingdom (the lord's MapFaction), apart from service XP.
    public static int GetLordReputation(Hero lord) => Query(nameof(GetLordReputation), () => SaSApiActions.GetLordReputation(lord), 0);
    public static int GetKingdomReputation(IFaction faction) => Query(nameof(GetKingdomReputation), () => SaSApiActions.GetKingdomReputation(faction), 0);
    public static int MaxReputation => SubModule.Balance?.ReputationMax ?? 0;

    // ---------- v2: actions (null = done or queued; else a refusal id, nothing changed) ----------
    // Enlist, end of service and gear run on the next tick once the map is free (no mission, no conversation) and are checked again then (a late refusal goes to the SaS log).

    // rank <= 0: SaS's joining rank; 1..MaxRank: that rank. The same enlistment as the lord talk, without EnlistVeto and the pay bargain.
    public static string? TryEnlist(Hero lord, int rank) => Query(nameof(TryEnlist), () => SaSApiActions.TryEnlist(lord, rank), SaSApiActions.Failed);

    // endingId: "released" | "retired" | "deserted" | "ended"; gearId: "kit_returned" | "kit_kept" | "baggage_lost" | "" (the ending's own). No SaS reward or penalty.
    public static string? TryEndService(string endingId, string gearId) =>
        Query(nameof(TryEndService), () => SaSApiActions.TryEndService(endingId, gearId), SaSApiActions.Failed);

    // amount > 0: through ServiceXpFilter with your sourceId ("" = "api"); amount < 0: removed, not below the rank's start. Rank-ups come with SaS's daily tick.
    public static string? AddServiceXp(int amount, string sourceId) =>
        Query(nameof(AddServiceXp), () => SaSApiActions.AddServiceXp(amount, sourceId), SaSApiActions.Failed);

    // The rank at its starting XP, without the promotion talk (StateChanged / promoted or demoted follow).
    public static string? SetRank(int rank) => Query(nameof(SetRank), () => SaSApiActions.SetRank(rank), SaSApiActions.Failed);

    // The troop's battle set worn as the player's state-issue kit: own items replaced go to the inventory, state-issue ones back to the armoury.
    public static string? IssueKit(CharacterObject troop) => Query(nameof(IssueKit), () => SaSApiActions.IssueKit(troop), SaSApiActions.Failed);

    // One item worn in a battle slot (not the banner slot) as a state-issue copy, as the weaponsmith hands out.
    public static string? IssueItem(ItemObject item, EquipmentIndex slot) => Query(nameof(IssueItem), () => SaSApiActions.IssueItem(item, slot), SaSApiActions.Failed);

    // Plain change within 0..MaxReputation (no perks, no relation, no kingdom share). Enlisted or not.
    public static string? ChangeLordReputation(Hero lord, int amount) =>
        Query(nameof(ChangeLordReputation), () => SaSApiActions.ChangeLordReputation(lord, amount), SaSApiActions.Failed);
    public static string? ChangeKingdomReputation(IFaction faction, int amount) =>
        Query(nameof(ChangeKingdomReputation), () => SaSApiActions.ChangeKingdomReputation(faction, amount), SaSApiActions.Failed);

    // ---------- v2: hooks (SaS asks them before it decides; handlers in subscription order, each gets the result so far) ----------
    // Synchronous, main thread, maybe often (ServiceXpFilter: every hit in battle): keep them fast. Actions return "busy" inside a handler.

    // (lord, sourceId "lord_talk" | "reform_talk") → null to allow, or the localized reason shown on the greyed-out line. Not asked by TryEnlist or sas.enlist.
    public static event Func<Hero, string, string?> EnlistVeto
    {
        add => SaSApiHooks.EnlistVeto.Add(value);
        remove => SaSApiHooks.EnlistVeto.Remove(value);
    }

    // (lord, rank) → rank (clamped to 1..MaxRank). Asked wherever SaS works out the joining rank: talk greeting, terms and wage, the enlistment, GetJoiningRank.
    public static event Func<Hero, int, int> JoiningRankFilter
    {
        add => SaSApiHooks.JoiningRankFilter.Add(value);
        remove => SaSApiHooks.JoiningRankFilter.Remove(value);
    }

    // (lord, rank, troop) → the troop whose battle set is issued on enlisting; null keeps the troop given. A troop without a battle set is ignored.
    public static event Func<Hero, int, CharacterObject?, CharacterObject?> KitTroopFilter
    {
        add => SaSApiHooks.KitTroopFilter.Add(value);
        remove => SaSApiHooks.KitTroopFilter.Remove(value);
    }

    // (amount, sourceId, victim) → amount (≥ 0). Every SaS service XP grant above 0; victim = the troop hit or beaten (battle_hit, battle_kill, arena), else null.
    public static event Func<int, string, CharacterObject?, int> ServiceXpFilter
    {
        add => SaSApiHooks.ServiceXpFilter.Add(value);
        remove => SaSApiHooks.ServiceXpFilter.Remove(value);
    }

    // (nextRank) → null to allow, or the localized reason (shown after the next-rank line). The XP keeps adding up while held.
    public static event Func<int, string?> PromotionVeto
    {
        add => SaSApiHooks.PromotionVeto.Add(value);
        remove => SaSApiHooks.PromotionVeto.Remove(value);
    }

    // (slots, stock): add or remove items of the weaponsmith's stock for these slots; SaS then keeps each item once, and only if it fits one of the slots.
    public static event Action<IReadOnlyList<EquipmentIndex>, List<ItemObject>> WeaponsmithStockFilter
    {
        add => SaSApiHooks.WeaponsmithStockFilter.Add(value);
        remove => SaSApiHooks.WeaponsmithStockFilter.Remove(value);
    }

    // Allegiance and Experience screens (end of character creation): false hides the kingdom / troop. Refusing every one shows them all.
    public static event Func<Kingdom, bool> StartingKingdomFilter
    {
        add => SaSApiHooks.StartingKingdomFilter.Add(value);
        remove => SaSApiHooks.StartingKingdomFilter.Remove(value);
    }

    public static event Func<CharacterObject, bool> StartingTroopFilter
    {
        add => SaSApiHooks.StartingTroopFilter.Add(value);
        remove => SaSApiHooks.StartingTroopFilter.Remove(value);
    }

    // (kingdom, troop) picked on the Allegiance and Experience screens, raised when character creation ends after SaS applied them (null: not picked).
    public static event Action<Kingdom?, CharacterObject?> StartingChoiceMade
    {
        add => SaSApiHooks.StartingChoiceMade.Add(value);
        remove => SaSApiHooks.StartingChoiceMade.Remove(value);
    }

    // ---------- internal ----------

    // Contract: nothing throws into the caller.
    private static T Query<T>(string member, Func<T> query, T fallback)
    {
        try
        {
            return query();
        }
        catch (Exception ex)
        {
            SaSLogger.Error($"Public API: {member} failed.", ex);
            return fallback;
        }
    }

    // sas.api: version, campaign state and every listener / handler.
    internal static string DescribeListeners()
    {
        StringBuilder text = new();
        text.Append("API version ").Append(ApiVersion).Append(", campaign ").Append(SaSApiPublisher.IsCampaignReady ? "ready" : "not ready").Append('.');
        SaSApiHooks.AppendHandlers(text, nameof(StateChanged), StateChanged?.GetInvocationList());
        SaSApiHooks.AppendHandlers(text, nameof(ServiceEvent), ServiceEvent?.GetInvocationList());
        SaSApiHooks.DescribeHooks(text);
        return text.ToString();
    }

    internal static void RaiseStateChanged()
    {
        if (StateChanged is not { } handlers)
            return;
        foreach (Delegate handler in handlers.GetInvocationList())
        {
            try
            {
                ((Action)handler)();
            }
            catch (Exception ex)
            {
                SaSLogger.Error($"Public API: StateChanged listener {handler.Method.DeclaringType?.FullName}.{handler.Method.Name} failed.", ex);
            }
        }
    }

    internal static void RaiseServiceEvent(string eventId, string outcomeId, string summary, IReadOnlyList<Hero> heroes)
    {
        if (ServiceEvent is not { } handlers)
            return;
        foreach (Delegate handler in handlers.GetInvocationList())
        {
            try
            {
                ((Action<string, string, string, IReadOnlyList<Hero>>)handler)(eventId, outcomeId, summary, heroes);
            }
            catch (Exception ex)
            {
                SaSLogger.Error($"Public API: ServiceEvent listener {handler.Method.DeclaringType?.FullName}.{handler.Method.Name} failed ({eventId}/{outcomeId}).", ex);
            }
        }
    }
}
