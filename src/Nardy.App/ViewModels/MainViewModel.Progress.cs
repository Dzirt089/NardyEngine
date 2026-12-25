using System.Globalization;
using Nardy.App.Services;

namespace Nardy.App.ViewModels;

/// <summary>Итоги и прогресс: график пипсов, удача кубиков, история партий и итог по уровню (спека 19).</summary>
public sealed partial class MainViewModel
{
    private const int RecentGamesShown = 10;
    private const string RecentDateFormat = "dd.MM HH:mm";
    private const string Separator = " · ";

    private readonly List<PipSample> _pipHistory = new();
    private PlayerColor? _sampledMover;
    private bool _gameRecorded;
    private IReadOnlyList<GameRecord> _records = Array.Empty<GameRecord>();
    private IReadOnlyList<string> _recentGames = Array.Empty<string>();

    /// <summary>Пипсы человека и соперника после каждого хода партии (первая точка — старт).</summary>
    public IReadOnlyList<PipSample> PipHistory { get; private set; } = Array.Empty<PipSample>();

    /// <summary>Удача кубиков: сумма очков человека и соперника за партию.</summary>
    public string DiceLuckText
    {
        get
        {
            var difference = _humanDice.Pips - _opponentDice.Pips;
            return IsFriendGame
                ? string.Create(
                    CultureInfo.CurrentCulture,
                    $"Кубики: Белые выбросили {_humanDice.Pips}, Чёрные {_opponentDice.Pips} (разница {difference:+0;-0;0})")
                : string.Create(
                    CultureInfo.CurrentCulture,
                    $"Кубики: вы выбросили {_humanDice.Pips}, соперник {_opponentDice.Pips} (разница {difference:+0;-0;0})");
        }
    }

    /// <summary>Итог против выбранного уровня в выбранном варианте — для лобби.</summary>
    public string LevelRecordText
    {
        get
        {
            var tally = GameHistory.TallyFor(_records, SelectedVariant.Variant.Name, SelectedLevel.Level.Name);
            return tally.Games == 0
                ? "Против этого соперника партий ещё не было"
                : string.Create(CultureInfo.CurrentCulture, $"Против этого соперника: побед {tally.Wins} из {tally.Games}");
        }
    }

    /// <summary>Последние партии, новые сверху.</summary>
    public IReadOnlyList<string> RecentGames => _recentGames;

    /// <summary>Есть ли что показать в истории.</summary>
    public bool HasRecentGames => _recentGames.Count > 0;

    private void LoadHistory()
    {
        _records = _history.Load();
        _recentGames = BuildRecentGames();
        RefreshMatchStats();
    }

    private void ResetProgress()
    {
        _pipHistory.Clear();
        _sampledMover = null;
        _gameRecorded = false;
        ResetFeedback();
    }

    /// <summary>Вызывается из Refresh: точка графика при смене очереди и запись партии при окончании.</summary>
    private void RefreshProgress()
    {
        var mover = _game.Status.IsFinished ? (PlayerColor?)null : _game.CurrentPlayer;
        if (_pipHistory.Count == 0 || mover != _sampledMover)
        {
            var variant = SelectedVariant.Variant;
            _pipHistory.Add(new PipSample(
                GameStatistics.PipCount(_game.Board, _human, variant),
                GameStatistics.PipCount(_game.Board, _human.Opponent(), variant)));
            _sampledMover = mover;
            PipHistory = _pipHistory.ToList().AsReadOnly();
            OnPropertyChanged(nameof(PipHistory));
        }

        if (_game.Status.IsFinished && !_gameRecorded)
        {
            RecordGame();
        }

        OnPropertyChanged(nameof(DiceLuckText));
    }

    private void RecordGame()
    {
        _gameRecorded = true;
        var mode = IsNetworkGame ? GameModes.Network : IsFriendGame ? GameModes.Friend : GameModes.Ai;
        var isAi = mode == GameModes.Ai;
        var won = IsFriendGame ? _game.Winner == PlayerColor.White : _game.Winner == _human;
        var now = _time.GetUtcNow();
        var duration = Math.Max(0, (int)(now - _gameStartedAt).TotalSeconds);
        var record = new GameRecord(
            now,
            SelectedVariant.Variant.Name,
            SelectedVariant.Title,
            isAi ? SelectedLevel.Level.Name : string.Empty,
            isAi ? SelectedLevel.Label : string.Empty,
            won,
            _movesPlayed,
            _mistakes,
            _inaccuracies,
            _humanDice.Pips,
            _opponentDice.Pips)
        {
            Mode = mode,
            HumanColor = _human.Name,
            WinnerColor = _game.Winner?.Name ?? string.Empty,
            DurationSeconds = duration,
            HitsHuman = HitsBy(_human),
            HitsOpponent = HitsBy(_human.Opponent()),
            RollsHuman = _humanDice.Rolls,
            RollsOpponent = _opponentDice.Rolls,
            DoublesHuman = _humanDice.Doubles,
            DoublesOpponent = _opponentDice.Doubles,
            HintsUsed = _hintsUsed,
            PipHistory = _pipHistory.Count == 0 ? null : _pipHistory.Select(point => new GamePipPoint(point.Human, point.Opponent)).ToArray(),
        };
        var saved = _history.Append(record);
        if (!saved.IsSuccess)
        {
            MainViewModelLog.HistorySaveFailed(_logger, saved.Error);
        }

        LoadHistory();
        OnPropertyChanged(nameof(LevelRecordText));
        OnPropertyChanged(nameof(RecentGames));
        OnPropertyChanged(nameof(HasRecentGames));
    }

    private IReadOnlyList<string> BuildRecentGames() =>
        _records
            .Reverse()
            .Take(RecentGamesShown)
            .Select(FormatRecord)
            .ToList()
            .AsReadOnly();

    private string FormatRecord(GameRecord record)
    {
        var local = TimeZoneInfo.ConvertTime(record.FinishedAt, _time.LocalTimeZone);
        var outcome = record.Won ? "победа" : "поражение";
        return string.Join(
            Separator,
            local.ToString(RecentDateFormat, CultureInfo.InvariantCulture),
            record.VariantTitle,
            record.LevelTitle,
            outcome,
            string.Create(CultureInfo.CurrentCulture, $"ошибок {record.Mistakes}"));
    }
}
