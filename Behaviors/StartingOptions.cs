using System;
using System.Collections.Generic;
using System.Reflection;
using ServeAsSoldier.Compat;
using ServeAsSoldier.Core;
using ServeAsSoldier.Diagnostics;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterCreationContent;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace ServeAsSoldier.Behaviors;

// SaS-FEATURE: Allegiance (kingdom) and Experience (troop) screens after the last vanilla character-creation screen (Sandbox and Story mode), opening with the start culture's kingdom and then its lowest-tier troop picked: combat skills raised to the troop's, the kingdom given the reputation band whose joining rank is the troop's tier (tier 1 none, 2 Known … 5 and above Favoured; joining rank at most 5) and its lords met, renown above Balance.StartRenownAboveTier; other mods may hide kingdoms / troops (public API StartingKingdomFilter / StartingTroopFilter, all shown when every one is hidden) and hear the choice (StartingChoiceMade) | gate: setting:AllegianceAndExperienceScreensEnabled
// Own character-creation content handler (no Harmony patch): registered after every vanilla handler, it adds its screens once every other screen exists.
internal class StartingOptions : CampaignBehaviorBase, ICharacterCreationContentHandler
{
    // Chain: last vanilla screen → sas_kingdom_menu → sas_tier_menu (last, no next menu).
    // CharacterCreationManager.StartNarrativeStage opens the screen whose input is "start"; TrySwitchToNextMenu the first screen whose input is the current one.
    private const string FirstMenuInputId = "start";
    private const string KingdomMenuId = "sas_kingdom_menu";
    private const string TierMenuId = "sas_tier_menu";
    private const string KingdomOptionPrefix = "sas_kingdom_";
    private const string TierOptionPrefix = "sas_tier_";

    // Handlers run in priority order: Sandbox CharacterCreationCampaignBehavior 800, StoryModeCharacterCreationCampaignBehavior 900,
    // NavalCharacterCreationCampaignBehavior 1000. Vanilla registers with fixed numbers and no fallback: a number one of them uses would crash it,
    // so ours stays far above them. A taken priority (SortedList key) throws ArgumentException: the next free one is tried.
    private const int HandlerPriority = 100000;
    private const int HandlerPriorityTries = 100;

    // Scene "character_menu_new" (the same in Sandbox and Story mode). Leader and troop stand on Story mode's escape-screen spots.
    private const string PlayerSpawnPoint = "spawnpoint_player_1";
    private const string LeaderSpawnPoint = "spawnpoint_player_brother_stage";
    private const string TroopSpawnPoint = "spawnpoint_brother_brother_stage";
    private const string PlayerCharacterId = "sas_player_character";
    private const string LeaderCharacterId = "sas_leader_character";
    private const string TroopCharacterId = "sas_troop_character";

    // Vanilla character-creation animations: standing (parent screen), battle ready with a shield / without one (childhood screen).
    private const string StandingMaleAnimation = "act_character_creation_male_default_standing";
    private const string StandingFemaleAnimation = "act_character_creation_female_default_standing";
    private const string ShieldReadyAnimation = "act_childhood_ready_handshield";
    private const string WeaponReadyAnimation = "act_childhood_fierce";
    // Story mode escape screen, "You organized the travelers to break out": player (our leader's spot) and brother (our troop's spot).
    private const string LeaderAnimation = "act_childhood_manners";
    private const string TroopAnimation = "act_childhood_tough";

    // MBEquipmentRoster has no public way to hold a given Equipment; private field checked against 1.5.7. Re-check on a new game version.
    private const string RosterEquipmentsField = "_equipments";
    private static readonly FieldInfo? RosterEquipments = typeof(MBEquipmentRoster).GetField(RosterEquipmentsField, BindingFlags.Instance | BindingFlags.NonPublic);

    // Applied and cleared once when character creation ends.
    private Kingdom? _selectedKingdom;
    private int _startingTier = 1;
    private CharacterObject? _startingTroop;

    // Shown on the screens; the menus hold these same lists and the view draws them on every menu change and option pick.
    private readonly List<NarrativeMenuCharacter> _kingdomCharacters = [];
    private readonly List<NarrativeMenuCharacter> _tierCharacters = [];
    private CharacterObject? _previewTroop;
    // Options in the order listed, with what each picks (for the pick made when a screen opens with nothing picked).
    private readonly List<KeyValuePair<Kingdom, NarrativeMenuOption>> _kingdomOptions = [];
    private readonly List<KeyValuePair<CharacterObject, NarrativeMenuOption>> _troopOptions = [];

    // Kingdom whose leader and troop are shown; read by CharacterCreationNarrativeStageViewPatch (the view colours everyone with the start culture).
    private static IFaction? _previewFaction;

    internal static bool TryGetPreviewColors(string characterId, out uint color1, out uint color2)
    {
        if (_previewFaction is { } faction && (characterId == LeaderCharacterId || characterId == TroopCharacterId))
        {
            color1 = faction.Color;
            color2 = faction.Color2;
            return true;
        }
        color1 = 0;
        color2 = 0;
        return false;
    }

    public override void RegisterEvents()
    {
        CampaignEvents.OnCharacterCreationInitializedEvent.AddNonSerializedListener(this, OnCharacterCreationInitialized);
        CampaignEvents.OnCharacterCreationIsOverEvent.AddNonSerializedListener(this, OnCharacterCreationIsOver);
    }

    // No saved state.
    public override void SyncData(IDataStore dataStore) { }

    // ---------- content handler ----------

    // Setting off: no screens, so nothing is picked; ApplyStartingChoice then changes nothing and still raises StartingChoiceMade (null, null), as the public API promises.
    private void OnCharacterCreationInitialized(CharacterCreationManager manager)
    {
        if (!SubModule.Settings.AllegianceAndExperienceScreensEnabled)
            return;
        for (int i = 0; i < HandlerPriorityTries; i++)
        {
            try
            {
                manager.RegisterCharacterCreationContentHandler(this, HandlerPriority + i);
                return;
            }
            catch (ArgumentException)
            {
                // Priority taken by another mod's handler: try the next one.
            }
        }
        SaSLogger.Warn($"StartingOptions: no free character-creation handler priority from {HandlerPriority}; Allegiance and Experience screens not added.");
    }

    public void InitializeContent(CharacterCreationManager characterCreationManager) { }

    // Every handler's InitializeContent has run (Story mode removes the age screen and adds its escape screen there): our screens follow the last screen.
    public void AfterInitializeContent(CharacterCreationManager characterCreationManager)
    {
        _selectedKingdom = null;
        _startingTier = 1;
        _startingTroop = null;
        _previewTroop = null;
        _previewFaction = null;
        NarrativeMenu? last = LastMenu(characterCreationManager);
        if (last == null)
        {
            SaSLogger.Warn("StartingOptions: no character-creation screen opens first; Allegiance and Experience screens not added.");
            return;
        }
        AddKingdomMenu(characterCreationManager, last.StringId);
        AddTierMenu(characterCreationManager);
    }

    public void OnStageCompleted(CharacterCreationStageBase stage) { }

    public void OnCharacterCreationFinalize(CharacterCreationManager characterCreationManager) { }

    // Follows the chain as the Next button does; a loop ends the walk.
    private static NarrativeMenu? LastMenu(CharacterCreationManager manager)
    {
        NarrativeMenu? current = NextMenu(manager, FirstMenuInputId);
        HashSet<NarrativeMenu> visited = [];
        while (current != null && visited.Add(current))
        {
            NarrativeMenu? next = NextMenu(manager, current.StringId);
            if (next == null)
                return current;
            current = next;
        }
        return current;
    }

    private static NarrativeMenu? NextMenu(CharacterCreationManager manager, string inputMenuId)
    {
        MBReadOnlyList<NarrativeMenu> menus = manager.NarrativeMenus;
        for (int i = 0; i < menus.Count; i++)
        {
            if (menus[i].InputMenuId == inputMenuId)
                return menus[i];
        }
        return null;
    }

    // ---------- Allegiance (kingdom) ----------

    private void AddKingdomMenu(CharacterCreationManager manager, string inputMenuId)
    {
        _kingdomCharacters.Clear();
        _kingdomOptions.Clear();
        NarrativeMenu menu = new(KingdomMenuId, inputMenuId, TierMenuId,
            Texts.StartingAllegiance,
            Texts.WhileWarRagedOnIn,
            _kingdomCharacters, KingdomCharacterArgs);
        List<Kingdom> kingdoms = OfferedKingdoms();
        for (int i = 0; i < kingdoms.Count; i++)
            menu.AddNarrativeMenuOption(KingdomOption(kingdoms[i]));
        manager.AddNewMenu(menu);
    }

    // Every kingdom, less those another mod's StartingKingdomFilter refuses (public API); all of them when it refuses every one, so the screen keeps a choice.
    private static List<Kingdom> OfferedKingdoms()
    {
        List<Kingdom> all = [];
        List<Kingdom> allowed = [];
        foreach (Kingdom kingdom in Campaign.Current.Kingdoms)
        {
            all.Add(kingdom);
            if (SaSApiHooks.IsStartingKingdomAllowed(kingdom))
                allowed.Add(kingdom);
        }
        if (allowed.Count > 0)
            return allowed;
        if (all.Count > 0)
            SaSLogger.Warn("StartingOptions: the public API's StartingKingdomFilter refused every kingdom; all are offered.");
        return all;
    }

    private NarrativeMenuOption KingdomOption(Kingdom kingdom)
    {
        TextObject description = new(Texts.Ids.YouFoughtInTheService);
        description.SetTextVariable("LEADER", kingdom.Leader.Name);
        description.SetTextVariable("KINGDOM", kingdom.Name);
        NarrativeMenuOption option = new(KingdomOptionPrefix + kingdom.StringId, kingdom.Name, description,
            SetKingdomArgs, _ => true, _ => OnKingdomSelected(kingdom), null);
        _kingdomOptions.Add(new KeyValuePair<Kingdom, NarrativeMenuOption>(kingdom, option));
        return option;
    }

    // The allegiance itself grants nothing (0 focus, 0 skill levels, 0 attribute points).
    private static void SetKingdomArgs(NarrativeMenuOptionArgs args)
    {
        args.SetAffectedSkills([DefaultSkills.Roguery]);
        args.SetFocusToSkills(0);
        args.SetLevelToSkills(0);
        args.SetLevelToAttribute(DefaultCharacterAttributes.Cunning, 0);
    }

    private void OnKingdomSelected(Kingdom kingdom)
    {
        _selectedKingdom = kingdom;
        ShowKingdomCharacters();
    }

    // Menu entered (next or previous): characters set here directly, so the empty list leaves nothing for ModifyMenuCharacters to overwrite.
    // Nothing picked yet: the first kingdom of the culture chosen at the start is picked (culture = CharacterCreationContent.SelectedCulture).
    private List<NarrativeMenuCharacterArgs> KingdomCharacterArgs(CultureObject culture, string occupationType, CharacterCreationManager manager)
    {
        if (manager.CurrentMenu is { StringId: KingdomMenuId } menu && !manager.SelectedOptions.ContainsKey(menu))
            PickCultureKingdom(manager, culture);
        ShowKingdomCharacters();
        return [];
    }

    // The game's view marks the option picked when it lists them (CharacterCreationNarrativeStageVM.RefreshMenu reads SelectedOptions).
    private void PickCultureKingdom(CharacterCreationManager manager, CultureObject? culture)
    {
        if (culture == null)
            return;
        for (int i = 0; i < _kingdomOptions.Count; i++)
        {
            if (_kingdomOptions[i].Key.Culture == culture)
            {
                manager.OnNarrativeMenuOptionSelected(_kingdomOptions[i].Value);
                return;
            }
        }
    }

    // The kingdom's leader and its strongest elite troop, battle ready; no kingdom picked yet: the player.
    private void ShowKingdomCharacters()
    {
        _kingdomCharacters.Clear();
        Hero? leader = _selectedKingdom?.Leader;
        _previewFaction = leader != null ? _selectedKingdom : null;
        if (leader == null)
        {
            _kingdomCharacters.Add(StandingPlayer());
            return;
        }
        _kingdomCharacters.Add(ArmedCharacter(LeaderCharacterId, leader.BodyProperties, leader.CharacterObject.Race, leader.IsFemale,
            leader.BattleEquipment, LeaderSpawnPoint, LeaderAnimation));
        CharacterObject? troop = StrongestEliteTroop(leader.Culture);
        if (troop != null)
            _kingdomCharacters.Add(ArmedCharacter(TroopCharacterId, troop.GetBodyProperties(troop.FirstBattleEquipment, -1), troop.Race, troop.IsFemale,
                troop.FirstBattleEquipment, TroopSpawnPoint, TroopAnimation));
    }

    // Highest tier of the culture's elite tree (basic tree if it has none); ties keep the first found.
    private static CharacterObject? StrongestEliteTroop(CultureObject culture)
    {
        CharacterObject? root = culture.EliteBasicTroop ?? culture.BasicTroop;
        CharacterObject? best = null;
        if (root == null)
            return null;
        List<CharacterObject> open = [root];
        HashSet<CharacterObject> seen = [root];
        for (int i = 0; i < open.Count; i++)
        {
            CharacterObject troop = open[i];
            if (troop.FirstBattleEquipment != null && (best == null || troop.Tier > best.Tier))
                best = troop;
            CharacterObject[]? upgrades = troop.UpgradeTargets;
            if (upgrades == null)
                continue;
            for (int j = 0; j < upgrades.Length; j++)
            {
                if (upgrades[j] != null && seen.Add(upgrades[j]))
                    open.Add(upgrades[j]);
            }
        }
        return best;
    }

    // ---------- Experience (troop → starting tier) ----------

    // Troop trees of every kingdom culture; IsSelectedKingdomTroop shows only the chosen kingdom's.
    private void AddTierMenu(CharacterCreationManager manager)
    {
        _tierCharacters.Clear();
        _troopOptions.Clear();
        NarrativeMenu menu = new(TierMenuId, KingdomMenuId, string.Empty,
            Texts.StartingExperience,
            Texts.ThroughBattleYouDistinguishedYourself,
            _tierCharacters, TierCharacterArgs);
        HashSet<CultureObject> cultures = [];
        foreach (Kingdom kingdom in Campaign.Current.Kingdoms)
        {
            if (!cultures.Add(kingdom.Culture))
                continue;
            List<CharacterObject> troops = OfferedTroops(kingdom.Culture);
            for (int i = 0; i < troops.Count; i++)
                menu.AddNarrativeMenuOption(TroopOption(troops[i]));
        }
        manager.AddNewMenu(menu);
    }

    // The culture's troops (EnlistmentBehavior.GetTroopsList), less those another mod's StartingTroopFilter refuses (public API); all of them when it refuses every one.
    private static List<CharacterObject> OfferedTroops(CultureObject culture)
    {
        List<CharacterObject> all = EnlistmentBehavior.GetTroopsList(culture);
        List<CharacterObject> allowed = [];
        for (int i = 0; i < all.Count; i++)
        {
            if (SaSApiHooks.IsStartingTroopAllowed(all[i]))
                allowed.Add(all[i]);
        }
        if (allowed.Count > 0)
            return allowed;
        if (all.Count > 0)
            SaSLogger.Warn($"StartingOptions: the public API's StartingTroopFilter refused every {culture.Name} troop; all are offered.");
        return all;
    }

    private NarrativeMenuOption TroopOption(CharacterObject troop)
    {
        NarrativeMenuOption option = new(TierOptionPrefix + troop.StringId, troop.Name, TroopDescription(troop),
            args => SetTroopArgs(args, troop), _ => IsSelectedKingdomTroop(troop), _ => OnTroopSelected(troop), _ => ApplyTroopChoice(troop));
        _troopOptions.Add(new KeyValuePair<CharacterObject, NarrativeMenuOption>(troop, option));
        return option;
    }

    private static TextObject TroopDescription(CharacterObject troop)
    {
        TextObject text = new(Texts.Ids.YourSkillsWillBeBoosted);
        text.SetTextVariable("ONEHANDED", troop.GetSkillValue(DefaultSkills.OneHanded));
        text.SetTextVariable("TWOHANDED", troop.GetSkillValue(DefaultSkills.TwoHanded));
        text.SetTextVariable("POLEARM", troop.GetSkillValue(DefaultSkills.Polearm));
        text.SetTextVariable("BOW", troop.GetSkillValue(DefaultSkills.Bow));
        text.SetTextVariable("CROSSBOW", troop.GetSkillValue(DefaultSkills.Crossbow));
        text.SetTextVariable("THROWING", troop.GetSkillValue(DefaultSkills.Throwing));
        text.SetTextVariable("RIDING", troop.GetSkillValue(DefaultSkills.Riding));
        text.SetTextVariable("ATHLETICS", troop.GetSkillValue(DefaultSkills.Athletics));
        text.SetTextVariable("TIER", troop.Tier);
        return text;
    }

    // Tier - 1 focus into the troop's mobility skill and best weapon skill; attribute Control (ranged) / Vigor at 0.
    private static void SetTroopArgs(NarrativeMenuOptionArgs args, CharacterObject troop)
    {
        args.SetAffectedSkills([MobilitySkill(troop), WeaponSkill(troop)]);
        args.SetFocusToSkills(troop.Tier - 1);
        args.SetLevelToSkills(0);
        args.SetLevelToAttribute(troop.IsRanged ? DefaultCharacterAttributes.Control : DefaultCharacterAttributes.Vigor, 0);
    }

    private bool IsSelectedKingdomTroop(CharacterObject troop) =>
        _selectedKingdom != null && troop.Culture == _selectedKingdom.Culture;

    private void OnTroopSelected(CharacterObject troop)
    {
        _previewTroop = troop;
        ShowTierCharacters();
    }

    // Menu entered: no troop of the chosen kingdom picked yet (first visit, or the kingdom changed since) → its lowest-tier troop is picked.
    private List<NarrativeMenuCharacterArgs> TierCharacterArgs(CultureObject culture, string occupationType, CharacterCreationManager manager)
    {
        if (manager.CurrentMenu is { StringId: TierMenuId } menu && !IsSelectedKingdomTroopPicked(manager, menu))
            PickWeakestTroop(manager);
        ShowTierCharacters();
        return [];
    }

    private bool IsSelectedKingdomTroopPicked(CharacterCreationManager manager, NarrativeMenu menu)
    {
        if (!manager.SelectedOptions.TryGetValue(menu, out NarrativeMenuOption picked))
            return false;
        for (int i = 0; i < _troopOptions.Count; i++)
        {
            if (_troopOptions[i].Value == picked)
                return IsSelectedKingdomTroop(_troopOptions[i].Key);
        }
        return false;
    }

    // Lowest tier of the chosen kingdom's troops; ties keep the first listed. The game's view marks the option picked when it lists them.
    private void PickWeakestTroop(CharacterCreationManager manager)
    {
        KeyValuePair<CharacterObject, NarrativeMenuOption>? weakest = null;
        for (int i = 0; i < _troopOptions.Count; i++)
        {
            CharacterObject troop = _troopOptions[i].Key;
            if (IsSelectedKingdomTroop(troop) && (weakest == null || troop.Tier < weakest.Value.Key.Tier))
                weakest = _troopOptions[i];
        }
        if (weakest != null)
            manager.OnNarrativeMenuOptionSelected(weakest.Value.Value);
    }

    // The player in the picked troop's battle set (the kit EnlistmentBehavior.KitTroop issues), battle ready; none picked for this kingdom: standing.
    private void ShowTierCharacters()
    {
        _tierCharacters.Clear();
        CharacterObject player = CharacterObject.PlayerCharacter;
        if (_previewTroop is { FirstBattleEquipment: { } kit } troop && IsSelectedKingdomTroop(troop))
        {
            NarrativeMenuCharacter character = ArmedCharacter(PlayerCharacterId, player.GetBodyProperties(null, -1), player.Race, player.IsFemale, kit, PlayerSpawnPoint);
            character.ChangeAge(player.Age);
            _tierCharacters.Add(character);
            return;
        }
        _tierCharacters.Add(StandingPlayer());
    }

    // Raises (never lowers) the hero's combat skills to the troop's and remembers it and its tier.
    private void ApplyTroopChoice(CharacterObject troop)
    {
        foreach (SkillObject skill in CombatSkills())
        {
            int value = troop.GetSkillValue(skill);
            if (Hero.MainHero.GetSkillValue(skill) < value)
                Hero.MainHero.HeroDeveloper.SetInitialSkillLevel(skill, value);
        }
        _startingTroop = troop;
        _startingTier = troop.Tier;
    }

    // ---------- shown characters ----------

    // The player in the character-creation default clothes, standing.
    private static NarrativeMenuCharacter StandingPlayer()
    {
        CharacterObject player = CharacterObject.PlayerCharacter;
        NarrativeMenuCharacter character = new(PlayerCharacterId, player.GetBodyProperties(null, -1), player.Race, player.IsFemale);
        character.ChangeAge(player.Age);
        character.SetAnimationId(player.IsFemale ? StandingFemaleAnimation : StandingMaleAnimation);
        character.SetSpawnPointEntityId(PlayerSpawnPoint);
        return character;
    }

    // Wears the set and holds its first melee weapon, plus its shield unless the weapon is two-handed.
    // No animation given: battle ready (with or without a shield).
    private static NarrativeMenuCharacter ArmedCharacter(string id, BodyProperties body, int race, bool isFemale, Equipment equipment, string spawnPoint, string? animation = null)
    {
        NarrativeMenuCharacter character = new(id, body, race, isFemale);
        SetEquipment(character, equipment);
        EquipmentIndex weapon = FirstWeaponSlot(equipment, IsMeleeWeapon);
        EquipmentIndex shield = weapon != EquipmentIndex.None && equipment[weapon].Item.ItemType == ItemObject.ItemTypeEnum.TwoHandedWeapon
            ? EquipmentIndex.None
            : FirstWeaponSlot(equipment, IsShield);
        character.EquipRightHandItemWithEquipmentIndex(weapon);
        character.EquipLeftHandItemWithEquipmentIndex(shield);
        character.SetAnimationId(animation ?? (shield != EquipmentIndex.None ? ShieldReadyAnimation : WeaponReadyAnimation));
        character.SetSpawnPointEntityId(spawnPoint);
        return character;
    }

    // The view draws MBEquipmentRoster.DefaultEquipment (its first equipment); a roster of its own holding a copy of the set.
    private static void SetEquipment(NarrativeMenuCharacter character, Equipment equipment)
    {
        if (RosterEquipments == null)
        {
            SaSLogger.Warn($"StartingOptions: MBEquipmentRoster.{RosterEquipmentsField} not found; character-creation preview keeps the default clothes.");
            return;
        }
        MBEquipmentRoster roster = new();
        RosterEquipments.SetValue(roster, new MBList<Equipment> { equipment.Clone(false) });
        character.SetEquipment(roster);
    }

    private static EquipmentIndex FirstWeaponSlot(Equipment equipment, Func<ItemObject, bool> match)
    {
        for (EquipmentIndex slot = EquipmentIndex.WeaponItemBeginSlot; slot < EquipmentIndex.NumPrimaryWeaponSlots; slot++)
        {
            ItemObject? item = equipment[slot].Item;
            if (item != null && match(item))
                return slot;
        }
        return EquipmentIndex.None;
    }

    private static bool IsMeleeWeapon(ItemObject item) =>
        item.ItemType is ItemObject.ItemTypeEnum.OneHandedWeapon or ItemObject.ItemTypeEnum.TwoHandedWeapon or ItemObject.ItemTypeEnum.Polearm;

    private static bool IsShield(ItemObject item) => item.ItemType == ItemObject.ItemTypeEnum.Shield;

    // ---------- end of character creation ----------

    // The event fires once per start-up step, 0..9 (CampaignEvents.OnCharacterCreationIsOver; re-check the count on a new game version).
    // The last step keeps this after every vanilla handler (vanilla's advanced start runs at step 8).
    private const int CharacterCreationLastStep = 9;

    private void OnCharacterCreationIsOver(int step)
    {
        if (step == CharacterCreationLastStep)
            ApplyStartingChoice();
    }

    private void ApplyStartingChoice()
    {
        if (_selectedKingdom is { AliveLords: { } lords } kingdom)
        {
            // The band whose rank (EnlistmentBehavior.KingdomBandRank) is the troop's tier: tier 1 none, 2 Known, 3 Trusted, 4 Valued, 5 and above Favoured.
            int band = Math.Max(0, Math.Min(_startingTier - 1, (int)EnlistmentBehavior.ReputationBand.Favoured));
            EnlistmentBehavior.SetKingdomReputation(kingdom, EnlistmentBehavior.BandFloor((EnlistmentBehavior.ReputationBand)band));
            foreach (Hero lord in lords)
                lord.SetHasMet();
        }
        Clan.PlayerClan.AddRenown(Math.Max(0, _startingTier - SubModule.Balance.StartRenownAboveTier) * SubModule.Balance.StartRenownPerTier, true);
        SaSApiHooks.RaiseStartingChoiceMade(_selectedKingdom, _startingTroop);
        // One-shot: a later new game in this session starts from a clean choice.
        _selectedKingdom = null;
        _startingTier = 1;
        _startingTroop = null;
        _previewTroop = null;
        _previewFaction = null;
        _kingdomCharacters.Clear();
        _tierCharacters.Clear();
        _kingdomOptions.Clear();
        _troopOptions.Clear();
    }

    // ---------- helpers ----------

    // The troop's trade, also read by EnlistmentBehavior.KitTroop: Riding if mounted, else Athletics; its best ranged skill if it is a ranged troop, else its best melee skill.
    internal static SkillObject MobilitySkill(CharacterObject troop) => troop.IsMounted ? DefaultSkills.Riding : DefaultSkills.Athletics;
    internal static SkillObject WeaponSkill(CharacterObject troop) => HighestSkill(troop, troop.IsRanged ? RangedSkills() : MeleeSkills());

    // Ties keep the earlier skill.
    private static SkillObject HighestSkill(CharacterObject troop, SkillObject[] skills)
    {
        SkillObject best = skills[0];
        for (int i = 1; i < skills.Length; i++)
        {
            if (troop.GetSkillValue(skills[i]) > troop.GetSkillValue(best))
                best = skills[i];
        }
        return best;
    }

    // Built per call: DefaultSkills are objects of the running game; a static cache would outlive the campaign.
    private static SkillObject[] MeleeSkills() => [DefaultSkills.OneHanded, DefaultSkills.TwoHanded, DefaultSkills.Polearm];
    private static SkillObject[] RangedSkills() => [DefaultSkills.Bow, DefaultSkills.Crossbow, DefaultSkills.Throwing];
    private static SkillObject[] CombatSkills() =>
        [DefaultSkills.OneHanded, DefaultSkills.TwoHanded, DefaultSkills.Polearm, DefaultSkills.Bow, DefaultSkills.Crossbow, DefaultSkills.Throwing, DefaultSkills.Riding, DefaultSkills.Athletics];
}
