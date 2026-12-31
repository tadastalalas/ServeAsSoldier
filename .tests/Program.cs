using System;
using System.IO;
using System.Linq;
using System.Reflection;

static class Program
{
    public static readonly string GameDlls = Meta("GameDlls");
    public static readonly string ModFiles = Meta("ModFiles");

    static string Meta(string key) => typeof(Program).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().First(x => x.Key == key).Value;

    static int Main()
    {
        AppDomain.CurrentDomain.AssemblyResolve += (s, e) =>
        {
            string name = new AssemblyName(e.Name).Name;
            if (AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(x => x.GetName().Name == name) is { } loaded)
                return loaded;
            string path = GameDlls + name + ".dll";
            return File.Exists(path) ? Assembly.LoadFrom(path) : null;
        };
        return Tests.Run();
    }
}
