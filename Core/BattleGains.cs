using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;

namespace ServeAsSoldier.Core;

// What the player's side gained in the main party's current battle (Missions\SoldierMission records it where it is given), listed on the battle results window
// (Patches\SPScoreboardVMPatch.cs). Display only, not saved. Starts over when the main party's battle changes; cleared on leaving service (EnlistmentState.Reset).
internal static class BattleGains
{
    private static MapEvent? _battle;

    internal static float KillRenown { get; private set; }
    // Service XP of hits and kills, perk shares included (PerkServiceXp). Reputation is apart (EnlistmentBehavior.BattleReputationFor).
    internal static int ServiceXp { get; private set; }
    internal static int HeadHunterGold { get; private set; }
    internal static int HeadHunterKills { get; private set; }
    internal static readonly Dictionary<PerkObject, float> PerkRenown = [];
    internal static readonly Dictionary<PerkObject, int> PerkServiceXp = [];
    // The player's paid kills by troop name: count and denars (EnlistmentBehavior.AddKillPay).
    internal static readonly Dictionary<string, (int Count, int Gold)> KillPay = [];

    internal static bool IsFor(MapEvent battle) => battle != null && _battle == battle;

    internal static void AddKillRenown(float renown)
    {
        Track();
        KillRenown += renown;
    }

    internal static void AddPerkRenown(PerkObject perk, float renown)
    {
        Track();
        PerkRenown.TryGetValue(perk, out float total);
        PerkRenown[perk] = total + renown;
    }

    internal static void AddServiceXp(int xp)
    {
        Track();
        ServiceXp += xp;
    }

    internal static void AddPerkServiceXp(PerkObject perk, int xp)
    {
        Track();
        PerkServiceXp.TryGetValue(perk, out int total);
        PerkServiceXp[perk] = total + xp;
    }

    internal static void AddHeadHunterGold(int gold)
    {
        Track();
        HeadHunterGold += gold;
        HeadHunterKills++;
    }

    internal static void AddKillPay(CharacterObject victim, int gold)
    {
        Track();
        string name = victim.Name.ToString();
        KillPay.TryGetValue(name, out (int Count, int Gold) total);
        KillPay[name] = (total.Count + 1, total.Gold + gold);
    }

    internal static void Clear()
    {
        _battle = null;
        KillRenown = 0f;
        ServiceXp = HeadHunterGold = HeadHunterKills = 0;
        PerkRenown.Clear();
        PerkServiceXp.Clear();
        KillPay.Clear();
    }

    private static void Track()
    {
        MapEvent? battle = MobileParty.MainParty?.MapEvent;
        if (battle == _battle)
            return;
        Clear();
        _battle = battle;
    }
}
