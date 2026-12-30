using System;
using System.Collections.Generic;
using System.Text;
using ServeAsSoldier.Core;
using ServeAsSoldier.Diagnostics;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Localization;

namespace ServeAsSoldier.Compat;

// SaS-FEATURE: Public API v2 hooks for add-on mods: refuse an enlistment SaS offers in its talks, change the joining rank, the troop whose kit is issued on enlisting, every service XP grant, hold a promotion, edit the weaponsmith's stock, limit the kingdoms / troops of the Allegiance and Experience screens, hear the choice made there | gate: always | Wrapper: SaS asks the hooks before it decides
// Storage and calls behind SaSPublicApi's hook events. Ids are the public contract (docs\PublicApi.md): never rename.
// Handlers run inside SaS's own code, on the main thread. One that throws is logged and dropped for the session. A hook asked again from inside one of its
// own handlers (a handler calling a query that asks the same hook) runs no handlers. SaS's API actions are refused while any hook runs (IsRunning).
internal static class SaSApiHooks
{
    // ---------- ids (public contract) ----------

    // EnlistVeto source: the SaS talk offering the enlistment.
    internal const string EnlistLordTalk = "lord_talk";
    internal const string EnlistReformTalk = "reform_talk";

    // ServiceXpFilter source: what earned the XP. Console XP (sas.add_xp, sas.promote) is exact: no hook.
    internal const string XpDaily = "daily";
    internal const string XpPerk = "perk";
    internal const string XpBattleHit = "battle_hit";
    internal const string XpBattleKill = "battle_kill";
    internal const string XpArena = "arena";
    internal const string XpTournament = "tournament";
    internal const string XpPrisoners = "prisoners";
    internal const string XpConsole = "console";
    // SaSPublicApi.AddServiceXp without a source of its own.
    internal const string XpApi = "api";

    // ---------- hooks ----------

    internal static readonly Hook<Func<Hero, string, string?>> EnlistVeto = new(nameof(EnlistVeto));
    internal static readonly Hook<Func<Hero, int, int>> JoiningRankFilter = new(nameof(JoiningRankFilter));
    internal static readonly Hook<Func<Hero, int, CharacterObject?, CharacterObject?>> KitTroopFilter = new(nameof(KitTroopFilter));
    internal static readonly Hook<Func<int, string, CharacterObject?, int>> ServiceXpFilter = new(nameof(ServiceXpFilter));
    internal static readonly Hook<Func<int, string?>> PromotionVeto = new(nameof(PromotionVeto));
    internal static readonly Hook<Action<IReadOnlyList<EquipmentIndex>, List<ItemObject>>> WeaponsmithStockFilter = new(nameof(WeaponsmithStockFilter));
    internal static readonly Hook<Func<Kingdom, bool>> StartingKingdomFilter = new(nameof(StartingKingdomFilter));
    internal static readonly Hook<Func<CharacterObject, bool>> StartingTroopFilter = new(nameof(StartingTroopFilter));
    internal static readonly Hook<Action<Kingdom?, CharacterObject?>> StartingChoiceMade = new(nameof(StartingChoiceMade));

    // Hooks running now (nested: a handler can trigger SaS code that asks another hook).
    private static int _depth;

    internal static bool IsRunning => _depth > 0;

    // One hook: handlers in subscription order, copied on change so a call allocates nothing (ServiceXpFilter runs on every hit in battle).
    internal sealed class Hook<T>(string name) where T : Delegate
    {
        private T[] _handlers = [];
        private bool _running;

        internal string Name => name;
        internal T[] Handlers => _handlers;

        internal void Add(T? handler)
        {
            if (handler == null)
                return;
            T[] next = new T[_handlers.Length + 1];
            Array.Copy(_handlers, next, _handlers.Length);
            next[_handlers.Length] = handler;
            _handlers = next;
        }

        // The last equal handler, as a delegate's -= removes.
        internal void Remove(T? handler)
        {
            if (handler == null)
                return;
            int index = Array.LastIndexOf(_handlers, handler);
            if (index < 0)
                return;
            T[] next = new T[_handlers.Length - 1];
            Array.Copy(_handlers, 0, next, 0, index);
            Array.Copy(_handlers, index + 1, next, index, _handlers.Length - index - 1);
            _handlers = next;
        }

        // False: no handler, or this hook is already running.
        internal bool TryEnter(out T[] handlers)
        {
            handlers = _handlers;
            if (handlers.Length == 0 || _running)
                return false;
            _running = true;
            _depth++;
            return true;
        }

        internal void Exit()
        {
            _running = false;
            _depth--;
        }

        internal void Drop(T handler, Exception ex)
        {
            SaSLogger.Error($"Public API: {name} handler {HandlerName(handler)} failed; removed for this session.", ex);
            Remove(handler);
        }
    }

    // ---------- calls from SaS code ----------

    // Enlistment offered in an SaS talk (source: EnlistLordTalk / EnlistReformTalk): the first reason given wins; null = allowed.
    internal static TextObject? EnlistVetoReason(Hero lord, string source)
    {
        if (!EnlistVeto.TryEnter(out Func<Hero, string, string?>[] handlers))
            return null;
        string? reason = null;
        try
        {
            for (int i = 0; i < handlers.Length && reason == null; i++)
            {
                try
                {
                    reason = handlers[i](lord, source);
                }
                catch (Exception ex)
                {
                    EnlistVeto.Drop(handlers[i], ex);
                }
                if (reason is { Length: 0 })
                    reason = null;
            }
        }
        finally
        {
            EnlistVeto.Exit();
        }
        return reason != null ? ReasonText(reason) : null;
    }

    // EnlistmentBehavior.JoiningTier: each handler gets the rank so far; kept within 1..MaxTier.
    internal static int FilterJoiningRank(Hero lord, int rank)
    {
        if (!JoiningRankFilter.TryEnter(out Func<Hero, int, int>[] handlers))
            return rank;
        try
        {
            for (int i = 0; i < handlers.Length; i++)
            {
                int next;
                try
                {
                    next = handlers[i](lord, rank);
                }
                catch (Exception ex)
                {
                    JoiningRankFilter.Drop(handlers[i], ex);
                    continue;
                }
                rank = ClampRank(next);
            }
        }
        finally
        {
            JoiningRankFilter.Exit();
        }
        return rank;
    }

    // Enlist kit (EnlistmentBehavior.StoreOwnGearAndIssueKit): each handler gets the troop so far (SaS's pick first); null keeps it, a troop without a battle set is ignored.
    internal static CharacterObject? FilterKitTroop(Hero lord, int rank, CharacterObject? troop)
    {
        if (!KitTroopFilter.TryEnter(out Func<Hero, int, CharacterObject?, CharacterObject?>[] handlers))
            return troop;
        try
        {
            for (int i = 0; i < handlers.Length; i++)
            {
                CharacterObject? picked;
                try
                {
                    picked = handlers[i](lord, rank, troop);
                }
                catch (Exception ex)
                {
                    KitTroopFilter.Drop(handlers[i], ex);
                    continue;
                }
                if (picked == null)
                    continue;
                if (picked.FirstBattleEquipment == null)
                    SaSLogger.Warn($"Public API: KitTroopFilter handler {HandlerName(handlers[i])} picked {picked.StringId}, which has no battle set; ignored.");
                else
                    troop = picked;
            }
        }
        finally
        {
            KitTroopFilter.Exit();
        }
        return troop;
    }

    // EnlistmentBehavior.AddServiceXp: each handler gets the amount so far, never below 0. Not for 0 XP or console XP. victim: the troop hit or beaten (battle, arena).
    internal static int FilterServiceXp(int amount, string source, CharacterObject? victim)
    {
        if (amount <= 0 || source == XpConsole || !ServiceXpFilter.TryEnter(out Func<int, string, CharacterObject?, int>[] handlers))
            return amount;
        try
        {
            for (int i = 0; i < handlers.Length; i++)
            {
                int next;
                try
                {
                    next = handlers[i](amount, source, victim);
                }
                catch (Exception ex)
                {
                    ServiceXpFilter.Drop(handlers[i], ex);
                    continue;
                }
                amount = Math.Max(0, next);
            }
        }
        finally
        {
            ServiceXpFilter.Exit();
        }
        return amount;
    }

    // Daily rank-up (EnlistmentBehavior.DailyTick) and the next-rank line: the first reason given holds the promotion to nextRank; null = allowed.
    internal static TextObject? PromotionVetoReason(int nextRank)
    {
        if (!PromotionVeto.TryEnter(out Func<int, string?>[] handlers))
            return null;
        string? reason = null;
        try
        {
            for (int i = 0; i < handlers.Length && reason == null; i++)
            {
                try
                {
                    reason = handlers[i](nextRank);
                }
                catch (Exception ex)
                {
                    PromotionVeto.Drop(handlers[i], ex);
                }
                if (reason is { Length: 0 })
                    reason = null;
            }
        }
        finally
        {
            PromotionVeto.Exit();
        }
        return reason != null ? ReasonText(reason) : null;
    }

    // EnlistmentBehavior.GetAvailableGear: handlers edit the stock of these slots; then each item is kept once, and only if it fits one of the slots.
    internal static void FilterWeaponsmithStock(IReadOnlyList<EquipmentIndex> slots, List<ItemObject> stock)
    {
        if (!WeaponsmithStockFilter.TryEnter(out Action<IReadOnlyList<EquipmentIndex>, List<ItemObject>>[] handlers))
            return;
        try
        {
            for (int i = 0; i < handlers.Length; i++)
            {
                try
                {
                    handlers[i](slots, stock);
                }
                catch (Exception ex)
                {
                    WeaponsmithStockFilter.Drop(handlers[i], ex);
                }
            }
        }
        finally
        {
            WeaponsmithStockFilter.Exit();
        }
        HashSet<ItemObject> seen = [];
        int kept = 0;
        for (int i = 0; i < stock.Count; i++)
        {
            ItemObject? item = stock[i];
            if (item == null || !FitsAnySlot(slots, item) || !seen.Add(item))
                continue;
            stock[kept++] = item;
        }
        stock.RemoveRange(kept, stock.Count - kept);
    }

    // Allegiance and Experience screens (Behaviors\StartingOptions): offered unless a handler refuses.
    internal static bool IsStartingKingdomAllowed(Kingdom kingdom)
    {
        if (!StartingKingdomFilter.TryEnter(out Func<Kingdom, bool>[] handlers))
            return true;
        try
        {
            for (int i = 0; i < handlers.Length; i++)
            {
                try
                {
                    if (!handlers[i](kingdom))
                        return false;
                }
                catch (Exception ex)
                {
                    StartingKingdomFilter.Drop(handlers[i], ex);
                }
            }
            return true;
        }
        finally
        {
            StartingKingdomFilter.Exit();
        }
    }

    internal static bool IsStartingTroopAllowed(CharacterObject troop)
    {
        if (!StartingTroopFilter.TryEnter(out Func<CharacterObject, bool>[] handlers))
            return true;
        try
        {
            for (int i = 0; i < handlers.Length; i++)
            {
                try
                {
                    if (!handlers[i](troop))
                        return false;
                }
                catch (Exception ex)
                {
                    StartingTroopFilter.Drop(handlers[i], ex);
                }
            }
            return true;
        }
        finally
        {
            StartingTroopFilter.Exit();
        }
    }

    // End of character creation, after SaS applied the choice: the kingdom and troop picked on its screens (null: none).
    internal static void RaiseStartingChoiceMade(Kingdom? kingdom, CharacterObject? troop)
    {
        if (!StartingChoiceMade.TryEnter(out Action<Kingdom?, CharacterObject?>[] handlers))
            return;
        try
        {
            for (int i = 0; i < handlers.Length; i++)
            {
                try
                {
                    handlers[i](kingdom, troop);
                }
                catch (Exception ex)
                {
                    StartingChoiceMade.Drop(handlers[i], ex);
                }
            }
        }
        finally
        {
            StartingChoiceMade.Exit();
        }
    }

    // ---------- helpers ----------

    internal static int ClampRank(int rank) => Math.Max(1, Math.Min(rank, EnlistRules.MaxTier));

    // A reason from another mod, already localized by it.
    private static TextObject ReasonText(string reason)
    {
        TextObject text = new(Texts.Ids.RawApiReason);
        text.SetTextVariable("REASON", reason);
        return text;
    }

    private static bool FitsAnySlot(IReadOnlyList<EquipmentIndex> slots, ItemObject item)
    {
        for (int i = 0; i < slots.Count; i++)
        {
            if (Equipment.IsItemFitsToSlot(slots[i], item))
                return true;
        }
        return false;
    }

    internal static string HandlerName(Delegate handler) =>
        $"{handler.Method.DeclaringType?.FullName}.{handler.Method.Name} ({handler.Method.DeclaringType?.Assembly.GetName().Name})";

    // sas.api: one line per event or hook with its handlers.
    internal static void AppendHandlers(StringBuilder text, string name, Delegate[]? handlers)
    {
        text.Append("\n  ").Append(name).Append(": ");
        if (handlers == null || handlers.Length == 0)
        {
            text.Append("none");
            return;
        }
        for (int i = 0; i < handlers.Length; i++)
        {
            if (i > 0)
                text.Append(", ");
            text.Append(HandlerName(handlers[i]));
        }
    }

    internal static void DescribeHooks(StringBuilder text)
    {
        AppendHandlers(text, EnlistVeto.Name, EnlistVeto.Handlers);
        AppendHandlers(text, JoiningRankFilter.Name, JoiningRankFilter.Handlers);
        AppendHandlers(text, KitTroopFilter.Name, KitTroopFilter.Handlers);
        AppendHandlers(text, ServiceXpFilter.Name, ServiceXpFilter.Handlers);
        AppendHandlers(text, PromotionVeto.Name, PromotionVeto.Handlers);
        AppendHandlers(text, WeaponsmithStockFilter.Name, WeaponsmithStockFilter.Handlers);
        AppendHandlers(text, StartingKingdomFilter.Name, StartingKingdomFilter.Handlers);
        AppendHandlers(text, StartingTroopFilter.Name, StartingTroopFilter.Handlers);
        AppendHandlers(text, StartingChoiceMade.Name, StartingChoiceMade.Handlers);
    }
}
