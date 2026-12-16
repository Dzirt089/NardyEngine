using Microsoft.Extensions.Logging.Abstractions;
using Nardy.App.Services;
using Nardy.App.ViewModels;

namespace Nardy.App.Tests.Support;

/// <summary>Собирает главную модель представления без окна и без контейнера: зависимости передаются конструктором.</summary>
internal sealed class ViewModelFixture
{
    public ViewModelFixture(int seed, IEvaluatorProvider? evaluators = null, ISettingsStore? settings = null)
    {
        Evaluators = evaluators ?? Support.Evaluators.None();
        Settings = settings ?? new MemorySettingsStore();
        Dispatcher = new QueuedUiDispatcher();
        ViewModel = new MainViewModel(
            new LevelChooser(Evaluators),
            new GameRulesFactory(),
            Evaluators,
            new FixedRandomFactory(seed),
            Dispatcher,
            Settings,
            NullLogger<MainViewModel>.Instance);
    }

    public IEvaluatorProvider Evaluators { get; }

    public ISettingsStore Settings { get; }

    public QueuedUiDispatcher Dispatcher { get; }

    public MainViewModel ViewModel { get; }

    /// <summary>Первый seed, при котором бросок — не дубль: после первого шага остаётся ещё один кубик.</summary>
    public static int SeedWithoutDouble { get; } =
        Enumerable.Range(0, 1000).First(seed => !Dice.Roll(new Random(seed)).IsDouble);

    /// <summary>Играет шаги человека (первый легальный ход), пока очередь не перейдёт к ИИ.</summary>
    public void PlayHumanTurn()
    {
        ViewModel.Roll();
        while (ViewModel.Game.CurrentPlayer == ViewModel.HumanPlayer && !ViewModel.IsGameOver)
        {
            var legal = ViewModel.Game.GetLegalMoves();
            ViewModel.PlayMove(legal.Count == 0 ? Move.Pass() : legal[0]);
        }
    }
}
