using ServeAsSoldier.Core;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.Core;
using TaleWorlds.Localization;

namespace ServeAsSoldier.Patches;

// Role duties (Scout, Quartermaster, Surgeon, Engineer, FirstMate, Navigator). The player is never written into the lord's seat:
// the Effective<Role> getters return him only where vanilla falls back to the lord (seat empty or its holder not in the party),
// so a member any mod puts in the seat always wins. EnlistmentBehavior.CheckRoleDuty (hourly) ends the duty when the seat is lost.
internal static class EnlistedPartyRole
{
    // Hot path (getter Postfix): duty compare first, then party identity, then vanilla's fallback.
    internal static void Override(MobileParty party, Duty duty, ref Hero result)
    {
        if (EnlistmentState.Duty != duty || party == null || EnlistRules.LordParty != party)
            return;
        if (result == party.LeaderHero)
            result = Hero.MainHero;
    }

    internal static PartyRole ToPartyRole(Duty duty) => duty switch
    {
        Duty.Scout => PartyRole.Scout,
        Duty.Quartermaster => PartyRole.Quartermaster,
        Duty.Surgeon => PartyRole.Surgeon,
        Duty.Engineer => PartyRole.Engineer,
        Duty.FirstMate => PartyRole.FirstMate,
        Duty.Navigator => PartyRole.Navigator,
        _ => PartyRole.None
    };

    internal static TextObject RoleName(PartyRole role) => role switch
    {
        PartyRole.Scout => Texts.RoleScout,
        PartyRole.Quartermaster => Texts.RoleQuartermaster,
        PartyRole.Surgeon => Texts.RoleSurgeon,
        PartyRole.Engineer => Texts.RoleEngineer,
        PartyRole.FirstMate => Texts.RoleFirstMate,
        PartyRole.Navigator => Texts.RoleNavigator,
        _ => new TextObject(string.Empty)
    };

    // Roles the game offers; War Sails adds FirstMate / Navigator through its ClanMemberPartyRoleModel.
    internal static bool IsAvailable(PartyRole role)
    {
        foreach (PartyRole assignable in Campaign.Current.Models.ClanMemberPartyRoleModel.GetAssignablePartyRoles())
        {
            if (assignable == role)
                return true;
        }
        return false;
    }

    internal static SkillObject? RelevantSkill(PartyRole role) =>
        Campaign.Current.Models.ClanMemberPartyRoleModel.GetRelevantSkillForPartyRole(role);

    // A party member other than the leader who really works the seat; null when the leader does it himself.
    internal static Hero? RealHolder(MobileParty party, PartyRole role)
    {
        Hero? holder = party.GetRoleHolder(role);
        return holder != null && holder != party.LeaderHero && holder.PartyBelongedTo == party ? holder : null;
    }

    // Null when the player may take or keep the role; otherwise the reason: role not offered, seat held, or the leader's skill not lower.
    internal static TextObject? BlockReason(MobileParty party, PartyRole role)
    {
        TextObject roleName = RoleName(role);
        if (!IsAvailable(role) || RelevantSkill(role) is not { } skill)
        {
            TextObject none = new TextObject(Texts.Ids.ThisPartyNeedsNo);
            none.SetTextVariable("ROLE", roleName);
            return none;
        }
        if (RealHolder(party, role) is { } holder)
        {
            TextObject held = new TextObject(Texts.Ids.AlreadyServesAsTheParty);
            held.SetTextVariable("HOLDER", holder.Name);
            held.SetTextVariable("ROLE", roleName);
            return held;
        }
        if (party.LeaderHero is not { } leader)
            return null;
        int leaderSkill = leader.GetSkillValue(skill);
        int playerSkill = Hero.MainHero.GetSkillValue(skill);
        if (leaderSkill < playerSkill)
            return null;
        TextObject better = new TextObject(Texts.Ids.IsABetterThanYou);
        better.SetTextVariable("LORD", leader.Name);
        better.SetTextVariable("ROLE", roleName);
        better.SetTextVariable("SKILL", skill.Name);
        better.SetTextVariable("LORD_SKILL", leaderSkill);
        better.SetTextVariable("PLAYER_SKILL", playerSkill);
        return better;
    }
}