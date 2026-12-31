using System;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Settlements;

namespace ServeAsSoldier.Core;

// Read-only facade over EnlistmentState. The only allowed form for enlist/tier checks.
internal static class EnlistRules
{
    internal static int OfficerTier => SubModule.Balance.OfficerTier;
    internal static int MaxTier => SubModule.Balance.MaxTier;
    internal static bool IsEnlisted => EnlistmentState.Lord != null;
    internal static bool IsOfficer => IsEnlisted && EnlistmentState.Tier >= OfficerTier;
    internal static bool IsMaxTier => IsEnlisted && EnlistmentState.Tier >= MaxTier;
    internal static bool HasTier(int tier) => IsEnlisted && EnlistmentState.Tier >= tier;
    // Pose for the regular bringing a promotion; null for anyone else.
    internal static string? PromotionSpeakerPose(CharacterObject character) =>
        IsEnlisted && character == EnlistmentState.PromotionSpeaker ? EnlistmentState.PromotionSpeakerPose : null;
    // Companion cap: tiers below OfficerTier get (tier - Balance.CompanionMinTier + 1) * CompanionsPerTier, never above the clan's limit; OfficerTier+ or not enlisted = the clan's limit.
    internal static int CompanionCapAt(int tier) => tier >= OfficerTier
        ? Clan.PlayerClan.CompanionLimit
        : Math.Min(Clan.PlayerClan.CompanionLimit, Math.Max(0, (tier - SubModule.Balance.CompanionMinTier + 1) * SubModule.Balance.CompanionsPerTier));
    internal static int CompanionCap => IsEnlisted ? CompanionCapAt(EnlistmentState.Tier) : Clan.PlayerClan.CompanionLimit;
    internal static bool CanHireCompanion => Clan.PlayerClan.Companions.Count < CompanionCap;
    // Term over: retirement is the honourable exit (ask for leave / abandon hidden); Zero = not started yet (service saved before terms existed).
    internal static bool IsTermServed => IsEnlisted && EnlistmentState.TermEndTime != CampaignTime.Zero && EnlistmentState.TermEndTime.IsPast;
    // Term served and no "Let me think on it" wait running.
    internal static bool IsRetirementOfferDue => IsTermServed && !EnlistmentState.RetirementAskTime.IsFuture;
    // Vanilla left the lord's own troops without any pay at the last pay-out (1 = nothing paid; he or his clan is short of gold): the player gets none either.
    internal static bool AreLordTroopsUnpaid => LordParty is { HasUnpaidWages: >= 1f };
    // No wage for Balance.LeaveUnpaidDays days in a row (0 = never): the lord lets him go for free (ask for leave). A served term has the retirement offer.
    internal static bool IsUnpaidLeaveOpen =>
        IsEnlisted && !IsTermServed && SubModule.Balance.LeaveUnpaidDays > 0 && EnlistmentState.UnpaidDays >= SubModule.Balance.LeaveUnpaidDays;
    internal static Hero? Lord => EnlistmentState.Lord;
    internal static MobileParty? LordParty => EnlistmentState.Lord?.PartyBelongedTo;
    internal static bool IsLordInBattle => LordParty?.MapEvent != null;
    // The lord's party is inside a town or castle under siege.
    internal static bool IsLordBesieged => LordParty?.CurrentSettlement is { IsUnderSiege: true };
    // Settlement visits (party_wait "Visit …").
    internal static bool CanVisitSettlements => IsEnlisted && EnlistmentState.Tier >= SubModule.Balance.VisitSettlementMinTier;
    // party_wait "Ride out as bait for bandits" (EnlistmentBehavior.BaitRun.cs).
    internal static bool CanBaitBandits => IsEnlisted && EnlistmentState.Tier >= SubModule.Balance.BaitMinTier;
    // party_wait "Attack enemy villagers" / "Attack the enemy caravan" (EnlistmentBehavior.Cavalry.cs).
    internal static bool CanRaidVillagers => IsEnlisted && EnlistmentState.Tier >= SubModule.Balance.CavalryVillagerMinTier;
    internal static bool CanRaidCaravans => IsEnlisted && EnlistmentState.Tier >= SubModule.Balance.CavalryCaravanMinTier;
    internal static bool IsVisitingSettlement => EnlistmentState.VisitedSettlement != null;
    // The settlement is the castle he visits with his lord (SaSSettlementAccessModel: no gate menu, no gate bribe).
    internal static bool IsVisitingCastle(Settlement settlement) =>
        IsEnlisted && settlement is { IsCastle: true } && settlement == EnlistmentState.VisitedSettlement;
    // The lord's town, castle or village if it can be visited: he is out of battle, no SaS event, no siege or battle there, village not looted.
    internal static Settlement? VisitableSettlement =>
        Lord?.CurrentSettlement is { } settlement && (settlement.IsTown || settlement.IsCastle || settlement.IsVillage) && !IsLordInBattle && !EnlistmentState.OngoingEvent
        && !settlement.IsUnderSiege && settlement.Party.MapEvent == null && settlement.Village?.VillageState != Village.VillageStates.Looted
            ? settlement
            : null;
    // The player's party is in the lord's MapEvent (joined his side or his army).
    internal static bool IsInLordBattle => LordParty?.MapEvent is { } battle && battle == MobileParty.MainParty.MapEvent;
    // The party leads SaS's temporary battle army (EnlistmentBehavior.CreateTempArmy).
    internal static bool IsTempArmyLeader(MobileParty party) =>
        IsEnlisted && EnlistmentState.TempArmy is { } army && army.LeaderParty == party && party.Army == army;
    // SaS's own war/peace sync (EnlistmentBehavior.UpdateDiplomacy / UndoDiplomacy) below OfficerTier: no popup, no chat-log line.
    internal static bool IsDiplomacySyncNoticeHidden => EnlistmentBehavior.IsSyncingDiplomacy && IsEnlisted && !IsOfficer;
    // A SaS random event is running (EnlistmentState.OngoingEvent).
    internal static bool IsEventRunning => IsEnlisted && EnlistmentState.OngoingEvent;
    // Random events: none running, the lord's party not in a battle (also a town entered while vanilla still finalizes the siege) nor in a besieged town or castle, the player not visiting a settlement or out on the map (bait run, cavalry sortie), and not within Balance.EventSiegeQuietHours of a siege assault his side won.
    internal static bool IsEventAllowed =>
        !EnlistmentState.OngoingEvent && !IsLordInBattle && !IsLordBesieged && !IsVisitingSettlement && !IsOutOnMap
        && EnlistmentState.SiegeWonTime.ElapsedHoursUntilNow >= SubModule.Balance.EventSiegeQuietHours;
    // Text for !IsEventAllowed (the events' StartError, printed by sas.event); sas.status shows which part holds.
    internal const string EventOnHoldReason = "Random events are on hold: one is running, the lord's party is in a battle or in a besieged town or castle, the player is visiting a settlement or out on a bait run or cavalry sortie, or the siege quiet hours are not over (see sas.status).";
    // party_wait "Ride out as bait for bandits" is running: the main party rides visibly on the map (EnlistmentBehavior.BaitRun.cs).
    internal static bool IsBaitRunning => EnlistmentBehavior.IsBaitRunning;
    // A villager / caravan sortie is running: the main party rides visibly on the map with the lord's horsemen (EnlistmentBehavior.Cavalry.cs).
    internal static bool IsSortieRunning => EnlistmentBehavior.IsSortieRunning;
    // Bait run or cavalry sortie: the main party is shown on the map, away from the lord.
    internal static bool IsOutOnMap => IsBaitRunning || IsSortieRunning;
    // The lord's settlement while the hidden main party waits outside it (no visit or SaS event inside, not out on the map); null otherwise or not enlisted.
    // Vanilla's settlement-only upkeep checks the party itself: SaS counts this stay instead (EnlistmentBehavior.SettlementStay, SaSPartyWageModel).
    internal static Settlement? StaySettlement =>
        Lord?.CurrentSettlement is { } settlement && MobileParty.MainParty.CurrentSettlement == null && !IsOutOnMap ? settlement : null;
    // Display only: the party the player and his party are shown as part of (battle results, encounter menu, tooltips, nameplates).
    // The cavalry detachment on a sortie, else the lord's party; none when not enlisted or on a bait run (the player's own party shows then).
    internal static MobileParty? HostParty => !IsEnlisted || IsBaitRunning ? null : EnlistmentBehavior.CavalryDetachment ?? LordParty;
    // The army shown in the bottom-right army panel: the lord's real army; none for SaS's temporary battle army or when not enlisted.
    internal static Army? ShownArmy => IsEnlisted && LordParty?.Army is { } army && army != EnlistmentState.TempArmy ? army : null;
    // HostParty while it fights in the main party's MapEvent on the main party's side.
    internal static PartyBase? BattleHostParty =>
        HostParty is { MapEvent: { } battle } host && battle == MobileParty.MainParty.MapEvent && host.Party.MapEventSide == PartyBase.MainParty.MapEventSide
            ? host.Party
            : null;
    // The player's own fight: a random event, bait run or sortie is running and the main party opened its side of the battle
    // (MapEventSide.LeaderParty = the party the side was created with). A battle the main party joined is the lord's.
    internal static bool IsOwnFight =>
        (IsEventRunning || IsOutOnMap) && PartyBase.MainParty.MapEventSide?.LeaderParty == PartyBase.MainParty;
}