using Nardy.App.Services;

namespace Nardy.App.ViewModels;

/// <summary>Этап 20 «Ощущение»: отделка доски, скорость анимаций, номера пунктов, стрелки соперника, звук и вибрация.</summary>
public sealed partial class MainViewModel
{
    private static readonly IReadOnlyDictionary<BoardStyle, string> BoardStyleTitles = new Dictionary<BoardStyle, string>
    {
        [BoardStyle.Wood] = "Дерево",
        [BoardStyle.Felt] = "Сукно",
        [BoardStyle.Walnut] = "Тёмное дерево",
    };

    private static readonly IReadOnlyDictionary<AnimationSpeed, string> SpeedTitles = new Dictionary<AnimationSpeed, string>
    {
        [AnimationSpeed.Slow] = "Медленно",
        [AnimationSpeed.Normal] = "Обычно",
        [AnimationSpeed.Fast] = "Быстро",
    };

    private readonly List<HintArrow> _lastMoveArrows = new();
    private IReadOnlyList<HintArrow> _plannedAiArrows = Array.Empty<HintArrow>();
    private IGameFeedback _feedback = new NullGameFeedback();
    private BoardStyleOption _selectedBoardStyle = new(BoardStyle.Wood, BoardStyleTitles[BoardStyle.Wood]);
    private AnimationSpeedOption _selectedAnimationSpeed = new(AnimationSpeed.Normal, SpeedTitles[AnimationSpeed.Normal]);
    private bool _showPointNumbers = true;
    private bool _showOpponentArrows = true;
    private bool _soundEnabled = true;
    private bool _vibrationEnabled = true;
    private bool _feedbackSynced;
    private long _cueRollId;
    private int _cueHits;
    private int _cueMoves;
    private bool _cueFinished;

    /// <summary>Отделки доски для выбора.</summary>
    public IReadOnlyList<BoardStyleOption> BoardStyles { get; private set; } = Array.Empty<BoardStyleOption>();

    /// <summary>Скорости анимаций для выбора.</summary>
    public IReadOnlyList<AnimationSpeedOption> AnimationSpeeds { get; private set; } = Array.Empty<AnimationSpeedOption>();

    /// <summary>Выбранная отделка доски. Сохраняется в настройках.</summary>
    public BoardStyleOption SelectedBoardStyle
    {
        get => _selectedBoardStyle;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (SetProperty(ref _selectedBoardStyle, value))
            {
                SaveSettings();
                Refresh();
            }
        }
    }

    /// <summary>Выбранная скорость анимаций. Сохраняется в настройках.</summary>
    public AnimationSpeedOption SelectedAnimationSpeed
    {
        get => _selectedAnimationSpeed;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (SetProperty(ref _selectedAnimationSpeed, value))
            {
                SaveSettings();
                Refresh();
            }
        }
    }

    /// <summary>Показывать номера пунктов на доске. Сохраняется в настройках.</summary>
    public bool ShowPointNumbers
    {
        get => _showPointNumbers;
        set
        {
            if (SetProperty(ref _showPointNumbers, value))
            {
                SaveSettings();
                Refresh();
            }
        }
    }

    /// <summary>
    /// Показывать стрелки хода соперника: после хода компьютера или второго игрока на доске остаются стрелки
    /// последнего хода. Сохраняется в настройках; в сетевой партии стрелки не показываются всегда.
    /// </summary>
    public bool ShowOpponentArrows
    {
        get => _showOpponentArrows;
        set
        {
            if (SetProperty(ref _showOpponentArrows, value))
            {
                SaveSettings();
                Refresh();
            }
        }
    }

    /// <summary>Звук сигналов. Сохраняется в настройках.</summary>
    public bool SoundEnabled
    {
        get => _soundEnabled;
        set
        {
            if (SetProperty(ref _soundEnabled, value))
            {
                SaveSettings();
            }
        }
    }

    /// <summary>Вибрация сигналов. Сохраняется в настройках.</summary>
    public bool VibrationEnabled
    {
        get => _vibrationEnabled;
        set
        {
            if (SetProperty(ref _vibrationEnabled, value))
            {
                SaveSettings();
            }
        }
    }

    /// <summary>Платформа умеет звук: показывать переключатель «Звук».</summary>
    public bool HasSoundOption => _feedback.SupportsSound;

    /// <summary>Платформа умеет вибрацию: показывать переключатель «Вибрация».</summary>
    public bool HasVibrationOption => _feedback.SupportsVibration;

    private IReadOnlyList<HintArrow> OpponentArrows => !_showOpponentArrows || IsNetworkGame
        ? Array.Empty<HintArrow>()
        : IsFriendGame
            ? (_lastMover is null ? Array.Empty<HintArrow>() : HintArrow.Chain(_lastMoveArrows))
            : _lastMover == _ai ? HintArrow.Chain(_lastMoveArrows) : Array.Empty<HintArrow>();

    private IReadOnlyList<HintArrow> CurrentPlannedArrows => !_showOpponentArrows || IsNetworkGame
        ? Array.Empty<HintArrow>()
        : _plannedAiArrows;

    private void InitFeel(IGameFeedback feedback)
    {
        ArgumentNullException.ThrowIfNull(feedback);
        _feedback = feedback;
        BoardStyles = Enumeration.GetAll<BoardStyle>()
            .Select(style => new BoardStyleOption(style, BoardStyleTitles[style]))
            .ToList()
            .AsReadOnly();
        AnimationSpeeds = Enumeration.GetAll<AnimationSpeed>()
            .Select(speed => new AnimationSpeedOption(speed, SpeedTitles[speed]))
            .ToList()
            .AsReadOnly();
        _selectedBoardStyle = BoardStyles[0];
        _selectedAnimationSpeed = AnimationSpeeds.First(option => option.Speed == AnimationSpeed.Normal);
    }

    private void ApplyFeelSettings(AppSettings stored)
    {
        var style = ResolveName(stored.BoardStyle, "доска", BoardStyle.Wood);
        _selectedBoardStyle = BoardStyles.First(option => option.Style == style);
        var speed = ResolveName(stored.AnimationSpeed, "скорость анимаций", AnimationSpeed.Normal);
        _selectedAnimationSpeed = AnimationSpeeds.First(option => option.Speed == speed);
        _showPointNumbers = !stored.HidePointNumbers;
        _showOpponentArrows = !stored.HideOpponentArrows;
        _soundEnabled = !stored.Mute;
        _vibrationEnabled = !stored.NoVibration;
    }

    private AppSettings WithFeelSettings(AppSettings settings) => settings with
    {
        BoardStyle = _selectedBoardStyle.Style.Name,
        AnimationSpeed = _selectedAnimationSpeed.Speed.Name,
        HidePointNumbers = !_showPointNumbers,
        HideOpponentArrows = !_showOpponentArrows,
        Mute = !_soundEnabled,
        NoVibration = !_vibrationEnabled,
    };

    private void MarkLastMoveArrow(Move move)
    {
        if (move.IsPass)
        {
            return;
        }

        var from = move.IsBarEntry ? HintArrow.Bar : move.From.Number;
        var to = move.IsBearOff ? HintArrow.Home : move.To.Number;
        _lastMoveArrows.Add(new HintArrow(from, to));
    }

    private static IReadOnlyList<HintArrow> BuildPlannedArrows(IReadOnlyList<Move> moves)
    {
        var arrows = new List<HintArrow>(moves.Count);
        foreach (var move in moves)
        {
            if (!move.IsPass)
            {
                arrows.Add(HintArrow.From(move));
            }
        }

        return HintArrow.Chain(arrows.AsReadOnly());
    }

    /// <summary>Новая партия: базовые значения сигналов заново берутся из первого Refresh, без звука.</summary>
    private void ResetFeedback() => _feedbackSynced = false;

    /// <summary>Вызывается из Refresh: сравнивает счётчики с прошлым кадром и подаёт сигналы.</summary>
    private void RefreshFeedback()
    {
        var hits = _hitsWhite + _hitsBlack;
        var finished = _game.Status.IsFinished;
        if (!_feedbackSynced)
        {
            SyncFeedback(hits, finished);
            return;
        }

        if (_rollId != _cueRollId)
        {
            Signal(FeedbackCue.Dice);
        }

        if (hits > _cueHits)
        {
            Signal(FeedbackCue.Hit);
        }
        else if (_movesPlayed > _cueMoves)
        {
            Signal(FeedbackCue.Move);
        }

        if (finished && !_cueFinished)
        {
            Signal(IsFriendGame || _game.Winner == _human ? FeedbackCue.Victory : FeedbackCue.Defeat);
        }

        SyncFeedback(hits, finished);
    }

    private void SyncFeedback(int hits, bool finished)
    {
        _cueRollId = _rollId;
        _cueHits = hits;
        _cueMoves = _movesPlayed;
        _cueFinished = finished;
        _feedbackSynced = true;
    }

    private void Signal(FeedbackCue cue)
    {
        var sound = _soundEnabled && _feedback.SupportsSound;
        var vibrate = _vibrationEnabled && _feedback.SupportsVibration;
        if (sound || vibrate)
        {
            _feedback.Play(cue, sound, vibrate);
        }
    }
}
