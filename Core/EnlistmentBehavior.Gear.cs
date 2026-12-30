using System;
using System.Collections.Generic;
using ServeAsSoldier.Behaviors;
using ServeAsSoldier.Compat;
using ServeAsSoldier.Data;
using ServeAsSoldier.Diagnostics;
using ServeAsSoldier.UI;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Conversation;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.Core;
using TaleWorlds.Localization;
using TaleWorlds.ObjectSystem;
using ItemType = TaleWorlds.Core.ItemObject.ItemTypeEnum;

namespace ServeAsSoldier.Core;

// SaS-FEATURE: Service gear — on enlisting the inventory goes to the baggage train, the worn gear to the inventory (slots noted) and the kit of a troop of the joining tier is issued; on leaving the kit is handed in (own gear back on, baggage returned), kept with the baggage returned, or kept with the baggage lost (ServiceEnd); the inventory is never emptied; officers take their own belongings back from the baggage at the weaponsmith (state-issue items stay until the service ends); kits issued as state-issue items (SaS item modifiers); weaponsmith issuing the culture troops' gear up to the player's tier, greeting by tier | gate: IsEnlisted
public partial class EnlistmentBehavior
{
    private static readonly EquipmentIndex[] _weaponSlots = [EquipmentIndex.WeaponItemBeginSlot, EquipmentIndex.Weapon1, EquipmentIndex.Weapon2, EquipmentIndex.Weapon3];
    private static readonly EquipmentIndex[] _headSlot = [EquipmentIndex.Head];
    private static readonly EquipmentIndex[] _capeSlot = [EquipmentIndex.Cape];
    private static readonly EquipmentIndex[] _bodySlot = [EquipmentIndex.Body];
    private static readonly EquipmentIndex[] _glovesSlot = [EquipmentIndex.Gloves];
    private static readonly EquipmentIndex[] _legSlot = [EquipmentIndex.Leg];
    private static readonly EquipmentIndex[] _horseSlot = [EquipmentIndex.Horse];
    private static readonly EquipmentIndex[] _harnessSlot = [EquipmentIndex.HorseHarness];

    // ---------- own gear, service kit and baggage (enlist / leave) ----------

    // Enlist: the worn battle gear goes to the inventory; OwnGear (set by the caller) keeps which slot each item came from.
    private static void MoveWornGearToInventory(Equipment worn)
    {
        ItemRoster inventory = MobileParty.MainParty.ItemRoster;
        for (EquipmentIndex slot = EquipmentIndex.WeaponItemBeginSlot; slot < EquipmentIndex.NumEquipmentSetSlots; slot++)
        {
            EquipmentElement element = worn[slot];
            if (element.Item == null)
                continue;
            inventory.AddToCounts(element, 1);
            worn[slot] = EquipmentElement.Invalid;
        }
    }

    // Service kit of a new recruit: the troop's battle set as state-issue copies, every slot except the banner (as Copy Equipment); slots the set leaves empty are emptied.
    private static void IssueKit(Hero hero, Equipment kit)
    {
        for (EquipmentIndex slot = EquipmentIndex.WeaponItemBeginSlot; slot < EquipmentIndex.NumEquipmentSetSlots; slot++)
        {
            if (slot != EquipmentIndex.ExtraWeaponSlot)
                GiveStateIssueEquipmentElement(hero, kit[slot], slot);
        }
    }

    // Whose kit a new recruit gets: the culture troop (Copy Equipment's list) of the joining tier, or of the highest tier below it. Of several, the one whose
    // trade the player knows best (KitScore); ties keep the list order. No troop up to that tier: the culture's lowest one. Null: no troop with a battle set at all.
    private static CharacterObject? KitTroop(Hero lord, int tier)
    {
        Hero player = Hero.MainHero;
        CharacterObject? best = null;
        CharacterObject? lowest = null;
        int bestScore = 0;
        List<CharacterObject> troops = GetTroopsList(lord.Culture);
        for (int i = 0; i < troops.Count; i++)
        {
            CharacterObject troop = troops[i];
            if (troop.FirstBattleEquipment == null)
                continue;
            if (lowest == null || troop.Tier < lowest.Tier)
                lowest = troop;
            if (troop.Tier > tier)
                continue;
            int score = KitScore(player, troop);
            if (best == null || troop.Tier > best.Tier || (troop.Tier == best.Tier && score > bestScore))
            {
                best = troop;
                bestScore = score;
            }
        }
        return best ?? lowest;
    }

    // The player's skill in the troop's weapon skill plus in its mobility skill (the two skills the Experience screen raises for that troop).
    private static int KitScore(Hero player, CharacterObject troop) =>
        player.GetSkillValue(StartingOptions.WeaponSkill(troop)) + player.GetSkillValue(StartingOptions.MobilitySkill(troop));

    // Kit handed in (ServiceEnd.KitReturned). Only service items leave the player; everything else he wears or carries stays.
    // 1. Worn service items go to the inventory.
    // 2. Every slot that is now empty gets back the item it held at enlistment (OwnGear), if the inventory still has it.
    // 3. Service items left in the inventory are dropped, except as many as the player owned before this service (kit kept from an earlier one) and does not wear.
    private static void ReturnKit()
    {
        Equipment worn = Hero.MainHero.BattleEquipment;
        ItemRoster inventory = MobileParty.MainParty.ItemRoster;
        for (EquipmentIndex slot = EquipmentIndex.WeaponItemBeginSlot; slot < EquipmentIndex.NumEquipmentSetSlots; slot++)
        {
            EquipmentElement element = worn[slot];
            if (!IsStateIssue(element))
                continue;
            inventory.AddToCounts(element, 1);
            worn[slot] = EquipmentElement.Invalid;
        }

        if (EnlistmentState.OwnGear is { } own)
        {
            for (EquipmentIndex slot = EquipmentIndex.WeaponItemBeginSlot; slot < EquipmentIndex.NumEquipmentSetSlots; slot++)
            {
                EquipmentElement element = own[slot];
                if (element.Item == null || worn[slot].Item != null || CountInRoster(inventory, element) == 0)
                    continue;
                inventory.AddToCounts(element, -1);
                worn[slot] = element;
            }
        }

        // Snapshot first: the roster changes while removing.
        List<ItemRosterElement> serviceStacks = [];
        foreach (ItemRosterElement stack in inventory)
        {
            if (IsStateIssue(stack.EquipmentElement))
                serviceStacks.Add(stack);
        }
        for (int i = 0; i < serviceStacks.Count; i++)
        {
            EquipmentElement element = serviceStacks[i].EquipmentElement;
            int ownedAndCarried = Math.Max(0, OwnedBeforeService(element) - CountInEquipment(worn, element));
            int surplus = serviceStacks[i].Amount - ownedAndCarried;
            if (surplus > 0)
                inventory.AddToCounts(element, -surplus);
        }
    }

    // How many of this exact item (same modifier) the player wore when he enlisted: OwnGear slots, plus the slot-less list of a service started on 1.4.8.0.
    private static int OwnedBeforeService(EquipmentElement element)
    {
        int count = EnlistmentState.OwnGear is { } own ? CountInEquipment(own, element) : 0;
        return EnlistmentState.StoredGear is { } legacy ? count + CountInRoster(legacy, element) : count;
    }

    private static int CountInEquipment(Equipment equipment, EquipmentElement element)
    {
        int count = 0;
        for (EquipmentIndex slot = EquipmentIndex.WeaponItemBeginSlot; slot < EquipmentIndex.NumEquipmentSetSlots; slot++)
        {
            if (equipment[slot].IsEqualTo(element))
                count++;
        }
        return count;
    }

    private static int CountInRoster(ItemRoster roster, EquipmentElement element)
    {
        int count = 0;
        foreach (ItemRosterElement stack in roster)
        {
            if (stack.EquipmentElement.IsEqualTo(element))
                count += stack.Amount;
        }
        return count;
    }

    // Save load, enlisted, no OwnGear: the service started on 1.4.8.0, which saved the own gear as a plain item list (StoredGear) with copies of it in the inventory.
    // Armour, horse, harness and banner have one possible slot each and get it in OwnGear; weapons have no slot on record, so they stay in StoredGear
    // (counted as owned by ReturnKit) and in the inventory.
    private static void ConvertLegacyOwnGear()
    {
        if (EnlistmentState.OwnGear != null)
            return;
        Equipment own = new(Hero.MainHero.BattleEquipment);
        for (EquipmentIndex slot = EquipmentIndex.WeaponItemBeginSlot; slot < EquipmentIndex.NumEquipmentSetSlots; slot++)
            own[slot] = EquipmentElement.Invalid;
        EnlistmentState.OwnGear = own;
        if (EnlistmentState.StoredGear is not { } legacy)
            return;
        List<ItemRosterElement> stacks = [];
        foreach (ItemRosterElement stack in legacy)
            stacks.Add(stack);
        for (int i = 0; i < stacks.Count; i++)
        {
            EquipmentElement element = stacks[i].EquipmentElement;
            if (element.Item == null)
                continue;
            EquipmentIndex slot = FixedSlotOf(element.Item);
            if (slot == EquipmentIndex.None || own[slot].Item != null)
                continue;
            own[slot] = element;
            legacy.AddToCounts(element, -1);
        }
    }

    // Baggage that stays with the baggage train (ServiceEnd.BaggageLost); the player is told if there was any. Reset() empties it.
    private static void LoseBaggage()
    {
        if (EnlistmentState.StoredItems.Count > 0)
            MBInformationManager.AddQuickInformation(Texts.TheBelongingsYouLeftWith, 0, Hero.MainHero.CharacterObject, null, "");
    }

    // Officer's privilege (weaponsmith): the player's own belongings leave the baggage train. State-issue items stay in it until the service ends,
    // so a discharge's hand-in (ReturnKit, run before the baggage comes back) never takes a kit kept from an earlier service for this service's kit.
    private static void TakeOwnBaggageBack()
    {
        ItemRoster inventory = MobileParty.MainParty.ItemRoster;
        List<ItemRosterElement> own = [];
        foreach (ItemRosterElement stack in EnlistmentState.StoredItems)
        {
            if (!IsStateIssue(stack.EquipmentElement))
                own.Add(stack);
        }
        for (int i = 0; i < own.Count; i++)
        {
            EnlistmentState.StoredItems.Remove(own[i]);
            inventory.AddToCounts(own[i].EquipmentElement, own[i].Amount);
        }
        SaSLogger.Debug($"Baggage: {own.Count} own stacks back to the inventory, {EnlistmentState.StoredItems.Count} state-issue stacks stay.");
    }

    // stateIssue true: the baggage holds a state-issue item; false: an item of the player's own.
    private static bool BaggageHolds(bool stateIssue)
    {
        foreach (ItemRosterElement stack in EnlistmentState.StoredItems)
        {
            if (IsStateIssue(stack.EquipmentElement) == stateIssue)
                return true;
        }
        return false;
    }

    // Armour, horse, harness and banner have one fixed slot; None for weapons and anything else.
    private static EquipmentIndex FixedSlotOf(ItemObject item) => item.Type switch
    {
        ItemType.HeadArmor => EquipmentIndex.Head,
        ItemType.Cape => EquipmentIndex.Cape,
        ItemType.BodyArmor => EquipmentIndex.Body,
        ItemType.HandArmor => EquipmentIndex.Gloves,
        ItemType.LegArmor => EquipmentIndex.Leg,
        ItemType.Horse => EquipmentIndex.Horse,
        ItemType.HorseHarness => EquipmentIndex.HorseHarness,
        ItemType.Banner => EquipmentIndex.ExtraWeaponSlot,
        _ => EquipmentIndex.None,
    };

    // Kit handed in (ServiceEnd.KitReturned), run before ReturnKit so the player's step 3 never drops an item a companion takes back. For each companion still in the party:
    // 1. Worn service items go back to the armoury, except one that is the slot's own record (kit kept from an earlier service, still worn).
    // 2. Every slot that is now empty gets back its CompanionStoredGear item, if the inventory has it (own items replaced by the weaponsmith went there).
    // Companions out of the party are left as they are: their own items are not in the party's inventory.
    private static void ReturnCompanionKits()
    {
        ItemRoster inventory = MobileParty.MainParty.ItemRoster;
        TroopRoster members = MobileParty.MainParty.MemberRoster;
        foreach (KeyValuePair<CharacterObject, Equipment> stored in EnlistmentState.CompanionStoredGear)
        {
            if (!members.Contains(stored.Key))
                continue;
            Equipment worn = stored.Key.FirstBattleEquipment;
            for (EquipmentIndex slot = EquipmentIndex.WeaponItemBeginSlot; slot < EquipmentIndex.NumEquipmentSetSlots; slot++)
            {
                EquipmentElement own = stored.Value[slot];
                if (IsStateIssue(worn[slot]) && !worn[slot].IsEqualTo(own))
                    worn[slot] = EquipmentElement.Invalid;
                if (own.Item == null || worn[slot].Item != null || CountInRoster(inventory, own) == 0)
                    continue;
                inventory.AddToCounts(own, -1);
                worn[slot] = own;
            }
        }
    }

    // Once per service, before the weaponsmith or the inventory can change it: a companion not stored yet still wears an untouched kit.
    internal static void StoreCompanionGear(CharacterObject companion)
    {
        if (!EnlistmentState.CompanionStoredGear.ContainsKey(companion))
            EnlistmentState.CompanionStoredGear.Add(companion, new Equipment(companion.FirstBattleEquipment));
    }

    // Every hero in the player's party except the player (enlist; save load, for services started before this existed).
    internal static void StorePartyCompanionsGear()
    {
        List<TroopRosterElement> roster = MobileParty.MainParty.MemberRoster.GetTroopRoster();
        for (int i = 0; i < roster.Count; i++)
        {
            if (roster[i].Character is { IsHero: true } hero && hero != CharacterObject.PlayerCharacter)
                StoreCompanionGear(hero);
        }
    }

    // Snapshot first: the source roster changes while moving.
    internal static void TransferAllItems(ItemRoster source, ItemRoster target)
    {
        List<ItemRosterElement> stacks = [];
        foreach (ItemRosterElement stack in source)
            stacks.Add(stack);
        for (int i = 0; i < stacks.Count; i++)
        {
            source.Remove(stacks[i]);
            target.AddToCounts(stacks[i].EquipmentElement, stacks[i].Amount);
        }
    }

    // ---------- state-issue kit ----------

    // Puts the item into the hero's slot with its SaS modifier (ModuleData\SaS_Item_Modifiers.xml); an empty element just clears the slot.
    internal static void GiveStateIssueEquipmentElement(Hero hero, EquipmentElement element, EquipmentIndex slot)
    {
        if (element.Item is not { } item)
        {
            hero.CharacterObject.Equipment[slot] = element;
            return;
        }
        string? modifierId = StateIssueModifierId(item);
        ItemModifier? modifier = modifierId != null ? MBObjectManager.Instance.GetObject<ItemModifier>(modifierId) : null;
        hero.CharacterObject.Equipment[slot] = new EquipmentElement(item, modifier, null, false);
    }
    
    // Weaponsmith hand-out (card Select, Copy Equipment). A replaced own item (player or companion) goes to the inventory with its modifier. A companion's slot also
    // notes it (CompanionStoredGear: snapshot at first, then the own item the hand-out replaced), which is what the slot takes back from the inventory when the kit is handed in.
    // A replaced state-issue item goes back to the armoury, or every Select would hand out a copy. Then the item is worn as a state-issue copy.
    internal static void IssueToCharacter(CharacterObject target, ItemObject item, EquipmentIndex slot)
    {
        PutWornItemAway(target, slot);
        GiveStateIssueEquipmentElement(target.HeroObject, new EquipmentElement(item, null, null, false), slot);
    }

    // Weaponsmith window (card Select, Copy Equipment): unless Settings.AllowMultipleShields, a new shield also replaces one worn in another slot, as in the vanilla inventory.
    // The public API's IssueItem calls IssueToCharacter directly and is not limited.
    internal static void HandOutToCharacter(CharacterObject target, ItemObject item, EquipmentIndex slot)
    {
        if (item.Type == ItemType.Shield && !SubModule.Settings.AllowMultipleShields)
        {
            Equipment worn = target.FirstBattleEquipment;
            for (int i = 0; i < _weaponSlots.Length; i++)
            {
                EquipmentIndex other = _weaponSlots[i];
                if (other == slot || worn[other].Item?.Type != ItemType.Shield)
                    continue;
                PutWornItemAway(target, other);
                worn[other] = EquipmentElement.Invalid;
            }
        }
        IssueToCharacter(target, item, slot);
    }

    // Before a slot is overwritten or emptied. An already empty slot keeps the companion's noted item: a shield taken off by the one-shield rule must still come back at discharge.
    private static void PutWornItemAway(CharacterObject target, EquipmentIndex slot)
    {
        EquipmentElement worn = target.FirstBattleEquipment[slot];
        if (target != CharacterObject.PlayerCharacter)
            StoreCompanionGear(target);
        if (worn.Item == null || IsStateIssue(worn))
            return;
        if (target != CharacterObject.PlayerCharacter)
            EnlistmentState.CompanionStoredGear[target][slot] = worn;
        PartyBase.MainParty.ItemRoster.AddToCounts(worn, 1);
    }

    // Public API IssueKit, mid-service: the player wears the troop's battle set as state-issue copies, every slot except the banner (as IssueKit). Each replaced
    // item goes as in a weaponsmith hand-out (IssueToCharacter): an own one to the inventory, a state-issue one back to the armoury; slots the set leaves empty are emptied so.
    internal static void ReissueKit(CharacterObject troop)
    {
        Hero hero = Hero.MainHero;
        Equipment kit = troop.FirstBattleEquipment;
        Equipment worn = CharacterObject.PlayerCharacter.FirstBattleEquipment;
        ItemRoster inventory = PartyBase.MainParty.ItemRoster;
        for (EquipmentIndex slot = EquipmentIndex.WeaponItemBeginSlot; slot < EquipmentIndex.NumEquipmentSetSlots; slot++)
        {
            if (slot == EquipmentIndex.ExtraWeaponSlot)
                continue;
            EquipmentElement own = worn[slot];
            if (own.Item != null && !IsStateIssue(own))
                inventory.AddToCounts(own, 1);
            GiveStateIssueEquipmentElement(hero, kit[slot], slot);
        }
    }

    // Shared by every modifier id in ModuleData\SaS_Item_Modifiers.xml.
    private const string StateIssueModifierPrefix = "sas_";

    internal static bool IsStateIssue(EquipmentElement element) =>
        element.ItemModifier?.StringId.StartsWith(StateIssueModifierPrefix, StringComparison.Ordinal) == true;

    // Armour, horse and weapon modifier; null for anything else (banners, goods).
    private static string? StateIssueModifierId(ItemObject item)
    {
        if (item.ArmorComponent != null)
            return "sas_armor";
        if (item.HorseComponent != null)
            return "sas_horse";
        if (item.WeaponComponent != null)
            return "sas_weapon";
        return null;
    }

    // ---------- weaponsmith (party_wait "change equipment") ----------

    // The armorer is spawned in civilian equipment (civilianGear): mods like CEK define no battle sets for these NPCs.
    private static void OpenWeaponsmithConversation()
    {
        if (EnlistRules.Lord?.Culture?.Armorer is not { } armorer)
            return;
        EnlistmentState.Conversation = SaSConversation.Weaponsmith;
        OpenConversation(armorer, true);
    }

    // start → sas_weaponsmith_menu (item types | baggage back, officers) → sas_weaponsmith_give / sas_weaponsmith_baggage_reply → sas_weaponsmith_after (more → menu | done → close).
    private static void AddWeaponsmithDialog(CampaignGameStarter starter)
    {
        starter.AddDialogLine("sas_weaponsmith_start", "start", "sas_weaponsmith_menu", Texts.Ids.RawWeaponsmithGreeting, sas_weaponsmith_start_on_condition, sas_weaponsmith_start_on_consequence, LordDialogPriority);
        starter.AddPlayerLine("sas_weaponsmith_weapon_1", "sas_weaponsmith_menu", "sas_weaponsmith_give", Texts.Ids.WeaponsmithWeapon1, sas_weaponsmith_weapon_1_on_condition, sas_weaponsmith_weapon_1_on_consequence);
        starter.AddPlayerLine("sas_weaponsmith_weapon_2", "sas_weaponsmith_menu", "sas_weaponsmith_give", Texts.Ids.WeaponsmithWeapon2, sas_weaponsmith_weapon_2_on_condition, sas_weaponsmith_weapon_2_on_consequence);
        starter.AddPlayerLine("sas_weaponsmith_weapon_3", "sas_weaponsmith_menu", "sas_weaponsmith_give", Texts.Ids.WeaponsmithWeapon3, sas_weaponsmith_weapon_3_on_condition, sas_weaponsmith_weapon_3_on_consequence);
        starter.AddPlayerLine("sas_weaponsmith_weapon_4", "sas_weaponsmith_menu", "sas_weaponsmith_give", Texts.Ids.WeaponsmithWeapon4, sas_weaponsmith_weapon_4_on_condition, sas_weaponsmith_weapon_4_on_consequence);
        starter.AddPlayerLine("sas_weaponsmith_helmet", "sas_weaponsmith_menu", "sas_weaponsmith_give", Texts.Ids.WeaponsmithHelmet, sas_weaponsmith_helmet_on_condition, sas_weaponsmith_helmet_on_consequence);
        starter.AddPlayerLine("sas_weaponsmith_cape", "sas_weaponsmith_menu", "sas_weaponsmith_give", Texts.Ids.WeaponsmithCape, sas_weaponsmith_cape_on_condition, sas_weaponsmith_cape_on_consequence);
        starter.AddPlayerLine("sas_weaponsmith_body", "sas_weaponsmith_menu", "sas_weaponsmith_give", Texts.Ids.WeaponsmithBody, sas_weaponsmith_body_on_condition, sas_weaponsmith_body_on_consequence);
        starter.AddPlayerLine("sas_weaponsmith_gloves", "sas_weaponsmith_menu", "sas_weaponsmith_give", Texts.Ids.WeaponsmithGloves, sas_weaponsmith_gloves_on_condition, sas_weaponsmith_gloves_on_consequence);
        starter.AddPlayerLine("sas_weaponsmith_boots", "sas_weaponsmith_menu", "sas_weaponsmith_give", Texts.Ids.WeaponsmithBoots, sas_weaponsmith_boots_on_condition, sas_weaponsmith_boots_on_consequence);
        starter.AddPlayerLine("sas_weaponsmith_horse", "sas_weaponsmith_menu", "sas_weaponsmith_give", Texts.Ids.WeaponsmithHorse, sas_weaponsmith_horse_on_condition, sas_weaponsmith_horse_on_consequence);
        starter.AddPlayerLine("sas_weaponsmith_harness", "sas_weaponsmith_menu", "sas_weaponsmith_give", Texts.Ids.WeaponsmithHarness, sas_weaponsmith_harness_on_condition, sas_weaponsmith_harness_on_consequence);
        starter.AddPlayerLine("sas_weaponsmith_baggage", "sas_weaponsmith_menu", "sas_weaponsmith_baggage_reply", Texts.Ids.WeaponsmithBaggage, sas_weaponsmith_baggage_on_condition, sas_weaponsmith_baggage_on_consequence);
        starter.AddPlayerLine("sas_weaponsmith_never_mind", "sas_weaponsmith_menu", "close_window", Texts.Ids.WeaponsmithNeverMind, null, null);
        starter.AddDialogLine("sas_weaponsmith_give", "sas_weaponsmith_give", "sas_weaponsmith_after", Texts.Ids.WeaponsmithGive, null, null);
        starter.AddDialogLine("sas_weaponsmith_baggage_reply", "sas_weaponsmith_baggage_reply", "sas_weaponsmith_after", Texts.Ids.RawWeaponsmithBaggageReply, null, null);
        starter.AddPlayerLine("sas_weaponsmith_more", "sas_weaponsmith_after", "sas_weaponsmith_ask_more", Texts.Ids.WeaponsmithMore, null, null);
        starter.AddDialogLine("sas_weaponsmith_ask_more", "sas_weaponsmith_ask_more", "sas_weaponsmith_menu", Texts.Ids.WeaponsmithAskMore, null, null);
        starter.AddPlayerLine("sas_weaponsmith_done", "sas_weaponsmith_after", "close_window", Texts.Ids.WeaponsmithDone, null, null);
    }

    // Greeting bands below OfficerTier: recruits up to this tier, then soldiers up to the next, then veterans.
    private const int RecruitGreetingMaxTier = 2;
    private const int SoldierGreetingMaxTier = 4;

    private static bool sas_weaponsmith_start_on_condition()
    {
        if (EnlistmentState.Conversation != SaSConversation.Weaponsmith)
            return false;
        MBTextManager.SetTextVariable("SAS_WEAPONSMITH_GREETING", WeaponsmithGreeting());
        return true;
    }

    private static TextObject WeaponsmithGreeting()
    {
        if (EnlistRules.IsMaxTier)
            return Texts.ForYouTheFinestThe;
        if (EnlistRules.IsOfficer)
            return Texts.CommanderTheBetterPiecesAre;
        if (EnlistmentState.Tier <= RecruitGreetingMaxTier)
            return Texts.AnotherFreshOneTakeWhat;
        if (EnlistmentState.Tier <= SoldierGreetingMaxTier)
            return Texts.StillInOnePieceI;
        return Texts.AVeteranKitForA;
    }
    
    // Characters picked with Switch Character, kept for the whole weaponsmith talk; every new talk starts with the player.
    private static readonly List<CharacterObject> _weaponsmithTargets = [];

    private static void sas_weaponsmith_start_on_consequence()
    {
        _weaponsmithTargets.Clear();
        _weaponsmithTargets.Add(CharacterObject.PlayerCharacter);
        ClearConversation();
    }

    // Officers only, while the baggage holds something of the player's own. The reply is picked here, before the consequence moves the items.
    private static bool sas_weaponsmith_baggage_on_condition()
    {
        if (!EnlistRules.IsOfficer || !BaggageHolds(false))
            return false;
        MBTextManager.SetTextVariable("SAS_WEAPONSMITH_BAGGAGE_REPLY", BaggageHolds(true) ? Texts.WeaponsmithBaggageIssueStays : Texts.WeaponsmithBaggageAll);
        return true;
    }

    private static void sas_weaponsmith_baggage_on_consequence() => TakeOwnBaggageBack();
    
    private static void sas_weaponsmith_weapon_1_on_consequence() => OpenEquipmentSelector(_weaponSlots, "Wep0");
    private static void sas_weaponsmith_weapon_2_on_consequence() => OpenEquipmentSelector(_weaponSlots, "Wep1");
    private static void sas_weaponsmith_weapon_3_on_consequence() => OpenEquipmentSelector(_weaponSlots, "Wep2");
    private static void sas_weaponsmith_weapon_4_on_consequence() => OpenEquipmentSelector(_weaponSlots, "Wep3");
    private static void sas_weaponsmith_helmet_on_consequence() => OpenEquipmentSelector(_headSlot, "Head");
    private static void sas_weaponsmith_cape_on_consequence() => OpenEquipmentSelector(_capeSlot, "Cape");
    private static void sas_weaponsmith_body_on_consequence() => OpenEquipmentSelector(_bodySlot, "Body");
    private static void sas_weaponsmith_gloves_on_consequence() => OpenEquipmentSelector(_glovesSlot, "Gloves");
    private static void sas_weaponsmith_boots_on_consequence() => OpenEquipmentSelector(_legSlot, "Leg");
    private static void sas_weaponsmith_horse_on_consequence() => OpenEquipmentSelector(_horseSlot, "Horse");
    private static void sas_weaponsmith_harness_on_consequence() => OpenEquipmentSelector(_harnessSlot, "Harness");
    
    // Item-type options: shown only with stock; the count goes into the option text.
    private static bool sas_weaponsmith_weapon_1_on_condition() => HasStock(_weaponSlots, "WEAPON_1_COUNT");
    private static bool sas_weaponsmith_weapon_2_on_condition() => HasStock(_weaponSlots, "WEAPON_2_COUNT");
    private static bool sas_weaponsmith_weapon_3_on_condition() => HasStock(_weaponSlots, "WEAPON_3_COUNT");
    private static bool sas_weaponsmith_weapon_4_on_condition() => HasStock(_weaponSlots, "WEAPON_4_COUNT");
    private static bool sas_weaponsmith_helmet_on_condition() => HasStock(_headSlot, "HELMET_COUNT");
    private static bool sas_weaponsmith_cape_on_condition() => HasStock(_capeSlot, "CAPE_COUNT");
    private static bool sas_weaponsmith_body_on_condition() => HasStock(_bodySlot, "BODY_COUNT");
    private static bool sas_weaponsmith_gloves_on_condition() => HasStock(_glovesSlot, "GLOVES_COUNT");
    private static bool sas_weaponsmith_boots_on_condition() => HasStock(_legSlot, "BOOTS_COUNT");
    private static bool sas_weaponsmith_horse_on_condition() => HasStock(_horseSlot, "HORSE_COUNT");
    private static bool sas_weaponsmith_harness_on_condition() => HasStock(_harnessSlot, "HARNESS_COUNT");

    // Same stock the selector shows (GetAvailableGear).
    private static bool HasStock(IReadOnlyList<EquipmentIndex> slots, string countTag)
    {
        int count = GetAvailableGear(slots).Count;
        MBTextManager.SetTextVariable(countTag, count.ToString());
        return count > 0;
    }

    // equipmentType is the selector's slot key (SaSEquipmentCardVM.ToEquipmentSlot); time stops while it is open.
    private static void OpenEquipmentSelector(IReadOnlyList<EquipmentIndex> slots, string equipmentType)
    {
        EquipmentSelectorLayer.CreateVMLayer(GetAvailableGear(slots), equipmentType, _weaponsmithTargets);
        Campaign.Current.TimeControlMode = CampaignTimeControlMode.Stop;
    }

    // Weaponsmith stock for the slots, first-seen order: every battle set of the culture troops up to the player's tier (all of them at MaxTier), plus the lord's come-of-age noble kit at MaxTier;
    // then another mod may add or remove items (public API WeaponsmithStockFilter).
    internal static List<ItemObject> GetAvailableGear(IReadOnlyList<EquipmentIndex> slots)
    {
        List<ItemObject> gear = [];
        if (EnlistRules.Lord is not { } lord)
            return gear;
        HashSet<ItemObject> seen = [];
        bool maxTier = EnlistRules.IsMaxTier;
        foreach (CharacterObject troop in GetTroopsList(lord.Clan.Culture))
        {
            if (!maxTier && troop.Tier > EnlistmentState.Tier)
                continue;
            foreach (Equipment kit in troop.BattleEquipments)
                AddSlotItems(kit, slots, gear, seen);
        }
        if (maxTier && Campaign.Current.Models.EquipmentSelectionModel.GetEquipmentForHeroComeOfAge(lord, Equipment.EquipmentType.Battle) is { } nobleKit)
            AddSlotItems(nobleKit, slots, gear, seen);
        SaSApiHooks.FilterWeaponsmithStock(slots, gear);
        return gear;
    }

    private static void AddSlotItems(Equipment kit, IReadOnlyList<EquipmentIndex> slots, List<ItemObject> gear, HashSet<ItemObject> seen)
    {
        for (int i = 0; i < slots.Count; i++)
        {
            if (kit[slots[i]].Item is { } item && seen.Add(item))
                gear.Add(item);
        }
    }

    // ---------- culture troop trees ----------

    // One list per culture, built on first use and cleared at every campaign start / load (RegisterEvents); shared, so callers only read it.
    private static readonly Dictionary<CultureObject, List<CharacterObject>> _troopTrees = new();
    
    // BasicTroop, EliteBasicTroop and this culture's SaS_Additional_Troops.xml roots, then every upgrade target depth-first; the Experience screen and the copy-gear list show troops in this order.
    internal static List<CharacterObject> GetTroopsList(CultureObject culture)
    {
        if (_troopTrees.TryGetValue(culture, out List<CharacterObject> cached))
            return cached;
        
        List<CharacterObject> troops = [];
        Stack<CharacterObject> pending = new();
        AddTroop(culture.BasicTroop);
        AddTroop(culture.EliteBasicTroop);
        foreach (Recruit recruit in SubModule.AdditionalTroops)
        {
            if (recruit.GetCharacter() is { } root && root.Culture == culture)
                AddTroop(root);
        }
        while (pending.Count > 0)
        {
            if (pending.Pop().UpgradeTargets is not { } upgrades)
                continue;
            for (int i = 0; i < upgrades.Length; i++)
                AddTroop(upgrades[i]);
        }
        _troopTrees[culture] = troops;
        return troops;

        void AddTroop(CharacterObject? troop)
        {
            if (troop == null || troops.Contains(troop))
                return;
            troops.Add(troop);
            pending.Push(troop);
        }
    }
}