using HarmonyLib;
using SandBox.View.Map;
using ServeAsSoldier.Core;
using TaleWorlds.CampaignSystem.Conversation;
using TaleWorlds.CampaignSystem.Settlements;
using TaleWorlds.CampaignSystem.Settlements.Locations;

namespace ServeAsSoldier.Patches;

// SaS-FEATURE: Map talks show the place the partner is in: the keep for lords in a town or castle, its streets for the lord's men | gate: IsEnlisted | Prefix: vanilla takes the settlement from the main hero (hidden party, outside) and the room from LocationComplex.Current (set only while the player visits), so it falls back to open terrain; both arguments are filled in before the data object is made (its setters are private)
// Only caller: GauntletMapConversationView.CreateConversationTableau, once per talk. CreateFrom checked against 1.5.7.
[HarmonyPatch(typeof(MapConversationTableauData), nameof(MapConversationTableauData.CreateFrom))]
internal class MapConversationTableauDataPatch
{
    private static void Prefix(ConversationCharacterData conversationPartnerData, ref Settlement settlement, ref string locationId)
    {
        // During a visit vanilla knows both.
        if (!EnlistRules.IsEnlisted || LocationComplex.Current != null)
            return;
        settlement ??= TalkPlace.SettlementOf(conversationPartnerData.Character)!;
        // Main party inside without a visit (arena, random event): vanilla has the settlement but no room.
        if (settlement is { IsFortification: true })
            locationId ??= TalkPlace.RoomOf(conversationPartnerData.Character, settlement)!;
    }
}
