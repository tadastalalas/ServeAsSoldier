using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using ServeAsSoldier.Core;
using ServeAsSoldier.Diagnostics;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Actions;
using TaleWorlds.CampaignSystem.Conversation;
using TaleWorlds.CampaignSystem.Encounters;
using TaleWorlds.CampaignSystem.MapEvents;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;

// ReSharper disable UnusedType.Global
// ReSharper disable UnusedMember.Local

namespace ServeAsSoldier.Patches;

// SaS-FEATURE: No loot screens after battle while enlisted (troops/prisoners/items/ships go to the lord) | gate: IsEnlisted | Prefix: vanilla opens the party screen and advances EncounterState inside the method, so it must be skipped and the state forced to End
[HarmonyPatch(typeof(PlayerEncounter), "DoLootMembersAndPrisonersOfParty")]
internal class PlayerEncounterPatch
{
    // EncounterState setter is private; write the backing field directly.
    private static readonly AccessTools.FieldRef<PlayerEncounter, PlayerEncounterState> MapEventState =
        AccessTools.FieldRefAccess<PlayerEncounter, PlayerEncounterState>("_mapEventState");

    private static bool Prefix(PlayerEncounter __instance)
    {
        if (!EnlistRules.IsEnlisted || __instance == null)
            return true;

        MapEventState(__instance) = PlayerEncounterState.End;
        return false;
    }
}

// SaS-FEATURE: Enlisted player stays in the lord's unfinished naval battle (after a naval mission or a save load) instead of being kicked out and rafted for owning no ship | gate: IsEnlisted | Transpiler: only the method's own MobileParty.MainParty.Ships.Count check changes; a Prefix would have to copy the whole method, and other shipless parties must still be removed
// PlayerEncounter.DoWait hands this part to the map event's component; the check sits in the field battle component.
[HarmonyPatch(typeof(FieldBattleEventComponent), nameof(FieldBattleEventComponent.UpdatePlayerEncounterState))]
internal class PlayerEncounterDoWaitPatch
{
    private const string TargetName = "FieldBattleEventComponent.UpdatePlayerEncounterState";

    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        MethodInfo getMainParty = AccessTools.PropertyGetter(typeof(MobileParty), nameof(MobileParty.MainParty));
        MethodInfo getShips = AccessTools.PropertyGetter(typeof(MobileParty), nameof(MobileParty.Ships));
        MethodInfo helper = AccessTools.Method(typeof(PlayerEncounterDoWaitPatch), nameof(MainPartyShipCount));

        List<CodeInstruction> codes = [.. instructions];
        int replaced = 0;

        // `MobileParty.MainParty.Ships.Count` → `MainPartyShipCount(MobileParty.MainParty)`.
        for (int i = 0; i < codes.Count - 2; i++)
        {
            if (!codes[i].Calls(getMainParty) || !codes[i + 1].Calls(getShips) || !IsGetCount(codes[i + 2]))
                continue;

            codes[i + 1] = new CodeInstruction(OpCodes.Call, helper).WithLabels(codes[i + 1].labels).WithBlocks(codes[i + 1].blocks);
            codes.RemoveAt(i + 2);
            replaced++;
        }

        if (replaced != 1)
            SaSLogger.Warn($"{TargetName}: expected 1 MobileParty.MainParty.Ships.Count site, patched {replaced}. Verify IL against current game version.");

        return codes;
    }

    private static bool IsGetCount(CodeInstruction code) => code.operand is MethodInfo method && method.Name == "get_Count";

    // Shipless is normal while enlisted: the player sails on the lord's ships.
    private static int MainPartyShipCount(MobileParty party)
    {
        int count = party?.Ships.Count ?? 0;
        return count == 0 && EnlistRules.IsEnlisted ? 1 : count;
    }
}

// SaS-FEATURE: After the lord's battle at a village the enlisted player does not start his own raid / forced volunteers / forced supplies (hostile action, loot, raiding_village) | gate: IsEnlisted | Prefix: DoEnd starts them for the encounter's attacker, which SaS's join makes the player; for these map events the rest of DoEnd is only Finish(true), done here
[HarmonyPatch(typeof(PlayerEncounter), "DoEnd")]
internal class PlayerEncounterDoEndPatch
{
    private static bool Prefix(PlayerEncounter __instance, MapEvent ____mapEvent, ref bool ____stateHandled)
    {
        if (!EnlistRules.IsEnlisted || __instance == null
                                    || ____mapEvent is not { } mapEvent || !(mapEvent.IsRaid || mapEvent.IsForcingVolunteers || mapEvent.IsForcingSupplies))
            return true;

        ____stateHandled = true;
        // Vanilla keeps the encounter open after a simulated battle the player's side did not win.
        if (__instance.BattleSimulation == null || mapEvent.WinningSide == mapEvent.PlayerSide)
            PlayerEncounter.Finish(true);
        return false;
    }
}

// SaS-FEATURE: No conversation with heroes captured in the lord's battle (lords, bandit militia leaders); the lord takes them prisoner | gate: IsEnlisted | Prefix: empties the player's hero prisoner share before vanilla builds its CapturedLord conversation list from it
[HarmonyPatch(typeof(PlayerEncounter), "DoCaptureHeroes")]
internal class PlayerEncounterDoCaptureHeroesPatch
{
    private static void Prefix(PlayerEncounter __instance)
    {
        if (!EnlistRules.IsEnlisted || __instance?.RosterToReceiveLootPrisoners == null || EnlistRules.LordParty is not { } lordParty)
            return;

        List<TroopRosterElement> heroes = [.. __instance.RosterToReceiveLootPrisoners.RemoveIf(element => element.Character.IsHero)];
        for (int i = 0; i < heroes.Count; i++)
        {
            if (heroes[i].Character.HeroObject is { IsAlive: true } hero)
                TakePrisonerAction.Apply(lordParty.Party, hero);
        }
    }
}

// SaS-FEATURE: No conversation with prisoners freed in the lord's battle; the lord's enemies (bandit militia leaders included) become his prisoners, the rest are released, player-clan heroes stay vanilla | gate: IsEnlisted | Prefix: empties the player's hero member share before vanilla builds its FreeOrCapturePrisonerHero conversation list from it
[HarmonyPatch(typeof(PlayerEncounter), "DoFreeOrCapturePrisonerHeroes")]
internal class PlayerEncounterDoFreeOrCapturePrisonerHeroesPatch
{
    private static void Prefix(PlayerEncounter __instance)
    {
        if (!EnlistRules.IsEnlisted || __instance?.RosterToReceiveLootMembers == null || EnlistRules.LordParty is not { } lordParty)
            return;

        List<TroopRosterElement> heroes = [.. __instance.RosterToReceiveLootMembers.RemoveIf(IsFreedPrisonerHero)];
        for (int i = 0; i < heroes.Count; i++)
        {
            if (heroes[i].Character.HeroObject is not { IsAlive: true, IsPrisoner: true } hero)
                continue;

            if (hero.MapFaction != null && FactionManager.IsAtWarAgainstFaction(hero.MapFaction, lordParty.MapFaction))
                TakePrisonerAction.Apply(lordParty.Party, hero);
            else
                EndCaptivityAction.ApplyByReleasedAfterBattle(hero);
        }
    }

    // Vanilla's filter minus the player's clan, whose freed heroes keep the vanilla conversation.
    private static bool IsFreedPrisonerHero(TroopRosterElement element) =>
        element.Character.HeroObject is { } hero && hero.PartyBelongedToAsPrisoner != PartyBase.MainParty && hero.Clan != Clan.PlayerClan;
}

// SaS-FEATURE: No thank-you conversation from allied lords the lord's party helped in battle (the soldier did not lead the rescue) | gate: IsEnlisted | Postfix: empties the helped-heroes list right after vanilla builds it, so its next call goes straight to CaptureHeroes
[HarmonyPatch(typeof(PlayerEncounter), "DoPlayerVictory")]
internal class PlayerEncounterDoPlayerVictoryPatch
{
    private static void Postfix(List<Hero> ____helpedHeroes)
    {
        if (EnlistRules.IsEnlisted)
            ____helpedHeroes?.Clear();
    }
}

// SaS-FEATURE: No crash when a party with no leader and no troops left (e.g. beaten bandits) meets the briefly active main party after the lord's battle | gate: IsEnlisted | Prefix: vanilla opens the conversation with the null ConversationHelper.GetConversationCharacterPartyLeader result inside the method (NRE in GauntletMapConversationView.CreateConversationTableau), so it must be skipped; the encounter is closed on the next tick
[HarmonyPatch(typeof(PlayerEncounter), "DoMeetingInternal")]
internal class PlayerEncounterDoMeetingInternalPatch
{
    private static bool Prefix(PartyBase ____encounteredParty)
    {
        if (!EnlistRules.IsEnlisted || ____encounteredParty is not { IsMobile: true } party
                                    || ConversationHelper.GetConversationCharacterPartyLeader(party) != null)
            return true;
        SaSLogger.Warn($"Meeting with {party.Name} skipped: the party has no leader and no troops; encounter closed.");
        SubModule.ExecuteActionOnNextTick(CloseEncounter);
        return false;
    }

    private static void CloseEncounter()
    {
        if (PlayerEncounter.Current != null && MobileParty.MainParty.MapEvent == null)
            PlayerEncounter.Finish(true);
    }
}