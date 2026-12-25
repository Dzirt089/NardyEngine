using System.Globalization;
using Microsoft.Extensions.Logging;
using Nardy.App.Controls;
using Nardy.App.Services;
using Nardy.App.Services.Network;
using Nardy.App.Services.Updates;

namespace Nardy.App.ViewModels;

/// <summary>
/// Главная модель представления: выбор варианта, уровня, цвета и темы, команды партии, ход ИИ. Состояние партии живёт только
/// в <see cref="GameState"/> из Core; здесь оно переводится в свойства и команды (backend.md §6, AGENTS_NARDY.md §7).
/// Белые всегда ходят первыми: если человек играет Чёрными, первый ход делает ИИ.
/// </summary>
public sealed partial class MainViewModel : ViewModelBase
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
    private const string MoveWithoutDataText = "нет данных";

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
    private readonly DelegateCommand _endTurnCommand;
    private readonly List<int> _lastMovePoints = new();

    private PlayerColor _human = PlayerColor.White;
    private PlayerColor _turnActor = PlayerColor.White;
    private readonly IGameHistoryStore _history;
    private readonly TimeProvider _time;
    private DateTimeOffset _gameStartedAt;
    private PlayerColor _ai = PlayerColor.Black;
    private PlayerColor? _lastMover;
    private GameState _game;
    private IMoveSelector? _selector;
    private Random _diceRandom;
    private Random _aiRandom;
    private TurnStart? _turnStart;
    private readonly List<TurnStep> _turnSteps = [];
    private int _gameVersion;
    private int _movesPlayed;
    private int _hitsWhite;
    private int _hitsBlack;
    private Board? _previousBoard;
    private int _previousBarOpponent;
    private Point? _selectedFrom;
    private bool _barSelected;
    private CompositeRoute? _pendingRoute;
    private DelegateCommand? _pendingMoveCommand;
    private bool _isAiThinking;
    private long _rollId;
    private bool _rollByHuman = true;
    private bool _reduceMotion;
    private bool _autoRoll = true;
    private bool _openingRoll = true;
    private bool _openingPending;
    private Dice? _openingDice;
    private string? _openingNote;
    private bool _awaitingEndTurn;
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
    private string _statsHomeText = string.Empty;
    private string _statsBarText = string.Empty;
    private string _statsHouseText = string.Empty;
    private string _statsPipText = string.Empty;
    private string _statsHitsText = string.Empty;
    private string _statsMovesText = string.Empty;
    private string _opponentInfoText = string.Empty;
    private string _opponentLevelText = string.Empty;

    /// <summary>Создаёт модель; зависимости приходят конструктором (IServiceProvider не передаётся).</summary>
    /// <param name="levelChooser">Список доступных уровней.</param>
    /// <param name="rulesFactory">Фабрика правил вариантов.</param>
    /// <param name="evaluators">Оценщики позиции по вариантам.</param>
    /// <param name="randomFactory">Источник генераторов случайных чисел.</param>
    /// <param name="dispatcher">Публикация на UI-поток.</param>
    /// <param name="settings">Хранилище настроек.</param>
    /// <param name="history">История партий.</param>
    /// <param name="time">Часы приложения (время записи партий).</param>
    /// <param name="feedback">Звук и вибрация платформы.</param>
    /// <param name="updates">Сервис проверки и установки обновлений.</param>
    /// <param name="linkSharer">Передача ссылки на последний релиз.</param>
    /// <param name="network">Сервис локальной игры по Wi-Fi.</param>
    /// <param name="playerNames">Имя игрока для объявлений в Wi-Fi-игре.</param>
    /// <param name="logger">Журнал.</param>
    public MainViewModel(
        LevelChooser levelChooser,
        GameRulesFactory rulesFactory,
        IEvaluatorProvider evaluators,
        IRandomFactory randomFactory,
        IUiDispatcher dispatcher,
        ISettingsStore settings,
        IGameHistoryStore history,
        TimeProvider time,
        IGameFeedback feedback,
        IUpdateService updates,
        ILinkSharer linkSharer,
        ILanGameService network,
        IPlayerNameProvider playerNames,
        ILogger<MainViewModel> logger)
    {
        ArgumentNullException.ThrowIfNull(history);
        ArgumentNullException.ThrowIfNull(time);
        ArgumentNullException.ThrowIfNull(updates);
        ArgumentNullException.ThrowIfNull(linkSharer);
        ArgumentNullException.ThrowIfNull(network);
        ArgumentNullException.ThrowIfNull(playerNames);
        _history = history;
        _time = time;
        _updates = updates;
        _linkSharer = linkSharer;
        _network = network;
        _playerNames = playerNames;
        SubscribeNetwork();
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
        LoadHistory();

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
        InitFeel(feedback);
        ApplyLoadedSettings();

        _newGameCommand = new DelegateCommand(_ => NewGame());
        _rollCommand = new DelegateCommand(_ => Roll(), _ => CanRoll);
        _passCommand = new DelegateCommand(_ => Pass(), _ => CanPass);
        _undoCommand = new DelegateCommand(_ => Undo(), _ => CanUndo);
        _boardClickCommand = new DelegateCommand(OnBoardCommand);
        _endTurnCommand = new DelegateCommand(_ => EndTurn(), _ => CanEndTurn);
        InitTutorial();

        _diceRandom = _randomFactory.CreateDice();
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

    /// <summary>Сообщение о загруженной нейросети для меню; пусто, если модель недоступна.</summary>
    public string ModelStatusText =>
        _evaluators.GetEvaluator(SelectedVariant.Variant) is { IsReady: true }
            ? SelectedVariant.Variant == NardyVariant.Long
                ? "Модель длинных нард загружена: доступны нейро-уровни (ориентир КМС)."
                : "Модель wildbg загружена: доступны нейро-уровни (ориентир КМС)."
            : string.Empty;

    /// <summary>Механика выбранного уровня: чем играет соперник (случайные ходы, эвристика, MCTS, нейро-MCTS).</summary>
    public string LevelMechanismText => SelectedLevel.Level.MechanismText;

    /// <summary>Есть ли сообщение о загруженной модели для показа в меню.</summary>
    public bool HasModelStatus => ModelStatusText.Length > 0;

    /// <summary>Выбран нейроуровень при готовой модели — в шапке показывается бейдж «нейро».</summary>
    public bool IsNeuralOpponent =>
        !IsFriendGame && !IsNetworkGame && _evaluators.GetEvaluator(SelectedVariant.Variant) is { IsReady: true } && SelectedLevel.Level.NeuralNetworkRequired;

    /// <summary>Строка версии для шторки «Подробности» (спека 22, §3).</summary>
    public string VersionText => AppVersion.Display;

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
            OnPropertyChanged(nameof(ModelStatusText));
            OnPropertyChanged(nameof(HasModelStatus));
            OnPropertyChanged(nameof(IsNeuralOpponent));
            OnPropertyChanged(nameof(SetupTitle));
            OnPropertyChanged(nameof(SetupSubtitle));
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
                OnPropertyChanged(nameof(IsNeuralOpponent));
                OnPropertyChanged(nameof(LevelMechanismText));
                OnPropertyChanged(nameof(OpponentLevelText));
                OnPropertyChanged(nameof(LevelRecordText));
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

    /// <summary>Уменьшить анимации: бросок кубиков и полёты шашек показываются сразу. Сохраняется в настройках.</summary>
    public bool ReduceMotion
    {
        get => _reduceMotion;
        set
        {
            if (SetProperty(ref _reduceMotion, value))
            {
                SaveSettings();
            }
        }
    }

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
        private set
        {
            if (SetProperty(ref _statusText, value))
            {
                OnPropertyChanged(nameof(ActionNoteText));
                OnPropertyChanged(nameof(HasActionNote));
            }
        }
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

    /// <summary>Выброшенные шашки по цветам (подсказка «из 15»).</summary>
    public string StatsHomeText
    {
        get => _statsHomeText;
        private set => SetProperty(ref _statsHomeText, value);
    }

    /// <summary>Шашки на баре по цветам.</summary>
    public string StatsBarText
    {
        get => _statsBarText;
        private set => SetProperty(ref _statsBarText, value);
    }

    /// <summary>Шашки в домашней зоне по цветам.</summary>
    public string StatsHouseText
    {
        get => _statsHouseText;
        private set => SetProperty(ref _statsHouseText, value);
    }

    /// <summary>Сколько очков осталось пройти (пипсы) по цветам; меньше — ближе к победе.</summary>
    public string StatsPipText
    {
        get => _statsPipText;
        private set => SetProperty(ref _statsPipText, value);
    }

    /// <summary>Сколько шашек сбито соперниками у каждого цвета.</summary>
    public string StatsHitsText
    {
        get => _statsHitsText;
        private set => SetProperty(ref _statsHitsText, value);
    }

    /// <summary>Сколько шагов сыграно в партии (включая шаги ИИ).</summary>
    public string StatsMovesText
    {
        get => _statsMovesText;
        private set => SetProperty(ref _statsMovesText, value);
    }

    /// <summary>Соперник одной строкой: уровень, вариант, цвет человека.</summary>
    public string OpponentInfoText
    {
        get => _opponentInfoText;
        private set => SetProperty(ref _opponentInfoText, value);
    }

    /// <summary>Разряд-ориентир соперника коротко для шапки (например, «КМС», «I разряд», «Без разряда»).</summary>
    public string OpponentLevelText
    {
        get => _opponentLevelText;
        private set => SetProperty(ref _opponentLevelText, value);
    }

    /// <summary>Партия идёт (не окончена): показываются игровые действия.</summary>
    public bool IsPlaying => !IsGameOver;

    /// <summary>Партия окончена.</summary>
    public bool IsGameOver => _game.Status.IsFinished;

    /// <summary>Цвет человека в текущей партии.</summary>
    public PlayerColor HumanPlayer => _human;

    /// <summary>Состояние партии (только для чтения; изменяется через команды модели).</summary>
    public GameState Game => _game;

    /// <summary>Можно бросить кубики.</summary>
    public bool CanRoll => !IsNetworkGame && !IsColorDrawOpen && (IsFriendGame || _selector is not null) && !IsAiThinking && !IsGameOver && IsHumanTurn && _game.Dice is null;

    /// <summary>Можно пропустить ход: кубики брошены, ходов нет.</summary>
    public bool CanPass => !IsAiThinking && !IsGameOver && IsHumanTurn && !_awaitingEndTurn && _game.Dice is not null && _game.GetLegalMoves().Count == 0;

    /// <summary>
    /// Можно отменить последний шаг текущего хода (по одному кубику). Прошлые ходы и ход ИИ не отменяются.
    /// В сетевой партии ведущий отменяет свой шаг сам, гость отправляет запрос ведущему.
    /// </summary>
    public bool CanUndo
    {
        get
        {
            if (IsAiThinking || IsGameOver || _networkDisconnected)
            {
                return false;
            }

            if (IsNetworkGame)
            {
                if (_networkRequestPending || _turnActor != _human)
                {
                    return false;
                }

                return IsNetworkHost
                    ? _networkTurnMoves.Count > 0 && _turnSteps.Count > 0
                    : _networkTurnMoves.Count > 0;
            }

            return _turnSteps.Count > 0 && _game.CanUndoLastMove;
        }
    }

    /// <summary>Кубики сыграны, ход ждёт подтверждения «Закончить ход» (спека 17, §3.3).</summary>
    public bool CanEndTurn =>
        _awaitingEndTurn && !IsAiThinking && !IsGameOver && !_networkRequestPending
        && (!IsNetworkGame || _turnActor == _human);

    /// <summary>Команда «Закончить ход».</summary>
    public DelegateCommand EndTurnCommand => _endTurnCommand;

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

    /// <summary>Есть отложенный ход на свою шашку, которую только что выбрали вместо предыдущей.</summary>
    public bool HasPendingMove => _pendingRoute is not null;

    /// <summary>Подпись кнопки подтверждения отложенного хода, например «Пойти 24→20».</summary>
    public string PendingMoveText
    {
        get
        {
            if (_pendingRoute is not { } route)
            {
                return string.Empty;
            }

            var first = route.Steps[0];
            var from = first.IsBarEntry ? "Бар" : first.From.Number.ToString(CultureInfo.CurrentCulture);
            return string.Create(CultureInfo.CurrentCulture, $"Пойти {from}→{route.TargetNumber}");
        }
    }

    /// <summary>Команда подтверждения хода на свою шашку, выбранную вместо предыдущей.</summary>
    public DelegateCommand PendingMoveCommand => _pendingMoveCommand ??= new DelegateCommand(_ => ConfirmPendingMove());

    private bool IsHumanTurn => IsFriendGame
        ? !IsGameOver && !_awaitingEndTurn
        : IsNetworkGame
            ? !IsGameOver && !_awaitingEndTurn && !_networkRequestPending
                && _turnActor == _human && _game.CurrentPlayer == _human && _game.Dice is not null
            : _game.CurrentPlayer == _human;

    /// <summary>Начинает новую партию с выбранными вариантом, уровнем и цветом; если человек играет Чёрными, ИИ ходит первым.</summary>
    public void NewGame()
    {
        if (IsNetworkGame)
        {
            StatusText = "В сетевой партии новая партия создаётся через экран «Игра по Wi-Fi».";
            Refresh();
            return;
        }

        PrepareGame();
        Start();
    }

    /// <summary>
    /// Запускает ход ИИ, если очередь у него (человек играет Чёрными). Вызывается после создания окна, а не из конструктора:
    /// диспетчер UI к этому моменту уже существует.
    /// </summary>
    public void Start()
    {
        if (IsNetworkGame || IsColorDrawOpen || !IsArenaOpen || IsAiThinking || IsGameOver || _game.Dice is not null || (!IsFriendGame && _selector is null) || _awaitingEndTurn)
        {
            return;
        }

        if (_openingPending)
        {
            PlayOpening();
        }
        else if (IsFriendGame)
        {
            StartFriendTurn();
        }
        else if (_game.CurrentPlayer == _ai)
        {
            StartAiTurn();
        }
        else if (_autoRoll)
        {
            // Спека 17, §3.3: ход человека начинается с автоматического броска.
            Roll();
        }
    }

    /// <summary>Подтверждает сыгранный ход и передаёт очередь сопернику.</summary>
    public void EndTurn()
    {
        if (!CanEndTurn)
        {
            return;
        }

        if (IsNetworkGuest)
        {
            _networkRequestPending = true;
            StatusText = NetworkEndTurnSentText;
            Refresh();
            RefreshNetworkGameState();
            _ = SendNetworkEndTurnRequestAsync();
            return;
        }

        if (IsNetworkGame)
        {
            HostCompleteNetworkTurn();
            return;
        }

        _awaitingEndTurn = false;
        _reviewText = null;
        AppendHumanMoveLog();
        if (!IsFriendGame && _turnStart is { } start)
        {
            ReviewTurn(start);
        }

        _turnStart = null;
        _turnSteps.Clear();
        if (IsFriendGame)
        {
            StartFriendTurn();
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

        if (IsFriendGame)
        {
            _turnActor = _game.CurrentPlayer;
        }

        _openingPending = false;
        var result = _game.Roll(_diceRandom);
        if (result.IsFailure)
        {
            StatusText = result.Error;
            Refresh();
            return;
        }

        BeginHumanTurn(result.Value);
    }

    /// <summary>Начинает ход человека с уже брошенными кубиками: номер броска, статистика, точка отмены, подсказка.</summary>
    /// <param name="dice">Кубики этого хода.</param>
    private void BeginHumanTurn(Dice dice)
    {
        var actor = IsFriendGame ? _turnActor : _human;
        _rollId++;
        _rollByHuman = true;
        CountRoll(actor, dice);

        _turnStart = new TurnStart(_game.Board, dice, _lastMovePoints.ToArray(), _lastMoveArrows.ToArray(), _lastMover, _movesPlayed, _hitsWhite, _hitsBlack, actor);
        _turnSteps.Clear();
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

    /// <summary>Отменяет последний шаг текущего хода (один кубик); повторное нажатие откатывает предыдущий шаг.</summary>
    public void Undo()
    {
        if (!CanUndo)
        {
            return;
        }

        if (IsNetworkGuest)
        {
            RequestNetworkUndo();
            return;
        }

        if (!UndoLastLocalStep())
        {
            return;
        }

        StatusText = "Шаг отменён: выберите шашку.";
        Refresh();
        if (IsNetworkHost)
        {
            BroadcastNetworkState();
        }
    }

    /// <summary>Откатывает последний шаг локального хода и сопутствующие счётчики; возвращает <see langword="false"/>, если шага нет.</summary>
    private bool UndoLastLocalStep()
    {
        if (_turnSteps.Count == 0 || !_game.CanUndoLastMove)
        {
            return false;
        }

        var undone = _game.UndoLastMove();
        if (undone.IsFailure)
        {
            return false;
        }

        var step = _turnSteps[^1];
        _turnSteps.RemoveAt(_turnSteps.Count - 1);
        _lastMovePoints.Clear();
        _lastMovePoints.AddRange(step.LastMovePoints);
        _lastMoveArrows.Clear();
        _lastMoveArrows.AddRange(step.LastMoveArrows);
        _lastMover = step.LastMover;
        _movesPlayed = step.MovesPlayed;
        _hitsWhite = step.HitsWhite;
        _hitsBlack = step.HitsBlack;
        _previousBoard = step.PreviousBoard;
        _previousBarOpponent = step.PreviousBarOpponent;
        if (_pendingHumanMoves.Count > step.PendingMoves)
        {
            _pendingHumanMoves.RemoveRange(step.PendingMoves, _pendingHumanMoves.Count - step.PendingMoves);
        }

        if (IsNetworkHost && _networkTurnMoves.Count > 0)
        {
            _networkTurnMoves.RemoveAt(_networkTurnMoves.Count - 1);
        }

        _awaitingEndTurn = false;
        ClearSelection();
        return true;
    }

    /// <summary>Применяет ход человека (или пропуск). Сыгранный ход ждёт «Закончить ход», пропуск передаёт очередь сразу.</summary>
    /// <param name="move">Ход из <see cref="GameState.GetLegalMoves"/> или <see cref="Move.Pass"/>.</param>
    /// <returns>Итог применения.</returns>
    public MoveResult PlayMove(Move move) => PlaySteps(new[] { move });

    /// <summary>Применяет цепочку шагов одной шашки (ход на сумму кубиков, спека 17, §3.2) по одному шагу через Core.</summary>
    /// <param name="steps">Шаги по порядку; каждый легален в позиции после предыдущего.</param>
    /// <returns>Итог последнего применённого шага.</returns>
    public MoveResult PlaySteps(IReadOnlyList<Move> steps)
    {
        ArgumentNullException.ThrowIfNull(steps);
        if (steps.Count == 0)
        {
            return MoveResult.Failure(Move.None, "Ход не задан.");
        }

        if ((!IsHumanTurn && !(IsNetworkHost && _processingRemoteMove)) || IsAiThinking)
        {
            return MoveResult.Failure(steps[0], "Сейчас не ваш ход.");
        }

        ClearSelection();
        if (IsNetworkGuest)
        {
            return RequestNetworkMove(steps);
        }

        var actor = IsFriendGame || IsNetworkGame ? _turnActor : _human;
        var result = MoveResult.Failure(steps[0], "Ход не задан.");
        var passed = false;
        foreach (var move in steps)
        {
            var step = new TurnStep(
                _lastMovePoints.ToArray(),
                _lastMoveArrows.ToArray(),
                _lastMover,
                _movesPlayed,
                _hitsWhite,
                _hitsBlack,
                _previousBoard,
                _previousBarOpponent,
                _pendingHumanMoves.Count);
            result = _game.ApplyMove(move);
            if (!result.IsSuccess)
            {
                MainViewModelLog.MoveRejected(_logger, result.Error);
                StatusText = result.Error;
                Refresh();
                return result;
            }

            if (!move.IsPass)
            {
                _turnSteps.Add(step);
            }

            if (IsNetworkHost)
            {
                _networkTurnMoves.Add(NetworkMove.FromMove(result.Move));
            }

            passed = move.IsPass;
            MarkLastMove(move, actor);
            CountStep(actor);
            RecordHumanStep(move);
            if (_game.Status.IsFinished || _game.CurrentPlayer != actor)
            {
                break;
            }
        }

        if (_game.Status.IsFinished)
        {
            AppendHumanMoveLog();
            StatusText = FinishedText();
        }
        else if (IsNetworkGame)
        {
            if (passed)
            {
                AppendHumanMoveLog();
                _awaitingEndTurn = false;
                _turnStart = null;
                StartNetworkTurnOnHost();
                return result;
            }

            if (_game.CurrentPlayer != actor || _game.Dice is null)
            {
                _awaitingEndTurn = true;
                StatusText = EndTurnHintText + ".";
            }
            else
            {
                _awaitingEndTurn = false;
                StatusText = "Выберите шашку.";
            }
        }
        else if (IsFriendGame)
        {
            if (_game.CurrentPlayer != actor)
            {
                if (passed)
                {
                    AppendHumanMoveLog();
                    StartFriendTurn();
                    return result;
                }

                _awaitingEndTurn = true;
                StatusText = EndTurnHintText + ".";
            }
            else
            {
                StatusText = "Выберите шашку.";
            }
        }
        else if (_game.CurrentPlayer == _ai && passed)
        {
            AppendHumanMoveLog();
            StartAiTurn();
            return result;
        }
        else if (_game.CurrentPlayer == _ai)
        {
            _awaitingEndTurn = true;
            StatusText = EndTurnHintText + ".";
        }
        else
        {
            StatusText = "Выберите шашку.";
        }

        Refresh();
        if (IsNetworkHost)
        {
            BroadcastNetworkState();
        }

        return result;
    }

    /// <summary>Обрабатывает клик по доске: до броска — бросок кубиков, иначе выбор шашки или ход на цель.</summary>
    /// <param name="hit">Область под указателем.</param>
    public void OnBoardClick(BoardHit hit)
    {
        if (CanRoll)
        {
            // Спека 16, §4: до броска тап по доске бросает кубики (как кнопка «Бросить кубики»).
            Roll();
            return;
        }

        if (IsAiThinking || IsGameOver || !IsHumanTurn || _game.Dice is null)
        {
            return;
        }

        var legal = _game.GetLegalMoves();
        var isBarSelected = hit.Kind == BoardHitKind.Bar && _barSelected;
        var isPointSelected = hit.Kind == BoardHitKind.Point && _selectedFrom == Point.FromNumber(hit.PointNumber);
        var canSelectBar = hit.Kind == BoardHitKind.Bar && legal.Any(m => m.IsBarEntry);
        var canSelectPoint = hit.Kind == BoardHitKind.Point
            && legal.Any(m => !m.IsBarEntry && m.From == Point.FromNumber(hit.PointNumber));
        var pendingRoute = FindRoute(hit);

        // Спека 37, 40: тап по другой своей шашке (или бару), которой сейчас можно ходить, переключает выбор
        // и никогда не выполняет ход первой шашкой — даже если этот пункт является целью для неё. Если ход на эту
        // шашку был легален, он запоминается и доступен кнопкой подтверждения в панели действий.
        if ((canSelectBar && !isBarSelected) || (canSelectPoint && !isPointSelected))
        {
            ClearSelection();
            if (canSelectBar)
            {
                _barSelected = true;
            }
            else
            {
                _selectedFrom = Point.FromNumber(hit.PointNumber);
                _pendingRoute = pendingRoute;
            }

            Refresh();
            return;
        }

        if (isBarSelected || isPointSelected)
        {
            // Повторный тап по выбранному источнику оставляет его выбранным: это нужно для перетаскивания.
            return;
        }

        if (FindRoute(hit) is { } route)
        {
            PlaySteps(route.Steps);
            return;
        }

        ClearSelection();
        Refresh();
    }

    /// <summary>Снимает выделение шашки или бара, если оно есть; возвращает <see langword="true"/>, если выбор был снят.</summary>
    public bool ClearSelectionIfAny()
    {
        if (_selectedFrom is null && !_barSelected)
        {
            return false;
        }

        ClearSelection();
        Refresh();
        return true;
    }

    /// <summary>Ставит заданную позицию и очередь хода. Только для тестов: так проверяются редкие случаи (нет ходов) без подбора seed.</summary>
    /// <param name="board">Позиция.</param>
    /// <param name="mover">Чей ход.</param>
    internal void LoadPosition(Board board, PlayerColor mover)
    {
        _gameVersion++;
        _openingPending = false;
        _isAiThinking = false;
        _awaitingEndTurn = false;
        _turnActor = mover;
        ClearSelection();
        _turnStart = null;
        _turnSteps.Clear();
        _lastMovePoints.Clear();
        _lastMoveArrows.Clear();
        ResetMoveLog();
        _lastMover = null;
        _movesPlayed = 0;
        _hitsWhite = 0;
        _hitsBlack = 0;
        ResetDiceStats();
        ResetMentor();
        ResetProgress();
        _game = new GameState(_game.Rules, board, mover);
        _gameStartedAt = _time.GetUtcNow();
        _previousBoard = _game.Board;
        _previousBarOpponent = _game.Board.BarCount(mover.Opponent());
        StatusText = "Позиция загружена.";
        Refresh();
    }

    /// <summary>Ставит позицию, очередь хода и кубики. Только для тестов редких случаев (взятие, нет ходов).</summary>
    /// <param name="board">Позиция.</param>
    /// <param name="mover">Чей ход.</param>
    /// <param name="dice">Кубики этой очереди.</param>
    internal void LoadPosition(Board board, PlayerColor mover, Dice dice)
    {
        LoadPosition(board, mover);
        _game.Roll(dice);
        _rollId++;
        _turnActor = mover;
        _rollByHuman = mover == _human;
        _turnStart = new TurnStart(_game.Board, dice, Array.Empty<int>(), Array.Empty<HintArrow>(), null, 0, 0, 0, mover);
        StatusText = "Выберите шашку.";
        Refresh();
    }

    private static LevelOption FindOption(IReadOnlyList<LevelOption> options, DifficultyLevel level) =>
        options.First(option => option.Level == level);

    private void PrepareGame()
    {
        _gameVersion++;
        // Новая партия — новый номер броска: недоигранный бросок прошлой партии обрывается, а не продолжается на новой доске.
        _rollId++;
        _isAiThinking = false;
        _awaitingEndTurn = false;
        _networkRole = NetworkRole.None;
        _networkRequestPending = false;
        _networkDisconnected = false;
        _networkDisconnectText = string.Empty;
        _networkTurnMoves.Clear();
        OnPropertyChanged(nameof(IsAiThinking));
        ClearSelection();
        ResetDiceStats();
        ResetMentor();
        ResetProgress();
        _turnStart = null;
        _turnSteps.Clear();
        _lastMovePoints.Clear();
        _lastMoveArrows.Clear();
        ResetMoveLog();
        _lastMover = null;
        _movesPlayed = 0;
        _hitsWhite = 0;
        _hitsBlack = 0;

        _openingPending = false;
        _openingDice = null;
        _openingNote = null;
        ResetColorDraw();
        _human = PlayerColor.White;
        _ai = PlayerColor.Black;
        _turnActor = PlayerColor.White;
        var variant = SelectedVariant.Variant;
        var rules = _rulesFactory.Create(variant);
        _game = new GameState(rules, PlayerColor.White);
        _gameStartedAt = _time.GetUtcNow();
        _previousBoard = _game.Board;
        _previousBarOpponent = 0;
        _diceRandom = _randomFactory.CreateDice();
        _aiRandom = _randomFactory.Create();

        if (_gameFriendMode)
        {
            _selector = null;
            _openingPending = _openingRoll;
            StatusText = _openingRoll ? OpeningPendingText : FriendRollStatus(PlayerColor.White);
            MainViewModelLog.GameStarted(_logger, variant.Name, FriendModeTitle, ColorTitles[_human]);
        }
        else
        {
            try
            {
                // Сначала жребий: от его исхода зависит, за кого играет человек и кто начинает партию.
                BeginColorDraw();
                _selector = AiFactory.Create(SelectedLevel.Level, _evaluators.GetEvaluator(variant), _aiRandom, rules);
                MainViewModelLog.GameStarted(_logger, variant.Name, SelectedLevel.Label, ColorTitles[_human]);
            }
            catch (DomainException ex)
            {
                _selector = null;
                ResetColorDraw();
                StatusText = ex.Message;
                MainViewModelLog.AiCreationFailed(_logger, ex.Message);
            }
        }

        Refresh();
        RaiseColorDrawChanged();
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
            _reduceMotion = stored.ReduceMotion;
            _autoRoll = !stored.ManualRoll;
            _openingRoll = !stored.SkipOpeningRoll;
            _tutorialSeen = stored.TutorialSeen;
            _isTutorialOpen = !stored.TutorialSeen;
            ApplyFeelSettings(stored);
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

        var saved = _settings.Save(WithFeelSettings(new AppSettings(
            _selectedVariant.Variant.Name,
            _selectedLevel.Level.Name,
            _humanColor.Color.Name,
            _selectedTheme.Theme.Name)
        {
            ReduceMotion = _reduceMotion,
            ManualRoll = !_autoRoll,
            SkipOpeningRoll = !_openingRoll,
            TutorialSeen = _tutorialSeen,
        }));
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

    private CompositeRoute? FindRoute(BoardHit hit)
    {
        var target = hit.Kind switch
        {
            BoardHitKind.Home => CompositeMoves.HomeTarget,
            BoardHitKind.Point => hit.PointNumber,
            _ => (int?)null,
        };
        return target is { } number ? SelectedRoutes().FirstOrDefault(route => route.TargetNumber == number) : null;
    }

    private IReadOnlyList<CompositeRoute> SelectedRoutes()
    {
        if ((_selectedFrom is null && !_barSelected) || !IsHumanTurn || IsAiThinking || _game.Dice is null || _game.Status.IsFinished)
        {
            return Array.Empty<CompositeRoute>();
        }

        var actor = IsFriendGame ? _turnActor : _human;
        return CompositeMoves.FindRoutes(_game.Rules, _game.Board, actor, _game.RemainingDice, _barSelected ? null : _selectedFrom);
    }

    private void ClearSelection()
    {
        _selectedFrom = null;
        _barSelected = false;
        _pendingRoute = null;
        ClearHint();
    }

    private void ConfirmPendingMove()
    {
        if (_pendingRoute is not { } route || !IsHumanTurn || IsAiThinking || _game.Dice is null || _game.Status.IsFinished)
        {
            ClearSelection();
            Refresh();
            return;
        }

        var steps = route.Steps;
        ClearSelection();
        PlaySteps(steps);
    }

    private void MarkLastMove(Move move, PlayerColor mover)
    {
        // Подсвечивается последний ход одного игрока: когда ходит другой, прежние пункты стираются.
        if (_lastMover != mover)
        {
            _lastMovePoints.Clear();
            _lastMoveArrows.Clear();
            _lastMover = mover;
        }

        MarkLastMoveArrow(move);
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

    private void StartAiTurn(Dice? preset = null, string? statusPrefix = null)
    {
        if (IsFriendGame || IsNetworkGame)
        {
            return;
        }

        var roll = preset is { } presetDice ? _game.Roll(presetDice) : _game.Roll(_diceRandom);
        if (roll.IsSuccess)
        {
            _rollId++;
            _rollByHuman = false;
            CountRoll(_ai, roll.Value);
        }

        if (roll.IsFailure || _selector is null)
        {
            StatusText = roll.IsFailure ? roll.Error : "ИИ недоступен.";
            Refresh();
            return;
        }

        _isAiThinking = true;
        StatusText = statusPrefix is null ? AiThinkingText : $"{statusPrefix} {AiThinkingText}";
        OnPropertyChanged(nameof(IsAiThinking));
        Refresh();

        var version = _gameVersion;
        var rules = _game.Rules;
        var board = _game.Board;
        var dice = roll.Value;
        var selector = _selector;
        var player = _ai;
        var pendingReview = TakePendingReview();

        // Тяжёлая работа — вне UI-потока; результат публикуется через диспетчер (backend.md §6).
        // Сначала ждём разбор хода человека: оценщик не вызывается из двух потоков сразу (спека 18, §2.5).
        _ = Task.Run(async () =>
        {
            var review = await pendingReview.ConfigureAwait(false);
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

            // Разбор хода человека и ход соперника — одной публикацией: сначала оценка, затем ход.
            _dispatcher.Post(() =>
            {
                if (review is not null)
                {
                    ApplyReview(version, review);
                }

                ApplyAiPlan(version, plan);
            });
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
            CountStep(_ai);
            played.Add(move.ToString());
        }

        AppendAiMoveLog(played);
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
        else if (_autoRoll && IsHumanTurn && _selector is not null)
        {
            // Спека 17, §3.3: после хода соперника кубики человека бросаются сами.
            var opponentMoves = $"{TakeOpeningNote()}{ColorTitles[_ai]}: {string.Join(", ", played)}.";
            Roll();
            StatusText = $"{opponentMoves} {StatusText}";
            return;
        }
        else
        {
            StatusText = $"{TakeOpeningNote()}{ColorTitles[_ai]}: {string.Join(", ", played)}. Ваш ход — бросьте кубики.";
        }

        Refresh();
    }

    private string FinishedText() =>
        _game.Winner is { } winner ? $"Партия окончена: победили {ColorTitles[winner].ToLowerInvariant()}." : "Партия окончена.";

    private void CountStep(PlayerColor mover)
    {
        var board = _game.Board;
        _previousBoard ??= board;
        var opponent = mover.Opponent();
        var barDelta = board.BarCount(opponent) - _previousBarOpponent;
        if (barDelta > 0)
        {
            if (ReferenceEquals(mover, PlayerColor.White))
            {
                _hitsWhite += barDelta;
            }
            else
            {
                _hitsBlack += barDelta;
            }
        }

        if (!board.Equals(_previousBoard))
        {
            _movesPlayed++;
        }

        _previousBoard = board;
        _previousBarOpponent = board.BarCount(opponent);
    }

    private void Refresh()
    {
        Board = BuildSnapshot();
        CurrentPlayerText = _game.Status.IsFinished ? "Партия окончена" : $"Ходят: {ColorTitles[_game.CurrentPlayer]}";
        DiceText = _game.Dice is { } dice ? $"На кубиках: {dice}" : "Кубики ещё не брошены";
        var board = _game.Board;
        ScoreText = string.Create(
            CultureInfo.CurrentCulture,
            $"Выброшено — Белые: {board.HomeCount(PlayerColor.White)}, Чёрные: {board.HomeCount(PlayerColor.Black)}. На баре — Белые: {board.BarCount(PlayerColor.White)}, Чёрные: {board.BarCount(PlayerColor.Black)}.");
        RefreshStatistics(board);
        OnPropertyChanged(nameof(IsGameOver));
        OnPropertyChanged(nameof(IsPlaying));
        OnPropertyChanged(nameof(HumanPlayer));
        RaiseCommandStates();
    }

    private void RefreshStatistics(Board board)
    {
        var variant = SelectedVariant.Variant;
        StatsHomeText = $"Белые {board.HomeCount(PlayerColor.White)} · Чёрные {board.HomeCount(PlayerColor.Black)} из {Nardy.Core.Board.CheckersPerPlayer}";
        StatsBarText = $"Белые {board.BarCount(PlayerColor.White)} · Чёрные {board.BarCount(PlayerColor.Black)}";
        StatsHouseText = $"Белые {GameStatistics.HouseCount(board, PlayerColor.White, variant)} · Чёрные {GameStatistics.HouseCount(board, PlayerColor.Black, variant)}";
        StatsPipText = $"Белые {GameStatistics.PipCount(board, PlayerColor.White, variant)} · Чёрные {GameStatistics.PipCount(board, PlayerColor.Black, variant)}";
        StatsHitsText = $"Белые {_hitsWhite} · Чёрные {_hitsBlack}";
        StatsMovesText = _movesPlayed.ToString(CultureInfo.CurrentCulture);
        OpponentInfoText = IsNetworkGame
            ? $"Игра по Wi-Fi · {SelectedVariant.Title} · вы: {ColorTitles[_human]}"
            : IsFriendGame
                ? $"Партия с другом · {SelectedVariant.Title}"
                : $"{SelectedLevel.Label} · {SelectedVariant.Title} · вы: {ColorTitles[_human]}";
        OpponentLevelText = IsFriendGame || IsNetworkGame ? string.Empty : SelectedLevel.Level.SportsRank;
        OnPropertyChanged(nameof(IsNeuralOpponent));
        OnPropertyChanged(nameof(ModelStatusText));
        OnPropertyChanged(nameof(HasModelStatus));
    }

    private void RaiseCommandStates()
    {
        _rollCommand.RaiseCanExecuteChanged();
        _passCommand.RaiseCanExecuteChanged();
        _undoCommand.RaiseCanExecuteChanged();
        _endTurnCommand.RaiseCanExecuteChanged();
        OnPropertyChanged(nameof(CanEndTurn));
        OnPropertyChanged(nameof(CanRoll));
        OnPropertyChanged(nameof(CanPass));
        OnPropertyChanged(nameof(CanUndo));
        OnPropertyChanged(nameof(HasPendingMove));
        OnPropertyChanged(nameof(PendingMoveText));
        RefreshArena();
        RefreshMentor();
        RefreshProgress();
        RefreshFeedback();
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
        foreach (var route in SelectedRoutes())
        {
            if (route.EndsHome)
            {
                homeIsTarget = true;
            }
            else
            {
                targets.Add(route.TargetNumber);
            }
        }

        var movable = new List<int>();
        var barMovable = false;
        if (IsHumanTurn && !IsAiThinking && !_game.Status.IsFinished)
        {
            foreach (var move in _game.GetLegalMoves())
            {
                if (move.IsBarEntry)
                {
                    barMovable = true;
                }
                else if (!movable.Contains(move.From.Number))
                {
                    movable.Add(move.From.Number);
                }
            }
        }

        var hintArrows = BuildHintArrows();
        var hintActive = hintArrows.Count > 0;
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
            // Спека 38: при активной подсказке наставника прошлые стрелки и маркеры ходов скрываются,
            // чтобы доска не была «перечёркнута» несколькими ходами сразу.
            hintActive ? Array.Empty<int>() : _lastMovePoints.Distinct().ToList().AsReadOnly(),
            _human == PlayerColor.White)
        {
            RollId = _rollId,
            RollByHuman = _rollByHuman,
            MovablePoints = movable.AsReadOnly(),
            BarMovable = barMovable,
            HintArrows = hintArrows,
            OpponentArrows = hintActive ? Array.Empty<HintArrow>() : OpponentArrows,
            Style = _selectedBoardStyle.Style,
            Speed = _selectedAnimationSpeed.Speed,
            ShowPointNumbers = _showPointNumbers,
        };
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

    private sealed record TurnStart(Board Board, Dice Dice, IReadOnlyList<int> LastMovePoints, IReadOnlyList<HintArrow> LastMoveArrows, PlayerColor? LastMover, int MovesPlayed, int HitsWhite, int HitsBlack, PlayerColor Actor);

    private sealed record TurnStep(
        IReadOnlyList<int> LastMovePoints,
        IReadOnlyList<HintArrow> LastMoveArrows,
        PlayerColor? LastMover,
        int MovesPlayed,
        int HitsWhite,
        int HitsBlack,
        Board? PreviousBoard,
        int PreviousBarOpponent,
        int PendingMoves);

    private sealed record AiTurnPlan(IReadOnlyList<Move> Moves, string? Error)
    {
        public static AiTurnPlan Success(IReadOnlyList<Move> moves) => new(moves, null);

        public static AiTurnPlan Failure(string error) => new(Array.Empty<Move>(), error);
    }
}
