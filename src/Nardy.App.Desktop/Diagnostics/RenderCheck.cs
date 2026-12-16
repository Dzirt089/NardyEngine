using Microsoft.Extensions.DependencyInjection;
using Nardy.App.Controls;
using Nardy.App.Services;
using Nardy.App.ViewModels;
using SkiaSharp;

namespace Nardy.App.Desktop.Diagnostics;

/// <summary>Режим --render: рисует доску в PNG через SkiaSharp без окна. Позиция получена тем же путём, что и в окне (модель представления).</summary>
internal static class RenderCheck
{
    private const int Seed = 42;
    private const int ImageWidth = 1100;
    private const int ImageHeight = 660;
    private const int Failure = 1;

    /// <summary>Рисует стартовую позицию с брошенными кубиками, выбранной шашкой и подсвеченными целями.</summary>
    /// <param name="path">Путь к PNG.</param>
    /// <param name="dark">Тёмная палитра.</param>
    /// <param name="modelsSearchStart">Каталог, с которого ищется models.</param>
    /// <param name="output">Вывод.</param>
    /// <returns>0 при успехе.</returns>
    public static int Run(string path, bool dark, string modelsSearchStart, TextWriter output)
    {
        var evaluators = EvaluatorSetup.Create(modelsSearchStart, output);
        using var provider = AppComposition.Build(services =>
        {
            services.AddSingleton(evaluators);
            services.AddSingleton<IUiDispatcher, SynchronousUiDispatcher>();
            services.AddSingleton<IRandomFactory>(new FixedSeedRandomFactory(Seed));
        });

        var viewModel = provider.GetRequiredService<MainViewModel>();
        viewModel.Roll();
        var legal = viewModel.Game.GetLegalMoves();
        if (legal.Count > 0)
        {
            viewModel.OnBoardClick(BoardHit.OfPoint(legal[0].From.Number));
        }

        var png = BoardRenderer.RenderPng(viewModel.Board, ImageWidth, ImageHeight, dark);
        if (png.IsFailure)
        {
            output.WriteLine($"RENDER: ОШИБКА: {png.Error}");
            return Failure;
        }

        var fullPath = Path.GetFullPath(path);
        var directory = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        File.WriteAllBytes(fullPath, png.Value);

        // Проверка по файлу, а не по параметрам: PNG читается обратно, и размеры берутся из него.
        using var decoded = SKBitmap.Decode(fullPath);
        if (decoded is null || decoded.Width != ImageWidth || decoded.Height != ImageHeight)
        {
            output.WriteLine("RENDER: ОШИБКА: PNG не читается или имеет неверный размер.");
            return Failure;
        }

        output.WriteLine($"{viewModel.DiceText}; легальных шагов: {legal.Count}; целей подсветки: {viewModel.Board.TargetPoints.Count}; тема: {(dark ? "тёмная" : "светлая")}");
        output.WriteLine($"RENDER: {fullPath} ({new FileInfo(fullPath).Length} байт, {decoded.Width}x{decoded.Height})");
        return 0;
    }
}
