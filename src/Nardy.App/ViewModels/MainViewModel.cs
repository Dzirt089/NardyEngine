using System.Globalization;
using Microsoft.Extensions.Logging;
using Nardy.App.Controls;
using Nardy.App.Services;

namespace Nardy.App.ViewModels;

/// <summary>
/// Главная модель представления: выбор варианта, уровня, цвета и темы, команды партии, ход ИИ. Состояние партии живёт только
/// в <see cref="GameState"/> из Core; здесь оно переводится в свойства и команды (backend.md §6, AGENTS_NARDY.md §7).
/// Белые всегда ходят первыми: если человек играет Чёрными, первый ход делает ИИ.
/// </summary>
public sealed class MainViewModel : ViewModelBase
{
    private static readonly IReadOnlyDictionary<NardyVariant, string> VariantTitles = new Dictionary<NardyVariant, string>
    {
        [NardyVariant.Short] = "Короткие нарды",
        [NardyVariant.Long] = "Длинные нарды",
    };

    private static readonly IReadOnlyDictionary<PlayerColor, string> ColorTitles = new Dictionary<PlayerColor, string>
    {
        [PlayerColor.White] = "Белые",
        [PlayerColor.Black] = "Чёрные",
    };

    private static readonly IReadOnlyDictionary<AppTheme, string> ThemeTitles = new Dictionary<AppTheme, string>
    {
        [AppTheme.Light] = "Светлая",
        [AppTheme.Dark] = "Тёмная",
    };

    private const string AiThinkingText = "Соперник думает…";

    private readonly LevelChooser _levelChooser;
    private readonly GameRulesFactory _rulesFactory;
    private readonly IEvaluatorProvider _evaluators;
    private readonly IRandomFactory _randomFactory;
    private readonly IUiDispatcher _dispatcher;
    private readonly ISettingsStore _settings;
    private readonly ILogger<MainViewModel> _logger;
    private readonly DelegateCommand _newGameCommand;
    private readonly DelegateCommand _rollCommand;
    private readonly DelegateCommand _passCommand;
    private readonly DelegateCommand _undoCommand;
    private readonly DelegateCommand _boardClickCommand;
    private readonly List<int> _lastMovePoints = new();

    private PlayerColor _human = PlayerColor.White;
    private PlayerColor _ai = PlayerColor.Black;
    private PlayerColor? _lastMover;
    private GameState _game;
    private IMoveSelector? _selector;
    private Random _diceRandom;
    private Random _aiRandom;
    private TurnStart? _turnStart;
    private int _gameVersion;
    private Point? _selectedFrom;
    private bool _barSelected;
    private bool _isAiThinking;
    private bool _isLoadingSettings;
    private IReadOnlyList<LevelOption> _levels;
    private VariantOption _selectedVariant;
    private LevelOption _selectedLevel;
    private ColorOption _humanColor;
    private ThemeOption _selectedTheme;
    private BoardSnapshot _board = BoardSnapshot.Empty;
    private string _statusText = string.Empty;
    private string _currentPlayerText = string.Empty;
    private string _diceText = string.Empty;
    private string _scoreText = string.Empty;

    /// <summary>Создаёт модель; зависимости приходят конструктором (IServiceProvider не передаётся).</summary>
    /// <param name="levelChooser">Список доступных уровней.</param>
    /// <param name="rulesFactory">Фабрика правил вариантов.</param>
    /// <param name="evaluators">Оценщики позиции по вариантам.</param>
    /// <param name="randomFactory">Источник генераторов случайных чисел.</param>
    /// <param name="dispatcher">Публикация на UI-поток.</param>
    /// <param name="settings">Хранилище настроек.</param>
    /// <param name="logger">Журнал.</param>
    public MainViewModel(
        LevelChooser levelChooser,
        GameRulesFactory rulesFactory,
        IEvaluatorProvider evaluators,
        IRandomFactory randomFactory,
        IUiDispatcher dispatcher,
        ISettingsStore settings,
        ILogger<MainViewModel> logger)
    {
        ArgumentNullException.ThrowIfNull(levelChooser);
        ArgumentNullException.ThrowIfNull(rulesFactory);
        ArgumentNullException.ThrowIfNull(evaluators);
        ArgumentNullException.ThrowIfNull(randomFactory);
        ArgumentNullException.ThrowIfNull(dispatcher);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(logger);

        _levelChooser = levelChooser;
        _rulesFactory = rulesFactory;
        _evaluators = evaluators;
        _randomFactory = randomFactory;
        _dispatcher = dispatcher;
        _settings = settings;
        _logger = logger;

        Variants = Enumeration.GetAll<NardyVariant>()
            .Select(variant => new VariantOption(variant, VariantTitles[variant]))
            .ToList()
            .AsReadOnly();
        Colors = new[] { PlayerColor.White, PlayerColor.Black }
            .Select(color => new ColorOption(color, ColorTitles[color]))
            .ToList()
            .AsReadOnly();
        Themes = Enumeration.GetAll<AppTheme>()
            .Select(theme => new ThemeOption(theme, ThemeTitles[theme]))
            .ToList()
            .AsReadOnly();

        _selectedVariant = Variants[0];
        _levels = _levelChooser.GetAvailableLevels(_selectedVariant.Variant);
        _selectedLevel = FindOption(_levels, LevelChooser.DefaultLevel);
        _humanColor = Colors[0];
        _selectedTheme = Themes[0];
        ApplyLoadedSettings();

        _newGameCommand = new DelegateCommand(_ => NewGame());
        _rollCommand = new DelegateCommand(_ => Roll(), _ => CanRoll);
        _passCommand = new DelegateCommand(_ => Pass(), _ => CanPass);
        _undoCommand = new DelegateCommand(_ => Undo(), _ => CanUndo);
        _boardClickCommand = new DelegateCommand(OnBoardCommand);

        _diceRandom = _randomFactory.Create();
        _aiRandom = _randomFactory.Create();
        _game = new GameState(_rulesFactory.Create(_selectedVariant.Variant), PlayerColor.White);
        PrepareGame();
    }

    /// <summary>Варианты нард для выбора.</summary>
    public IReadOnlyList<VariantOption> Variants { get; }

    /// <summary>Цвета, которыми может играть человек.</summary>
    public IReadOnlyList<ColorOption> Colors { get; }

    /// <summary>Темы оформления.</summary>
    public IReadOnlyList<ThemeOption> Themes { get; }

    /// <summary>Уровни, доступные для выбранного варианта (нейросетевые скрыты, пока нет модели).</summary>
    public IReadOnlyList<LevelOption> Levels => _levels;

    /// <summary>Подсказка, почему часть уровней скрыта; <see langword="null"/>, если скрытых уровней нет.</summary>
    public string? ModelHint => _levelChooser.GetModelHint(_selectedVariant.Variant);

    /// <summary>Есть ли подсказка про модель.</summary>
    public bool HasModelHint => ModelHint is not null;

    /// <summary>Выбранный вариант; смена пересчитывает список уровней, новая партия начинается командой «Новая партия».</summary>
    public VariantOption SelectedVariant
    {
        get => _selectedVariant;
        set
        {
            if (value is null || !SetProperty(ref _selectedVariant, value))
            {
                return;
            }

            _levels = _levelChooser.GetAvailableLevels(value.Variant);
            OnPropertyChanged(nameof(Levels));
            OnPropertyChanged(nameof(ModelHint));
            OnPropertyChanged(nameof(HasModelHint));
            var resolved = _levelChooser.ResolveSelection(value.Variant, _selectedLevel.Level);
            SelectedLevel = FindOption(_levels, resolved);
            SaveSettings();
        }
    }

    /// <summary>Выбранный уровень сложности.</summary>
    public LevelOption SelectedLevel
    {
        get => _selectedLevel;
        set
        {
            if (value is not null && SetProperty(ref _selectedLevel, value))
            {
                SaveSettings();
            }
        }
    }

    /// <summary>Цвет человека; применяется при следующей «Новой партии».</summary>
    public ColorOption HumanColor
    {
        get => _humanColor;
        set
        {
            if (value is not null && SetProperty(ref _humanColor, value))
            {
                SaveSettings();
            }
        }
    }

    /// <summary>Выбранная тема оформления.</summary>
    public ThemeOption SelectedTheme
    {
        get => _selectedTheme;
        set
        {
            if (value is not null && SetProperty(ref _selectedTheme, value))
            {
                OnPropertyChanged(nameof(IsDarkTheme));
                SaveSettings();
            }
        }
    }

    /// <summary>Тема тёмная.</summary>
    public bool IsDarkTheme => _selectedTheme.Theme.IsDark;

    /// <summary>Снимок доски для отрисовки.</summary>
    public BoardSnapshot Board
    {
        get => _board;
        private set => SetProperty(ref _board, value);
    }

    /// <summary>Подсказка или сообщение о последнем событии.</summary>
    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    /// <summary>Чей сейчас ход.</summary>
    public string CurrentPlayerText
    {
        get => _currentPlayerText;
        private set => SetProperty(ref _currentPlayerText, value);
    }

    /// <summary>Кубики текущей очереди.</summary>
    public string DiceText
    {
        get => _diceText;
        private set => SetProperty(ref _diceText, value);
    }

    /// <summary>Счёт: выброшенные шашки и шашки на баре.</summary>
    public string ScoreText
    {
        get => _scoreText;
        private set => SetProperty(ref _scoreText, value);
    }

    /// <summary>ИИ сейчас считает ход; пользовательский ввод блокируется, UI-поток свободен.</summary>
    public bool IsAiThinking
    {
        get => _isAiThinking;
        private set
        {
            if (SetProperty(ref _isAiThinking, value))
            {
                RaiseCommandStates();
            }
        }
    }

    /// <summary>Партия окончена.</summary>
    public bool IsGameOver => _game.Status.IsFinished;

    /// <summary>Цвет человека в текущей партии.</summary>
    public PlayerColor HumanPlayer => _human;

    /// <summary>Состояние партии (только для чтения; изменяется через команды модели).</summary>
    public GameState Game => _game;

    /// <summary>Можно бросить кубики.</summary>
    public bool CanRoll => _selector is not null && !IsAiThinking && !IsGameOver && IsHumanTurn && _game.Dice is null;

    /// <summary>Можно пропустить ход: кубики брошены, ходов нет.</summary>
    public bool CanPass => !IsAiThinking && !IsGameOver && IsHumanTurn && _game.Dice is not null && _game.GetLegalMoves().Count == 0;

    /// <summary>
    /// Можно отменить шаги текущего хода. Ограничение: возврат только к началу собственного хода (после броска, те же кубики);
    /// отменить ход ИИ или прошлые ходы нельзя — <see cref="GameState"/> отмену не поддерживает (docs/05-development.md).
    /// </summary>
    public bool CanUndo =>
        !IsAiThinking && !IsGameOver && IsHumanTurn && _game.Dice is not null
        && _turnStart is { } start && !_game.Board.Equals(start.Board);

    /// <summary>Команда «Новая партия».</summary>
    public DelegateCommand NewGameCommand => _newGameCommand;

    /// <summary>Команда «Бросить кубики».</summary>
    public DelegateCommand RollCommand => _rollCommand;

    /// <summary>Команда «Пропустить ход».</summary>
    public DelegateCommand PassCommand => _passCommand;

    /// <summary>Команда «Отмена хода».</summary>
    public DelegateCommand UndoCommand => _undoCommand;

    /// <summary>Команда клика по доске; параметр — <see cref="BoardHit"/>.</summary>
    public DelegateCommand BoardClickCommand => _boardClickCommand;

    private bool IsHumanTurn => _game.CurrentPlayer == _human;

    /// <summary>Начинает новую партию с выбранными вариантом, уровнем и цветом; если человек играет Чёрными, ИИ ходит первым.</summary>
    public void NewGame()
    {
        PrepareGame();
        Start();
    }

    /// <summary>
    /// Запускает ход ИИ, если очередь у него (человек играет Чёрными). Вызывается после создания окна, а не из конструктора:
    /// диспетчер UI к этому моменту уже существует.
    /// </summary>
    public void Start()
    {
        if (IsAiThinking || IsGameOver || _game.CurrentPlayer != _ai || _game.Dice is not null || _selector is null)
        {
            return;
        }

        StartAiTurn();
    }

    /// <summary>Бросает кубики человеку.</summary>
    public void Roll()
    {
        if (!CanRoll)
        {
            return;
        }

        var result = _game.Roll(_diceRandom);
        if (result.IsFailure)
        {
            StatusText = result.Error;
            Refresh();
            return;
        }

        _turnStart = new TurnStart(_game.Board, result.Value, _lastMovePoints.ToArray(), _lastMover);
        ClearSelection();
        StatusText = _game.GetLegalMoves().Count == 0
            ? "Ходов нет: нажмите «Пропустить ход»."
            : "Выберите шашку.";
        Refresh();
    }

    /// <summary>Пропускает ход, если легальных ходов нет.</summary>
    public void Pass()
    {
        if (!CanPass)
        {
            return;
        }

        PlayMove(Move.Pass());
    }

    /// <summary>Возвращает позицию к началу собственного хода (те же кубики).</summary>
    public void Undo()
    {
        if (!CanUndo || _turnStart is not { } start)
        {
            return;
        }

        _game = new GameState(_game.Rules, start.Board, _human);
        _game.Roll(start.Dice);
        _lastMovePoints.Clear();
        _lastMovePoints.AddRange(start.LastMovePoints);
        _lastMover = start.LastMover;
        ClearSelection();
        StatusText = "Ход отменён: выберите шашку.";
        Refresh();
    }

    /// <summary>Применяет ход человека (или пропуск) и передаёт очередь ИИ, если ход закончен.</summary>
    /// <param name="move">Ход из <see cref="GameState.GetLegalMoves"/> или <see cref="Move.Pass"/>.</param>
    /// <returns>Итог применения.</returns>
    public MoveResult PlayMove(Move move)
    {
        if (!IsHumanTurn || IsAiThinking)
        {
            return MoveResult.Failure(move, "Сейчас не ваш ход.");
        }

        var result = _game.ApplyMove(move);
        ClearSelection();
        if (!result.IsSuccess)
        {
            MainViewModelLog.MoveRejected(_logger, result.Error);
            StatusText = result.Error;
            Refresh();
            return result;
        }

        MarkLastMove(move, _human);
        if (_game.Status.IsFinished)
        {
            StatusText = FinishedText();
        }
        else if (_game.CurrentPlayer == _ai)
        {
            StartAiTurn();
            return result;
        }
        else
        {
            StatusText = "Выберите шашку.";
        }

        Refresh();
        return result;
    }

    /// <summary>Обрабатывает клик по доске: выбор шашки или ход на цель.</summary>
    /// <param name="hit">Область под указателем.</param>
    public void OnBoardClick(BoardHit hit)
    {
        if (IsAiThinking || IsGameOver || !IsHumanTurn || _game.Dice is null)
        {
            return;
        }

        var legal = _game.GetLegalMoves();
        var chosen = FindMoveToTarget(legal, hit);
        if (chosen is { } move)
        {
            PlayMove(move);
            return;
        }

        ClearSelection();
        if (hit.Kind == BoardHitKind.Bar && legal.Any(m => m.IsBarEntry))
        {
            _barSelected = true;
        }
        else if (hit.Kind == BoardHitKind.Point && legal.Any(m => !m.IsBarEntry && m.From == Point.FromNumber(hit.PointNumber)))
        {
            _selectedFrom = Point.FromNumber(hit.PointNumber);
        }

        Refresh();
    }

    /// <summary>Ставит заданную позицию и очередь хода. Только для тестов: так проверяются редкие случаи (нет ходов) без подбора seed.</summary>
    /// <param name="board">Позиция.</param>
    /// <param name="mover">Чей ход.</param>
    internal void LoadPosition(Board board, PlayerColor mover)
    {
        _gameVersion++;
        _isAiThinking = false;
        ClearSelection();
        _turnStart = null;
        _lastMovePoints.Clear();
        _lastMover = null;
        _game = new GameState(_game.Rules, board, mover);
        StatusText = "Позиция загружена.";
        Refresh();
    }

    private static LevelOption FindOption(IReadOnlyList<LevelOption> options, DifficultyLevel level) =>
        options.First(option => option.Level == level);

    private void PrepareGame()
    {
        _gameVersion++;
        _isAiThinking = false;
        OnPropertyChanged(nameof(IsAiThinking));
        ClearSelection();
        _turnStart = null;
        _lastMovePoints.Clear();
        _lastMover = null;

        _human = _humanColor.Color;
        _ai = _human.Opponent();
        var variant = SelectedVariant.Variant;
        var rules = _rulesFactory.Create(variant);
        _game = new GameState(rules, PlayerColor.White);
        _diceRandom = _randomFactory.Create();
        _aiRandom = _randomFactory.Create();

        try
        {
            _selector = AiFactory.Create(SelectedLevel.Level, _evaluators.GetEvaluator(variant), _aiRandom, rules);
            StatusText = _human == PlayerColor.White ? "Бросьте кубики." : "Белые ходят первыми: ход соперника.";
            MainViewModelLog.GameStarted(_logger, variant.Name, SelectedLevel.Label, ColorTitles[_human]);
        }
        catch (DomainException ex)
        {
            _selector = null;
            StatusText = ex.Message;
            MainViewModelLog.AiCreationFailed(_logger, ex.Message);
        }

        Refresh();
    }

    private void ApplyLoadedSettings()
    {
        _isLoadingSettings = true;
        try
        {
            var loaded = _settings.Load();
            if (loaded.IsFailure)
            {
                MainViewModelLog.SettingsDefaulted(_logger, loaded.Error);
            }

            var stored = loaded.IsSuccess ? loaded.Value : AppSettings.Default;
            var variant = ResolveName(stored.Variant, "вариант", NardyVariant.Short);
            _selectedVariant = Variants.First(option => option.Variant == variant);
            _levels = _levelChooser.GetAvailableLevels(variant);
            var requested = ResolveName(stored.Level, "уровень", LevelChooser.DefaultLevel);
            _selectedLevel = FindOption(_levels, _levelChooser.ResolveSelection(variant, requested));
            var color = ResolveName(stored.HumanColor, "цвет человека", PlayerColor.White);
            _humanColor = Colors.First(option => option.Color == color);
            var theme = ResolveName(stored.Theme, "тема", AppTheme.Light);
            _selectedTheme = Themes.First(option => option.Theme == theme);
        }
        finally
        {
            _isLoadingSettings = false;
        }
    }

    private T ResolveName<T>(string? name, string settingTitle, T fallback)
        where T : Enumeration
    {
        if (name is null)
        {
            return fallback;
        }

        var parsed = Enumeration.FromName<T>(name);
        if (parsed.IsSuccess)
        {
            return parsed.Value;
        }

        MainViewModelLog.SettingIgnored(_logger, settingTitle, name);
        return fallback;
    }

    private void SaveSettings()
    {
        if (_isLoadingSettings)
        {
            return;
        }

        var saved = _settings.Save(new AppSettings(
            _selectedVariant.Variant.Name,
            _selectedLevel.Level.Name,
            _humanColor.Color.Name,
            _selectedTheme.Theme.Name));
        if (saved.IsFailure)
        {
            MainViewModelLog.SettingsSaveFailed(_logger, saved.Error);
        }
    }

    private void OnBoardCommand(object? parameter)
    {
        if (parameter is BoardHit hit)
        {
            OnBoardClick(hit);
        }
    }

    private Move? FindMoveToTarget(IReadOnlyList<Move> legal, BoardHit hit)
    {
        if (_selectedFrom is null && !_barSelected)
        {
            return null;
        }

        foreach (var move in legal)
        {
            var fromMatches = _barSelected ? move.IsBarEntry : !move.IsBarEntry && _selectedFrom == move.From;
            if (!fromMatches)
            {
                continue;
            }

            var toMatches = hit.Kind switch
            {
                BoardHitKind.Home => move.IsBearOff,
                BoardHitKind.Point => !move.IsBearOff && move.To == Point.FromNumber(hit.PointNumber),
                _ => false,
            };
            if (toMatches)
            {
                return move;
            }
        }

        return null;
    }

    private void ClearSelection()
    {
        _selectedFrom = null;
        _barSelected = false;
    }

    private void MarkLastMove(Move move, PlayerColor mover)
    {
        // Подсвечивается последний ход одного игрока: когда ходит другой, прежние пункты стираются.
        if (_lastMover != mover)
        {
            _lastMovePoints.Clear();
            _lastMover = mover;
        }

        if (move.IsPass)
        {
            return;
        }

        if (!move.IsBarEntry)
        {
            _lastMovePoints.Add(move.From.Number);
        }

        if (!move.IsBearOff)
        {
            _lastMovePoints.Add(move.To.Number);
        }
    }

    private void StartAiTurn()
    {
        var roll = _game.Roll(_diceRandom);
        if (roll.IsFailure || _selector is null)
        {
            StatusText = roll.IsFailure ? roll.Error : "ИИ недоступен.";
            Refresh();
            return;
        }

        _isAiThinking = true;
        StatusText = AiThinkingText;
        OnPropertyChanged(nameof(IsAiThinking));
        Refresh();

        var version = _gameVersion;
        var rules = _game.Rules;
        var board = _game.Board;
        var dice = roll.Value;
        var selector = _selector;
        var player = _ai;

        // Тяжёлая работа — вне UI-потока; результат публикуется через диспетчер (backend.md §6).
        _ = Task.Run(() =>
        {
            AiTurnPlan plan;
            try
            {
                plan = PlanTurn(rules, board, dice, player, selector);
            }
            catch (Exception ex)
            {
                MainViewModelLog.AiTurnFailed(_logger, ex);
                plan = AiTurnPlan.Failure("Ход ИИ завершился ошибкой.");
            }

            _dispatcher.Post(() => ApplyAiPlan(version, plan));
        });
    }

    private static AiTurnPlan PlanTurn(IRules rules, Board board, Dice dice, PlayerColor player, IMoveSelector selector)
    {
        // ИИ проигрывает ход на копии: настоящий GameState меняется только на UI-потоке.
        var simulation = new GameState(rules, board, player);
        var rolled = simulation.Roll(dice);
        if (rolled.IsFailure)
        {
            return AiTurnPlan.Failure(rolled.Error);
        }

        var moves = new List<Move>();
        while (!simulation.Status.IsFinished && simulation.CurrentPlayer == player)
        {
            var move = simulation.GetLegalMoves().Count == 0
                ? Move.Pass()
                : selector.SelectMove(simulation.Board, simulation.RemainingDice, player);
            var applied = simulation.ApplyMove(move);
            if (!applied.IsSuccess)
            {
                return AiTurnPlan.Failure(applied.Error);
            }

            moves.Add(move);
        }

        return AiTurnPlan.Success(moves.AsReadOnly());
    }

    private void ApplyAiPlan(int version, AiTurnPlan plan)
    {
        if (version != _gameVersion)
        {
            return;
        }

        var played = new List<string>();
        var error = plan.Error;
        foreach (var move in plan.Moves)
        {
            var result = _game.ApplyMove(move);
            if (!result.IsSuccess)
            {
                error = result.Error;
                MainViewModelLog.AiMoveRejected(_logger, result.Error);
                break;
            }

            MarkLastMove(move, _ai);
            played.Add(move.ToString());
        }

        _isAiThinking = false;
        OnPropertyChanged(nameof(IsAiThinking));
        MainViewModelLog.AiTurnApplied(_logger, played.Count);

        if (error is not null)
        {
            StatusText = error;
        }
        else if (_game.Status.IsFinished)
        {
            StatusText = FinishedText();
        }
        else
        {
            StatusText = $"{ColorTitles[_ai]}: {string.Join(", ", played)}. Ваш ход — бросьте кубики.";
        }

        Refresh();
    }

    private string FinishedText() =>
        _game.Winner is { } winner ? $"Партия окончена: победили {ColorTitles[winner].ToLowerInvariant()}." : "Партия окончена.";

    private void Refresh()
    {
        Board = BuildSnapshot();
        CurrentPlayerText = _game.Status.IsFinished ? "Партия окончена" : $"Ходят: {ColorTitles[_game.CurrentPlayer]}";
        DiceText = _game.Dice is { } dice ? $"Кубики: {dice}" : "Кубики не брошены";
        var board = _game.Board;
        ScoreText = string.Create(
            CultureInfo.CurrentCulture,
            $"Выброшено — Белые: {board.HomeCount(PlayerColor.White)}, Чёрные: {board.HomeCount(PlayerColor.Black)}. На баре — Белые: {board.BarCount(PlayerColor.White)}, Чёрные: {board.BarCount(PlayerColor.Black)}.");
        OnPropertyChanged(nameof(IsGameOver));
        OnPropertyChanged(nameof(HumanPlayer));
        RaiseCommandStates();
    }

    private void RaiseCommandStates()
    {
        _rollCommand.RaiseCanExecuteChanged();
        _passCommand.RaiseCanExecuteChanged();
        _undoCommand.RaiseCanExecuteChanged();
        OnPropertyChanged(nameof(CanRoll));
        OnPropertyChanged(nameof(CanPass));
        OnPropertyChanged(nameof(CanUndo));
    }

    private BoardSnapshot BuildSnapshot()
    {
        var board = _game.Board;
        var white = new int[Point.Count];
        var black = new int[Point.Count];
        for (var index = 0; index < Point.Count; index++)
        {
            var point = Point.FromIndex(index);
            white[index] = board.GetCheckers(point, PlayerColor.White);
            black[index] = board.GetCheckers(point, PlayerColor.Black);
        }

        var targets = new List<int>();
        var homeIsTarget = false;
        if (IsHumanTurn && !IsAiThinking && (_selectedFrom is not null || _barSelected))
        {
            foreach (var move in _game.GetLegalMoves())
            {
                var fromMatches = _barSelected ? move.IsBarEntry : !move.IsBarEntry && _selectedFrom == move.From;
                if (!fromMatches)
                {
                    continue;
                }

                if (move.IsBearOff)
                {
                    homeIsTarget = true;
                }
                else
                {
                    targets.Add(move.To.Number);
                }
            }
        }

        return new BoardSnapshot(
            white,
            black,
            board.BarCount(PlayerColor.White),
            board.BarCount(PlayerColor.Black),
            board.HomeCount(PlayerColor.White),
            board.HomeCount(PlayerColor.Black),
            BuildDice(),
            _selectedFrom?.Number,
            _barSelected,
            targets.AsReadOnly(),
            homeIsTarget,
            _lastMovePoints.Distinct().ToList().AsReadOnly(),
            _human == PlayerColor.White);
    }

    private IReadOnlyList<DieView> BuildDice()
    {
        if (_game.Dice is not { } dice)
        {
            return Array.Empty<DieView>();
        }

        var remaining = _game.RemainingDice.ToList();
        var faces = new List<DieView>();
        foreach (var value in dice.Values())
        {
            var unused = remaining.Remove(value);
            faces.Add(new DieView(value, !unused));
        }

        return faces.AsReadOnly();
    }

    private sealed record TurnStart(Board Board, Dice Dice, IReadOnlyList<int> LastMovePoints, PlayerColor? LastMover);

    private sealed record AiTurnPlan(IReadOnlyList<Move> Moves, string? Error)
    {
        public static AiTurnPlan Success(IReadOnlyList<Move> moves) => new(moves, null);

        public static AiTurnPlan Failure(string error) => new(Array.Empty<Move>(), error);
    }
}
