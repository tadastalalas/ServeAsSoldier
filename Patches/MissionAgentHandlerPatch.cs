using HarmonyLib;
using SandBox.Missions.MissionLogics;
using ServeAsSoldier.Core;
using TaleWorlds.CampaignSystem.Settlements.Locations;
// ReSharper disable UnusedType.Global
// ReSharper disable UnusedMember.Local

namespace ServeAsSoldier.Patches;

// SaS-FEATURE: Clear ambient NPCs from the lord's settlement locations when a mission ends (ghost/duplicate NPC fix) | gate: IsEnlisted | Postfix: vanilla clears its own lists first, then SaS clears LocationComplex characters
[HarmonyPatch(typeof(MissionAgentHandler), "OnEndMission")]
internal class MissionAgentHandlerOnEndMissionPatch
{
    private static void Postfix()
    {
        LocationComplex complex = EnlistRules.Lord?.CurrentSettlement?.LocationComplex;
        if (complex == null)
            return;

        foreach (Location location in complex.GetListOfLocations())
        {
            switch (location.StringId)
            {
                case "center":
                case "village_center":
                case "lordshall":
                case "prison":
                case "tavern":
                    location.RemoveAllCharacters(static x => !x.Character.IsHero);
                    break;
            }
        }
    }
}

// SaS-FEATURE: Skip usable-point/prop collection in SaS-launched missions (arena training incl. own-party training, tournament, rival-gang and town-robber fights) | gate: EnlistmentState.DisableProps (set only by SaS mission starts) | Prefix: the whole method must not run; there is nothing to post-process
[HarmonyPatch(typeof(MissionAgentHandler), "GetAllProps")]
internal class MissionAgentHandlerGetAllPropsPatch
{
    private static bool Prefix() => !EnlistmentState.DisableProps;
}