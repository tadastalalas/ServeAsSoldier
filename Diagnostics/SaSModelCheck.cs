using System;
using System.IO;
using System.Reflection;
using System.Text;
using System.Xml;
using ServeAsSoldier.Models;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.ComponentInterfaces;
using TaleWorlds.Core;

namespace ServeAsSoldier.Diagnostics;

// SaS-FEATURE: Log warning (written also with "Logging for debugging" off) when another mod drops one of SaS's game models: healing while enlisted, soldier's wage, sea-raid minimum men, Content Trades during the lord's settlement stay, castle visits without the gate menu | gate: always
// The game uses only the last model added per kind. SaS's model takes part only while it is in the active model's BaseModel chain and no model above it
// is built on the game's own Default model (AddModel<T> sets BaseModel even for those, but the Default bodies never call it).
// False warnings: a mod that keeps SaS's model in its own field instead of BaseModel; a mod built on a Default model that still calls BaseModel itself.
internal static class SaSModelCheck
{
    // Stops the walk on a broken (cyclic) chain.
    private const int MaxChainLength = 16;
    private const string BaseModelProperty = "BaseModel";
    private const string ChainSeparator = " -> ";
    private const string BinFolderName = "bin";
    private const string SubModuleFileName = "SubModule.xml";
    private const string ModuleNameXPath = "Module/Name";
    private const string ModuleNameAttribute = "value";

    internal static void Run()
    {
        try
        {
            GameModels? models = Campaign.Current?.Models;
            if (models == null)
            {
                SaSLogger.Warn("Game model check skipped: the campaign has no game models.");
                return;
            }

            StringBuilder chains = new();
            bool allActive = Check<PartyHealingModel, SaSPartyHealingModel>(models.PartyHealingModel,
                "healing while enlisted is off (no SaS daily healing; battle survival chance not judged on the lord's party)", chains);
            allActive &= Check<ClanFinanceModel, SaSClanFinanceModel>(models.ClanFinanceModel,
                "the soldier's wage is not paid (0 gold a day) and the lord's clan pays none", chains);
            allActive &= Check<EncounterModel, SaSEncounterModel>(models.EncounterModel,
                "the lord's sea raids on villages keep War Sails' minimum of men for the enlisted player", chains);
            allActive &= Check<PartyWageModel, SaSPartyWageModel>(models.PartyWageModel,
                "Content Trades does not lower your own troops' wages while the lord's party stays in a settlement", chains);
            allActive &= Check<SettlementAccessModel, SaSSettlementAccessModel>(models.SettlementAccessModel,
                "visiting the lord's castle stops at the gate menu first", chains);
            if (allActive && SaSLogger.IsDebugEnabled)
                SaSLogger.Debug($"Game model check: every SaS model is active. Chains, active model first:{chains}");
        }
        catch (Exception ex)
        {
            SaSLogger.Error("Game model check failed", ex);
        }
    }

    // True when TSaS is in the active model's chain and no model above it is built on a game Default model.
    private static bool Check<TModel, TSaS>(TModel? active, string featureOff, StringBuilder chains)
        where TModel : MBGameModel<TModel>
        where TSaS : TModel
    {
        // protected T BaseModel { get; private set; } on the closed MBGameModel<TModel>.
        PropertyInfo baseModel = typeof(MBGameModel<TModel>).GetProperty(BaseModelProperty, BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new MissingMemberException(typeof(MBGameModel<TModel>).FullName, BaseModelProperty);
        Assembly gameAssembly = typeof(TModel).Assembly;

        StringBuilder chain = new();
        bool found = false;
        TModel? bypasser = null;
        Type? gameBody = null;
        TModel? model = active;
        for (int i = 0; model != null && i < MaxChainLength; i++)
        {
            if (i > 0)
                chain.Append(ChainSeparator);
            chain.Append(Describe(model.GetType()));
            if (model is TSaS)
                found = true;
            else if (!found && bypasser == null)
            {
                gameBody = GameBodyOf(model.GetType(), typeof(TModel), gameAssembly);
                if (gameBody != null)
                    bypasser = model;
            }
            model = baseModel.GetValue(model) as TModel;
        }
        if (model != null)
            chain.Append(ChainSeparator).Append("...");

        string kind = typeof(TModel).Name;
        chains.Append(' ').Append(kind).Append(": ").Append(chain).Append(';');
        if (found && bypasser == null)
            return true;

        // Not found: the active model replaced it. Found: the bypassing model above it is the one to load after.
        TModel? culprit = found ? bypasser : active;
        string problem;
        if (!found)
            problem = "is not in its chain: another mod replaced the model";
        else if (bypasser?.GetType() == gameBody)
            problem = $"is bypassed: the game's own {gameBody?.Name} was added again above it, and it never calls the models added before it";
        else
            problem = $"is bypassed: {Describe(bypasser!.GetType())} is built on the game's {gameBody?.Name}, which never calls the models added before it";
        string activeText = active == null ? "none" : Describe(active.GetType());
        string chainText = chain.Length == 0 ? "none" : chain.ToString();
        SaSLogger.Warn($"Game model check: {featureOff}. Serve as Soldier's {typeof(TSaS).Name} {problem}. " +
            $"Active {kind}: {activeText}. Chain, active model first: {chainText}. " +
            $"Load Serve as Soldier after {ModLabel(culprit?.GetType(), gameAssembly)} in the launcher; " +
            "if it already is, that mod replaces the model after loading or wraps it without BaseModel.");
        return false;
    }

    // The game's concrete model class (a Default*Model) the type is built on, or null for a model that derives from the abstract kind (a wrapper: War Sails, Story Mode, other mods).
    private static Type? GameBodyOf(Type type, Type kind, Assembly gameAssembly)
    {
        for (Type? t = type; t != null && t != kind; t = t.BaseType)
        {
            if (!t.IsAbstract && t.Assembly == gameAssembly)
                return t;
        }
        return null;
    }

    private static string Describe(Type type) => $"{type.FullName} [{type.Assembly.GetName().Name}]";

    // Whom to load Serve as Soldier after: the launcher name of the module the type's DLL sits in, with the DLL name.
    private static string ModLabel(Type? type, Assembly gameAssembly)
    {
        if (type == null)
            return "the mod that replaced it";
        if (type.Assembly == gameAssembly)
            return $"the mod that adds the game's own {type.Name} again";
        string dll = type.Assembly.GetName().Name;
        string? module = ModuleNameOf(type.Assembly);
        return module == null ? $"the mod with {dll}.dll" : $"{module} ({dll}.dll)";
    }

    // <module>\bin\<platform>\x.dll → Name in <module>\SubModule.xml, else the module folder name; null when the DLL has no file.
    private static string? ModuleNameOf(Assembly assembly)
    {
        try
        {
            if (assembly.IsDynamic || string.IsNullOrEmpty(assembly.Location))
                return null;
            DirectoryInfo? dir = new FileInfo(assembly.Location).Directory;
            while (dir != null && !string.Equals(dir.Name, BinFolderName, StringComparison.OrdinalIgnoreCase))
                dir = dir.Parent;
            DirectoryInfo? module = dir?.Parent;
            if (module == null)
                return null;
            string subModuleXml = Path.Combine(module.FullName, SubModuleFileName);
            if (!File.Exists(subModuleXml))
                return module.Name;
            XmlDocument doc = new();
            doc.Load(subModuleXml);
            string? name = (doc.SelectSingleNode(ModuleNameXPath) as XmlElement)?.GetAttribute(ModuleNameAttribute);
            return string.IsNullOrEmpty(name) ? module.Name : name;
        }
        catch (Exception ex)
        {
            SaSLogger.Debug($"Game model check: module of {assembly.GetName().Name} not found: {ex.Message}");
            return null;
        }
    }
}
