using System.Collections.Generic;
using ServeAsSoldier.Diagnostics;
using TaleWorlds.Core;
using TaleWorlds.ObjectSystem;

namespace ServeAsSoldier.Missions;

// Training kits checked against the loaded items (arena training, recruit training): a kit with a missing item gives way to the next one,
// the fighter's own weapons are the last fallback. Another mod can stop item loading part way (RBM Combat with Dell'Arte Della Guerra drops every later item, sas_training_* included).
// A kit = item ids for weapon slots 0–3, null = empty slot.
internal static class TrainingKits
{
    // The first kit whose items are all loaded; null = none, the fighter keeps his own weapons. Ids of skipped kits go to missing.
    internal static string?[]? FirstReady(List<string> missing, params string?[][] kits)
    {
        for (int i = 0; i < kits.Length; i++)
        {
            if (AddMissing(kits[i], missing) == 0)
                return kits[i];
        }
        return null;
    }

    // Per variant: preferred[i], else fallback[i] (same length); variants with neither are dropped. Same array when every preferred variant is ready.
    internal static string?[][] ReadyVariants(List<string> missing, string?[][] preferred, string?[][]? fallback = null)
    {
        List<string?[]> ready = new(preferred.Length);
        for (int i = 0; i < preferred.Length; i++)
        {
            string?[]? kit = fallback == null ? FirstReady(missing, preferred[i]) : FirstReady(missing, preferred[i], fallback[i]);
            if (kit != null)
                ready.Add(kit);
        }
        if (ready.Count != preferred.Length)
            return ready.ToArray();
        for (int i = 0; i < ready.Count; i++)
        {
            if (ready[i] != preferred[i])
                return ready.ToArray();
        }
        return preferred;
    }

    // A random kit; null when none is ready.
    internal static string?[]? Random(string?[][] kits) =>
        kits.Length == 0 ? null : kits[MBRandom.RandomInt(kits.Length)];

    // Weapon slots 0–3 from the kit; null kit = the weapons already in the equipment stay.
    internal static void Apply(Equipment equipment, string?[]? kit)
    {
        if (kit == null)
            return;
        for (EquipmentIndex slot = EquipmentIndex.WeaponItemBeginSlot; slot <= EquipmentIndex.Weapon3; slot++)
            equipment[slot] = Element(kit[(int)slot]);
    }

    internal static EquipmentElement Element(string? itemId) =>
        new(itemId == null ? null : MBObjectManager.Instance.GetObject<ItemObject>(itemId), null, null, false);

    // One log line per mission when a kit item is not loaded.
    internal static void WarnMissing(List<string> missing, string mission)
    {
        if (missing.Count > 0)
            SaSLogger.Warn($"{mission}: training items not loaded ({string.Join(", ", missing)}). Kits with them are skipped; fighters with no kit left keep their own weapons. Another mod stopped item loading part way (e.g. RBM Combat with Dell'Arte Della Guerra).");
    }

    // Missing or unfinished items of the kit, added to missing once each; returns how many the kit lacks.
    private static int AddMissing(string?[] kit, List<string> missing)
    {
        int count = 0;
        for (int i = 0; i < kit.Length; i++)
        {
            string? itemId = kit[i];
            if (itemId == null || MBObjectManager.Instance.GetObject<ItemObject>(itemId) is { IsReady: true })
                continue;
            count++;
            if (!missing.Contains(itemId))
                missing.Add(itemId);
        }
        return count;
    }
}
