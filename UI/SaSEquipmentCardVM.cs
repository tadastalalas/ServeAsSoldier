using System.Collections.Generic;
using Helpers;
using ServeAsSoldier.Core;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.ViewModelCollection;
using TaleWorlds.CampaignSystem.ViewModelCollection.Inventory;
using TaleWorlds.Core;
using TaleWorlds.Core.ImageIdentifiers;
using TaleWorlds.Core.ViewModelCollection.Generic;
using TaleWorlds.Core.ViewModelCollection.ImageIdentifiers;
using TaleWorlds.Core.ViewModelCollection.Information;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade;

namespace ServeAsSoldier.UI;

// SaS-FEATURE: Gear swap – one item card in the armoury selector (prefab SaSEquipmentCard.xml): image, stats, Select / Preview | gate: IsEnlisted
public class SaSEquipmentCardVM : ViewModel
{
    // Vanilla inventory-tooltip labels used more than once.
    private static readonly TextObject _typeLabel = Texts.CardType;
    private static readonly TextObject _speedLabel = Texts.CardSpeed;
    private static readonly TextObject _damageLabel = Texts.CardDamage;
    private static readonly TextObject _accuracyLabel = Texts.CardAccuracy;
    private static readonly TextObject _stackLabel = Texts.CardStackAmount;
    // SaS texts.
    private static readonly TextObject _cultureLabel = Texts.CardCulture;
    private static readonly TextObject _noCultureText = Texts.CardNoCulture;
    private static readonly TextObject _selectText = Texts.CardSelect;
    private static readonly TextObject _previewText = Texts.CardPreview;

    private readonly ItemObject _item;
    private readonly SaSEquipmentSelectorVM _container;
    private readonly EquipmentIndex _slot;
    // ItemProperties index of the "Requires" line, -1 if none.
    private int _requirementIndex = -1;

    private string _itemName;
    private ImageIdentifierVM _image;
    private MBBindingList<ItemFlagVM> _itemFlagList = [];
    private MBBindingList<ItemMenuTooltipPropertyVM> _itemProperties = [];
    private bool _canSelect = true;

    // equipmentType: slot key of the weaponsmith option that opened the selector (see ToEquipmentSlot).
    public SaSEquipmentCardVM(ItemObject item, SaSEquipmentSelectorVM container, string equipmentType)
    {
        _item = item;
        _container = container;
        _slot = ToEquipmentSlot(equipmentType);
        _itemName = item.Name.ToString();
        _image = new ItemImageIdentifierVM(item);
        WeaponComponentData? weapon = item.WeaponComponent?.Item?.GetWeaponWithUsageIndex(0);
        AddFlags(item, weapon);
        AddProperties(item, new EquipmentElement(item, null, null, false), weapon);
    }

    // ---------- bound by name in SaSEquipmentCard.xml — do not rename ----------

    [DataSourceProperty]
    public string ItemName
    {
        get => _itemName;
        set
        {
            if (value == _itemName) return;
            _itemName = value;
            OnPropertyChangedWithValue(value, nameof(ItemName));
        }
    }

    [DataSourceProperty]
    public ImageIdentifierVM Image
    {
        get => _image;
        set
        {
            if (value == _image) return;
            _image = value;
            OnPropertyChangedWithValue(value, nameof(Image));
        }
    }

    [DataSourceProperty]
    public MBBindingList<ItemFlagVM> ItemFlagList
    {
        get => _itemFlagList;
        set
        {
            if (value == _itemFlagList) return;
            _itemFlagList = value;
            OnPropertyChangedWithValue(value, nameof(ItemFlagList));
        }
    }

    [DataSourceProperty]
    public MBBindingList<ItemMenuTooltipPropertyVM> ItemProperties
    {
        get => _itemProperties;
        set
        {
            if (value == _itemProperties) return;
            _itemProperties = value;
            OnPropertyChangedWithValue(value, nameof(ItemProperties));
        }
    }
    
    [DataSourceProperty]
    public string SelectText => _selectText.ToString();

    [DataSourceProperty]
    public string PreviewText => _previewText.ToString();
    
    [DataSourceProperty]
    public bool CanSelect
    {
        get => _canSelect;
        set
        {
            if (value == _canSelect) return;
            _canSelect = value;
            OnPropertyChangedWithValue(value, nameof(CanSelect));
        }
    }

    // Select: every selected character wears the item as a state-issue copy; the window stays open.
    public void Apply()
    {
        IReadOnlyList<CharacterObject> targets = _container.SelectedCharacters;
        for (int i = 0; i < targets.Count; i++)
            EnlistmentBehavior.HandOutToCharacter(targets[i], _item, _slot);
        _container.RefreshPreview();
    }

    // Preview: the item on the tableau only.
    public void Preview() => _container.UnitCharacter.SetEquipment(_slot, new EquipmentElement(_item, null, null, false));
    
    // Select is off when every selected character already wears this item in the slot.
    internal void RefreshCanSelect()
    {
        if (_slot == EquipmentIndex.None)
        {
            CanSelect = false;
            return;
        }
        IReadOnlyList<CharacterObject> targets = _container.SelectedCharacters;
        bool allWear = true;
        for (int i = 0; i < targets.Count && allWear; i++)
            allWear = targets[i].Equipment[_slot].Item == _item;
        CanSelect = !allWear;
    }

    public override void OnFinalize()
    {
        base.OnFinalize();
        _image?.OnFinalize();
    }

    // ---------- flags (icons above the stats) ----------

    private void AddFlags(ItemObject item, WeaponComponentData? weapon)
    {
        if (weapon != null)
        {
            foreach ((string icon, TextObject text) in CampaignUIHelper.GetFlagDetailsForWeapon(weapon, UsageSetFlags(weapon), null))
                ItemFlagList.Add(new ItemFlagVM(icon, text));
        }
        if (item.IsUniqueItem)
            AddFlag("GeneralFlagIcons\\unique", "str_inventory_flag_unique");
        if (item.IsCivilian)
            AddFlag("GeneralFlagIcons\\civillian", "str_inventory_flag_civillian");
        if (item.ItemFlags.HasAnyFlag(ItemFlags.NotUsableByFemale))
            AddFlag("GeneralFlagIcons\\male_only", "str_inventory_flag_male_only");
        if (item.ItemFlags.HasAnyFlag(ItemFlags.NotUsableByMale))
            AddFlag("GeneralFlagIcons\\female_only", "str_inventory_flag_female_only");
        if (item.HorseComponent is { IsLiveStock: false })
        {
            if (item.ItemCategory == DefaultItemCategories.PackAnimal)
                AddFlag("MountFlagIcons\\weight_carrying_mount", "str_inventory_flag_carrying_mount");
            else
                AddFlag("MountFlagIcons\\speed_mount", "str_inventory_flag_speed_mount");
        }
    }

    private void AddFlag(string icon, string textId) => ItemFlagList.Add(new ItemFlagVM(icon, GameTexts.FindText(textId)));

    private static ItemObject.ItemUsageSetFlags UsageSetFlags(WeaponComponentData weapon) =>
        string.IsNullOrEmpty(weapon.ItemUsage) ? default : MBItem.GetItemUsageSetFlags(weapon.ItemUsage);

    // ---------- stat lines (display order) ----------

    private void AddProperties(ItemObject item, EquipmentElement element, WeaponComponentData? weapon)
    {
        AddColoredProperty("", item.Value + EnlistmentBehavior.CoinIcon, UIColors.Gold, 1, TooltipProperty.TooltipPropertyFlags.Cost);
        if (item.Culture is { Name: { } cultureName } culture)
            AddColoredProperty(_cultureLabel.ToString(), cultureName.ToString(), Color.FromUint(culture.Color));
        else
            AddColoredProperty(_cultureLabel.ToString(), _noCultureText.ToString(), UIColors.Gold);
        if (item.RelevantSkill != null && item.Difficulty > 0)
            AddSkillRequirement();
        if (item.HorseComponent != null)
            AddMountProperties(item, element);
        if (weapon != null)
            AddWeaponProperties(item, element, weapon);
        if (item.ArmorComponent != null)
            AddArmorProperties(item, element);
    }

    // "Requires: <skill> <difficulty>", green when the previewed character meets it.
    private void AddSkillRequirement()
    {
        _requirementIndex = ItemProperties.Count;
        ItemProperties.Add(CreateSkillRequirement());
    }

    // After Switch (SaSEquipmentSelectorVM.SelectCharacters): re-coloured for the new preview character.
    internal void RefreshSkillRequirement()
    {
        if (_requirementIndex < 0)
            return;
        ItemProperties.RemoveAt(_requirementIndex);
        ItemProperties.Insert(_requirementIndex, CreateSkillRequirement());
    }

    private ItemMenuTooltipPropertyVM CreateSkillRequirement()
    {
        bool met = _container.PreviewCharacter.GetSkillValue(_item.RelevantSkill) >= _item.Difficulty;
        return new ItemMenuTooltipPropertyVM(Texts.CardRequires.ToString(), $"{_item.RelevantSkill.Name} {_item.Difficulty}", 0, met ? UIColors.PositiveIndicator : UIColors.NegativeIndicator, false, null, TooltipProperty.TooltipPropertyFlags.None);
    }

    private void AddMountProperties(ItemObject item, EquipmentElement element)
    {
        AddTypeProperty(item);
        // {=mountTier} / {=weaponTier} / {=armorTier}: std_TaleWorlds_CampaignSystem_ViewModelCollection.xml (Sandbox).
        AddIntProperty(Texts.CardMountTier, (int)item.Tier + 1);
        AddIntProperty(Texts.CardChargeDamage, element.GetModifiedMountCharge(in EquipmentElement.Invalid));
        AddIntProperty(_speedLabel, element.GetModifiedMountSpeed(in EquipmentElement.Invalid));
        AddIntProperty(Texts.CardManeuver, element.GetModifiedMountManeuver(in EquipmentElement.Invalid));
        AddIntProperty(GameTexts.FindText("str_hit_points"), element.GetModifiedMountHitPoints());
        if (item.HasHorseComponent && item.HorseComponent.IsMount)
            AddProperty(Texts.CardMountType, item.ItemCategory.GetName().ToString());
    }

    private void AddWeaponProperties(ItemObject item, EquipmentElement element, WeaponComponentData weapon)
    {
        AddProperty(Texts.CardClass, GameTexts.FindText("str_inventory_weapon", weapon.WeaponClass.ToString()).ToString());
        if (item.BannerComponent == null)
            AddIntProperty(Texts.CardWeaponTier, (int)item.Tier + 1);
        ItemObject.ItemTypeEnum type = WeaponComponentData.GetItemTypeFromWeaponClass(weapon.WeaponClass);
        if (type is ItemObject.ItemTypeEnum.OneHandedWeapon or ItemObject.ItemTypeEnum.TwoHandedWeapon or ItemObject.ItemTypeEnum.Polearm)
        {
            if (weapon.SwingDamageType != DamageTypes.Invalid)
            {
                AddIntProperty(Texts.CardSwingSpeed, element.GetModifiedSwingSpeedForUsage(0));
                AddProperty(GameTexts.FindText("str_swing_damage"), ItemHelper.GetSwingDamageText(weapon, element.ItemModifier).ToString());
            }
            if (weapon.ThrustDamageType != DamageTypes.Invalid)
            {
                AddIntProperty(GameTexts.FindText("str_thrust_speed"), element.GetModifiedThrustSpeedForUsage(0));
                AddProperty(GameTexts.FindText("str_thrust_damage"), ItemHelper.GetThrustDamageText(weapon, element.ItemModifier).ToString());
            }
            AddIntProperty(Texts.CardLength, weapon.WeaponLength);
            AddIntProperty(Texts.CardHandling, element.GetModifiedHandlingForUsage(0));
        }
        if (type == ItemObject.ItemTypeEnum.Thrown)
        {
            AddIntProperty(Texts.CardWeaponLength, weapon.WeaponLength);
            AddProperty(_damageLabel, ItemHelper.GetMissileDamageText(weapon, element.ItemModifier).ToString());
            AddIntProperty(GameTexts.FindText("str_missile_speed"), element.GetModifiedMissileSpeedForUsage(0));
            AddIntProperty(_accuracyLabel, weapon.Accuracy);
            AddIntProperty(_stackLabel, (int)element.GetModifiedStackCountForUsage(0));
        }
        if (type == ItemObject.ItemTypeEnum.Shield)
        {
            AddIntProperty(_speedLabel, element.GetModifiedSwingSpeedForUsage(0));
            AddIntProperty(GameTexts.FindText("str_hit_points"), (int)element.GetModifiedMaximumHitPointsForUsage(0));
        }
        if (type is ItemObject.ItemTypeEnum.Bow or ItemObject.ItemTypeEnum.Crossbow)
        {
            AddIntProperty(_speedLabel, element.GetModifiedSwingSpeedForUsage(0));
            AddProperty(_damageLabel, ItemHelper.GetThrustDamageText(weapon, element.ItemModifier).ToString());
            AddIntProperty(_accuracyLabel, weapon.Accuracy);
            AddIntProperty(GameTexts.FindText("str_missile_speed"), element.GetModifiedMissileSpeedForUsage(0));
            if (type == ItemObject.ItemTypeEnum.Crossbow)
                AddIntProperty(Texts.CardAmmoLimit, (int)weapon.MaxDataValue);
        }
        if (weapon.IsAmmo)
        {
            if (type is not (ItemObject.ItemTypeEnum.Arrows or ItemObject.ItemTypeEnum.Bolts))
                AddIntProperty(_accuracyLabel, weapon.Accuracy);
            AddProperty(_damageLabel, ItemHelper.GetThrustDamageText(weapon, element.ItemModifier).ToString());
            AddIntProperty(_stackLabel, (int)element.GetModifiedStackCountForUsage(0));
        }
    }

    private void AddArmorProperties(ItemObject item, EquipmentElement element)
    {
        AddIntProperty(Texts.CardArmorTier, (int)item.Tier + 1);
        AddTypeProperty(item);
        int head = element.GetModifiedHeadArmor();
        if (head != 0)
            AddProperty(GameTexts.FindText("str_head_armor"), head.ToString());
        if (item.ArmorComponent.BodyArmor != 0)
        {
            if (item.Type == ItemObject.ItemTypeEnum.HorseHarness)
                AddProperty(Texts.CardHorseArmor, element.GetModifiedMountBodyArmor().ToString());
            else
                AddProperty(GameTexts.FindText("str_body_armor"), element.GetModifiedBodyArmor().ToString());
        }
        int leg = element.GetModifiedLegArmor();
        if (leg != 0)
            AddProperty(GameTexts.FindText("str_leg_armor"), leg.ToString());
        int arm = element.GetModifiedArmArmor();
        if (arm != 0)
            AddProperty(Texts.CardArmArmor, arm.ToString());
    }

    // str_inventory_type_<ItemTypeEnum>: Native module_strings.xml.
    private void AddTypeProperty(ItemObject item) =>
        AddProperty(_typeLabel, GameTexts.FindText("str_inventory_type_" + (int)item.Type).ToString());

    private void AddIntProperty(TextObject label, int value) => AddColoredProperty(label.ToString(), value.ToString(), Colors.White);

    private void AddProperty(TextObject label, string value) =>
        ItemProperties.Add(new ItemMenuTooltipPropertyVM(label.ToString(), value, 0, false, null));

    // Black = uncoloured line.
    private void AddColoredProperty(string label, string value, Color color, int textHeight = 0, TooltipProperty.TooltipPropertyFlags flags = TooltipProperty.TooltipPropertyFlags.None)
    {
        if (color == Colors.Black)
            ItemProperties.Add(new ItemMenuTooltipPropertyVM(label, value, textHeight, false, null));
        else
            ItemProperties.Add(new ItemMenuTooltipPropertyVM(label, value, textHeight, color, false, null, flags));
    }

    // Keys passed by the weaponsmith options (EnlistmentBehavior.Gear.cs).
    private static EquipmentIndex ToEquipmentSlot(string equipmentType) => equipmentType switch
    {
        "Wep0" => EquipmentIndex.WeaponItemBeginSlot,
        "Wep1" => EquipmentIndex.Weapon1,
        "Wep2" => EquipmentIndex.Weapon2,
        "Wep3" => EquipmentIndex.Weapon3,
        "Head" => EquipmentIndex.Head,
        "Cape" => EquipmentIndex.Cape,
        "Body" => EquipmentIndex.Body,
        "Gloves" => EquipmentIndex.Gloves,
        "Leg" => EquipmentIndex.Leg,
        "Horse" => EquipmentIndex.Horse,
        "Harness" => EquipmentIndex.HorseHarness,
        _ => EquipmentIndex.None,
    };
}