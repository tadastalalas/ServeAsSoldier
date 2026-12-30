using ServeAsSoldier.Core;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Localization;

namespace ServeAsSoldier.Patches;

// Shared by the war/peace notification VM patches: returns the non-player faction when the
// notification was raised by SaS's diplomacy sync (one side is the player's faction), else null.
internal static class EnlistedDiplomacyNotification
{
    internal static IFaction OtherFaction(IFaction first, IFaction second)
    {
        if (!EnlistRules.IsEnlisted || first == null || second == null) return null;
        IFaction player = Clan.PlayerClan?.MapFaction;
        if (player == null) return null;
        if (first == player) return second;
        return second == player ? first : null;
    }

    internal static string Format(string template, string otherKey, IFaction other)
    {
        TextObject text = new(template);
        text.SetTextVariable("SERVING_KINGDOM", EnlistRules.Lord.MapFaction?.Name);
        text.SetTextVariable(otherKey, other.Name);
        return text.ToString();
    }
}