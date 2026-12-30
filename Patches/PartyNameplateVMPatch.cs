using HarmonyLib;
using SandBox.ViewModelCollection.Nameplate;
using ServeAsSoldier.Core;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Localization;

// ReSharper disable UnusedType.Global
// ReSharper disable UnusedMember.Local
// ReSharper disable InconsistentNaming

namespace ServeAsSoldier.Patches;

// SaS-FEATURE: The lord's party nameplate keeps its normal look (no army icon, army colour or army name) while he leads SaS's temporary battle army | gate: IsEnlisted | Postfix: overrides the army binds vanilla recomputes on every refresh
[HarmonyPatch(typeof(PartyNameplateVM), nameof(PartyNameplateVM.RefreshDynamicProperties))]
internal class PartyNameplateVMPatch
{
    private static TextObject? _cachedName;
    private static string _cachedNameText = "";

    private static void Postfix(PartyNameplateVM __instance, ref bool ____isArmyBind, ref string ____factionColorBind, ref string ____fullNameBind)
    {
        if (__instance?.Party is not { } party || !EnlistRules.IsTempArmyLeader(party)) return;
        ____isArmyBind = false;
        ____factionColorBind = NonArmyColor(____factionColorBind);
        // Hot path: the hero keeps one name TextObject until renamed, so the string is rebuilt only then.
        TextObject name = party.LeaderHero?.Name ?? party.Name;
        if (!ReferenceEquals(name, _cachedName))
        {
            _cachedName = name;
            _cachedNameText = name.ToString();
        }
        ____fullNameBind = _cachedNameText;
    }

    private static string NonArmyColor(string color) =>
        color == PartyNameplateVM.PositiveArmyIndicator ? PartyNameplateVM.PositiveIndicator
        : color == PartyNameplateVM.NegativeArmyIndicator ? PartyNameplateVM.NegativeIndicator
        : color == PartyNameplateVM.AllianceArmyIndicator ? PartyNameplateVM.AllianceIndicator
        : color == PartyNameplateVM.NeutralArmyIndicator ? PartyNameplateVM.NeutralIndicator
        : color == PartyNameplateVM.MainPartyArmyIndicator ? PartyNameplateVM.MainPartyIndicator
        : color;
}