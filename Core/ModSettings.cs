using System;
using System.IO;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Serialization;
using ServeAsSoldier.Data;
using ServeAsSoldier.Diagnostics;

namespace ServeAsSoldier.Core;

// The only place mod code reads settings from. MCM loaded -> MCM. MCM not loaded -> ModConfiguration.xml.
internal static class ModSettings
{
    private static ModConfiguration _xml = new();
    private static XmlSerializer? _serializer;
    private static McmBridge? _mcm;

    internal static bool AllegianceAndExperienceScreensEnabled => _mcm != null ? _mcm.AllegianceAndExperienceScreensEnabled() : _xml.NewGame.AllegianceAndExperienceScreensEnabled;

    internal static int DailyXP => _mcm != null ? _mcm.DailyXP() : _xml.Ranks.DailyXP;

    internal static int Level1XP => _mcm != null ? _mcm.Level1XP() : _xml.Ranks.Level1XP;

    internal static int Level2XP => _mcm != null ? _mcm.Level2XP() : _xml.Ranks.Level2XP;

    internal static int Level3XP => _mcm != null ? _mcm.Level3XP() : _xml.Ranks.Level3XP;

    internal static int Level4XP => _mcm != null ? _mcm.Level4XP() : _xml.Ranks.Level4XP;

    internal static int Level5XP => _mcm != null ? _mcm.Level5XP() : _xml.Ranks.Level5XP;

    internal static int Level6XP => _mcm != null ? _mcm.Level6XP() : _xml.Ranks.Level6XP;

    internal static bool VassalageOfferEnabled => _mcm != null ? _mcm.VassalageOfferEnabled() : _xml.Ranks.VassalageOfferEnabled;

    internal static bool BanditAmbushEnabled => _mcm != null ? _mcm.BanditAmbushEnabled() : _xml.RandomEvents.BanditAmbushEnabled;

    internal static int BanditAmbushChance => _mcm != null ? _mcm.BanditAmbushChance() : _xml.RandomEvents.BanditAmbushChance;

    internal static bool RivalGangEnabled => _mcm != null ? _mcm.RivalGangEnabled() : _xml.RandomEvents.RivalGangEnabled;

    internal static int RivalGangChance => _mcm != null ? _mcm.RivalGangChance() : _xml.RandomEvents.RivalGangChance;

    internal static bool TownRobberEnabled => _mcm != null ? _mcm.TownRobberEnabled() : _xml.RandomEvents.TownRobberEnabled;

    internal static int TownRobberChance => _mcm != null ? _mcm.TownRobberChance() : _xml.RandomEvents.TownRobberChance;

    internal static bool ExtortionByDesertersEnabled => _mcm != null ? _mcm.ExtortionByDesertersEnabled() : _xml.RandomEvents.ExtortionByDesertersEnabled;

    internal static int ExtortionByDesertersChance => _mcm != null ? _mcm.ExtortionByDesertersChance() : _xml.RandomEvents.ExtortionByDesertersChance;

    internal static bool IllegalPoachersEnabled => _mcm != null ? _mcm.IllegalPoachersEnabled() : _xml.RandomEvents.IllegalPoachersEnabled;

    internal static int IllegalPoachersChance => _mcm != null ? _mcm.IllegalPoachersChance() : _xml.RandomEvents.IllegalPoachersChance;

    internal static bool TrainTroopsEnabled => _mcm != null ? _mcm.TrainTroopsEnabled() : _xml.RandomEvents.TrainTroopsEnabled;

    internal static int TrainTroopsChance => _mcm != null ? _mcm.TrainTroopsChance() : _xml.RandomEvents.TrainTroopsChance;

    internal static bool AbandonedOrphanEnabled => _mcm != null ? _mcm.AbandonedOrphanEnabled() : _xml.RandomEvents.AbandonedOrphanEnabled;

    internal static int AbandonedOrphanChance => _mcm != null ? _mcm.AbandonedOrphanChance() : _xml.RandomEvents.AbandonedOrphanChance;

    internal static bool AllowEventBattleSkip => _mcm != null ? _mcm.AllowEventBattleSkip() : _xml.RandomEvents.AllowEventBattleSkip;

    internal static bool LordBattleRenownEnabled => _mcm != null ? _mcm.LordBattleRenownEnabled() : _xml.BattlesAndGear.LordBattleRenownEnabled;

    internal static bool EventBattleRenownEnabled => _mcm != null ? _mcm.EventBattleRenownEnabled() : _xml.BattlesAndGear.EventBattleRenownEnabled;

    internal static bool AllowMultipleShields => _mcm != null ? _mcm.AllowMultipleShields() : _xml.BattlesAndGear.AllowMultipleShields;

    internal static bool OwnTroopsTrainingEnabled => _mcm != null ? _mcm.OwnTroopsTrainingEnabled() : _xml.Other.OwnTroopsTrainingEnabled;

    internal static bool ShowPerkMessages => _mcm != null ? _mcm.ShowPerkMessages() : _xml.Other.ShowPerkMessages;

    internal static bool TimeTraceLog => _mcm != null ? _mcm.TimeTraceLog() : _xml.TechnicalSettings.TimeTraceLog;

    internal static bool LoggingEnabled => _mcm != null ? _mcm.LoggingEnabled() : _xml.TechnicalSettings.LoggingEnabled;

    private static XmlSerializer Serializer => _serializer ??= new XmlSerializer(typeof(ModConfiguration));

    // Called on every campaign start.
    internal static void Reload()
    {
        _mcm = null;
        _xml = new ModConfiguration();

        if (McmBridge.Current is { } mcm)
        {
            if (mcm.HasSettings())
            {
                _mcm = mcm;
                return;
            }

            SaSLogger.Warn("MCM is loaded but returned no settings for this mod. Using " + ModInfo.ConfigurationFileName + " instead.");
        }

        _xml = LoadFromFile();
    }

    private static ModConfiguration LoadFromFile()
    {
        string path = Path.Combine(ModInfo.ModuleRoot, ModInfo.ConfigurationFileName);
        ModConfiguration configuration = new();

        if (!File.Exists(path))
        {
            SaSLogger.Warn(ModInfo.ConfigurationFileName + " was missing. Created it with the default settings.");
            TryWrite(path, configuration);
            return configuration;
        }

        try
        {
            configuration = Read(path);
            if (!HasEverySetting(path, configuration))
            {
                SaSLogger.Warn(ModInfo.ConfigurationFileName + " had missing settings. Added them with their default values.");
                TryWrite(path, configuration);
            }
        }
        catch (Exception ex) when (ex is InvalidOperationException or XmlException)
        {
            SaSLogger.Warn(ModInfo.ConfigurationFileName + " was broken and was replaced with the default settings. Reason: " + (ex.InnerException?.Message ?? ex.Message));
            configuration = new ModConfiguration();
            TryWrite(path, configuration);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            SaSLogger.Warn(ModInfo.ConfigurationFileName + " could not be opened. Using the default settings. Reason: " + ex.Message);
            configuration = new ModConfiguration();
        }

        // Out-of-range values are corrected in memory only; the file keeps what the player typed.
        configuration.Clamp();
        return configuration;
    }

    private static ModConfiguration Read(string path)
    {
        using FileStream stream = File.OpenRead(path);
        return Serializer.Deserialize(stream) as ModConfiguration ?? new ModConfiguration();
    }

    private static void TryWrite(string path, ModConfiguration configuration)
    {
        try
        {
            XmlWriterSettings writerSettings = new() { Indent = true, Encoding = Encoding.UTF8 };
            using XmlWriter writer = XmlWriter.Create(path, writerSettings);
            Serializer.Serialize(writer, configuration, NoNamespaces());
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            SaSLogger.Warn(ModInfo.ConfigurationFileName + " could not be written. The settings are kept in memory for this session. Reason: " + ex.Message);
        }
    }

    private static bool HasEverySetting(string path, ModConfiguration configuration)
    {
        XDocument complete = new();
        using (XmlWriter writer = complete.CreateWriter())
        {
            Serializer.Serialize(writer, configuration, NoNamespaces());
        }

        XElement? fileRoot = XDocument.Load(path).Root;
        return fileRoot != null && complete.Root != null && ContainsEveryElement(fileRoot, complete.Root);
    }

    private static bool ContainsEveryElement(XElement actual, XElement expected)
    {
        foreach (XElement expectedChild in expected.Elements())
        {
            XElement? actualChild = actual.Element(expectedChild.Name);
            if (actualChild == null || !ContainsEveryElement(actualChild, expectedChild)) return false;
        }

        return true;
    }

    private static XmlSerializerNamespaces NoNamespaces()
    {
        XmlSerializerNamespaces namespaces = new();
        namespaces.Add(string.Empty, string.Empty);
        return namespaces;
    }
}
