using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using ServeAsSoldier.Core;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.Core;
using TaleWorlds.Core.ImageIdentifiers;
using TaleWorlds.Core.ViewModelCollection;
using TaleWorlds.Core.ViewModelCollection.Generic;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace ServeAsSoldier.UI;

// SaS-FEATURE: Gear swap – armoury item selector window (prefab SaSEquipmentSelection.xml): card grid, character preview, Switch / Copy | gate: IsEnlisted
public class SaSEquipmentSelectorVM : ViewModel
{
    // Preview icons: armour column (head → legs), weapon column (slots 0–3).
    private static readonly EquipmentIndex[] _armorIconSlots = [EquipmentIndex.Head, EquipmentIndex.Cape, EquipmentIndex.Body, EquipmentIndex.Gloves, EquipmentIndex.Leg];
    private static readonly EquipmentIndex[] _weaponIconSlots = [EquipmentIndex.WeaponItemBeginSlot, EquipmentIndex.Weapon1, EquipmentIndex.Weapon2, EquipmentIndex.Weapon3];
    // Copied by Copy Equipment and listed in its hint: every battle slot except the banner.
    private static readonly EquipmentIndex[] _copySlots =
    [
        EquipmentIndex.WeaponItemBeginSlot, EquipmentIndex.Weapon1, EquipmentIndex.Weapon2, EquipmentIndex.Weapon3,
        EquipmentIndex.Head, EquipmentIndex.Cape, EquipmentIndex.Body, EquipmentIndex.Gloves, EquipmentIndex.Leg,
        EquipmentIndex.Horse, EquipmentIndex.HorseHarness
    ];
    private static readonly TextObject _titleText = Texts.SelectEquipment;
    private static readonly TextObject _switchText = Texts.SwitchCharacter;
    private static readonly TextObject _copyText = Texts.CopyEquipment;

    private MBBindingList<SaSEquipmentCardVM> _cards = [];
    private MBBindingList<CharacterEquipmentItemVM> _armorsList = [];
    private MBBindingList<CharacterEquipmentItemVM> _weaponsList = [];
    private CharacterViewModel _unitCharacter;
    private string _name = "";
    private readonly List<CharacterObject> _selectedCharacters;

    // selectedCharacters: the weaponsmith talk's selection, shared and changed in place by Switch so the next window opens with it.
    public SaSEquipmentSelectorVM(List<ItemObject> items, string equipmentType, List<CharacterObject> selectedCharacters)
    {
        _selectedCharacters = selectedCharacters;
        if (_selectedCharacters.Count == 0)
            _selectedCharacters.Add(CharacterObject.PlayerCharacter);
        // Sorting courtesy of TadasTheLithuanian (tadastalalas) from the SaS channel: highest tier first, then most valuable; ties keep the armoury order.
        foreach (ItemObject item in items.OrderByDescending(i => i.Tier).ThenByDescending(i => i.Value))
            _cards.Add(new SaSEquipmentCardVM(item, this, equipmentType));
        RefreshPreview();
    }

    // ---------- bound by name in SaSEquipmentSelection.xml — do not rename ----------

    [DataSourceProperty]
    public MBBindingList<SaSEquipmentCardVM> Cards
    {
        get => _cards;
        set
        {
            if (value == _cards) return;
            _cards = value;
            OnPropertyChangedWithValue(value, nameof(Cards));
        }
    }

    [DataSourceProperty]
    public string Name
    {
        get => _name;
        set
        {
            if (value == _name) return;
            _name = value;
            OnPropertyChangedWithValue(value, nameof(Name));
        }
    }

    [DataSourceProperty]
    public CharacterViewModel UnitCharacter
    {
        get => _unitCharacter;
        set
        {
            if (value == _unitCharacter) return;
            _unitCharacter = value;
            OnPropertyChangedWithValue(value, nameof(UnitCharacter));
        }
    }

    [DataSourceProperty]
    public MBBindingList<CharacterEquipmentItemVM> ArmorsList
    {
        get => _armorsList;
        set
        {
            if (value == _armorsList) return;
            _armorsList = value;
            OnPropertyChangedWithValue(value, nameof(ArmorsList));
        }
    }

    [DataSourceProperty]
    public MBBindingList<CharacterEquipmentItemVM> WeaponsList
    {
        get => _weaponsList;
        set
        {
            if (value == _weaponsList) return;
            _weaponsList = value;
            OnPropertyChangedWithValue(value, nameof(WeaponsList));
        }
    }
    
    [DataSourceProperty]
    public string TitleText => _titleText.ToString();

    [DataSourceProperty]
    public string SwitchText => _switchText.ToString();

    [DataSourceProperty]
    public string CopyText => _copyText.ToString();

    // Every hero in the player's party (the player and companions, allowed from Balance.CompanionMinTier).
    public void Switch()
    {
        List<InquiryElement> targets = [];
        List<TroopRosterElement> roster = MobileParty.MainParty.MemberRoster.GetTroopRoster();
        for (int i = 0; i < roster.Count; i++)
        {
            if (roster[i].Character.HeroObject is { } hero)
                targets.Add(HeroElement(hero));
        }
        ShowCharacterInquiry(Texts.SelectCharacterSToEquip.ToString(), targets, MobileParty.MainParty.MemberRoster.TotalHeroes, OnSwitchTargetsPicked);
    }

    // Source kit: a hero of the player's clan in the party (except the previewed one) or a culture troop up to the player's tier (any at MaxTier).
    public void Copy()
    {
        if (EnlistRules.Lord is not { } lord)
            return;
        CharacterObject preview = PreviewCharacter;
        List<InquiryElement> sources = [];
        List<TroopRosterElement> roster = MobileParty.MainParty.MemberRoster.GetTroopRoster();
        for (int i = 0; i < roster.Count; i++)
        {
            CharacterObject character = roster[i].Character;
            if (character.HeroObject?.Clan == Clan.PlayerClan && character != preview)
                sources.Add(KitElement(character));
        }
        bool maxTier = EnlistRules.IsMaxTier;
        foreach (CharacterObject troop in EnlistmentBehavior.GetTroopsList(lord.Culture))
        {
            if (maxTier || troop.Tier <= EnlistmentState.Tier)
                sources.Add(KitElement(troop));
        }
        TextObject title = new(Texts.Ids.GiveTheSameGearAs);
        title.SetTextVariable("NAME", preview.Name);
        ShowCharacterInquiry(title.ToString(), sources, 1, OnCopySourcePicked);
    }

    public void Close() => EquipmentSelectorLayer.DeleteVMLayer();

    // ---------- used by SaSEquipmentCardVM ----------

    // Characters a picked card or copied kit is given to; the first one drives the preview and the cards' skill check.
    internal IReadOnlyList<CharacterObject> SelectedCharacters => _selectedCharacters;
    internal CharacterObject PreviewCharacter => _selectedCharacters[0];

    // Re-syncs the preview column with the live equipment of the first selected character (after Select / Copy / Switch).
    internal void RefreshPreview()
    {
        SetCharacter(PreviewCharacter);
        for (int i = 0; i < _cards.Count; i++)
            _cards[i].RefreshCanSelect();
    }

    public override void OnFinalize()
    {
        base.OnFinalize();
        _unitCharacter?.OnFinalize();
        for (int i = 0; i < _cards.Count; i++)
            _cards[i].OnFinalize();
    }

    // ---------- inquiries (Switch / Copy) ----------

    private static void ShowCharacterInquiry(string title, List<InquiryElement> elements, int maxSelectable, Action<List<InquiryElement>> onContinue) =>
        MBInformationManager.ShowMultiSelectionInquiry(new MultiSelectionInquiryData(title, "", elements, true, 1, maxSelectable, Texts.SelectorContinue.ToString(), null, onContinue, null, "", false), false, false);

    // Picks are applied on the next tick, after the inquiry has closed.
    private void OnSwitchTargetsPicked(List<InquiryElement> picked)
    {
        if (picked is not { Count: > 0 })
            return;
        InformationManager.HideInquiry();
        List<CharacterObject> targets = new(picked.Count);
        for (int i = 0; i < picked.Count; i++)
            targets.Add((CharacterObject)picked[i].Identifier);
        SubModule.ExecuteActionOnNextTick(() => SelectCharacters(targets));
    }

    private void OnCopySourcePicked(List<InquiryElement> picked)
    {
        if (picked is not { Count: > 0 })
            return;
        InformationManager.HideInquiry();
        CharacterObject source = (CharacterObject)picked[0].Identifier;
        SubModule.ExecuteActionOnNextTick(() => CopyGear(source));
    }

    private void SelectCharacters(List<CharacterObject> characters)
    {
        _selectedCharacters.Clear();
        _selectedCharacters.AddRange(characters);
        RefreshPreview();
        for (int i = 0; i < _cards.Count; i++)
            _cards[i].RefreshSkillRequirement();
    }

    private static InquiryElement HeroElement(Hero hero) =>
        new(hero.CharacterObject, hero.EncyclopediaLinkWithName.ToString(), Portrait(hero.CharacterObject), true, null);

    private static InquiryElement KitElement(CharacterObject character)
    {
        TextObject name = new(Texts.Ids.CharacterGear);
        name.SetTextVariable("NAME", character.Name);
        return new InquiryElement(character, name.ToString(), Portrait(character), true, EquipmentHint(character.FirstBattleEquipment));
    }

    private static CharacterImageIdentifier Portrait(CharacterObject character) => new(CharacterCode.CreateFrom(character));

    // One item name per line.
    private static string EquipmentHint(Equipment? kit)
    {
        if (kit == null)
            return "";
        StringBuilder hint = new();
        for (int i = 0; i < _copySlots.Length; i++)
        {
            if (kit[_copySlots[i]].Item?.Name is { } name)
                hint.Append(name.ToString()).Append('\n');
        }
        return hint.ToString();
    }

    // ---------- copy ----------

    // Gives every selected character the source's battle kit slot by slot; items outside the armoury for the player's tier are refused.
    private void CopyGear(CharacterObject source)
    {
        Equipment kit = source.FirstBattleEquipment;
        List<ItemObject> stock = EnlistmentBehavior.GetAvailableGear(_copySlots);
        for (int c = 0; c < _selectedCharacters.Count; c++)
        {
            for (int s = 0; s < _copySlots.Length; s++)
                CopySlot(kit[_copySlots[s]].Item, _selectedCharacters[c], _copySlots[s], stock);
        }
        // Stay open: refresh tableau + equipment icons with the copied kit so the slot item can still be picked.
        RefreshPreview();
    }

    // Empty source slots leave the target's slot as is; items outside the armoury for the player's tier are refused.
    private static void CopySlot(ItemObject? item, CharacterObject target, EquipmentIndex slot, List<ItemObject> stock)
    {
        if (item == null)
            return;
        if (stock.Contains(item))
            EnlistmentBehavior.HandOutToCharacter(target, item, slot);
        else
        {
            TextObject message = new(Texts.Ids.IsNotAvailableInThe);
            message.SetTextVariable("ITEM", item.Name);
            InformationManager.DisplayMessage(new InformationMessage(message.ToString()));
        }
    }

    // ---------- preview ----------

    // Rebinds the preview column (tableau, name, equipment-type icons) to the character whose gear is being changed.
    private void SetCharacter(CharacterObject character)
    {
        UnitCharacter?.OnFinalize();
        UnitCharacter = new CharacterViewModel(CharacterViewModel.StanceTypes.None);
        UnitCharacter.FillFrom(character, -1);
        Name = character.Name.ToString();
        Equipment equipment = character.Equipment;
        FillSlotIcons(ArmorsList, equipment, _armorIconSlots);
        FillSlotIcons(WeaponsList, equipment, _weaponIconSlots);
    }

    private static void FillSlotIcons(MBBindingList<CharacterEquipmentItemVM> icons, Equipment equipment, EquipmentIndex[] slots)
    {
        icons.Clear();
        for (int i = 0; i < slots.Length; i++)
            icons.Add(new CharacterEquipmentItemVM(equipment[slots[i]].Item));
    }
}