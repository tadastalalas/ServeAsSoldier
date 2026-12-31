using System;
using System.IO;

namespace ServeAsSoldier.Core;

// Module identity and file locations. The module folder is found from the loaded DLL, so it is right
// wherever the game is installed.
internal static class ModInfo
{
    internal const string ModuleId = "ServeAsSoldier";
    // Released id: other mods can name it in HarmonyBefore / HarmonyAfter. Never change it.
    internal const string HarmonyId = ModuleId + ".Harmony";
    internal const string ConfigurationFileName = "ModConfiguration.xml";
    internal const string BalanceFileName = "ModuleData/SaS_Balance.xml";
    internal const string RecruitsFileName = "ModuleData/SaS_Additional_Troops.xml";
    internal const string LogFolderName = "logs";

    private static string? _moduleRoot;

    internal static string ModuleRoot => _moduleRoot ??= ResolveModuleRoot();

    private static string ResolveModuleRoot()
    {
        // <Module>\bin\<Platform>\*.dll -> <Module>
        string location = typeof(ModInfo).Assembly.Location;
        string? binFolder = string.IsNullOrEmpty(location) ? null : Path.GetDirectoryName(location);
        if (binFolder is { Length: > 0 })
            return Path.GetFullPath(Path.Combine(binFolder, "..", ".."));

        // The DLL was loaded without a file path: <game>\bin\<Platform>\ -> <game>\Modules\<ModuleId>
        return Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "Modules", ModuleId));
    }
}
