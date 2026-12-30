using System;
using System.IO;
using ServeAsSoldier.Core;

namespace ServeAsSoldier.Diagnostics;

// Append-only file log: <game>\Modules\ServeAsSoldier\logs\SaS_yyyy-MM-dd.log (date fixed at first write). Never on screen.
// Thread-safe; never throws.
internal static class SaSLogger
{
    private const string FilePrefix = "SaS_";

    private static readonly object Sync = new();
    private static string _path;

    // "Logging for debugging" (Settings.LoggingEnabled). On hot paths test it before building the message.
    internal static bool IsDebugEnabled => SubModule.Settings?.LoggingEnabled == true;

    // Debug detail: written only when "Logging for debugging" is on.
    public static void Debug(string message)
    {
        if (IsDebugEnabled)
            Write("DEBUG", message);
    }

    // Always written: only for lines behind their own switch, tested by the caller (SaSTimeTrace: Settings.TimeTraceLog). Everything else is Debug.
    public static void Log(string message) => Write("INFO ", message);

    // Problems: always written.
    public static void Warn(string message) => Write("WARN ", message);

    public static void Error(string message, Exception ex = null)
    {
        Write("ERROR", ex == null ? message : $"{message} | {ex.GetType().Name}: {ex.Message}");
        if (ex != null)
            Write("TRACE", ex.ToString());   // full chain incl. inner exceptions
    }

    private static void Write(string level, string message)
    {
        // Intentional catch-all: logging must never take the game down.
        try
        {
            lock (Sync)
                File.AppendAllText(_path ??= CreatePath(), $"[{DateTime.Now:HH:mm:ss.fff}] [{level}] {message}{Environment.NewLine}");
        }
        catch { }
    }

    private static string CreatePath()
    {
        string dir = Path.Combine(ModInfo.ModuleRoot, ModInfo.LogFolderName);
        Directory.CreateDirectory(dir);
        return Path.Combine(dir, $"{FilePrefix}{DateTime.Now:yyyy-MM-dd}.log");
    }
}