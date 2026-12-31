using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Xml;
using System.Xml.Linq;
using ServeAsSoldier.Diagnostics;
using TaleWorlds.Engine;
using TaleWorlds.Library;

namespace ServeAsSoldier.Core;

// The player's own balance numbers: Documents\Mount and Blade II Bannerlord\Configs\ServeAsSoldier\MyBalance.xml, outside the mod folder, so a mod update
// leaves them alone. It holds only the numbers the player changed; everything else stays as in SaS_Balance.xml, also numbers a later version changes.
// The file is created with an explanation and no numbers, and never written again.
internal static class PersonalBalance
{
    private const string FileName = "MyBalance.xml";
    private const string Explanation =
"""
<?xml version="1.0" encoding="utf-8"?>
<!--
    SERVE AS SOLDIER: YOUR OWN BALANCE NUMBERS

    Numbers in this file are used instead of the ones in Modules\ServeAsSoldier\ModuleData\SaS_Balance.xml.
    This file is not in the mod folder, so your numbers stay when you update the mod.

    HOW TO CHANGE A NUMBER
      1. Look it up in SaS_Balance.xml. The comments there explain every number.
      2. Copy only that line between <MyBalance> and </MyBalance> below and change the number, for example:
             <VisitSettlementMinTier>2</VisitSettlementMinTier>
      3. Load a save or start a campaign.
      Do not copy the whole file: then you would also keep old numbers that a new version of the mod changes.

    HOW TO GO BACK TO THE NORMAL NUMBERS
      Delete the line, or delete this whole file. The mod makes a new empty one.
      REINSTALLING THE MOD DOES NOT RESET THE NUMBERS IN HERE.

    The numbers that are used from this file are listed in the log: Modules\ServeAsSoldier\logs.
    The other settings are in the Mod Configuration Menu (MCM), or in Modules\ServeAsSoldier\ModConfiguration.xml if you do not use it.
-->
<MyBalance>

</MyBalance>
""";

    private static PlatformFilePath FilePath => new(EngineFilePaths.ConfigsPath + ("/" + ModInfo.ModuleId), FileName);

    // Called each time SaS_Balance.xml was read. Never throws: without a usable file the balance stays as it is.
    internal static void ApplyTo(Balance balance)
    {
        if (!FileHelper.FileExists(FilePath))
        {
            if (FileHelper.SaveFileString(FilePath, Explanation) != SaveResult.Success)
                SaSLogger.Warn($"{FileName} could not be created. Reason: {FileHelper.GetError()}");
            return;
        }

        if (FileHelper.GetFileContentString(FilePath) is { } text)
            Apply(balance, text);
        else
            SaSLogger.Warn($"{FileName} could not be opened, the numbers of {ModInfo.BalanceFileName} are used. Reason: {FileHelper.GetError()}");
    }

    // One wrong line is left out and logged, the others still count. Returns the changes for the log.
    internal static List<string> Apply(Balance balance, string text)
    {
        List<string> changes = [];
        XElement root;
        try
        {
            root = XDocument.Parse(text).Root!;
        }
        catch (XmlException ex)
        {
            SaSLogger.Warn($"{FileName} is broken, the numbers of {ModInfo.BalanceFileName} are used. Reason: {ex.Message}");
            return changes;
        }

        foreach (XElement element in root.Elements())
        {
            string name = element.Name.LocalName;
            if (typeof(Balance).GetField(name, BindingFlags.Instance | BindingFlags.Public) is not { } field)
            {
                SaSLogger.Warn($"{FileName}: there is no number {name} (any more), the line is ignored.");
                continue;
            }

            try
            {
                object before = field.GetValue(balance);
                object after = Parse(element.Value.Trim(), field.FieldType);
                field.SetValue(balance, after);
                if (!after.Equals(before))
                    changes.Add(string.Format(CultureInfo.InvariantCulture, "{0} {1} -> {2}", name, before, after));
            }
            catch (Exception ex) when (ex is FormatException or OverflowException or ArgumentException)
            {
                SaSLogger.Warn($"{FileName}: \"{element.Value}\" is not a valid value for {name}, the line is ignored.");
            }
        }

        // Always written: a player who forgot this file must find the reason why the numbers are not the normal ones.
        if (changes.Count > 0)
            SaSLogger.Log($"{FileName} in Documents changes {changes.Count} balance number(s): {string.Join(", ", changes)}. Delete that file to go back to the normal numbers.");
        return changes;
    }

    // The same notation as in SaS_Balance.xml: decimals with a dot, true / false, names for enums.
    private static object Parse(string value, Type type)
    {
        if (type == typeof(int))
            return XmlConvert.ToInt32(value);
        if (type == typeof(float))
            return XmlConvert.ToSingle(value);
        if (type == typeof(bool))
            return XmlConvert.ToBoolean(value);
        object parsed = Enum.Parse(type, value);
        return Enum.IsDefined(type, parsed) ? parsed : throw new FormatException();
    }
}
