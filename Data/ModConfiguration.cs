using System;

namespace ServeAsSoldier.Data;

// Shape of ModConfiguration.xml and the only place where the defaults and ranges of the settings live (MCMSettings uses them too).
// One section per MCM group, same names, same order. User-facing settings only: gameplay tunables go to Core\Balance.
public class ModConfiguration
{
    public const bool AllegianceAndExperienceScreensEnabledDefault = true;
    public const int DailyXPDefault = 32;
    public const int DailyXPMin = 0;
    public const int DailyXPMax = 1000;
    public const int Level1XPDefault = 1840;
    public const int Level1XPMin = 0;
    public const int Level1XPMax = 200000;
    public const int Level2XPDefault = 3750;
    public const int Level2XPMin = 0;
    public const int Level2XPMax = 200000;
    public const int Level3XPDefault = 6230;
    public const int Level3XPMin = 0;
    public const int Level3XPMax = 200000;
    public const int Level4XPDefault = 9870;
    public const int Level4XPMin = 0;
    public const int Level4XPMax = 200000;
    public const int Level5XPDefault = 14780;
    public const int Level5XPMin = 0;
    public const int Level5XPMax = 200000;
    public const int Level6XPDefault = 20940;
    public const int Level6XPMin = 0;
    public const int Level6XPMax = 200000;
    public const bool VassalageOfferEnabledDefault = true;
    public const bool BanditAmbushEnabledDefault = true;
    public const int BanditAmbushChanceDefault = 2500;
    public const int BanditAmbushChanceMin = 1;
    public const int BanditAmbushChanceMax = 10000;
    public const bool RivalGangEnabledDefault = true;
    public const int RivalGangChanceDefault = 5;
    public const int RivalGangChanceMin = 0;
    public const int RivalGangChanceMax = 100;
    public const bool TownRobberEnabledDefault = true;
    public const int TownRobberChanceDefault = 5;
    public const int TownRobberChanceMin = 0;
    public const int TownRobberChanceMax = 100;
    public const bool ExtortionByDesertersEnabledDefault = true;
    public const int ExtortionByDesertersChanceDefault = 5;
    public const int ExtortionByDesertersChanceMin = 0;
    public const int ExtortionByDesertersChanceMax = 100;
    public const bool IllegalPoachersEnabledDefault = true;
    public const int IllegalPoachersChanceDefault = 2;
    public const int IllegalPoachersChanceMin = 0;
    public const int IllegalPoachersChanceMax = 100;
    public const bool TrainTroopsEnabledDefault = true;
    public const int TrainTroopsChanceDefault = 5;
    public const int TrainTroopsChanceMin = 0;
    public const int TrainTroopsChanceMax = 100;
    public const bool AbandonedOrphanEnabledDefault = true;
    public const int AbandonedOrphanChanceDefault = 10;
    public const int AbandonedOrphanChanceMin = 0;
    public const int AbandonedOrphanChanceMax = 100;
    public const bool AllowEventBattleSkipDefault = true;
    public const bool LordBattleRenownEnabledDefault = false;
    public const bool EventBattleRenownEnabledDefault = false;
    public const bool AllowMultipleShieldsDefault = false;
    public const bool OwnTroopsTrainingEnabledDefault = true;
    public const bool ShowPerkMessagesDefault = true;
    public const bool TimeTraceLogDefault = false;
    public const bool LoggingEnabledDefault = false;

    public NewGameSection NewGame { get; set; } = new();
    public RanksSection Ranks { get; set; } = new();
    public RandomEventsSection RandomEvents { get; set; } = new();
    public BattlesAndGearSection BattlesAndGear { get; set; } = new();
    public OtherSection Other { get; set; } = new();
    public TechnicalSettingsSection TechnicalSettings { get; set; } = new();

    internal void Clamp()
    {
        Ranks.DailyXP = Math.Min(Math.Max(Ranks.DailyXP, DailyXPMin), DailyXPMax);
        Ranks.Level1XP = Math.Min(Math.Max(Ranks.Level1XP, Level1XPMin), Level1XPMax);
        Ranks.Level2XP = Math.Min(Math.Max(Ranks.Level2XP, Level2XPMin), Level2XPMax);
        Ranks.Level3XP = Math.Min(Math.Max(Ranks.Level3XP, Level3XPMin), Level3XPMax);
        Ranks.Level4XP = Math.Min(Math.Max(Ranks.Level4XP, Level4XPMin), Level4XPMax);
        Ranks.Level5XP = Math.Min(Math.Max(Ranks.Level5XP, Level5XPMin), Level5XPMax);
        Ranks.Level6XP = Math.Min(Math.Max(Ranks.Level6XP, Level6XPMin), Level6XPMax);
        RandomEvents.BanditAmbushChance = Math.Min(Math.Max(RandomEvents.BanditAmbushChance, BanditAmbushChanceMin), BanditAmbushChanceMax);
        RandomEvents.RivalGangChance = Math.Min(Math.Max(RandomEvents.RivalGangChance, RivalGangChanceMin), RivalGangChanceMax);
        RandomEvents.TownRobberChance = Math.Min(Math.Max(RandomEvents.TownRobberChance, TownRobberChanceMin), TownRobberChanceMax);
        RandomEvents.ExtortionByDesertersChance = Math.Min(Math.Max(RandomEvents.ExtortionByDesertersChance, ExtortionByDesertersChanceMin), ExtortionByDesertersChanceMax);
        RandomEvents.IllegalPoachersChance = Math.Min(Math.Max(RandomEvents.IllegalPoachersChance, IllegalPoachersChanceMin), IllegalPoachersChanceMax);
        RandomEvents.TrainTroopsChance = Math.Min(Math.Max(RandomEvents.TrainTroopsChance, TrainTroopsChanceMin), TrainTroopsChanceMax);
        RandomEvents.AbandonedOrphanChance = Math.Min(Math.Max(RandomEvents.AbandonedOrphanChance, AbandonedOrphanChanceMin), AbandonedOrphanChanceMax);
    }

    public class NewGameSection
    {
        public bool AllegianceAndExperienceScreensEnabled { get; set; } = AllegianceAndExperienceScreensEnabledDefault;
    }

    public class RanksSection
    {
        public int DailyXP { get; set; } = DailyXPDefault;
        public int Level1XP { get; set; } = Level1XPDefault;
        public int Level2XP { get; set; } = Level2XPDefault;
        public int Level3XP { get; set; } = Level3XPDefault;
        public int Level4XP { get; set; } = Level4XPDefault;
        public int Level5XP { get; set; } = Level5XPDefault;
        public int Level6XP { get; set; } = Level6XPDefault;
        public bool VassalageOfferEnabled { get; set; } = VassalageOfferEnabledDefault;
    }

    public class RandomEventsSection
    {
        public bool BanditAmbushEnabled { get; set; } = BanditAmbushEnabledDefault;
        public int BanditAmbushChance { get; set; } = BanditAmbushChanceDefault;
        public bool RivalGangEnabled { get; set; } = RivalGangEnabledDefault;
        public int RivalGangChance { get; set; } = RivalGangChanceDefault;
        public bool TownRobberEnabled { get; set; } = TownRobberEnabledDefault;
        public int TownRobberChance { get; set; } = TownRobberChanceDefault;
        public bool ExtortionByDesertersEnabled { get; set; } = ExtortionByDesertersEnabledDefault;
        public int ExtortionByDesertersChance { get; set; } = ExtortionByDesertersChanceDefault;
        public bool IllegalPoachersEnabled { get; set; } = IllegalPoachersEnabledDefault;
        public int IllegalPoachersChance { get; set; } = IllegalPoachersChanceDefault;
        public bool TrainTroopsEnabled { get; set; } = TrainTroopsEnabledDefault;
        public int TrainTroopsChance { get; set; } = TrainTroopsChanceDefault;
        public bool AbandonedOrphanEnabled { get; set; } = AbandonedOrphanEnabledDefault;
        public int AbandonedOrphanChance { get; set; } = AbandonedOrphanChanceDefault;
        public bool AllowEventBattleSkip { get; set; } = AllowEventBattleSkipDefault;
    }

    public class BattlesAndGearSection
    {
        public bool LordBattleRenownEnabled { get; set; } = LordBattleRenownEnabledDefault;
        public bool EventBattleRenownEnabled { get; set; } = EventBattleRenownEnabledDefault;
        public bool AllowMultipleShields { get; set; } = AllowMultipleShieldsDefault;
    }

    public class OtherSection
    {
        public bool OwnTroopsTrainingEnabled { get; set; } = OwnTroopsTrainingEnabledDefault;
        public bool ShowPerkMessages { get; set; } = ShowPerkMessagesDefault;
    }

    public class TechnicalSettingsSection
    {
        public bool TimeTraceLog { get; set; } = TimeTraceLogDefault;
        public bool LoggingEnabled { get; set; } = LoggingEnabledDefault;
    }
}
