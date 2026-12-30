using System;
using System.Collections.Generic;
using Helpers;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.CharacterDevelopment;
using TaleWorlds.CampaignSystem.ComponentInterfaces;
using TaleWorlds.CampaignSystem.Conversation;
using TaleWorlds.CampaignSystem.Conversation.Persuasion;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace ServeAsSoldier.Core;

// SaS-FEATURE: Persuasion talks with the lord on vanilla's persuasion system (progress bar, success chance on every argument, skill XP for the arguments of a won talk): pay bargain (Bargain.cs), plea when caught deserting (Desertion.cs), plea for an early discharge (Enlist.cs), reform-party talk (Reform.cs). Three rounds: the lord raises an objection drawn from his traits and the situation, the player answers with one of three arguments (Charm, Trade, Leadership, Tactics or Roguery; the lord's traits make each easier or harder; relation gives a head start; the player's Public Speaker makes every argument easier); a critical failure ends the talk at once | gate: always (each topic gates its own start)
// Flow: a topic start line → PersuasionRoundToken. There the lord either raises the next objection (→ arguments → reaction → round again)
// or one of the topic's exit lines takes over, chosen by PersuasionStage.
public partial class EnlistmentBehavior
{
    private enum PersuasionTopic { None, Enlist, Reenlist, DesertionPlea, DischargePlea, Reform }
    private enum PersuasionStage { Objection, Won, Lost, Blunder }

    private const string PersuasionRoundToken = "sas_persuasion_round";
    private const string PersuasionArgumentsToken = "sas_persuasion_arguments";
    private const string PersuasionReactionToken = "sas_persuasion_reaction";
    private const int PersuasionArgumentCount = 3;

    // Talk in progress (not saved: a conversation cannot be saved). Cleared by FinishPersuasionTalk or when the conversation ends.
    private static PersuasionTopic _persuasionTopic;
    private static List<PersuasionTask> _persuasionRounds = [];
    private static PersuasionDifficulty _persuasionDifficulty;
    private static bool _persuasionBlunder;

    private static bool IsPersuasionActive => _persuasionTopic != PersuasionTopic.None && ConversationManager.GetPersuasionIsActive();

    private void AddPersuasionLines(CampaignGameStarter starter)
    {
        starter.AddDialogLine("sas_persuasion_objection", PersuasionRoundToken, PersuasionArgumentsToken, Texts.Ids.RawPersuasionObjection, sas_persuasion_objection_on_condition, null);
        for (int i = 0; i < PersuasionArgumentCount; i++)
        {
            int index = i;
            starter.AddPlayerLine("sas_persuasion_argument_" + index, PersuasionArgumentsToken, PersuasionReactionToken, Texts.Ids.NoTranslation + "{" + ArgumentVariable(index) + "}",
                () => sas_persuasion_argument_on_condition(index), () => sas_persuasion_argument_on_consequence(index), 100,
                (out TextObject? explanation) => sas_persuasion_argument_on_clickable_condition(index, out explanation), () => sas_persuasion_argument_on_persuasion_option(index));
        }
        starter.AddPlayerLine("sas_persuasion_give_up", PersuasionArgumentsToken, PersuasionRoundToken, Texts.Ids.PersuasionGiveUp, sas_persuasion_give_up_on_condition, sas_persuasion_give_up_on_consequence);
        starter.AddDialogLine("sas_persuasion_reaction", PersuasionReactionToken, PersuasionRoundToken, Texts.Ids.RawPersuasionReaction, sas_persuasion_reaction_on_condition, sas_persuasion_reaction_on_consequence);
    }

    private static string ArgumentVariable(int index) => "SAS_PERSUASION_ARGUMENT_" + index;

    // Initial progress from the lord's relation (vanilla PersuasionModel.CalculateInitialPersuasionProgress).
    private static void StartPersuasionTalk(PersuasionTopic topic, Hero lord, List<PersuasionTask> rounds, float goal, PersuasionDifficulty difficulty)
    {
        Balance b = SubModule.Balance;
        _persuasionTopic = topic;
        _persuasionRounds = rounds;
        _persuasionDifficulty = difficulty;
        _persuasionBlunder = false;
        float startProgress = Campaign.Current.Models.PersuasionModel.CalculateInitialPersuasionProgress(lord.CharacterObject, goal, b.PersuasionSuccessValue);
        ConversationManager.StartPersuasion(goal, b.PersuasionSuccessValue, b.PersuasionFailValue, b.PersuasionCriticalSuccessValue, b.PersuasionCriticalFailValue, startProgress, difficulty);
        Campaign.Current.ConversationManager.ConversationEndOneShot += EndPersuasionTalk;
        if (PublicSpeakerSteps() > 0)
            PerkMessages.ShowEasierArguments(DefaultPerks.Charm.PublicSpeaker);
    }

    // Exit lines call this from their consequence; won = skill XP for the arguments that landed.
    private static void FinishPersuasionTalk(bool won)
    {
        if (won && IsPersuasionActive)
            GrantPersuasionXp();
        EndPersuasionTalk();
    }

    private static void EndPersuasionTalk()
    {
        if (_persuasionTopic == PersuasionTopic.None)
            return;
        _persuasionTopic = PersuasionTopic.None;
        _persuasionRounds = [];
        _persuasionBlunder = false;
        ConversationManager.EndPersuasion();
    }

    // Gate of every exit line: this topic's talk is running and has reached this stage.
    private static bool IsPersuasionStage(PersuasionTopic topic, PersuasionStage stage) =>
        _persuasionTopic == topic && IsPersuasionActive && CurrentPersuasionStage() == stage;

    // Blunder first; convinced → Won at once, rounds left or not; else Objection while rounds are left, then Lost.
    // Only an argument may lead into the next objection: while a persuasion is active, vanilla's conversation screen
    // (MissionConversationVM.OnConversationContinue) waits for an argument's result before it redraws, so any other answer would lock every option.
    private static PersuasionStage CurrentPersuasionStage()
    {
        if (_persuasionBlunder)
            return PersuasionStage.Blunder;
        if (ConversationManager.GetPersuasionProgressSatisfied())
            return PersuasionStage.Won;
        return CurrentPersuasionRound() != null ? PersuasionStage.Objection : PersuasionStage.Lost;
    }

    // First round with an argument left; null once every round is spent.
    private static PersuasionTask? CurrentPersuasionRound()
    {
        for (int i = 0; i < _persuasionRounds.Count; i++)
        {
            MBList<PersuasionOptionArgs> options = _persuasionRounds[i].Options;
            for (int j = 0; j < options.Count; j++)
            {
                if (!options[j].IsBlocked)
                    return _persuasionRounds[i];
            }
        }
        return null;
    }

    private static PersuasionTask? FindPersuasionRound(PersuasionOptionArgs option)
    {
        for (int i = 0; i < _persuasionRounds.Count; i++)
        {
            if (_persuasionRounds[i].Options.Contains(option))
                return _persuasionRounds[i];
        }
        return null;
    }

    private static void BlockAllPersuasionRounds()
    {
        for (int i = 0; i < _persuasionRounds.Count; i++)
            _persuasionRounds[i].BlockAllOptions();
    }

    private static Tuple<PersuasionOptionArgs, PersuasionOptionResult>? LastPersuasionChoice()
    {
        Tuple<PersuasionOptionArgs, PersuasionOptionResult>? last = null;
        foreach (Tuple<PersuasionOptionArgs, PersuasionOptionResult> chosen in ConversationManager.GetPersuasionChosenOptions())
            last = chosen;
        return last;
    }

    private static bool HasCriticalPersuasionSuccess()
    {
        foreach (Tuple<PersuasionOptionArgs, PersuasionOptionResult> chosen in ConversationManager.GetPersuasionChosenOptions())
        {
            if (chosen.Item2 == PersuasionOptionResult.CriticalSuccess)
                return true;
        }
        return false;
    }

    // How soon the lord was convinced: 1 = by the first round's argument (or on relation alone), 0 = only in the last round.
    // Every SaS argument spends its round, so the arguments chosen = the rounds argued.
    private static float PersuasionSpeed()
    {
        int argued = 0;
        foreach (Tuple<PersuasionOptionArgs, PersuasionOptionResult> _ in ConversationManager.GetPersuasionChosenOptions())
            argued++;
        int rounds = _persuasionRounds.Count;
        return rounds <= 1 ? 1f : MBMath.ClampFloat((rounds - argued) / (float)(rounds - 1), 0f, 1f);
    }

    // As vanilla LordDefectionCampaignBehavior.defection_successful_on_consequence: every argument that landed trains its skill, harder ones more.
    private static void GrantPersuasionXp()
    {
        Balance b = SubModule.Balance;
        foreach (Tuple<PersuasionOptionArgs, PersuasionOptionResult> chosen in ConversationManager.GetPersuasionChosenOptions())
        {
            if (chosen.Item2 is not (PersuasionOptionResult.Success or PersuasionOptionResult.CriticalSuccess))
                continue;
            PersuasionOptionArgs args = chosen.Item1;
            int coefficient = args.ArgumentStrength < PersuasionArgumentStrength.Normal ? Math.Abs((int)args.ArgumentStrength) * b.PersuasionXpCoefficient : b.PersuasionXpCoefficient;
            if (chosen.Item2 == PersuasionOptionResult.CriticalSuccess)
                coefficient *= b.PersuasionCriticalXpFactor;
            SkillLevelingManager.OnPersuasionSucceeded(Hero.MainHero, args.SkillUsed, _persuasionDifficulty, coefficient);
        }
    }

    // ---------- round building (used by the topics) ----------

    private static PersuasionTask PersuasionRound(int index, TextObject objection, TextObject failLine, params PersuasionOptionArgs[] arguments)
    {
        PersuasionTask round = new(index) { SpokenLine = objection, ImmediateFailLine = failLine };
        for (int i = 0; i < arguments.Length; i++)
            round.AddOptionToTask(arguments[i]);
        return round;
    }

    // The player's skill and trait set the chance (vanilla PersuasionModel.GetChances); critical = the argument lands as a critical success or not at all.
    // Every argument ends its round (canMoveToTheNextReservation). Public Speaker: Balance.PerkPublicSpeakerArgumentSteps easier.
    private static PersuasionOptionArgs PersuasionArgument(SkillObject skill, TraitObject playerTrait, int strength, string line, bool critical = false) =>
        new(skill, playerTrait, TraitEffect.Positive, ArgumentStrength(strength + PublicSpeakerSteps()), critical, new TextObject(line), null, false, true, false);

    private static int PublicSpeakerSteps() =>
        Hero.MainHero.GetPerkValue(DefaultPerks.Charm.PublicSpeaker) ? SubModule.Balance.PerkPublicSpeakerArgumentSteps : 0;

    // Normal = 0; each point easier / harder, clamped to ExtremelyHard..ExtremelyEasy.
    private static PersuasionArgumentStrength ArgumentStrength(int level) =>
        (PersuasionArgumentStrength)MBMath.ClampInt(level, (int)PersuasionArgumentStrength.ExtremelyHard, (int)PersuasionArgumentStrength.ExtremelyEasy);

    // ---------- shared lines ----------

    private static bool sas_persuasion_objection_on_condition()
    {
        if (!IsPersuasionActive || CurrentPersuasionStage() != PersuasionStage.Objection || CurrentPersuasionRound() is not { } round)
            return false;
        MBTextManager.SetTextVariable("SAS_PERSUASION_OBJECTION", round.SpokenLine, false);
        return true;
    }

    private static bool sas_persuasion_argument_on_condition(int index)
    {
        if (!IsPersuasionActive || CurrentPersuasionRound() is not { } round || index >= round.Options.Count)
            return false;
        PersuasionOptionArgs option = round.Options[index];
        TextObject line = new(Texts.Ids.PersuasionOptionLine);
        line.SetTextVariable("PERSUASION_OPTION_LINE", option.Line);
        line.SetTextVariable("SUCCESS_CHANCE", PersuasionHelper.ShowSuccess(option, true));
        MBTextManager.SetTextVariable(ArgumentVariable(index), line, false);
        return true;
    }

    private static bool sas_persuasion_argument_on_clickable_condition(int index, out TextObject? explanation)
    {
        bool blocked = CurrentPersuasionRound() is not { } round || index >= round.Options.Count || round.Options[index].IsBlocked;
        explanation = blocked ? Texts.PersuasionBlocked : null;
        return !blocked;
    }

    private static void sas_persuasion_argument_on_consequence(int index)
    {
        if (CurrentPersuasionRound() is { } round && index < round.Options.Count)
            round.Options[index].BlockTheOption(true);
    }

    // Only asked for a line whose condition passed, i.e. while the round has this argument.
    private static PersuasionOptionArgs sas_persuasion_argument_on_persuasion_option(int index) => CurrentPersuasionRound()!.Options[index];

    private static bool sas_persuasion_give_up_on_condition() => IsPersuasionActive && CurrentPersuasionRound() != null;

    private static void sas_persuasion_give_up_on_consequence() => BlockAllPersuasionRounds();

    private static bool sas_persuasion_reaction_on_condition()
    {
        if (!IsPersuasionActive || LastPersuasionChoice() is not { } chosen)
            return false;
        MBTextManager.SetTextVariable("SAS_PERSUASION_REACTION", PersuasionReaction(chosen.Item2, FindPersuasionRound(chosen.Item1)), false);
        return true;
    }

    // A blunder ends the talk; otherwise the round is spent (vanilla GetEffectChances: every SaS argument moves to the next round).
    private static void sas_persuasion_reaction_on_consequence()
    {
        if (LastPersuasionChoice() is not { } chosen)
            return;
        if (chosen.Item2 == PersuasionOptionResult.CriticalFailure)
        {
            _persuasionBlunder = true;
            BlockAllPersuasionRounds();
            return;
        }
        PersuasionModel model = Campaign.Current.Models.PersuasionModel;
        model.GetEffectChances(chosen.Item1, out float moveOnChance, out float blockOtherChance, model.GetDifficulty(_persuasionDifficulty));
        FindPersuasionRound(chosen.Item1)?.ApplyEffects(moveOnChance, blockOtherChance);
    }

    private static TextObject PersuasionReaction(PersuasionOptionResult result, PersuasionTask? round)
    {
        switch (result)
        {
            case PersuasionOptionResult.CriticalSuccess:
                return Texts.HaNowThatIsAn;
            case PersuasionOptionResult.Success:
                return Texts.HmThereIsSomethingIn;
            case PersuasionOptionResult.CriticalFailure:
                return _persuasionTopic switch
                {
                    PersuasionTopic.DesertionPlea => Texts.SilenceDoYouTakeMe,
                    PersuasionTopic.DischargePlea => Texts.EnoughIHaveHeardAll,
                    PersuasionTopic.Reform => Texts.ReformReactionBlunder,
                    _ => Texts.YouTestMyPatienceEnough
                };
            default:
                TextObject line = new(Texts.Ids.PersuasionRefusal);
                line.SetTextVariable("FAIL_LINE", round?.ImmediateFailLine ?? TextObject.GetEmpty());
                return line;
        }
    }
}
