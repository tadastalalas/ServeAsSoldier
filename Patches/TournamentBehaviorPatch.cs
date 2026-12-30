using HarmonyLib;
using SandBox.Tournaments.MissionLogics;
using ServeAsSoldier.Compat;
using ServeAsSoldier.Core;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.TournamentGames;
// ReSharper disable UnusedType.Global
// ReSharper disable UnusedMember.Local

namespace ServeAsSoldier.Patches;

// SaS-FEATURE: Tournament won by the player or a clan member while enlisted → kingdom reputation (+ lord reputation when the served lord is in that town) + service XP; the prize is left to the game (TournamentManager.GivePrizeToWinner puts it into the party inventory) | gate: IsEnlisted | Postfix: reads the winner after vanilla resolves the match
// Winner is only set on the final match, so this effectively fires once per tournament.
[HarmonyPatch(typeof(TournamentBehavior), "EndCurrentMatch")]
internal class TournamentBehaviorPatch
{
    private const int DuelistWinXp = 300;

    private static void Postfix(TournamentBehavior __instance)
    {
        if (!EnlistRules.IsEnlisted || __instance == null) return;

        // The field is _tournamentGame (1.5.7); the public TournamentGame property is used instead of a ___field injection.
        TournamentGame game = __instance.TournamentGame;
        if (game?.Prize == null) return;

        Hero winner = __instance.Winner?.Character?.HeroObject;
        if (winner == null || winner.Clan != Clan.PlayerClan) return;

        Balance b = SubModule.Balance;
        bool duelist = winner.GetPerkValue(DefaultPerks.OneHanded.Duelist);
        int xp = duelist ? (int)(b.TournamentWinXp * b.PerkDuelistTournamentXpFactor) : b.TournamentWinXp;
        Hero lord = EnlistRules.Lord!;
        EnlistmentBehavior.GainKingdomReputation(lord.MapFaction, b.TournamentKingdomReputation);
        if (game.Town?.Settlement is { } town && lord.CurrentSettlement == town)
            EnlistmentBehavior.GainLordReputation(lord, b.TournamentLordReputation);
        EnlistmentBehavior.AddServiceXp(xp, SaSApiHooks.XpTournament);
        if (duelist)
            PerkMessages.ShowServiceXp(winner, DefaultPerks.OneHanded.Duelist, xp - b.TournamentWinXp);
    }
}