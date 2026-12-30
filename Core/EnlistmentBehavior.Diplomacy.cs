using System;
using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.ComponentInterfaces;
using TaleWorlds.Core;

namespace ServeAsSoldier.Core;

// SaS-FEATURE: Diplomacy sync — player clan's wars and peace follow the serving kingdom (on enlist, on every war/peace change, undone on leave; below OfficerTier its popups and chat-log lines are hidden) | gate: IsEnlisted
public partial class EnlistmentBehavior
{
    // Re-entrancy guard: our own DeclareWar/MakePeace calls raise the two listeners below.
    private static bool _updatingDiplomacy;
    // Read by EnlistRules.IsDiplomacySyncNoticeHidden.
    internal static bool IsSyncingDiplomacy => _updatingDiplomacy;

    private void OnWarDeclared(IFaction faction1, IFaction faction2, DeclareWarAction.DeclareWarDetail detail) => QueueDiplomacySync();

    private void OnMakePeace(IFaction faction1, IFaction faction2, MakePeaceAction.MakePeaceDetail detail) => QueueDiplomacySync();

    // Deferred one tick: DeclareWarAction/MakePeaceAction notify map-UI receivers that do not exist yet inside a dialog/event callback.
    private static void QueueDiplomacySync()
    {
        if (EnlistRules.IsEnlisted && !_updatingDiplomacy)
            SubModule.ExecuteActionOnNextTick(UpdateDiplomacy);
    }

    // Player clan ends up at war with exactly the factions the lord's faction is at war with: kingdoms and independent clans (rebels, minor factions).
    internal static void UpdateDiplomacy()
    {
        if (_updatingDiplomacy || EnlistRules.Lord?.MapFaction is not { } lordFaction)
            return;
        _updatingDiplomacy = true;
        try
        {
            IFaction playerFaction = Clan.PlayerClan.MapFaction;
            foreach (IFaction faction in WarFactionsSnapshot(playerFaction))
            {
                bool atWarWithLord = faction.IsAtWarWith(lordFaction);
                bool atWarWithPlayer = faction.IsAtWarWith(playerFaction);
                if (atWarWithLord && !atWarWithPlayer)
                    DeclareWarAction.ApplyByDefault(faction, playerFaction);
                else if (!atWarWithLord && atWarWithPlayer)
                    MakePeaceAction.Apply(faction, playerFaction);
            }
        }
        finally
        {
            _updatingDiplomacy = false;
        }
    }

    // Leave service (Lord still set): end every war the player clan holds against the lord's enemies.
    private static void UndoDiplomacy()
    {
        if (_updatingDiplomacy || EnlistRules.Lord?.MapFaction is not { } lordFaction)
            return;
        _updatingDiplomacy = true;
        try
        {
            IFaction playerFaction = Clan.PlayerClan.MapFaction;
            foreach (IFaction faction in WarFactionsSnapshot(playerFaction))
            {
                if (faction.IsAtWarWith(lordFaction) && faction.IsAtWarWith(playerFaction))
                    MakePeaceAction.Apply(playerFaction, faction);
            }
        }
        finally
        {
            _updatingDiplomacy = false;
        }
    }

    // Map-level factions whose war with the player clan can change: kingdoms and clans in no kingdom (a rebel clan is its own faction,
    // RebellionsCampaignBehavior: DeclareWarAction.ApplyByRebellion(clan, kingdom)). Not bandits and no constant war: vanilla's
    // DefaultDiplomacyModel keeps those at war whatever DeclareWar/MakePeace do.
    // Snapshot: DeclareWarAction and MakePeaceAction modify Campaign.Current.Factions, which breaks a live foreach.
    private static List<IFaction> WarFactionsSnapshot(IFaction playerFaction)
    {
        DiplomacyModel diplomacy = Campaign.Current.Models.DiplomacyModel;
        List<IFaction> factions = [];
        foreach (IFaction faction in Campaign.Current.Factions)
        {
            if (faction == playerFaction || faction.IsEliminated || faction.IsBanditFaction
                || faction is not ({ IsKingdomFaction: true } or Clan { Kingdom: null })
                || diplomacy.IsAtConstantWar(faction, playerFaction))
                continue;
            factions.Add(faction);
        }
        return factions;
    }
}
