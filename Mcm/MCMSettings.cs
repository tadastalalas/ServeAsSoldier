using MCM.Abstractions.Attributes;
using MCM.Abstractions.Attributes.v2;
using MCM.Abstractions.Base.Global;
using ServeAsSoldier.Core;
using ServeAsSoldier.Data;

namespace ServeAsSoldier.Mcm;

// Compiled into ServeAsSoldier.MCM.dll (Mcm.targets), which is loaded only when MCM is active. MCM types belong only in this folder.
internal class MCMSettings : AttributeGlobalSettings<MCMSettings>
{
    private const string SaveFormat = "json2";

    // Never change the Id after the release: it resets every player's saved settings.
    public override string Id => ModInfo.ModuleId;

    public override string DisplayName => Texts.ModName.ToString();

    public override string FolderName => ModInfo.ModuleId;

    public override string FormatType => SaveFormat;

    [SettingPropertyBool(Texts.Ids.AllegianceAndExperienceScreensEnabledSetting, Order = 0, RequireRestart = false, HintText = Texts.Ids.AllegianceAndExperienceScreensEnabledHint)]
    [SettingPropertyGroup(Texts.Ids.GroupNewGame, GroupOrder = 0)]
    public bool AllegianceAndExperienceScreensEnabled { get; set; } = ModConfiguration.AllegianceAndExperienceScreensEnabledDefault;

    [SettingPropertyInteger(Texts.Ids.DailyXPSetting, ModConfiguration.DailyXPMin, ModConfiguration.DailyXPMax, Order = 0, RequireRestart = false, HintText = Texts.Ids.DailyXPHint)]
    [SettingPropertyGroup(Texts.Ids.GroupRanks, GroupOrder = 1)]
    public int DailyXP { get; set; } = ModConfiguration.DailyXPDefault;

    [SettingPropertyInteger(Texts.Ids.Level1XPSetting, ModConfiguration.Level1XPMin, ModConfiguration.Level1XPMax, Order = 1, RequireRestart = false, HintText = Texts.Ids.Level1XPHint)]
    [SettingPropertyGroup(Texts.Ids.GroupRanks, GroupOrder = 1)]
    public int Level1XP { get; set; } = ModConfiguration.Level1XPDefault;

    [SettingPropertyInteger(Texts.Ids.Level2XPSetting, ModConfiguration.Level2XPMin, ModConfiguration.Level2XPMax, Order = 2, RequireRestart = false, HintText = Texts.Ids.Level2XPHint)]
    [SettingPropertyGroup(Texts.Ids.GroupRanks, GroupOrder = 1)]
    public int Level2XP { get; set; } = ModConfiguration.Level2XPDefault;

    [SettingPropertyInteger(Texts.Ids.Level3XPSetting, ModConfiguration.Level3XPMin, ModConfiguration.Level3XPMax, Order = 3, RequireRestart = false, HintText = Texts.Ids.Level3XPHint)]
    [SettingPropertyGroup(Texts.Ids.GroupRanks, GroupOrder = 1)]
    public int Level3XP { get; set; } = ModConfiguration.Level3XPDefault;

    [SettingPropertyInteger(Texts.Ids.Level4XPSetting, ModConfiguration.Level4XPMin, ModConfiguration.Level4XPMax, Order = 4, RequireRestart = false, HintText = Texts.Ids.Level4XPHint)]
    [SettingPropertyGroup(Texts.Ids.GroupRanks, GroupOrder = 1)]
    public int Level4XP { get; set; } = ModConfiguration.Level4XPDefault;

    [SettingPropertyInteger(Texts.Ids.Level5XPSetting, ModConfiguration.Level5XPMin, ModConfiguration.Level5XPMax, Order = 5, RequireRestart = false, HintText = Texts.Ids.Level5XPHint)]
    [SettingPropertyGroup(Texts.Ids.GroupRanks, GroupOrder = 1)]
    public int Level5XP { get; set; } = ModConfiguration.Level5XPDefault;

    [SettingPropertyInteger(Texts.Ids.Level6XPSetting, ModConfiguration.Level6XPMin, ModConfiguration.Level6XPMax, Order = 6, RequireRestart = false, HintText = Texts.Ids.Level6XPHint)]
    [SettingPropertyGroup(Texts.Ids.GroupRanks, GroupOrder = 1)]
    public int Level6XP { get; set; } = ModConfiguration.Level6XPDefault;

    [SettingPropertyBool(Texts.Ids.VassalageOfferEnabledSetting, Order = 7, RequireRestart = false, HintText = Texts.Ids.VassalageOfferEnabledHint)]
    [SettingPropertyGroup(Texts.Ids.GroupRanks, GroupOrder = 1)]
    public bool VassalageOfferEnabled { get; set; } = ModConfiguration.VassalageOfferEnabledDefault;

    [SettingPropertyBool(Texts.Ids.BanditAmbushEnabledSetting, Order = 0, RequireRestart = false, HintText = Texts.Ids.BanditAmbushEnabledHint)]
    [SettingPropertyGroup(Texts.Ids.GroupRandomEvents, GroupOrder = 2)]
    public bool BanditAmbushEnabled { get; set; } = ModConfiguration.BanditAmbushEnabledDefault;

    [SettingPropertyInteger(Texts.Ids.BanditAmbushChanceSetting, ModConfiguration.BanditAmbushChanceMin, ModConfiguration.BanditAmbushChanceMax, Order = 1, RequireRestart = false, HintText = Texts.Ids.BanditAmbushChanceHint)]
    [SettingPropertyGroup(Texts.Ids.GroupRandomEvents, GroupOrder = 2)]
    public int BanditAmbushChance { get; set; } = ModConfiguration.BanditAmbushChanceDefault;

    [SettingPropertyBool(Texts.Ids.RivalGangEnabledSetting, Order = 2, RequireRestart = false, HintText = Texts.Ids.RivalGangEnabledHint)]
    [SettingPropertyGroup(Texts.Ids.GroupRandomEvents, GroupOrder = 2)]
    public bool RivalGangEnabled { get; set; } = ModConfiguration.RivalGangEnabledDefault;

    [SettingPropertyInteger(Texts.Ids.RivalGangChanceSetting, ModConfiguration.RivalGangChanceMin, ModConfiguration.RivalGangChanceMax, Order = 3, RequireRestart = false, HintText = Texts.Ids.RivalGangChanceHint)]
    [SettingPropertyGroup(Texts.Ids.GroupRandomEvents, GroupOrder = 2)]
    public int RivalGangChance { get; set; } = ModConfiguration.RivalGangChanceDefault;

    [SettingPropertyBool(Texts.Ids.TownRobberEnabledSetting, Order = 4, RequireRestart = false, HintText = Texts.Ids.TownRobberEnabledHint)]
    [SettingPropertyGroup(Texts.Ids.GroupRandomEvents, GroupOrder = 2)]
    public bool TownRobberEnabled { get; set; } = ModConfiguration.TownRobberEnabledDefault;

    [SettingPropertyInteger(Texts.Ids.TownRobberChanceSetting, ModConfiguration.TownRobberChanceMin, ModConfiguration.TownRobberChanceMax, Order = 5, RequireRestart = false, HintText = Texts.Ids.TownRobberChanceHint)]
    [SettingPropertyGroup(Texts.Ids.GroupRandomEvents, GroupOrder = 2)]
    public int TownRobberChance { get; set; } = ModConfiguration.TownRobberChanceDefault;

    [SettingPropertyBool(Texts.Ids.ExtortionByDesertersEnabledSetting, Order = 6, RequireRestart = false, HintText = Texts.Ids.ExtortionByDesertersEnabledHint)]
    [SettingPropertyGroup(Texts.Ids.GroupRandomEvents, GroupOrder = 2)]
    public bool ExtortionByDesertersEnabled { get; set; } = ModConfiguration.ExtortionByDesertersEnabledDefault;

    [SettingPropertyInteger(Texts.Ids.ExtortionByDesertersChanceSetting, ModConfiguration.ExtortionByDesertersChanceMin, ModConfiguration.ExtortionByDesertersChanceMax, Order = 7, RequireRestart = false, HintText = Texts.Ids.ExtortionByDesertersChanceHint)]
    [SettingPropertyGroup(Texts.Ids.GroupRandomEvents, GroupOrder = 2)]
    public int ExtortionByDesertersChance { get; set; } = ModConfiguration.ExtortionByDesertersChanceDefault;

    [SettingPropertyBool(Texts.Ids.IllegalPoachersEnabledSetting, Order = 8, RequireRestart = false, HintText = Texts.Ids.IllegalPoachersEnabledHint)]
    [SettingPropertyGroup(Texts.Ids.GroupRandomEvents, GroupOrder = 2)]
    public bool IllegalPoachersEnabled { get; set; } = ModConfiguration.IllegalPoachersEnabledDefault;

    [SettingPropertyInteger(Texts.Ids.IllegalPoachersChanceSetting, ModConfiguration.IllegalPoachersChanceMin, ModConfiguration.IllegalPoachersChanceMax, Order = 9, RequireRestart = false, HintText = Texts.Ids.IllegalPoachersChanceHint)]
    [SettingPropertyGroup(Texts.Ids.GroupRandomEvents, GroupOrder = 2)]
    public int IllegalPoachersChance { get; set; } = ModConfiguration.IllegalPoachersChanceDefault;

    [SettingPropertyBool(Texts.Ids.TrainTroopsEnabledSetting, Order = 10, RequireRestart = false, HintText = Texts.Ids.TrainTroopsEnabledHint)]
    [SettingPropertyGroup(Texts.Ids.GroupRandomEvents, GroupOrder = 2)]
    public bool TrainTroopsEnabled { get; set; } = ModConfiguration.TrainTroopsEnabledDefault;

    [SettingPropertyInteger(Texts.Ids.TrainTroopsChanceSetting, ModConfiguration.TrainTroopsChanceMin, ModConfiguration.TrainTroopsChanceMax, Order = 11, RequireRestart = false, HintText = Texts.Ids.TrainTroopsChanceHint)]
    [SettingPropertyGroup(Texts.Ids.GroupRandomEvents, GroupOrder = 2)]
    public int TrainTroopsChance { get; set; } = ModConfiguration.TrainTroopsChanceDefault;

    [SettingPropertyBool(Texts.Ids.AbandonedOrphanEnabledSetting, Order = 12, RequireRestart = false, HintText = Texts.Ids.AbandonedOrphanEnabledHint)]
    [SettingPropertyGroup(Texts.Ids.GroupRandomEvents, GroupOrder = 2)]
    public bool AbandonedOrphanEnabled { get; set; } = ModConfiguration.AbandonedOrphanEnabledDefault;

    [SettingPropertyInteger(Texts.Ids.AbandonedOrphanChanceSetting, ModConfiguration.AbandonedOrphanChanceMin, ModConfiguration.AbandonedOrphanChanceMax, Order = 13, RequireRestart = false, HintText = Texts.Ids.AbandonedOrphanChanceHint)]
    [SettingPropertyGroup(Texts.Ids.GroupRandomEvents, GroupOrder = 2)]
    public int AbandonedOrphanChance { get; set; } = ModConfiguration.AbandonedOrphanChanceDefault;

    [SettingPropertyBool(Texts.Ids.AllowEventBattleSkipSetting, Order = 14, RequireRestart = false, HintText = Texts.Ids.AllowEventBattleSkipHint)]
    [SettingPropertyGroup(Texts.Ids.GroupRandomEvents, GroupOrder = 2)]
    public bool AllowEventBattleSkip { get; set; } = ModConfiguration.AllowEventBattleSkipDefault;

    [SettingPropertyBool(Texts.Ids.LordBattleRenownEnabledSetting, Order = 0, RequireRestart = false, HintText = Texts.Ids.LordBattleRenownEnabledHint)]
    [SettingPropertyGroup(Texts.Ids.GroupBattlesAndGear, GroupOrder = 3)]
    public bool LordBattleRenownEnabled { get; set; } = ModConfiguration.LordBattleRenownEnabledDefault;

    [SettingPropertyBool(Texts.Ids.EventBattleRenownEnabledSetting, Order = 1, RequireRestart = false, HintText = Texts.Ids.EventBattleRenownEnabledHint)]
    [SettingPropertyGroup(Texts.Ids.GroupBattlesAndGear, GroupOrder = 3)]
    public bool EventBattleRenownEnabled { get; set; } = ModConfiguration.EventBattleRenownEnabledDefault;

    [SettingPropertyBool(Texts.Ids.AllowMultipleShieldsSetting, Order = 2, RequireRestart = false, HintText = Texts.Ids.AllowMultipleShieldsHint)]
    [SettingPropertyGroup(Texts.Ids.GroupBattlesAndGear, GroupOrder = 3)]
    public bool AllowMultipleShields { get; set; } = ModConfiguration.AllowMultipleShieldsDefault;

    [SettingPropertyBool(Texts.Ids.OwnTroopsTrainingEnabledSetting, Order = 0, RequireRestart = false, HintText = Texts.Ids.OwnTroopsTrainingEnabledHint)]
    [SettingPropertyGroup(Texts.Ids.GroupOther, GroupOrder = 4)]
    public bool OwnTroopsTrainingEnabled { get; set; } = ModConfiguration.OwnTroopsTrainingEnabledDefault;

    [SettingPropertyBool(Texts.Ids.ShowPerkMessagesSetting, Order = 1, RequireRestart = false, HintText = Texts.Ids.ShowPerkMessagesHint)]
    [SettingPropertyGroup(Texts.Ids.GroupOther, GroupOrder = 4)]
    public bool ShowPerkMessages { get; set; } = ModConfiguration.ShowPerkMessagesDefault;

    [SettingPropertyBool(Texts.Ids.TimeTraceLogSetting, Order = 0, RequireRestart = false, HintText = Texts.Ids.TimeTraceLogHint)]
    [SettingPropertyGroup(Texts.Ids.GroupTechnicalSettings, GroupOrder = 5)]
    public bool TimeTraceLog { get; set; } = ModConfiguration.TimeTraceLogDefault;

    [SettingPropertyBool(Texts.Ids.LoggingEnabledSetting, Order = 1, RequireRestart = false, HintText = Texts.Ids.LoggingEnabledHint)]
    [SettingPropertyGroup(Texts.Ids.GroupTechnicalSettings, GroupOrder = 5)]
    public bool LoggingEnabled { get; set; } = ModConfiguration.LoggingEnabledDefault;
}
