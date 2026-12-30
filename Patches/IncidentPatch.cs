using HarmonyLib;
using ServeAsSoldier.Core;
using TaleWorlds.CampaignSystem.CampaignBehaviors;
using TaleWorlds.CampaignSystem.Incidents;
using TaleWorlds.CampaignSystem.Party;
// ReSharper disable UnusedType.Global
// ReSharper disable UnusedMember.Local
// ReSharper disable InconsistentNaming

namespace ServeAsSoldier.Patches;

// SaS-FEATURE: The game's map events ("Rooster theft", "Mining", "Drift ice" …) stay away from an enlisted player, except those about his own workshops and fiefs; sea events also stay away from a player without a ship (War Sails crash) | gate: IsEnlisted, sea events always | Prefix: vanilla's conditions must not run, War Sails' own throw without a ship (PartyBase.FlagShip on an empty list)
// Every event passes here twice: when one is picked (IncidentManager.GetOccurableEventsForTrigger) and right before it is shown (Campaign.RealTick).
[HarmonyPatch(typeof(Incident), nameof(Incident.CanIncidentBeInvoked))]
internal class IncidentPatch
{
    // NavalDLC.CampaignBehaviors.NavalIncidentsCampaignBehaviour.IncidentTrigger; SaS does not reference NavalDLC.
    private const string LeavingPort = "LeavingPort";
    private const string LeavingEncounterAtSea = "LeavingEncounterAtSea";
    private const string LeavingNavalBattle = "LeavingNavalBattle";

    private static bool Prefix(Incident __instance, ref bool __result)
    {
        // Not gated on the service: it can end in the same naval battle, and then the player still has no ship.
        if (EnlistRules.IsEnlisted ? IsOwnProperty(__instance) : !IsSeaEvent(__instance) || MobileParty.MainParty.Ships.Count > 0)
            return true;

        __result = false;
        return false;
    }

    // All others are written for the commander of a party: his men, stores, camp and siege. Those are the lord's.
    private static bool IsOwnProperty(Incident incident) =>
        incident.TypeId is IncidentsCampaignBehaviour.IncidentType.Workshop or IncidentsCampaignBehaviour.IncidentType.FiefManagement;

    private static bool IsSeaEvent(Incident incident) =>
        incident.Trigger is { } trigger
        && (trigger.HasTrigger(LeavingPort) || trigger.HasTrigger(LeavingEncounterAtSea) || trigger.HasTrigger(LeavingNavalBattle));
}
