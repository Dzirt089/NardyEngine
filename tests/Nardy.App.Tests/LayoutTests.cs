using System.Text.RegularExpressions;
using Nardy.App.Controls;
using Nardy.App.Views;

namespace Nardy.App.Tests;

/// <summary>
/// Проверки разметки лобби и экрана-арены по исходникам (без запуска Avalonia) и чистых правил раскладки
/// (спека 16, решение D-021 вместо D-018).
/// </summary>
public sealed class LayoutTests
{
    private const string Screen = "src/Nardy.App/Views/GameScreen.axaml";
    private const string ScreenCode = "src/Nardy.App/Views/GameScreen.axaml.cs";
    private const string Lobby = "src/Nardy.App/Views/LobbyView.axaml";
    private const string Home = "src/Nardy.App/Views/HomeView.axaml";
    private const string Menu = "src/Nardy.App/Views/MenuView.axaml";
    private const string About = "src/Nardy.App/Views/AboutView.axaml";
    private const string Settings = "src/Nardy.App/Views/SettingsSheet.axaml";
    private const string Details = "src/Nardy.App/Views/DetailsSheet.axaml";
    private const double Precision = 0.001;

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

    private static bool RepoFileExists(string relativePath)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "NardyEngine.sln")))
        {
            directory = directory.Parent;
        }

        return directory is not null && File.Exists(Path.Combine(directory.FullName, relativePath));
    }

    [Fact]
    public void Вид_партии_красит_фон_кистью_из_палитры()
    {
        Assert.Contains("Background=\"{DynamicResource AppWindowBackgroundBrush}\"", ReadRepoFile(Screen));
    }

    [Fact]
    public void Вид_партии_показывает_индикатор_хода_ИИ()
    {
        var view = ReadRepoFile(Screen);

        Assert.All(new[] { "<ProgressBar", "IsVisible=\"{Binding IsAiThinking}\"", "Соперник думает…" }, token => Assert.Contains(token, view));
    }

    [Fact]
    public void Главный_экран_настройка_арена_и_меню_переключаются_по_модели()
    {
        var view = ReadRepoFile(Screen);

        Assert.All(
            new[]
            {
                "<local:HomeView", "IsVisible=\"{Binding IsHomeOpen}\"",
                "<local:LobbyView", "IsVisible=\"{Binding IsLobbyOpen}\"",
                "<local:MenuView", "IsVisible=\"{Binding IsMenuOpen}\"",
                "<local:AboutView", "IsVisible=\"{Binding IsAboutOpen}\"",
                "<local:StatsView", "IsVisible=\"{Binding IsStatsOpen}\"",
                "x:Name=\"Arena\"", "IsVisible=\"{Binding IsArenaOpen}\"",
            },
            token => Assert.Contains(token, view));
    }

    [Fact]
    public void Главный_экран_предлагает_семь_пунктов()
    {
        var home = ReadRepoFile(Home);

        Assert.All(
            new[]
            {
                "Короткие нарды с ИИ", "Длинные нарды с ИИ", "Обучение нардам", "Партия с другом", "Статистика", "Меню", "О программе",
                "OpenShortAiCommand", "OpenLongAiCommand", "OpenTutorialCommand", "OpenFriendGameCommand", "OpenStatsCommand", "OpenMenuCommand", "OpenAboutCommand",
            },
            token => Assert.Contains(token, home));
        Assert.Equal(7, Regex.Matches(home, "AutomationProperties\\.Name=\"[^\"]+\"").Count);
    }

    [Fact]
    public void Главное_окно_раскладывает_карточки_в_гармоничную_сетку()
    {
        var home = ReadRepoFile(Home);

        Assert.All(
            new[]
            {
                "x:Name=\"StatsCard\"", "<WrapPanel", "Property=\"Width\" Value=\"282\"", "Classes=\"home-card mode\"",
                "Игра и обучение", "Приложение",
            },
            token => Assert.Contains(token, home));
    }

    [Fact]
    public void Меню_показывает_настройки_и_выход()
    {
        var menu = ReadRepoFile(Menu);

        Assert.All(
            new[] { "SettingsSheet", "ExitCommand", "GoBackCommand", "CanExit" },
            token => Assert.Contains(token, menu));
        Assert.DoesNotContain("OpenStatsCommand", menu);
        Assert.DoesNotContain("Статистика", menu);
        Assert.DoesNotContain("OpenAboutCommand", menu);
        Assert.DoesNotContain("О программе", menu);
        Assert.All(
            new[] { "VersionText", "Обновления", "CheckUpdatesCommand", "UpdateStatus", "UpdateActionCommand" },
            token => Assert.DoesNotContain(token, menu));
    }

    [Fact]
    public void Окно_о_программе_показывает_версию_обновления_и_ссылку_на_релиз()
    {
        var about = ReadRepoFile(About);

        Assert.All(
            new[]
            {
                "GoBackCommand", "VersionText", "Обновления", "CheckUpdatesCommand", "UpdateStatus", "UpdateActionCommand",
                "UpdateProgress", "LatestReleaseUrl", "ShareReleaseLinkCommand", "ReleaseLinkStatusText",
            },
            token => Assert.Contains(token, about));
    }

    [Fact]
    public void Настройка_партии_различает_ИИ_и_друга()
    {
        var lobby = ReadRepoFile(Lobby);

        Assert.All(
            new[] { "SetupTitle", "SetupSubtitle", "IsAiSetup", "IsFriendSetup", "GoBackCommand" },
            token => Assert.Contains(token, lobby));
    }

    [Fact]
    public void Настройки_в_меню_не_запускают_партию_скрытно()
    {
        Assert.Contains("IsVisible=\"{Binding IsArenaOpen}\"", ReadRepoFile(Settings));
    }

    [Fact]
    public void Лобби_начинает_партию_большой_кнопкой_играть()
    {
        var lobby = ReadRepoFile(Lobby);

        Assert.All(new[] { "Content=\"Играть\"", "Command=\"{Binding PlayCommand}\"", "Classes=\"action primary hero\"" }, token => Assert.Contains(token, lobby));
    }

    [Fact]
    public void Лобби_показывает_уровень_и_не_засоряет_его_техническими_пояснениями()
    {
        var lobby = ReadRepoFile(Lobby);

        Assert.All(
            new[] { "Levels", "IsNeuralOpponent", "IsFriendSetup", "Variants" },
            token => Assert.Contains(token, lobby));
        Assert.All(
            new[] { "LevelMechanismText", "LevelRecordText", "ориентир сложности по шкале ЕВСК", "ModelStatusText", "ModelHint", "MCTS" },
            token => Assert.DoesNotContain(token, lobby));
    }

    [Fact]
    public void В_настройке_партии_нет_выбора_варианта_цвета_темы_обучения_и_последних_партий()
    {
        var lobby = ReadRepoFile(Lobby);

        Assert.All(
            new[] { "Themes", "SelectedTheme", "Colors", "HumanColor", "OpenTutorialCommand", "RecentGamesCard", "RecentGames", "Content=\"Обучение\"" },
            token => Assert.DoesNotContain(token, lobby));
    }

    [Fact]
    public void Лобби_предлагает_продолжить_идущую_партию()
    {
        var lobby = ReadRepoFile(Lobby);

        Assert.All(new[] { "Command=\"{Binding ContinueCommand}\"", "IsVisible=\"{Binding CanContinue}\"" }, token => Assert.Contains(token, lobby));
    }

    [Fact]
    public void Арена_показывает_плашки_игроков()
    {
        var view = ReadRepoFile(Screen);

        Assert.All(
            new[] { "HumanPlateTitle", "OpponentPlateTitle", "HumanPipText", "OpponentPipText", "OpponentLevelText", "IsNeuralOpponent", "IsHumanTurnActive", "IsOpponentTurnActive" },
            token => Assert.Contains(token, view));
    }

    [Fact]
    public void Плашки_рисуют_цвет_шашки_кистями_палитры()
    {
        var view = ReadRepoFile(Screen);

        Assert.All(new[] { "AppWhiteCheckerBrush", "AppBlackCheckerBrush", "IsHumanWhite" }, token => Assert.Contains(token, view));
    }

    [Fact]
    public void Кисть_белой_шашки_берётся_из_палитры()
    {
        var palette = BoardPalette.For(dark: false);

        Assert.Equal(ThemeBrushes.ToColor(palette.WhiteChecker), ThemeBrushes.BrushColors(palette)[ThemeBrushes.WhiteCheckerKey]);
    }

    [Fact]
    public void Кисть_чёрной_шашки_берётся_из_палитры()
    {
        var palette = BoardPalette.For(dark: true);

        Assert.Equal(ThemeBrushes.ToColor(palette.BlackChecker), ThemeBrushes.BrushColors(palette)[ThemeBrushes.BlackCheckerKey]);
    }

    [Fact]
    public void Главная_кнопка_по_ситуации_акцентная_и_крупная()
    {
        var view = ReadRepoFile(Screen);

        Assert.All(
            new[] { "Command=\"{Binding PrimaryActionCommand}\"", "Content=\"{Binding PrimaryActionText}\"", "IsVisible=\"{Binding HasPrimaryAction}\"", "Classes=\"action primary\"" },
            token => Assert.Contains(token, view));
    }

    [Fact]
    public void Пропуск_и_отмена_хода_видны_только_когда_доступны()
    {
        var view = ReadRepoFile(Screen);

        Assert.All(
            new[] { "Content=\"Пропустить ход\"", "IsVisible=\"{Binding CanPass}\"", "Content=\"Отмена хода\"", "IsVisible=\"{Binding CanUndo}\"" },
            token => Assert.Contains(token, view));
    }

    [Fact]
    public void Панель_управления_плавающая_карточка()
    {
        Assert.Contains("x:Name=\"ActionBar\" Classes=\"floating\"", ReadRepoFile(Screen));
    }

    [Fact]
    public void Настройки_и_подробности_открываются_иконками_в_шторках()
    {
        var view = ReadRepoFile(Screen);

        Assert.All(
            new[] { "x:Name=\"SettingsButton\"", "AutomationProperties.Name=\"Настройки\"", "x:Name=\"DetailsButton\"", "AutomationProperties.Name=\"Подробности\"", "<local:SettingsSheet", "<local:DetailsSheet", "x:Name=\"SheetOverlay\"" },
            token => Assert.Contains(token, view));
    }

    [Fact]
    public void Арена_ведёт_на_главную_иконкой()
    {
        var view = ReadRepoFile(Screen);

        Assert.All(new[] { "Command=\"{Binding OpenHomeCommand}\"", "AutomationProperties.Name=\"На главную\"" }, token => Assert.Contains(token, view));
    }

    [Fact]
    public void Старая_панель_рядом_с_доской_удалена()
    {
        Assert.False(RepoFileExists("src/Nardy.App/Views/GamePanel.axaml"));
    }

    [Fact]
    public void Шторка_настроек_содержит_настройки_и_новую_партию()
    {
        var sheet = ReadRepoFile(Settings);

        Assert.All(
            new[] { "Levels", "Themes", "ReduceMotion", "Content=\"Новая партия\"", "NewGameCommand" },
            token => Assert.Contains(token, sheet));
        Assert.All(
            new[] { "SelectedVariant", "Colors", "HumanColor", "OpeningRoll", "Разыгрывать первый ход", "LevelMechanismText", "ориентир сложности по шкале ЕВСК", "ModelStatusText", "ModelHint", "Обновления", "CheckUpdatesCommand", "UpdateStatus", "UpdateActionCommand" },
            token => Assert.DoesNotContain(token, sheet));
    }

    [Fact]
    public void Баннер_обновления_есть_в_окне_и_содержит_кнопки()
    {
        var view = ReadRepoFile(Screen);

        Assert.All(
            new[]
            {
                "x:Name=\"UpdateBanner\"", "IsVisible=\"{Binding IsUpdateBannerVisible}\"", "Text=\"{Binding UpdateTitleText}\"",
                "Command=\"{Binding UpdateActionCommand}\"", "Command=\"{Binding DismissUpdateCommand}\"", "Content=\"Позже\"",
            },
            token => Assert.Contains(token, view));
    }

    [Fact]
    public void Баннер_розыгрыша_цвета_есть_на_арене_и_показывает_этапы()
    {
        var view = ReadRepoFile(Screen);

        Assert.All(
            new[]
            {
                "x:Name=\"ColorDrawOverlay\"", "IsVisible=\"{Binding IsColorDrawOpen}\"", "Text=\"{Binding ColorDrawTitle}\"",
                "Text=\"{Binding ColorDrawText}\"", "Text=\"{Binding ColorDrawOpponentDieText}\"",
                "Text=\"{Binding ColorDrawHumanDieText}\"", "Command=\"{Binding AdvanceColorDrawCommand}\"",
                "Classes.rolling=\"{Binding IsColorDrawOpponentRolling}\"", "Classes.rolling=\"{Binding IsColorDrawHumanRolling}\"",
            },
            token => Assert.Contains(token, view));
        Assert.Contains("IsColorDrawOpen", ReadRepoFile(ScreenCode));
        Assert.Contains("AdvanceColorDraw", ReadRepoFile(ScreenCode));
    }

    [Fact]
    public void Шторка_подробностей_показывает_статистику()
    {
        var sheet = ReadRepoFile(Details);

        Assert.All(
            new[] { "OpponentInfoText", "StatsPipText", "StatsHouseText", "StatsHomeText", "StatsBarText", "StatsHitsText", "StatsMovesText" },
            token => Assert.Contains(token, sheet));
    }

    [Fact]
    public void Приложение_при_запуске_открывает_главный_экран()
    {
        Assert.Contains("viewModel.OpenHome();", ReadRepoFile("src/Nardy.App/NardyApplication.axaml.cs"));
    }

    [Fact]
    public void Арена_раскладывается_кодом_по_правилам_GameLayout()
    {
        var code = ReadRepoFile(ScreenCode);

        Assert.All(new[] { "GameLayout.IsWide", "GameLayout.FitBoard", "GameLayout.ArenaBoardArea", "HorizontalAlignment.Center" }, token => Assert.Contains(token, code));
    }

    [Fact]
    public void В_портрете_доске_остаётся_всё_кроме_строк_арены()
    {
        var area = GameLayout.ArenaBoardArea(360, 780, wide: false);

        Assert.Equal((360d, 780d - GameLayout.ArenaTopBarHeight - GameLayout.ArenaPlatesHeight - GameLayout.ArenaActionBarHeight), area);
    }

    [Fact]
    public void В_широкой_раскладке_доске_остаётся_всё_кроме_верхней_строки_и_полосы_действий()
    {
        var area = GameLayout.ArenaBoardArea(1180, 720, wide: true);

        Assert.Equal((1180d - GameLayout.ArenaActionRailWidth, 720d - GameLayout.ArenaTopBarHeight), area);
    }

    [Fact]
    public void Нехватка_места_даёт_нулевую_область_доски()
    {
        Assert.Equal((100d, 0d), GameLayout.ArenaBoardArea(100, 100, wide: false));
    }

    [Fact]
    public void Доска_вписывается_по_ширине()
    {
        Assert.Equal(496 / 1.5, GameLayout.FitBoard(496, 360).Height, Precision);
    }

    [Fact]
    public void Доска_вписывается_по_высоте()
    {
        Assert.Equal(300, GameLayout.FitBoard(400, 200).Width, Precision);
    }

    [Fact]
    public void Доска_без_места_имеет_нулевой_размер()
    {
        Assert.Equal((0d, 0d), GameLayout.FitBoard(0, 200));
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
    public void Android_меню_вертикальное_а_арена_горизонтальная()
    {
        var activity = ReadRepoFile("src/Nardy.App.Android/MainActivity.cs");

        Assert.All(
            new[] { "ScreenOrientation.Portrait", "ScreenOrientation.SensorLandscape", "IsArenaOpen" },
            token => Assert.Contains(token, activity));
    }

    [Fact]
    public void Короткий_ландшафт_отдаёт_доске_весь_экран_и_тонкие_боковые_полосы()
    {
        var code = ReadRepoFile(ScreenCode);

        Assert.All(new[] { "ArrangeShortLandscape", "56,*,196", "SetColorDrawCompact" }, token => Assert.Contains(token, code));
    }

    [Fact]
    public void Шторки_в_арене_компактные_и_не_на_весь_экран()
    {
        var code = ReadRepoFile(ScreenCode);
        var layout = ReadRepoFile("src/Nardy.App/Views/GameLayout.cs");

        Assert.All(
            new[]
            {
                "SheetMaxWidthPortrait = 420", "SheetHeightShare = 0.62", "SheetShortWidth = 340",
                "HorizontalAlignment.Right", "VerticalAlignment.Center", "SheetCornerRadius",
            },
            token => Assert.Contains(token, code));
        Assert.Contains("SheetWidth = 360", layout);
        Assert.DoesNotContain("SheetHeightShare = 0.85", code);
        Assert.DoesNotContain("лист на всю ширину", code);
    }

    [Fact]
    public void Кнопка_назад_обрабатывается_системой_и_клавишами()
    {
        var code = ReadRepoFile(ScreenCode);

        Assert.All(
            new[] { "BackRequested", "OnBackRequested", "GoBack", "ClearSelectionIfAny", "KeyModifiers.Alt" },
            token => Assert.Contains(token, code));
    }

    [Fact]
    public void Android_арена_открывается_на_полный_экран()
    {
        var activity = ReadRepoFile("src/Nardy.App.Android/MainActivity.cs");

        Assert.All(
            new[]
            {
                "WindowCompat.GetInsetsController", "WindowInsetsControllerCompat", "BehaviorShowTransientBarsBySwipe",
                "TopLevel.GetTopLevel", "InsetsManager", "IsSystemBarVisible", "ApplyFullscreen",
            },
            token => Assert.Contains(token, activity));
        Assert.DoesNotContain("decor.SystemUiFlags", activity);
    }

    [Fact]
    public void Android_возвращает_полный_экран_и_пересоздаёт_активность_после_фона()
    {
        var activity = ReadRepoFile("src/Nardy.App.Android/MainActivity.cs");

        Assert.All(
            new[]
            {
                "LaunchMode = LaunchMode.SingleInstance", "ConfigChanges.ScreenLayout", "ConfigChanges.SmallestScreenSize",
                "OnStop", "OnResume", "OnWindowFocusChanged", "Recreate()", "RestoreFullscreen",
            },
            token => Assert.Contains(token, activity));
    }

    [Fact]
    public void Android_настройки_и_подробности_остаются_горизонтальными_в_арене()
    {
        var activity = ReadRepoFile("src/Nardy.App.Android/MainActivity.cs");
        var screen = ReadRepoFile(ScreenCode);

        Assert.All(new[] { "IsArenaOpen: true", "IsGameLandscape" }, token => Assert.Contains(token, activity));
        Assert.DoesNotContain("IsSheetOpen: false", activity);
        Assert.Contains("ArrangeSheet(wide, shortLandscape)", screen);
        Assert.Contains("<WrapPanel", ReadRepoFile(Settings));
        Assert.Contains("<WrapPanel", ReadRepoFile(Details));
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
        Assert.Contains("long.onnx", project);
        Assert.Contains("AndroidEvaluatorSetup.Create", activity);
        Assert.Contains("OnnxShortModelLoader", setup);
        Assert.Contains("BuildLong", setup);
    }

    [Fact]
    public void Арена_показывает_подсказку_хода()
    {
        var view = ReadRepoFile(Screen);

        Assert.All(new[] { "{Binding TurnHintText}", "Classes.accent=\"{Binding IsTurnHintAccent}\"" }, token => Assert.Contains(token, view));
    }

    [Fact]
    public void Отмена_хода_рисуется_со_стрелкой_назад()
    {
        Assert.Contains("Classes=\"action undo\"", ReadRepoFile(Screen));
    }

    [Fact]
    public void Панель_действий_не_показывает_подтверждение_выбора()
    {
        var view = ReadRepoFile(Screen);

        Assert.All(
            new[] { "HintCommand", "PassCommand", "UndoCommand" },
            token => Assert.Contains(token, view));
        Assert.DoesNotContain("PendingMove", view);
    }

    [Fact]
    public void Диаграмма_статистики_обрезает_длинные_подписи_и_не_накладывает_их_на_полосы()
    {
        var chart = ReadRepoFile("src/Nardy.App/Controls/StatsBarChart.cs");
        var view = ReadRepoFile("src/Nardy.App/Views/StatsView.axaml");

        Assert.All(
            new[] { "MaxTextWidth", "MaxLineCount = 1", "TextTrimming.CharacterEllipsis", "Math.Clamp(width * 0.45, 80, 200)" },
            token => Assert.Contains(token, chart));
        Assert.Contains("Height=\"220\"", view);
    }

    [Fact]
    public void Экран_статистики_показывает_расширенные_графики_и_последнюю_партию()
    {
        var view = ReadRepoFile("src/Nardy.App/Views/StatsView.axaml");

        Assert.All(
            new[]
            {
                "StatsTrendChart", "StatsWinRateTrend", "PipChart", "StatsDiceSeries",
                "HasLastGame", "LastGameResultText", "LastGamePips", "LastGameTitleText",
                "StatsRecentRows", "StatsAverageDurationText", "StatsAverageMovesText",
                "StatsAverageMistakesText", "StatsAverageHintsText",
            },
            token => Assert.Contains(token, view));
    }

    [Fact]
    public void Карточка_итога_предлагает_новую_партию_и_главную()
    {
        var view = ReadRepoFile(Screen);

        Assert.All(new[] { "x:Name=\"ResultCard\"", "{Binding ResultTitle}", "{Binding OpenHomeCommand}", "{Binding NewGameCommand}" }, token => Assert.Contains(token, view));
    }

    [Fact]
    public void Арена_знает_горячие_клавиши()
    {
        var code = ReadRepoFile(ScreenCode);

        Assert.All(new[] { "Key.Space", "Key.Enter", "Key.Escape", "Key.Back", "KeyModifiers.Control" }, token => Assert.Contains(token, code));
    }

    [Fact]
    public void Настройки_предлагают_автобросок()
    {
        Assert.Contains("IsChecked=\"{Binding AutoRoll}\"", ReadRepoFile("src/Nardy.App/Views/SettingsSheet.axaml"));
    }

    [Fact]
    public void Настройки_позволяют_скрыть_стрелки_хода_соперника()
    {
        Assert.Contains("IsChecked=\"{Binding ShowOpponentArrows}\"", ReadRepoFile("src/Nardy.App/Views/SettingsSheet.axaml"));
    }

    [Fact]
    public void У_каждого_чекбокса_настроек_есть_кнопка_справки_с_описанием()
    {
        var sheet = ReadRepoFile("src/Nardy.App/Views/SettingsSheet.axaml");
        var checkboxes = Regex.Matches(sheet, "<CheckBox\\b").Count;

        Assert.True(checkboxes >= 6, $"чекбоксов: {checkboxes}");
        Assert.Equal(checkboxes, Regex.Matches(sheet, "Classes=\"help\"").Count);
        Assert.Equal(checkboxes, Regex.Matches(sheet, "ToolTip\\.Tip=\"[^\"]{20,}\"").Count);
        Assert.Equal(checkboxes, Regex.Matches(sheet, "AutomationProperties\\.Name=\"Справка: [^\"]+\"").Count);
        Assert.Equal(checkboxes, Regex.Matches(sheet, "<Flyout\\b").Count);
        Assert.Equal(checkboxes, Regex.Matches(sheet, "ColumnDefinitions=\"\\*,Auto\"").Count);
    }

    [Fact]
    public void Подробности_показывают_статистику_кубиков()
    {
        Assert.Contains("{Binding StatsDiceText}", ReadRepoFile("src/Nardy.App/Views/DetailsSheet.axaml"));
    }

    [Fact]
    public void Широкая_раскладка_показывает_журнал_ходов()
    {
        var view = ReadRepoFile(Screen);
        var code = ReadRepoFile(ScreenCode);

        Assert.All(
            new[]
            {
                "x:Name=\"Rail\"", "x:Name=\"MoveLogCard\"", "Text=\"Ходы\"", "ItemsSource=\"{Binding MoveLog}\"",
                "IsVisible=\"{Binding !HasMoveLog}\"", "Text=\"Ходов пока нет.\"",
            },
            token => Assert.Contains(token, view));
        Assert.All(new[] { "_moveLogCard.IsVisible = true", "_moveLogCard.IsVisible = false" }, token => Assert.Contains(token, code));
    }

    [Fact]
    public void Доска_понимает_перетаскивание_указателем()
    {
        var view = ReadRepoFile("src/Nardy.App/Controls/BoardView.cs");

        Assert.All(
            new[] { "PointerMoved", "PointerReleased", "PointerCaptureLost", "BoardDrag", "Capture(" },
            token => Assert.Contains(token, view));
    }

    [Fact]
    public void Портретная_доска_горизонтальная_и_на_всю_ширину()
    {
        var (width, height) = GameLayout.FitPortraitBoard(360, 796);

        Assert.Equal(344, width, Precision);
        Assert.Equal(344 / 1.5, height, Precision);
    }

    [Fact]
    public void Портретная_доска_не_зависит_от_высоты_панели_действий()
    {
        Assert.Equal(GameLayout.FitPortraitBoard(360, 796), GameLayout.FitPortraitBoard(360, 640));
    }

    [Fact]
    public void Портретная_доска_без_места_имеет_нулевой_размер()
    {
        Assert.Equal((0d, 0d), GameLayout.FitPortraitBoard(10, 300));
    }

    [Fact]
    public void Короткий_ландшафт_телефона_отличается_от_десктопа()
    {
        Assert.True(GameLayout.IsShortLandscape(796, 360) && !GameLayout.IsShortLandscape(1180, 720));
    }

    [Fact]
    public void Портретная_раскладка_держит_доску_и_док_фиксированными()
    {
        var code = ReadRepoFile(ScreenCode);

        Assert.All(
            new[]
            {
                "GameLayout.FitPortraitBoard", "GameLayout.PortraitActionDockHeight",
                "GameLayout.PortraitMoveLogHeight", "GameLayout.PortraitTopBarHeight",
            },
            token => Assert.Contains(token, code));
    }

    [Fact]
    public void Журнал_ходов_в_портрете_добирает_свободное_место()
    {
        var height = GameLayout.PortraitMoveLogHeight(360, 760);

        Assert.InRange(height, GameLayout.PortraitMoveLogMinHeight, GameLayout.PortraitMoveLogMaxHeight);
    }

    [Fact]
    public void Журнал_ходов_в_портрете_не_меньше_минимума_на_низком_экране()
    {
        Assert.Equal(GameLayout.PortraitMoveLogMinHeight, GameLayout.PortraitMoveLogHeight(360, 560));
    }

    [Fact]
    public void Кнопки_действий_имеют_гибкую_ширину()
    {
        var view = ReadRepoFile(Screen);

        Assert.DoesNotContain("MinWidth=\"200\"", view);
        Assert.DoesNotContain("MinWidth=\"150\"", view);
        Assert.Contains("<UniformGrid", view);
    }

    [Fact]
    public void Плашка_fps_не_рисуется_на_доске()
    {
        var view = ReadRepoFile("src/Nardy.App/Controls/BoardView.cs");

        Assert.DoesNotContain("debugFps", view);
    }

    [Fact]
    public void Анимация_доски_синхронизирована_с_кадрами_дисплея()
    {
        var view = ReadRepoFile("src/Nardy.App/Controls/BoardView.cs");

        Assert.All(new[] { "RequestAnimationFrame", "OnAnimationFrame" }, token => Assert.Contains(token, view));
        Assert.DoesNotContain("DispatcherTimer", view);
    }
}
