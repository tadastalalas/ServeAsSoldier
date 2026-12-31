using System;
using System.IO;
using System.Reflection;
using ServeAsSoldier.Diagnostics;
using TaleWorlds.ModuleManager;

namespace ServeAsSoldier.Core;

// The way to the settings in Mod Configuration Menu (MCM), which is optional.
// No type of this DLL may be built on an MCM type (base class, field, property, signature): the game reads all types of it at launch and stops
// when MCM is not installed. MCMSettings is therefore in ServeAsSoldier.MCM.dll (folder Mcm), which is loaded only when MCM is active.
internal abstract class McmBridge
{
    private const string McmModuleId = "Bannerlord.MBOptionScreen";
    private const string SettingsDllName = ModInfo.ModuleId + ".MCM.dll";
    private const string ReaderTypeName = "ServeAsSoldier.Mcm.McmSettingsReader";

    // null = MCM is not there, ModConfiguration.xml is used.
    internal static McmBridge? Current { get; private set; }

    // False when MCM knows no settings of this mod.
    internal abstract bool HasSettings();

    internal abstract bool AllegianceAndExperienceScreensEnabled();

    internal abstract int DailyXP();

    internal abstract int Level1XP();

    internal abstract int Level2XP();

    internal abstract int Level3XP();

    internal abstract int Level4XP();

    internal abstract int Level5XP();

    internal abstract int Level6XP();

    internal abstract bool VassalageOfferEnabled();

    internal abstract bool BanditAmbushEnabled();

    internal abstract int BanditAmbushChance();

    internal abstract bool RivalGangEnabled();

    internal abstract int RivalGangChance();

    internal abstract bool TownRobberEnabled();

    internal abstract int TownRobberChance();

    internal abstract bool ExtortionByDesertersEnabled();

    internal abstract int ExtortionByDesertersChance();

    internal abstract bool IllegalPoachersEnabled();

    internal abstract int IllegalPoachersChance();

    internal abstract bool TrainTroopsEnabled();

    internal abstract int TrainTroopsChance();

    internal abstract bool AbandonedOrphanEnabled();

    internal abstract int AbandonedOrphanChance();

    internal abstract bool AllowEventBattleSkip();

    internal abstract bool LordBattleRenownEnabled();

    internal abstract bool EventBattleRenownEnabled();

    internal abstract bool AllowMultipleShields();

    internal abstract bool OwnTroopsTrainingEnabled();

    internal abstract bool ShowPerkMessages();

    internal abstract bool TimeTraceLog();

    internal abstract bool LoggingEnabled();

    // Called in SubModule.OnSubModuleLoad: MCM looks for settings classes only once, right before the main menu.
    internal static void Load()
    {
        if (Current != null || !ModuleHelper.IsModuleActive(McmModuleId)) return;

        try
        {
            string folder = Path.GetDirectoryName(typeof(McmBridge).Assembly.Location) ?? string.Empty;
            Type reader = Assembly.LoadFrom(Path.Combine(folder, SettingsDllName)).GetType(ReaderTypeName, throwOnError: true)!;
            Current = (McmBridge)Activator.CreateInstance(reader, nonPublic: true)!;
        }
        catch (Exception ex)
        {
            SaSLogger.Warn(SettingsDllName + " could not be loaded. Using " + ModInfo.ConfigurationFileName + " instead. Reason: " + ex.GetType().Name + ": " + ex.Message);
        }
    }
}
