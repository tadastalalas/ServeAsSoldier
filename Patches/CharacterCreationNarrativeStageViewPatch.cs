using HarmonyLib;
using SandBox.GauntletUI.CharacterCreation;
using ServeAsSoldier.Behaviors;
using TaleWorlds.CampaignSystem.CharacterCreationContent;
using TaleWorlds.MountAndBlade;

namespace ServeAsSoldier.Patches;

// SaS-FEATURE: Allegiance screen (character creation): the leader and elite troop wear their kingdom's colours | gate: always | Postfix: vanilla colours every shown character with the start culture's colours
// Private CreateAgentVisual(NarrativeMenuCharacter, MatrixFrame), checked against 1.5.7. Re-check on a new game version.
[HarmonyPatch(typeof(CharacterCreationNarrativeStageView), "CreateAgentVisual")]
internal class CharacterCreationNarrativeStageViewPatch
{
    private static void Postfix(NarrativeMenuCharacter character, AgentVisualsData __result)
    {
        if (__result != null && character != null && StartingOptions.TryGetPreviewColors(character.StringId, out uint color1, out uint color2))
            __result.ClothColor1(color1).ClothColor2(color2);
    }
}
