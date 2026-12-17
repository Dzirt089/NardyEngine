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
        var panel = ReadRepoFile("src/Nardy.App/Views/GamePanel.axaml");

        Assert.Contains("Command=\"{Binding RollCommand}\"", panel);
        Assert.Contains("Classes=\"action primary\"", panel);
    }

    [Fact]
    public void Вид_партии_переключает_раскладку_по_ширине()
    {
        var code = ReadRepoFile("src/Nardy.App/Views/GameScreen.axaml.cs");

        Assert.Contains("GameLayout.IsWide", code);
        Assert.Contains("MoveBoard", code);
    }

    [Fact]
    public void Вид_партии_имеет_компактную_шапку_доску_и_панель_под_ней()
    {
        var view = ReadRepoFile("src/Nardy.App/Views/GameScreen.axaml");

        Assert.Contains("x:Name=\"DesktopLayout\"", view);
        Assert.Contains("x:Name=\"MobileLayout\"", view);
        Assert.Contains("x:Name=\"MobileBoardHost\"", view);
        Assert.Contains("x:Name=\"MobilePanel\"", view);
        Assert.DoesNotContain("SheetDetails", view);
        Assert.DoesNotContain("SheetToggleButton", view);
    }

    [Fact]
    public void Портретная_раскладка_оставляет_панели_место_и_сжимает_доску_при_нехватке_высоты()
    {
        var rows = GameLayout.PortraitRows(796, GameLayout.MobileBoardHeight(360, 796 - 48 - 140));

        Assert.Equal(48, rows.Header, 3);
        Assert.Equal(240, rows.Board, 3);
        Assert.Equal(796 - 48 - 240, rows.Panel, 3);
    }

    [Fact]
    public void Низкий_экран_в_портрете_уменьшает_доску_ради_панели()
    {
        var rows = GameLayout.PortraitRows(420, 360);

        Assert.Equal(420 - 48 - 140, rows.Board, 3);
        Assert.Equal(140, rows.Panel, 3);
    }

    [Fact]
    public void Портретная_раскладка_задаёт_высоты_строк_кодом()
    {
        var code = ReadRepoFile("src/Nardy.App/Views/GameScreen.axaml.cs");

        Assert.Contains("GameLayout.PortraitRows", code);
        Assert.Contains("_mobileLayout.RowDefinitions = new RowDefinitions", code);
    }

    [Fact]
    public void Панель_партии_общая_для_широкой_и_портретной_раскладки()
    {
        var view = ReadRepoFile("src/Nardy.App/Views/GameScreen.axaml");
        var panel = ReadRepoFile("src/Nardy.App/Views/GamePanel.axaml");

        Assert.Contains("<local:GamePanel Margin=\"12,10\" />", view);
        Assert.Contains("x:Name=\"MobilePanel\"", view);
        Assert.Contains("Command=\"{Binding RollCommand}\"", panel);
        Assert.Contains("ModelStatusText", panel);
        Assert.Contains("IsNeuralOpponent", panel);
    }

    [Fact]
    public void Портретная_доска_занимает_всю_ширину_без_боковых_полей()
    {
        var view = ReadRepoFile("src/Nardy.App/Views/GameScreen.axaml");
        var code = ReadRepoFile("src/Nardy.App/Views/GameScreen.axaml.cs");

        var hostLine = view.Split('\n').First(line => line.Contains("x:Name=\"MobileBoardHost\""));
        Assert.Contains("Padding=\"0\"", hostLine);
        Assert.Contains("_board.Width = width;", code);
        Assert.Contains("HorizontalAlignment.Stretch", code);
    }

    [Fact]
    public void Доска_рисуется_в_порядке_строк_шапка_доска_панель()
    {
        var view = ReadRepoFile("src/Nardy.App/Views/GameScreen.axaml");

        var header = view.IndexOf("x:Name=\"MenuButton\"", StringComparison.Ordinal);
        var board = view.IndexOf("x:Name=\"MobileBoardHost\"", StringComparison.Ordinal);
        var panel = view.IndexOf("x:Name=\"MobilePanelCard\"", StringComparison.Ordinal);
        Assert.True(header > 0 && board > header && panel > board);
    }

    [Fact]
    public void Широкая_доска_вписывается_в_пропорции_3_2_и_центрируется()
    {
        var code = ReadRepoFile("src/Nardy.App/Views/GameScreen.axaml.cs");

        Assert.Contains("GameLayout.FitBoard", code);
        Assert.Contains("HorizontalAlignment.Center", code);
        Assert.Contains("VerticalAlignment.Center", code);
    }

    [Fact]
    public void Широкая_панель_уже_и_доске_больше_места()
    {
        Assert.Equal(300, GameLayout.PanelWidth);
        Assert.Equal(300, GameLayout.SidePanelWidth(796), 3);
        Assert.Equal(300, GameLayout.SidePanelWidth(2280), 3);
        Assert.Equal(200, GameLayout.SidePanelWidth(500), 3);
    }

    [Fact]
    public void Доска_вписывается_в_прямоугольник_по_ширине_или_высоте()
    {
        Assert.Equal(496, GameLayout.FitBoard(496, 360).Width, 3);
        Assert.Equal(496 / 1.5, GameLayout.FitBoard(496, 360).Height, 3);
        Assert.Equal(300, GameLayout.FitBoard(300, 760).Width, 3);
        Assert.Equal(200, GameLayout.FitBoard(300, 760).Height, 3);
        Assert.Equal(300, GameLayout.FitBoard(400, 200).Width, 3);
        Assert.Equal(200, GameLayout.FitBoard(400, 200).Height, 3);
        Assert.Equal((0, 0), GameLayout.FitBoard(0, 200));
        Assert.Equal((0, 0), GameLayout.FitBoard(400, 0));
    }

    [Fact]
    public void Вид_партии_показывает_статистику_в_подробностях()
    {
        var panel = ReadRepoFile("src/Nardy.App/Views/GamePanel.axaml");

        Assert.Contains("StatsPipText", panel);
        Assert.Contains("StatsHouseText", panel);
        Assert.Contains("OpponentInfoText", panel);
    }

    [Fact]
    public void Android_приложение_следует_ориентации_датчика()
    {
        var activity = ReadRepoFile("src/Nardy.App.Android/MainActivity.cs");

        Assert.DoesNotContain("ScreenOrientation.Landscape", activity);
    }

    [Fact]
    public void Android_голова_подключает_ONNX_и_модели_ассетами()
    {
        var project = ReadRepoFile("src/Nardy.App.Android/Nardy.App.Android.csproj");
        var activity = ReadRepoFile("src/Nardy.App.Android/MainActivity.cs");
        var setup = ReadRepoFile("src/Nardy.App.Android/Services/AndroidEvaluatorSetup.cs");

        Assert.Contains("Nardy.AI.Onnx", project);
        Assert.Contains("short-wildbg-contact.onnx", project);
        Assert.Contains("short-wildbg-race.onnx", project);
        Assert.Contains("short-wildbg.onnx", project);
        Assert.Contains("AndroidEvaluatorSetup.Create", activity);
        Assert.Contains("OnnxShortModelLoader", setup);
    }

    [Fact]
    public void Вид_партии_показывает_бейдж_нейро_и_состояние_модели()
    {
        var view = ReadRepoFile("src/Nardy.App/Views/GameScreen.axaml");

        Assert.Contains("IsNeuralOpponent", view);
        Assert.Contains("ModelStatusText", view);
    }

    [Fact]
    public void Панель_показывает_механику_уровня_и_ориентир_разряда()
    {
        var panel = ReadRepoFile("src/Nardy.App/Views/GamePanel.axaml");
        var view = ReadRepoFile("src/Nardy.App/Views/GameScreen.axaml");

        Assert.Contains("LevelMechanismText", panel);
        Assert.Contains("ориентир сложности по шкале ЕВСК", panel);
        Assert.Contains("LevelMechanismText", view);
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
