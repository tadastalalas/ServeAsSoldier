using System.Collections.Generic;
using System.Globalization;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;
using TaleWorlds.MountAndBlade;

namespace ServeAsSoldier.Core;

// SaS-FEATURE: Chat line naming the perk each time an SaS perk effect is applied (another clan hero's perk with his name); frequent effects (hits, battle reputation, Corps-a-corps service XP, Peasant Leader training progress) added up into one line per perk when the mission ends, or on the next tick outside missions | gate: setting:ShowPerkMessages
internal static class PerkMessages
{
    private enum Kind
    {
        Renown,
        LordReputation,
        SkillXpHits,
        ServiceXp,
        TrainingProgress,
    }

    private sealed class Tally(Hero owner, PerkObject perk, Kind kind, Hero? lord)
    {
        internal readonly Hero Owner = owner;
        internal readonly PerkObject Perk = perk;
        internal readonly Kind Kind = kind;
        internal readonly Hero? Lord = lord;
        internal float Amount;
        internal int Count;
    }

    private static readonly Color MessageColor = Colors.Cyan;
    private static readonly List<Tally> _tallies = [];
    private static bool _flushQueued;

    private static bool Enabled => SubModule.Settings.ShowPerkMessages;

    internal static void ShowRenown(Hero owner, PerkObject perk, float amount)
    {
        if (Enabled && amount > 0f)
            Display(RenownText(Label(owner, perk), amount));
    }

    internal static void ShowGold(Hero owner, PerkObject perk, int amount)
    {
        if (Enabled && amount > 0)
            Display(AmountText(Texts.Ids.PerkMessageGold, Label(owner, perk), amount));
    }

    internal static void ShowServiceXp(Hero owner, PerkObject perk, int amount)
    {
        if (Enabled && amount > 0)
            Display(AmountText(Texts.Ids.PerkMessageServiceXp, Label(owner, perk), amount));
    }

    internal static void ShowRelation(PerkObject perk, Hero lord, int amount)
    {
        if (Enabled && amount > 0)
            Display(AmountText(Texts.Ids.PerkMessageRelation, perk.Name, amount).SetTextVariable("LORD", lord.Name));
    }

    internal static void ShowTroopXp(PerkObject perk, Hero lord, int amount)
    {
        if (Enabled && amount > 0)
            Display(AmountText(Texts.Ids.PerkMessageTroopXp, perk.Name, amount).SetTextVariable("LORD", lord.Name));
    }

    internal static void AddRenown(Hero owner, PerkObject perk, float amount)
    {
        if (Enabled && amount > 0f)
            Add(owner, perk, Kind.Renown, null, amount);
    }

    // The player's reputation perks (Young and Respectful, In Bloom, Camaraderie).
    internal static void AddLordReputation(PerkObject perk, Hero lord, int amount)
    {
        if (Enabled && amount > 0)
            Add(Hero.MainHero, perk, Kind.LordReputation, lord, amount);
    }

    internal static void AddSkillXpHit(Hero owner, PerkObject perk)
    {
        if (Enabled)
            Add(owner, perk, Kind.SkillXpHits, null, 0f);
    }

    // Corps-a-corps: bonus service XP per melee hit / kill.
    internal static void AddServiceXp(Hero owner, PerkObject perk, int amount)
    {
        if (Enabled && amount > 0)
            Add(owner, perk, Kind.ServiceXp, null, amount);
    }

    // Peasant Leader: bonus progress per hit / kill in the recruit-training event.
    internal static void AddTrainingProgress(PerkObject perk, int amount)
    {
        if (Enabled && amount > 0)
            Add(Hero.MainHero, perk, Kind.TrainingProgress, null, amount);
    }

    internal static void ShowSkillXp(Hero owner, PerkObject perk, SkillObject skill, int amount)
    {
        if (Enabled && amount > 0)
            Display(AmountText(Texts.Ids.PerkMessageSkillXp, Label(owner, perk), amount).SetTextVariable("SKILL", skill.Name));
    }

    internal static void ShowEasierArguments(PerkObject perk)
    {
        if (Enabled)
            Display(new TextObject(Texts.Ids.PerkMessageEasierArguments).SetTextVariable("PERK", perk.Name));
    }

    // One line per tally; called when a mission ends (SoldierMission.OnEndMission) and on the tick after a tally outside missions.
    internal static void Flush()
    {
        _flushQueued = false;
        for (int i = 0; i < _tallies.Count; i++)
        {
            Tally tally = _tallies[i];
            TextObject label = Label(tally.Owner, tally.Perk);
            switch (tally.Kind)
            {
                case Kind.Renown:
                    if (tally.Count > 1)
                        label = new TextObject(Texts.Ids.PerkMessageTimes).SetTextVariable("PERK", label).SetTextVariable("COUNT", tally.Count);
                    Display(RenownText(label, tally.Amount));
                    break;
                case Kind.LordReputation:
                    Display(AmountText(Texts.Ids.PerkMessageLordReputation, label, (int)tally.Amount).SetTextVariable("LORD", tally.Lord!.Name));
                    break;
                case Kind.SkillXpHits:
                    Display(new TextObject(Texts.Ids.PerkMessageSkillXpHits).SetTextVariable("PERK", label).SetTextVariable("COUNT", tally.Count));
                    break;
                case Kind.ServiceXp:
                    Display(AmountText(Texts.Ids.PerkMessageServiceXp, label, (int)tally.Amount));
                    break;
                case Kind.TrainingProgress:
                    Display(AmountText(Texts.Ids.PerkMessageTrainingProgress, label, (int)tally.Amount));
                    break;
            }
        }
        _tallies.Clear();
    }

    // Game end: the queued flush is dropped with SubModule's queue, and tallies belong to the game that made them.
    internal static void Clear()
    {
        _tallies.Clear();
        _flushQueued = false;
    }

    private static void Add(Hero owner, PerkObject perk, Kind kind, Hero? lord, float amount)
    {
        Tally? tally = null;
        for (int i = 0; i < _tallies.Count; i++)
        {
            Tally t = _tallies[i];
            if (t.Owner == owner && t.Perk == perk && t.Kind == kind && t.Lord == lord)
            {
                tally = t;
                break;
            }
        }
        if (tally == null)
        {
            tally = new Tally(owner, perk, kind, lord);
            _tallies.Add(tally);
        }
        tally.Amount += amount;
        tally.Count++;
        if (Mission.Current == null && !_flushQueued)
        {
            _flushQueued = true;
            SubModule.ExecuteActionOnNextTick(Flush);
        }
    }

    // The player's perk by its name; another hero's (companion) as "Perk (Name)".
    private static TextObject Label(Hero owner, PerkObject perk) =>
        owner == Hero.MainHero ? perk.Name : new TextObject(Texts.Ids.PerkMessageOtherHero).SetTextVariable("PERK", perk.Name).SetTextVariable("HERO", owner.Name);

    private static TextObject RenownText(TextObject label, float amount) =>
        new TextObject(Texts.Ids.PerkMessageRenown).SetTextVariable("PERK", label).SetTextVariable("AMOUNT", amount.ToString("0.##", CultureInfo.InvariantCulture));

    private static TextObject AmountText(string id, TextObject label, int amount) =>
        new TextObject(id).SetTextVariable("PERK", label).SetTextVariable("AMOUNT", amount);

    private static void Display(TextObject text) =>
        InformationManager.DisplayMessage(new InformationMessage(text.ToString(), MessageColor));
}
