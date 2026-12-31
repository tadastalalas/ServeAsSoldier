using ServeAsSoldier.Core;
using ServeAsSoldier.Data;

namespace ServeAsSoldier.Mcm;

// Created by McmBridge.Load. Reads the live values, players change them in the middle of a game.
internal sealed class McmSettingsReader : McmBridge
{
    internal override bool HasSettings() => MCMSettings.Instance != null;

    internal override bool AllegianceAndExperienceScreensEnabled() => MCMSettings.Instance?.AllegianceAndExperienceScreensEnabled ?? ModConfiguration.AllegianceAndExperienceScreensEnabledDefault;

    internal override int DailyXP() => MCMSettings.Instance?.DailyXP ?? ModConfiguration.DailyXPDefault;

    internal override int Level1XP() => MCMSettings.Instance?.Level1XP ?? ModConfiguration.Level1XPDefault;

    internal override int Level2XP() => MCMSettings.Instance?.Level2XP ?? ModConfiguration.Level2XPDefault;

    internal override int Level3XP() => MCMSettings.Instance?.Level3XP ?? ModConfiguration.Level3XPDefault;

    internal override int Level4XP() => MCMSettings.Instance?.Level4XP ?? ModConfiguration.Level4XPDefault;

    internal override int Level5XP() => MCMSettings.Instance?.Level5XP ?? ModConfiguration.Level5XPDefault;

    internal override int Level6XP() => MCMSettings.Instance?.Level6XP ?? ModConfiguration.Level6XPDefault;

    internal override bool VassalageOfferEnabled() => MCMSettings.Instance?.VassalageOfferEnabled ?? ModConfiguration.VassalageOfferEnabledDefault;

    internal override bool BanditAmbushEnabled() => MCMSettings.Instance?.BanditAmbushEnabled ?? ModConfiguration.BanditAmbushEnabledDefault;

    internal override int BanditAmbushChance() => MCMSettings.Instance?.BanditAmbushChance ?? ModConfiguration.BanditAmbushChanceDefault;

    internal override bool RivalGangEnabled() => MCMSettings.Instance?.RivalGangEnabled ?? ModConfiguration.RivalGangEnabledDefault;

    internal override int RivalGangChance() => MCMSettings.Instance?.RivalGangChance ?? ModConfiguration.RivalGangChanceDefault;

    internal override bool TownRobberEnabled() => MCMSettings.Instance?.TownRobberEnabled ?? ModConfiguration.TownRobberEnabledDefault;

    internal override int TownRobberChance() => MCMSettings.Instance?.TownRobberChance ?? ModConfiguration.TownRobberChanceDefault;

    internal override bool ExtortionByDesertersEnabled() => MCMSettings.Instance?.ExtortionByDesertersEnabled ?? ModConfiguration.ExtortionByDesertersEnabledDefault;

    internal override int ExtortionByDesertersChance() => MCMSettings.Instance?.ExtortionByDesertersChance ?? ModConfiguration.ExtortionByDesertersChanceDefault;

    internal override bool IllegalPoachersEnabled() => MCMSettings.Instance?.IllegalPoachersEnabled ?? ModConfiguration.IllegalPoachersEnabledDefault;

    internal override int IllegalPoachersChance() => MCMSettings.Instance?.IllegalPoachersChance ?? ModConfiguration.IllegalPoachersChanceDefault;

    internal override bool TrainTroopsEnabled() => MCMSettings.Instance?.TrainTroopsEnabled ?? ModConfiguration.TrainTroopsEnabledDefault;

    internal override int TrainTroopsChance() => MCMSettings.Instance?.TrainTroopsChance ?? ModConfiguration.TrainTroopsChanceDefault;

    internal override bool AbandonedOrphanEnabled() => MCMSettings.Instance?.AbandonedOrphanEnabled ?? ModConfiguration.AbandonedOrphanEnabledDefault;

    internal override int AbandonedOrphanChance() => MCMSettings.Instance?.AbandonedOrphanChance ?? ModConfiguration.AbandonedOrphanChanceDefault;

    internal override bool AllowEventBattleSkip() => MCMSettings.Instance?.AllowEventBattleSkip ?? ModConfiguration.AllowEventBattleSkipDefault;

    internal override bool LordBattleRenownEnabled() => MCMSettings.Instance?.LordBattleRenownEnabled ?? ModConfiguration.LordBattleRenownEnabledDefault;

    internal override bool EventBattleRenownEnabled() => MCMSettings.Instance?.EventBattleRenownEnabled ?? ModConfiguration.EventBattleRenownEnabledDefault;

    internal override bool AllowMultipleShields() => MCMSettings.Instance?.AllowMultipleShields ?? ModConfiguration.AllowMultipleShieldsDefault;

    internal override bool OwnTroopsTrainingEnabled() => MCMSettings.Instance?.OwnTroopsTrainingEnabled ?? ModConfiguration.OwnTroopsTrainingEnabledDefault;

    internal override bool ShowPerkMessages() => MCMSettings.Instance?.ShowPerkMessages ?? ModConfiguration.ShowPerkMessagesDefault;

    internal override bool TimeTraceLog() => MCMSettings.Instance?.TimeTraceLog ?? ModConfiguration.TimeTraceLogDefault;

    internal override bool LoggingEnabled() => MCMSettings.Instance?.LoggingEnabled ?? ModConfiguration.LoggingEnabledDefault;
}
