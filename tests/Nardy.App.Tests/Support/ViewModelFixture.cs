using Microsoft.Extensions.Logging.Abstractions;
using Nardy.App.Services;
using Nardy.App.Services.Network;
using Nardy.App.Services.Updates;
using Nardy.App.ViewModels;

namespace Nardy.App.Tests.Support;

/// <summary>Собирает главную модель представления без окна и без контейнера: зависимости передаются конструктором.</summary>
internal sealed class ViewModelFixture
{
    /// <param name="seed">Seed генераторов.</param>
    /// <param name="evaluators">Оценщики; по умолчанию — без моделей.</param>
    /// <param name="settings">
    /// Хранилище настроек. По умолчанию — с ручным броском и без розыгрыша первого хода: старые тесты проверяют ручной
    /// режим и старт Белыми, оба остаются в продукте (спека 17, §5; D-023). Автобросок проверяют <c>TurnFlowTests</c>,
    /// розыгрыш — <c>OpeningRollTests</c>.
    /// </param>
    /// <param name="history">История партий; по умолчанию — в памяти.</param>
    /// <param name="time">Часы; по умолчанию — системные.</param>
    /// <param name="feedback">Звук и вибрация; по умолчанию — без отклика.</param>
    /// <param name="playerNames">Имя игрока в Wi-Fi-игре; по умолчанию — как на Desktop.</param>
    /// <param name="linkSharer">Передача ссылки на релиз; по умолчанию — заглушка.</param>
    public ViewModelFixture(
        int seed,
        IEvaluatorProvider? evaluators = null,
        ISettingsStore? settings = null,
        IGameHistoryStore? history = null,
        TimeProvider? time = null,
        IGameFeedback? feedback = null,
        bool tutorialSeen = true,
        bool autoColorDraw = true,
        PlayerColor? forceHumanColor = null,
        IUpdateService? updateService = null,
        ILinkSharer? linkSharer = null,
        ILanGameService? networkService = null,
        IPlayerNameProvider? playerNames = null)
    {
        Evaluators = evaluators ?? Support.Evaluators.None();
        Settings = settings ?? ManualRollStore(tutorialSeen);
        History = history ?? new MemoryGameHistoryStore();
        Dispatcher = new QueuedUiDispatcher();
        ViewModel = new MainViewModel(
            new LevelChooser(Evaluators),
            new GameRulesFactory(),
            Evaluators,
            new FixedRandomFactory(seed),
            Dispatcher,
            Settings,
            History,
            time ?? TimeProvider.System,
            feedback ?? new NullGameFeedback(),
            updateService ?? new StubUpdateService(),
            linkSharer ?? new StubLinkSharer(),
            networkService ?? new FakeLanGameService(),
            playerNames ?? new DefaultPlayerNameProvider(),
            NullLogger<MainViewModel>.Instance);
        ViewModel.PropertyChanged += (_, args) =>
        {
            if (autoColorDraw && args.PropertyName == nameof(MainViewModel.IsColorDrawOpen) && ViewModel.IsColorDrawOpen)
            {
                DrainColorDraw();
            }
        };
        if (forceHumanColor is { } forced)
        {
            ForceHumanColor(forced);
        }
        else if (autoColorDraw && ViewModel.IsColorDrawOpen)
        {
            DrainColorDraw();
        }
    }

    public IEvaluatorProvider Evaluators { get; }

    public ISettingsStore Settings { get; }

    public IGameHistoryStore History { get; }

    public QueuedUiDispatcher Dispatcher { get; }

    public MainViewModel ViewModel { get; }

    /// <summary>Первый seed, при котором бросок — не дубль: после первого шага остаётся ещё один кубик.</summary>
    public static int SeedWithoutDouble { get; } =
        Enumerable.Range(0, 1000).First(seed => !Dice.Roll(new Random(seed)).IsDouble);

    /// <summary>Задаёт исход розыгрыша цвета и начинает новую партию; жребий пролистывается автоматически.</summary>
    /// <param name="color">Цвет, которым должен играть человек.</param>
    public void ForceHumanColor(PlayerColor color)
    {
        ViewModel.ForcedHumanColorForTests = color;
        ViewModel.NewGame();
    }

    /// <summary>Пролистывает розыгрыш цвета до начала партии.</summary>
    public void DrainColorDraw()
    {
        var guard = 0;
        while (ViewModel.IsColorDrawOpen && guard++ < 10)
        {
            ViewModel.AdvanceColorDraw();
        }
    }

    /// <summary>Играет шаги человека (первый легальный ход) и подтверждает ход «Закончить ход», пока очередь не перейдёт к ИИ.</summary>
    public void PlayHumanTurn()
    {
        ViewModel.Roll();
        while (ViewModel.Game.CurrentPlayer == ViewModel.HumanPlayer && !ViewModel.IsGameOver)
        {
            var legal = ViewModel.Game.GetLegalMoves();
            ViewModel.PlayMove(legal.Count == 0 ? Move.Pass() : legal[0]);
        }

        ViewModel.EndTurn();
    }

    private static MemorySettingsStore ManualRollStore(bool tutorialSeen)
    {
        var store = new MemorySettingsStore();
        // Обучение в тестах модели представления не показывается по умолчанию: его проверяет TutorialTests.
        // Настройки без сохранённого TutorialSeen по-прежнему означают «первый запуск» (спека 22, §8).
        store.Save(AppSettings.Default with { ManualRoll = true, SkipOpeningRoll = true, TutorialSeen = tutorialSeen });
        return store;
    }
}
