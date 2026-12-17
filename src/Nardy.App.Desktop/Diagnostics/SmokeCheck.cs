using System.ComponentModel;
using Microsoft.Extensions.DependencyInjection;
using Nardy.App.Services;
using Nardy.App.ViewModels;

namespace Nardy.App.Desktop.Diagnostics;

/// <summary>Режим --smoke: собирает композицию без окна, играет ход человека и ответ ИИ, печатает результат.</summary>
internal static class SmokeCheck
{
    private const int Seed = 20260101;
    private static readonly TimeSpan AiTimeout = TimeSpan.FromSeconds(120);

    /// <summary>Выполняет проверку.</summary>
    /// <param name="modelsSearchStart">Каталог, с которого ищется models.</param>
    /// <param name="output">Вывод.</param>
    /// <returns>0 — всё в порядке, 1 — есть ошибки.</returns>
    public static int Run(string modelsSearchStart, TextWriter output)
    {
        var failures = new List<string>();
        var evaluators = EvaluatorSetup.Create(modelsSearchStart, output);
        using var provider = AppComposition.Build(services =>
        {
            services.AddSingleton(evaluators);
            services.AddSingleton<IUiDispatcher, SynchronousUiDispatcher>();
            services.AddSingleton<IRandomFactory>(new FixedSeedRandomFactory(Seed));
        });

        var viewModel = provider.GetRequiredService<MainViewModel>();
        var chooser = provider.GetRequiredService<LevelChooser>();

        foreach (var variant in viewModel.Variants)
        {
            var labels = chooser.GetAvailableLevels(variant.Variant).Select(option => option.Label);
            output.WriteLine($"Уровни ({variant.Title}): {string.Join(", ", labels)}");
        }

        Check(failures, viewModel.Game.Status.IsFinished == false, "стартовая партия идёт");
        Check(failures, viewModel.Game.Board.TotalCheckers(PlayerColor.White) == Board.CheckersPerPlayer, "у Белых 15 шашек");
        Check(failures, viewModel.Levels.Any(option => option.Level == LevelChooser.DefaultLevel), "уровень по умолчанию доступен");

        viewModel.SelectedLevel = viewModel.Levels[0];
        viewModel.NewGame();
        output.WriteLine($"Новая партия: {viewModel.SelectedVariant.Title}, уровень {viewModel.SelectedLevel.Label}");

        using var aiFinished = new ManualResetEventSlim(false);
        PropertyChangedEventHandler handler = (_, args) =>
        {
            if (args.PropertyName == nameof(MainViewModel.IsAiThinking) && !viewModel.IsAiThinking)
            {
                aiFinished.Set();
            }
        };

        viewModel.Roll();
        Check(failures, viewModel.Game.Dice is not null, "кубики брошены");
        output.WriteLine(viewModel.DiceText);

        var steps = 0;
        viewModel.PropertyChanged += handler;
        while (viewModel.Game.CurrentPlayer == PlayerColor.White && !viewModel.IsGameOver)
        {
            var legal = viewModel.Game.GetLegalMoves();
            var result = viewModel.PlayMove(legal.Count == 0 ? Move.Pass() : legal[0]);
            Check(failures, result.IsSuccess, $"ход человека принят: {result.Error}");
            steps++;
            if (!result.IsSuccess)
            {
                break;
            }
        }

        output.WriteLine($"Шагов человека: {steps}");
        var aiDone = viewModel.IsAiThinking ? aiFinished.Wait(AiTimeout) : true;
        viewModel.PropertyChanged -= handler;
        Check(failures, aiDone, "ИИ ответил вовремя");
        Check(failures, !viewModel.IsAiThinking, "ИИ не считает");
        output.WriteLine(viewModel.StatusText);
        output.WriteLine(viewModel.ScoreText);

        output.WriteLine(failures.Count == 0 ? "SMOKE: OK" : "SMOKE: ОШИБКИ: " + string.Join("; ", failures));
        return failures.Count == 0 ? 0 : 1;
    }

    private static void Check(List<string> failures, bool condition, string description)
    {
        if (!condition)
        {
            failures.Add(description);
        }
    }
}
