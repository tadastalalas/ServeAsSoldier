using ServeAsSoldier.Core;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace ServeAsSoldier.UI;

// SaS-FEATURE: "Train with the troops" on-screen panel (prefab SaSTrainingHud.xml): training type, opponents defeated / left, gold to be paid, service XP and extra lord reputation against the session caps (hidden in own-party training), U / H / Tab key hints | gate: IsEnlisted (own-party training: not IsEnlisted)
public class SaSTrainingHudVM : ViewModel
{
    internal const string MovieName = "SaSTrainingHud";

    private static readonly TextObject _titleText = Texts.TrainWithTroops;
    private static readonly TextObject _switchText = Texts.PressUToSwitchCharacters;
    private static readonly TextObject _autoTrainOffText = Texts.PressHToToggleAuto;
    private static readonly TextObject _autoTrainOnText = Texts.AutoTrainIsOnPress;
    private static readonly TextObject _leaveText = Texts.PressTabToEndThe;

    private readonly string _typeText;
    private string _defeatedText = "";
    private string _leftText = "";
    private string _goldText = "";
    private string _xpText = "";
    private string _reputationText = "";
    private string _autoTrainText = "";
    private bool _canSwitch;

    // showServiceLines: false in own-party training (no gold, service XP or lord reputation).
    public SaSTrainingHudVM(TextObject trainingType, bool showServiceLines)
    {
        _typeText = trainingType.ToString();
        ShowServiceLines = showServiceLines;
    }

    // Called by CustomArenaBattleMissionController on the tick after something changed.
    internal void Refresh(int defeated, int ownDefeated, int left, int gold, int serviceXp, int lordReputation, bool autoTrain, bool canSwitch)
    {
        TextObject defeatedText = new(Texts.Ids.OpponentsDefeatedByYourHand);
        defeatedText.SetTextVariable("KILLS", defeated);
        defeatedText.SetTextVariable("OWN", ownDefeated);
        DefeatedText = defeatedText.ToString();
        TextObject leftText = new(Texts.Ids.OpponentsLeft);
        leftText.SetTextVariable("LEFT", left);
        LeftText = leftText.ToString();
        TextObject goldText = new(Texts.Ids.GoldEarnedDenarsPaidWhen);
        goldText.SetTextVariable("GOLD", gold);
        GoldText = goldText.ToString();
        TextObject xpText = new(Texts.Ids.ServiceXP);
        xpText.SetTextVariable("XP", serviceXp);
        xpText.SetTextVariable("MAX", SubModule.Balance.ArenaMaxServiceXp);
        XpText = xpText.ToString();
        TextObject reputationText = new(Texts.Ids.ExtraLordReputation);
        reputationText.SetTextVariable("REPUTATION", lordReputation);
        reputationText.SetTextVariable("MAX", SubModule.Balance.ArenaMaxLordReputation);
        ReputationText = reputationText.ToString();
        AutoTrainText = (autoTrain ? _autoTrainOnText : _autoTrainOffText).ToString();
        CanSwitch = canSwitch;
    }

    // ---------- bound by name in SaSTrainingHud.xml — do not rename ----------

    [DataSourceProperty]
    public string TitleText => _titleText.ToString();

    [DataSourceProperty]
    public string TypeText => _typeText;

    [DataSourceProperty]
    public string SwitchText => _switchText.ToString();

    [DataSourceProperty]
    public string LeaveText => _leaveText.ToString();

    [DataSourceProperty]
    public bool ShowServiceLines { get; }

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
    public string LeftText
    {
        get => _leftText;
        set
        {
            if (value == _leftText) return;
            _leftText = value;
            OnPropertyChangedWithValue(value, nameof(LeftText));
        }
    }

    [DataSourceProperty]
    public string GoldText
    {
        get => _goldText;
        set
        {
            if (value == _goldText) return;
            _goldText = value;
            OnPropertyChangedWithValue(value, nameof(GoldText));
        }
    }

    [DataSourceProperty]
    public string XpText
    {
        get => _xpText;
        set
        {
            if (value == _xpText) return;
            _xpText = value;
            OnPropertyChangedWithValue(value, nameof(XpText));
        }
    }

    [DataSourceProperty]
    public string ReputationText
    {
        get => _reputationText;
        set
        {
            if (value == _reputationText) return;
            _reputationText = value;
            OnPropertyChangedWithValue(value, nameof(ReputationText));
        }
    }

    [DataSourceProperty]
    public string AutoTrainText
    {
        get => _autoTrainText;
        set
        {
            if (value == _autoTrainText) return;
            _autoTrainText = value;
            OnPropertyChangedWithValue(value, nameof(AutoTrainText));
        }
    }

    [DataSourceProperty]
    public bool CanSwitch
    {
        get => _canSwitch;
        set
        {
            if (value == _canSwitch) return;
            _canSwitch = value;
            OnPropertyChangedWithValue(value, nameof(CanSwitch));
        }
    }
}