using Nardy.App.Views;

namespace Nardy.App.Tests;

/// <summary>Проверки разметки вида партии по исходникам (без запуска Avalonia): единый фон, индикатор ИИ, крупная кнопка, адаптивная раскладка.</summary>
public sealed class LayoutTests
{
    private static string ReadRepoFile(string relativePath)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "NardyEngine.sln")))
        {
            directory = directory.Parent;
        }

        Assert.NotNull(directory);
        return File.ReadAllText(Path.Combine(directory.FullName, relativePath));
    }

    [Fact]
    public void Вид_партии_красит_фон_кистью_из_палитры()
    {
        var view = ReadRepoFile("src/Nardy.App/Views/GameScreen.axaml");

        Assert.Contains("Background=\"{DynamicResource AppWindowBackgroundBrush}\"", view);
    }

    [Fact]
    public void Вид_партии_показывает_индикатор_хода_ИИ()
    {
        var view = ReadRepoFile("src/Nardy.App/Views/GameScreen.axaml");

        Assert.Contains("<ProgressBar", view);
        Assert.Contains("IsVisible=\"{Binding IsAiThinking}\"", view);
    }

    [Fact]
    public void Кнопка_броска_кубиков_акцентная_и_крупная()
    {
        var view = ReadRepoFile("src/Nardy.App/Views/GameScreen.axaml");

        Assert.Contains("Command=\"{Binding RollCommand}\"", view);
        Assert.Contains("Classes=\"action primary\"", view);
    }

    [Fact]
    public void Вид_партии_переключает_раскладку_по_ширине()
    {
        var code = ReadRepoFile("src/Nardy.App/Views/GameScreen.axaml.cs");

        Assert.Contains("GameLayout.IsWide", code);
        Assert.Contains("MoveBoard", code);
    }

    [Fact]
    public void Вид_партии_имеет_компактную_шапку_ряд_действий_и_шторку()
    {
        var view = ReadRepoFile("src/Nardy.App/Views/GameScreen.axaml");

        Assert.Contains("x:Name=\"DesktopLayout\"", view);
        Assert.Contains("x:Name=\"MobileLayout\"", view);
        Assert.Contains("x:Name=\"SheetDetails\"", view);
        Assert.Contains("x:Name=\"MenuOverlay\"", view);
    }

    [Fact]
    public void Вид_партии_показывает_статистику_в_подробностях()
    {
        var view = ReadRepoFile("src/Nardy.App/Views/GameScreen.axaml");

        Assert.Contains("StatsPipText", view);
        Assert.Contains("StatsHouseText", view);
        Assert.Contains("OpponentInfoText", view);
    }

    [Fact]
    public void Android_приложение_работает_в_горизонтальной_ориентации()
    {
        var activity = ReadRepoFile("src/Nardy.App.Android/MainActivity.cs");

        Assert.Contains("ScreenOrientation = ScreenOrientation.Landscape", activity);
    }

    [Fact]
    public void Широкий_режим_включается_для_десктопа_и_ландшафта()
    {
        Assert.True(GameLayout.IsWide(1180, 720) && GameLayout.IsWide(796, 360));
    }

    [Fact]
    public void Портрет_телефона_включает_мобильную_раскладку()
    {
        Assert.False(GameLayout.IsWide(360, 796));
    }

    [Fact]
    public void Мобильная_доска_вписывается_в_ширину_и_доступную_высоту()
    {
        Assert.Equal(240, GameLayout.MobileBoardHeight(360, 600), 3);
        Assert.Equal(180, GameLayout.MobileBoardHeight(360, 180), 3);
    }
}
