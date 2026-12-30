using ServeAsSoldier.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace ServeAsSoldier.UI;

// SaS-FEATURE: "Train the recruits" (TrainTroopsEvent) on-screen panel (prefab SaSRecruitTrainingHud.xml): recruit type, training progress against the goal, recruits left, opponents defeated, objective / result line, Tab hint | gate: IsEnlisted
public class SaSRecruitTrainingHudVM : ViewModel
{
    internal const string MovieName = "SaSRecruitTrainingHud";

    private static readonly TextObject _titleText = Texts.TrainRecruitsMission;
    private static readonly TextObject _objectiveText = Texts.WinBoutsWithYourRecruits;
    private static readonly TextObject _completedText = Texts.TrainingCompletePressTabTo;
    private static readonly TextObject _failedText = Texts.AllRecruitsAreDownPress;
    private static readonly TextObject _leaveText = Texts.PressTabToLeaveThe;

    private readonly string _recruitText;
    private string _progressText = "";
    private string _recruitsLeftText = "";
    private string _defeatedText = "";
    private string _statusText = "";
    private bool _isLeaveVisible = true;

    public SaSRecruitTrainingHudVM(TextObject recruitName)
    {
        TextObject recruitText = new(Texts.Ids.Recruits);
        recruitText.SetTextVariable("RECRUIT", recruitName);
        _recruitText = recruitText.ToString();
    }

    // Called by CustomArenaTrainingMissionController on the tick after something changed.
    internal void Refresh(int progress, int goal, int recruitsLeft, int defeated, bool completed, bool allRecruitsDown)
    {
        TextObject progressText = new(Texts.Ids.TrainingProgress);
        progressText.SetTextVariable("PROGRESS", progress);
        progressText.SetTextVariable("GOAL", goal);
        ProgressText = progressText.ToString();
        TextObject recruitsLeftText = new(Texts.Ids.RecruitsLeft);
        recruitsLeftText.SetTextVariable("LEFT", recruitsLeft);
        RecruitsLeftText = recruitsLeftText.ToString();
        TextObject defeatedText = new(Texts.Ids.RecruitOpponentsDefeated);
        defeatedText.SetTextVariable("KILLS", defeated);
        DefeatedText = defeatedText.ToString();
        StatusText = (completed ? _completedText : allRecruitsDown ? _failedText : _objectiveText).ToString();
        IsLeaveVisible = !completed && !allRecruitsDown;
    }

    // ---------- bound by name in SaSRecruitTrainingHud.xml — do not rename ----------

    [DataSourceProperty]
    public string TitleText => _titleText.ToString();

    [DataSourceProperty]
    public string RecruitText => _recruitText;

    [DataSourceProperty]
    public string LeaveText => _leaveText.ToString();

    [DataSourceProperty]
    public string ProgressText
    {
        get => _progressText;
        set
        {
            if (value == _progressText) return;
            _progressText = value;
            OnPropertyChangedWithValue(value, nameof(ProgressText));
        }
    }

    [DataSourceProperty]
    public string RecruitsLeftText
    {
        get => _recruitsLeftText;
        set
        {
            if (value == _recruitsLeftText) return;
            _recruitsLeftText = value;
            OnPropertyChangedWithValue(value, nameof(RecruitsLeftText));
        }
    }

    [DataSourceProperty]
    public string DefeatedText
    {
        get => _defeatedText;
        set
        {
            if (value == _defeatedText) return;
            _defeatedText = value;
            OnPropertyChangedWithValue(value, nameof(DefeatedText));
        }
    }

    [DataSourceProperty]
    public string StatusText
    {
        get => _statusText;
        set
        {
            if (value == _statusText) return;
            _statusText = value;
            OnPropertyChangedWithValue(value, nameof(StatusText));
        }
    }

    [DataSourceProperty]
    public bool IsLeaveVisible
    {
        get => _isLeaveVisible;
        set
        {
            if (value == _isLeaveVisible) return;
            _isLeaveVisible = value;
            OnPropertyChangedWithValue(value, nameof(IsLeaveVisible));
        }
    }
}
