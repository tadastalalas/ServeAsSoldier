using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Localization;

namespace ServeAsSoldier.Compat;

// Public: returned by SaSPublicApi.GetSnapshot to other mods. API contract (SaSPublicApi.ApiVersion): fields are only ever added, never renamed or removed.
public sealed class SaSServiceSnapshot
{
    // The commanding lord, his party (the hidden player travels inside it) and his faction.
    public Hero? Lord;
    public MobileParty? HostParty;
    public IFaction? Faction;
    // False while the player rides visibly on the map away from the lord (bait run, cavalry sortie).
    public bool IsPlayerInsideHostParty;
    public CampaignTime EnlistedSince;
    public int DaysServed;
    // Rank 1..MaxRank; officer from OfficerRank.
    public int Rank;
    public int MaxRank;
    public int OfficerRank;
    public bool IsOfficer;
    // Stable id ("private", "soldier", "corporal", "sergeant", "veteran", "captain", "champion") and the localized name.
    public string RankId = "";
    public TextObject? RankName;
    // Next rank when Xp goes over XpForNextRank; 0 at the top rank. RankStartXp: Xp on reaching this rank (API v2).
    public int Xp;
    public int XpForNextRank;
    public int RankStartXp;
    // Today's wage including a negotiated raise.
    public int DailyWage;
    // Stable id ("grunt_work", "quartermaster", ...) and the localized description shown in the camp menu.
    public string DutyId = "";
    public TextObject? DutyDescription;
    // Held back in reserve during the lord's current battle.
    public bool IsInReserve;
    // A SaS camp event (ambush, gang fight, ...) is running.
    public bool IsEventRunning;
    // Term served: retirement is the honourable way out; TermDaysLeft 0 then.
    public bool IsTermServed;
    public int TermDaysLeft;
}
