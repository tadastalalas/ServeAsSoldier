# Serve as Soldier — public integration API (v2)

Nexus article copy (BBCode): `Docs\PublicApi.nexus.txt` — every change here goes there too.

For mods that need to know about the player's service: AI dialogue bridges, journals, companion or UI mods. From v2 also for add-on mods built on SaS (scenarios, progression, gear): they enlist the player, end the service, give XP and kit, and change SaS's decisions through hooks instead of Harmony patches on SaS internals.
Type: `ServeAsSoldier.Compat.SaSPublicApi` (public static class in `ServeAsSoldier.dll`, up to SaS 1.5.7.9 `ServeAsSoldier.v<game version>.dll`; find the type by name, never by assembly name). Reach it by reflection so your mod does not hard-depend on SaS.

## Rules

- **Versioned, additive.** `SaSPublicApi.ApiVersion` (const int, now `2`). It rises when members are added; members and ids of an earlier version are never renamed or removed. Check `ApiVersion >= 2` before using a v2 member.
- **No overloads, no optional parameters.** `GetMethod(name)` always finds exactly one method; pass every argument.
- **Stable ids next to text.** Branch on ids (`"quartermaster"`, `"deserted"`, `"not_enlisted"`); show the localized text.
- **Never throws.** Queries and actions are safe at any time (main menu, loading, mid-battle). "Not applicable" = `false` / `0` / `null` / a refusal id.
- **Events after the change.** Raised on the main thread from the application tick, once per change, never while a conversation is open. State queries already show the new state inside a handler.
- **Listener isolation.** Each event handler runs in its own `try/catch`; failures go to the SaS log. A hook handler that throws is logged and removed for the rest of the session.
- **Not saved.** After a load, `StateChanged` fires once: rebuild from the queries. Subscriptions are static and outlive a campaign: subscribe once (`OnSubModuleLoad`), not on every game start.
- **Main thread only.** Call SaS from the game's own callbacks (behaviors, menus, missions), never from another thread.
- **Who is hooked.** The developer console command `sas.api` lists every mod subscribed to an event or hook.

## State queries

| Member | Type | Meaning |
|---|---|---|
| `ApiVersion` | `const int` | API version (`2`). |
| `IsPlayerEnlisted` | `bool` | Serving a lord right now. Cheap: safe every frame. |
| `CurrentLord` | `Hero?` | The commanding lord, else `null`. Cheap. |
| `HostParty` | `MobileParty?` | The lord's party. Cheap. |
| `GetSnapshot()` | `SaSServiceSnapshot?` | Everything below in one read; `null` when not enlisted. Allocates: read on `StateChanged`, not every frame. |
| `IsPartyReserved(MobileParty)` | `bool` | The bandit party SaS controls during a bait run: leave its AI alone. |
| `CanEnlist(Hero lord)` (v2) | `string?` | `null`: `TryEnlist(lord, 0)` would enlist now; else its refusal id. The lord's own say in a talk (crime rating, relation) and `EnlistVeto` are not part of it. |
| `GetJoiningRank(Hero lord)` (v2) | `int` | Rank SaS gives on enlisting with him (past service, kingdom reputation, transfer, then `JoiningRankFilter`); `0` without a campaign. |
| `GetRankStartXp(int rank)` (v2) | `int` | Service XP at which the rank starts (rank clamped to 1..7). Promotion to rank + 1 once `Xp` passes `GetRankStartXp(rank + 1) - 1` (at SaS's daily tick). |
| `GetKitTroops(CultureObject)` (v2) | `IReadOnlyList<CharacterObject>` | The culture's troops SaS issues kits and stocks the weaponsmith from, in SaS's order (basic and elite trees, `SaS_Additional_Troops.xml` roots, then their upgrades). A copy. |
| `IsStateIssue(EquipmentElement)` (v2) | `bool` | Handed out by SaS (its "State Issued" modifier): SaS takes it back when the kit is handed in. |
| `GetLordReputation(Hero)`, `GetKingdomReputation(IFaction)` (v2) | `int` | Reputation 0..`MaxReputation` with a lord / a kingdom (the lord's `MapFaction`), apart from service XP. |
| `MaxReputation` (v2) | `int` | Top of the reputation scale (`SaS_Balance.xml` `ReputationMax`, 1000). |

### The player inside the host party

While enlisted, the player's `MobileParty.MainParty` is hidden and moved along with the lord's party. Treat `HostParty`'s position as the player's position: do not order the lord to ride to the player, and do not start encounters with the hidden main party. During a bait run or cavalry sortie the player rides visibly on the map away from the lord: `SaSServiceSnapshot.IsPlayerInsideHostParty` is then `false`.

### `ServeAsSoldier.Compat.SaSServiceSnapshot` (public fields)

| Field | Type | Meaning |
|---|---|---|
| `Lord`, `HostParty`, `Faction` | `Hero?`, `MobileParty?`, `IFaction?` | Commander, his party, his map faction. |
| `IsPlayerInsideHostParty` | `bool` | `false` while out on the map (bait run, sortie). |
| `EnlistedSince`, `DaysServed` | `CampaignTime`, `int` | Start of this service. When the player picks up a term interrupted by a capture or the lord losing his party, `EnlistedSince` is moved later by the days away, so `DaysServed` counts only days in service. |
| `Rank`, `MaxRank`, `OfficerRank`, `IsOfficer` | `int`, `int`, `int`, `bool` | Rank 1..MaxRank (7); officer from rank 6. |
| `RankId`, `RankName` | `string`, `TextObject?` | See rank ids. |
| `Xp`, `XpForNextRank` | `int` | Promotion when `Xp` passes `XpForNextRank`; `0` at the top rank. |
| `RankStartXp` (v2) | `int` | `Xp` on reaching this rank (for a progress bar: `Xp - RankStartXp` of `XpForNextRank + 1 - RankStartXp`). |
| `DailyWage` | `int` | Today's wage including a negotiated raise. |
| `DutyId`, `DutyDescription` | `string`, `TextObject?` | See duty ids. |
| `IsInReserve` | `bool` | Held back in the lord's current battle. |
| `IsEventRunning` | `bool` | A SaS camp event is running. |
| `IsTermServed`, `TermDaysLeft` | `bool`, `int` | Term served: retirement is the honourable way out (`TermDaysLeft` `0`). |

## Events

| Event | Signature | Raised |
|---|---|---|
| `StateChanged` | `Action` | Enlisted / left, lord, rank, duty, reserve, term served or inside-host-party changed; once after a game is loaded or started. Not for XP or wage changes. |
| `ServiceEvent` | `Action<string eventId, string outcomeId, string summary, IReadOnlyList<Hero> heroes>` | Something happened (table below). `summary` is one localized sentence (variables filled in) a human or an LLM can read; `heroes` = everyone involved, the lord first. Raised before the `StateChanged` of the same change. |

Plain types only, so a reflection-only consumer can subscribe without referencing SaS.

### Event ids

| eventId | outcomeId | heroes after the lord |
|---|---|---|
| `enlisted` | `""` | — |
| `promoted`, `demoted` | `""` | — |
| `duty_changed` | the new duty id | — |
| `lord_changed` | `defected` (switched to the enemy lord in battle) | the old lord |
| `service_ended` | ending id (below) | — |
| `bandit_ambush` | `success` / `failure` | — |
| `illegal_poachers` | `success` / `failure` | — |
| `deserter_extortion` | `success` / `failure` | — |
| `rival_gang` | `success` / `failure` / `declined` | employer, rival |
| `town_robbery` | `success` / `failure` / `declined` | shop owner, gang leader |
| `train_recruits` | `success` / `failure` / `declined` | — |
| `abandoned_orphan` | `accepted` (adopted) / `declined` | the child (accepted) |

### Ending ids (`service_ended` outcome)

`retired` · `deserted` · `jailed_for_desertion` · `released` (discharged on request, bought out, officer released) · `vassalage` (became the king's vassal) · `left_for_vassalage` (left to swear to the king through the lord) · `lord_died` · `lord_captured` · `player_captured` · `lord_left_kingdom` · `lord_lost_party` · `ended` (any other way).

### Rank ids

`private` · `soldier` · `corporal` · `sergeant` · `veteran` · `captain` · `champion` (ranks 1–7).

### Duty ids

`none` · `grunt_work` · `guard_duty` · `cook` · `surgeon` · `engineer` · `quartermaster` · `scout` · `sergeant` · `strategist` · `artisan` · `special_provisioner` · `diplomat` · `suttler` · `first_mate` · `navigator`.

## Actions (v2)

Each returns `null` when done (or queued, below), else a refusal id: nothing changed. Inside a hook handler every action returns `"busy"`.
`TryEnlist`, `TryEndService`, `IssueKit` and `IssueItem` run on the next tick once the map is free (no mission, no conversation open), checked again then; a late refusal goes to the SaS log, and `StateChanged` / `ServiceEvent` follow as for any change. The others act at once.

| Member | Does |
|---|---|
| `TryEnlist(Hero lord, int rank)` | Enlists as the lord talk does (term, pay, own troops, baggage, kit, diplomacy, an interrupted term picked up again), without `EnlistVeto` and the pay bargain. `rank <= 0`: SaS's joining rank (`GetJoiningRank`); `1..7`: that rank, with the XP earned in it before when it is the rank last left at with him. A talk or scene still open is closed first, as after the lord talk. |
| `TryEndService(string endingId, string gearId)` | Ends the service. `endingId`: `released`, `retired`, `deserted` or `ended`: how the lord remembers it (`deserted`: one rank lower and probation on return) and what other mods hear. `gearId`: `kit_returned` (kit handed in, own gear back on, baggage returned), `kit_kept` (kit kept, baggage returned), `baggage_lost` (kit kept, baggage lost) or `""` for the ending's own (released / ended: `kit_returned`; retired: `kit_kept`; deserted: `baggage_lost`). No SaS reward or penalty (relation, crime, reputation): give your own. |
| `AddServiceXp(int amount, string sourceId)` | `amount > 0`: through `ServiceXpFilter` with your `sourceId` (`""` = `"api"`; use your own id). `amount < 0`: removed, never below the rank's start. Rank-ups come with SaS's daily tick. |
| `SetRank(int rank)` | The rank (1..7) at its starting XP, without the promotion talk; a duty the rank no longer allows falls back to grunt work. The current rank: nothing changes. |
| `IssueKit(CharacterObject troop)` | The player now wears the troop's battle set as state-issue copies (every slot except the banner). Each replaced own item goes to the inventory, a replaced state-issue item back to the armoury; slots the set leaves empty are emptied the same way. |
| `IssueItem(ItemObject item, EquipmentIndex slot)` | One item worn in a battle slot (`Weapon0`–`Weapon3`, `Head`, `Body`, `Leg`, `Gloves`, `Cape`, `Horse`, `HorseHarness`) as a state-issue copy, as the weaponsmith hands out; the replaced item as above. The weaponsmith's one-shield rule does not apply: a shield worn in another slot stays. |
| `ChangeLordReputation(Hero, int)`, `ChangeKingdomReputation(IFaction, int)` | Plain change within 0..`MaxReputation`: no perks, no relation, no kingdom share. Enlisted or not. |

### Refusal ids

`not_ready` (no campaign loaded) · `busy` (called from inside a hook handler) · `failed` (unexpected error, in the SaS log) · `not_enlisted` · `already_enlisted` · `player_prisoner` · `player_in_kingdom` (the player's clan is in a kingdom) · `player_in_battle` · `player_in_army` · `lord_unavailable` (not a living, free lord) · `lord_no_party` (no party, or he does not lead it) · `lord_no_kingdom` (mercenary clan or no kingdom) · `lord_at_war` (his kingdom is at war with the player) · `lord_in_battle` · `bad_rank` · `unknown_ending` · `unknown_gear` · `no_kit` (troop without a battle set) · `no_item` · `bad_slot` · `item_does_not_fit` · `no_faction`.

## Hooks (v2)

SaS asks these before it decides. Handlers run in subscription order, inside SaS's own code on the main thread, each getting the result so far. Keep them fast (`ServiceXpFilter` runs on every hit in battle) and do not call SaS actions from them (`"busy"`). Queries are fine; a hook asked again from inside its own handler runs no handlers.

| Event | Signature | SaS asks it |
|---|---|---|
| `EnlistVeto` | `Func<Hero lord, string sourceId, string? reason>` | When it offers enlistment in a talk: `sourceId` `lord_talk` (asking a lord to enlist) or `reform_talk` (talking a party-less lord into raising a party). Return `null` (or `""`) to allow, or the localized reason shown on the greyed-out line. Not asked by `TryEnlist` or `sas.enlist`. |
| `JoiningRankFilter` | `Func<Hero lord, int rank, int rank>` | Wherever it works out the joining rank: the enlist greeting, terms and wage, the enlistment itself, `GetJoiningRank`. Clamped to 1..7. |
| `KitTroopFilter` | `Func<Hero lord, int rank, CharacterObject? troop, CharacterObject? troop>` | On enlisting: the troop whose battle set is issued (SaS's pick first: a culture troop of the joining rank the player's skills suit best). Return `null` to keep the troop given; a troop without a battle set is ignored. |
| `ServiceXpFilter` | `Func<int amount, string sourceId, CharacterObject? victim, int amount>` | Every service XP grant above 0, before it is added. Result below 0 counts as 0. `sourceId` below; `victim` = the troop hit or beaten for `battle_hit`, `battle_kill`, `arena`, else `null`. The battle results window shows the amount after the hooks. |
| `PromotionVeto` | `Func<int nextRank, string? reason>` | At the daily rank-up and wherever the next-rank line is shown (camp-menu rank tooltip, service record, battle results). Return `null` to allow, or the localized reason shown after the next-rank line. XP keeps adding up while held. |
| `WeaponsmithStockFilter` | `Action<IReadOnlyList<EquipmentIndex> slots, List<ItemObject> stock>` | Whenever the weaponsmith's stock for a slot group is built (his options, the selector, copying a kit). Add or remove items; SaS then keeps each item once, and only if it fits one of the slots. |
| `StartingKingdomFilter` | `Func<Kingdom, bool>` | Allegiance and Experience screens (end of character creation): `false` hides the kingdom. Hiding every one shows them all. |
| `StartingTroopFilter` | `Func<CharacterObject troop, bool>` | Same, for the troops of the Experience screen. Hiding every troop of a culture shows them all. |

Also an event (not a hook): `StartingChoiceMade` — `Action<Kingdom? kingdom, CharacterObject? troop>`, raised when character creation ends, after SaS applied the choice made on the Allegiance and Experience screens (`null`: nothing picked, or the player turned the screens off with `AllegianceAndExperienceScreensEnabled`).

### XP source ids (`ServiceXpFilter`)

`daily` (daily service XP) · `perk` (Military Tradition) · `battle_hit` · `battle_kill` (hits and kills of the player and his clan's heroes in fights that give service XP: the lord's battles, bait runs, sorties, the ambush, poacher and deserter fights) · `arena` ("Train with the troops") · `tournament` (a tournament won) · `prisoners` (prisoners handed over for XP) · `api` or the caller's own id (`AddServiceXp`). Console XP (`sas.add_xp`, `sas.promote`) is exact and skips the hook.

## Add-on recipes (v2)

- **Your own way into service** (e.g. a recruiting office): `EnlistVeto` refusing `lord_talk` with your reason, then `TryEnlist(lord, 1)` when your rules say so.
- **A start rank unlocked across playthroughs**: `StartingTroopFilter` hides troops above the unlocked tier; `StartingChoiceMade` tells you the pick.
- **Your own troop tree progression**: `GetKitTroops(culture)` for the tree, `IssueKit(troop)` on `ServiceEvent` `promoted`, or when the player picks a troop of the same tier.
- **Faster or harder ranks**: `ServiceXpFilter` (scale by `sourceId`, or by `victim.Tier` against the player's rank), `PromotionVeto` for your own conditions.
- **Earned gear**: `IssueItem` for one unlocked item, or `WeaponsmithStockFilter` to add it to the weaponsmith's stock; `IsStateIssue` tells SaS's items from the player's own.

## Reflection example

```csharp
Type? api = AccessTools.TypeByName("ServeAsSoldier.Compat.SaSPublicApi");
if (api != null && (int)api.GetField("ApiVersion")!.GetRawConstantValue()! >= 1)
{
    Func<bool> isEnlisted = AccessTools.MethodDelegate<Func<bool>>(AccessTools.PropertyGetter(api, "IsPlayerEnlisted"));
    api.GetEvent("StateChanged")!.AddEventHandler(null, new Action(OnSaSStateChanged));
    api.GetEvent("ServiceEvent")!.AddEventHandler(null,
        new Action<string, string, string, IReadOnlyList<Hero>>(OnSaSServiceEvent));
}
```

Read snapshot fields by name (`snapshot.GetType().GetField("RankId")`) or with `dynamic`.

v2 hooks and actions the same way (subscribe once, e.g. in `OnSubModuleLoad`):

```csharp
if ((int)api.GetField("ApiVersion")!.GetRawConstantValue()! >= 2)
{
    api.GetEvent("EnlistVeto")!.AddEventHandler(null,
        new Func<Hero, string, string?>((lord, source) => source == "lord_talk" ? new TextObject("{=my_mod_001}Report to a recruiting office.").ToString() : null));
    api.GetEvent("ServiceXpFilter")!.AddEventHandler(null,
        new Func<int, string, CharacterObject?, int>((xp, source, victim) => source == "battle_kill" && victim != null && victim.Tier > 3 ? xp * 2 : xp));

    Func<Hero, int, string?> tryEnlist = AccessTools.MethodDelegate<Func<Hero, int, string?>>(AccessTools.Method(api, "TryEnlist"));
    string? refused = tryEnlist(lord, 1);   // null: enlisting on the next tick
}
```
