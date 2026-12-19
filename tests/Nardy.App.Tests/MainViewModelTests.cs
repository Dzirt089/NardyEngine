using Nardy.App.Controls;
using Nardy.App.Tests.Support;
using Nardy.App.ViewModels;

namespace Nardy.App.Tests;

public sealed class MainViewModelTests
{
    private static readonly TimeSpan AiWait = TimeSpan.FromSeconds(60);

    private static ViewModelFixture NoviceFixture(int? seed = null)
    {
        var fixture = new ViewModelFixture(seed ?? ViewModelFixture.SeedWithoutDouble);
        fixture.ViewModel.SelectedLevel = fixture.ViewModel.Levels[0];
        fixture.ViewModel.NewGame();
        return fixture;
    }

    [Fact]
    public void Партия_начинается_в_процессе_игры()
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble);

        Assert.Equal(GameStatus.InProgress, fixture.ViewModel.Game.Status);
    }

    [Fact]
    public void Первыми_ходят_Белые()
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble);

        Assert.Equal(PlayerColor.White, fixture.ViewModel.Game.CurrentPlayer);
    }

    [Fact]
    public void Короткие_нарды_играются_с_проходом_через_закрытый_пункт()
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble);

        var rules = Assert.IsType<ShortRules>(fixture.ViewModel.Game.Rules);

        Assert.False(rules.ClosedPointBlocksPassage);
    }

    [Fact]
    public void Выбор_длинных_нард_и_новая_партия_дают_правила_длинных_нард()
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble);

        fixture.ViewModel.SelectedVariant = fixture.ViewModel.Variants.First(option => option.Variant == NardyVariant.Long);
        fixture.ViewModel.NewGame();

        Assert.IsType<LongRules>(fixture.ViewModel.Game.Rules);
    }

    [Fact]
    public void Бросок_с_фиксированным_seed_воспроизводим()
    {
        var seed = ViewModelFixture.SeedWithoutDouble;
        var fixture = new ViewModelFixture(seed);

        fixture.ViewModel.Roll();

        Assert.Equal(Dice.Roll(new Random(seed)), fixture.ViewModel.Game.Dice);
    }

    [Fact]
    public void Бросок_уведомляет_об_изменении_текста_кубиков()
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble);
        fixture.ViewModel.LoadPosition(fixture.ViewModel.Game.Board, PlayerColor.White);
        var changed = new List<string?>();
        fixture.ViewModel.PropertyChanged += (_, args) => changed.Add(args.PropertyName);

        fixture.ViewModel.Roll();

        Assert.Contains(nameof(fixture.ViewModel.DiceText), changed);
    }

    [Fact]
    public void Повторный_бросок_до_хода_не_меняет_кубики()
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble);
        fixture.ViewModel.Roll();
        var first = fixture.ViewModel.Game.Dice;

        fixture.ViewModel.Roll();

        Assert.Equal(first, fixture.ViewModel.Game.Dice);
    }

    [Fact]
    public void Бросить_можно_только_до_броска()
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble);
        fixture.ViewModel.Roll();

        Assert.False(fixture.ViewModel.CanRoll);
    }

    [Fact]
    public void Ход_применяется_и_меняет_доску()
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble);
        fixture.ViewModel.Roll();
        var before = fixture.ViewModel.Game.Board;
        var move = fixture.ViewModel.Game.GetLegalMoves()[0];

        var result = fixture.ViewModel.PlayMove(move);

        Assert.True(result.IsSuccess && !fixture.ViewModel.Game.Board.Equals(before));
    }

    [Fact]
    public void Ход_без_броска_отклоняется()
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble);

        var result = fixture.ViewModel.PlayMove(Move.Play(Point.FromNumber(1), Point.FromNumber(2), 1));

        Assert.False(result.IsSuccess);
    }

    [Fact]
    public void Незаданный_ход_отклоняется_с_причиной()
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble);
        fixture.ViewModel.Roll();

        var result = fixture.ViewModel.PlayMove(Move.None);

        Assert.NotEmpty(result.Error);
    }

    [Fact]
    public void Пропуск_при_наличии_ходов_не_принимается()
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble);
        fixture.ViewModel.Roll();

        fixture.ViewModel.Pass();

        Assert.NotNull(fixture.ViewModel.Game.Dice);
    }

    [Fact]
    public void Пропуск_при_наличии_ходов_недоступен()
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble);
        fixture.ViewModel.Roll();

        Assert.False(fixture.ViewModel.CanPass);
    }

    [Fact]
    public void Отмена_до_первого_шага_недоступна()
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble);
        fixture.ViewModel.Roll();

        Assert.False(fixture.ViewModel.CanUndo);
    }

    [Fact]
    public void Отмена_после_шага_доступна()
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble);
        fixture.ViewModel.Roll();
        fixture.ViewModel.PlayMove(fixture.ViewModel.Game.GetLegalMoves()[0]);

        Assert.True(fixture.ViewModel.CanUndo);
    }

    [Fact]
    public void Отмена_возвращает_позицию_начала_хода()
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble);
        fixture.ViewModel.Roll();
        var start = fixture.ViewModel.Game.Board;
        fixture.ViewModel.PlayMove(fixture.ViewModel.Game.GetLegalMoves()[0]);

        fixture.ViewModel.Undo();

        Assert.Equal(start, fixture.ViewModel.Game.Board);
    }

    [Fact]
    public void Отмена_сохраняет_те_же_кубики()
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble);
        fixture.ViewModel.Roll();
        var dice = fixture.ViewModel.Game.Dice;
        fixture.ViewModel.PlayMove(fixture.ViewModel.Game.GetLegalMoves()[0]);

        fixture.ViewModel.Undo();

        Assert.Equal(dice, fixture.ViewModel.Game.Dice);
    }

    [Fact]
    public void Клик_по_шашке_с_ходом_выбирает_пункт()
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble);
        fixture.ViewModel.Roll();
        var source = fixture.ViewModel.Game.GetLegalMoves()[0].From;

        fixture.ViewModel.OnBoardClick(BoardHit.OfPoint(source.Number));

        Assert.Equal(source.Number, fixture.ViewModel.Board.SelectedPoint);
    }

    [Fact]
    public void Клик_по_шашке_подсвечивает_цели()
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble);
        fixture.ViewModel.Roll();
        var source = fixture.ViewModel.Game.GetLegalMoves()[0].From;

        fixture.ViewModel.OnBoardClick(BoardHit.OfPoint(source.Number));

        Assert.NotEmpty(fixture.ViewModel.Board.TargetPoints);
    }

    [Fact]
    public void Клик_по_цели_после_выбора_делает_ход()
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble);
        fixture.ViewModel.Roll();
        var before = fixture.ViewModel.Game.Board;
        var move = fixture.ViewModel.Game.GetLegalMoves()[0];
        fixture.ViewModel.OnBoardClick(BoardHit.OfPoint(move.From.Number));

        fixture.ViewModel.OnBoardClick(BoardHit.OfPoint(move.To.Number));

        Assert.NotEqual(before, fixture.ViewModel.Game.Board);
    }

    [Fact]
    public void Клик_по_пустому_пункту_ничего_не_выбирает()
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble);
        fixture.ViewModel.Roll();
        var empty = Enumerable.Range(1, Point.Count)
            .First(number => fixture.ViewModel.Game.Board.GetOwner(Point.FromNumber(number)) is null);

        fixture.ViewModel.OnBoardClick(BoardHit.OfPoint(empty));

        Assert.Null(fixture.ViewModel.Board.SelectedPoint);
    }

    [Fact]
    public void Клик_до_броска_бросает_кубики_и_не_выбирает_шашку()
    {
        // Спека 16, §4: тап по доске до броска бросает кубики (раньше клик игнорировался).
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble);

        fixture.ViewModel.OnBoardClick(BoardHit.OfPoint(1));

        Assert.NotNull(fixture.ViewModel.Game.Dice);
        Assert.Null(fixture.ViewModel.Board.SelectedPoint);
    }

    [Fact]
    public void После_хода_человека_ИИ_считает_и_ввод_заблокирован()
    {
        var fixture = NoviceFixture();

        fixture.PlayHumanTurn();

        Assert.True(fixture.ViewModel.IsAiThinking);
    }

    [Fact]
    public void Пока_ИИ_считает_бросок_заблокирован()
    {
        var fixture = NoviceFixture();

        fixture.PlayHumanTurn();

        Assert.False(fixture.ViewModel.CanRoll);
    }

    [Fact]
    public async Task Пока_результат_ИИ_не_опубликован_настоящая_доска_не_меняется()
    {
        var fixture = NoviceFixture();
        fixture.PlayHumanTurn();
        var boardBeforePublish = fixture.ViewModel.Game.Board;

        // Дадим фоновому потоку время посчитать и опубликовать: UI-поток при этом ничем не блокирован.
        var posted = await fixture.Dispatcher.WaitForPostAsync(AiWait);

        Assert.True(posted && fixture.ViewModel.Game.Board.Equals(boardBeforePublish));
    }

    [Fact]
    public async Task После_публикации_результата_ИИ_очередь_возвращается_человеку()
    {
        var fixture = NoviceFixture();
        fixture.PlayHumanTurn();
        await fixture.Dispatcher.WaitForPostAsync(AiWait);

        fixture.Dispatcher.RunAll();

        Assert.Equal(PlayerColor.White, fixture.ViewModel.Game.CurrentPlayer);
    }

    [Fact]
    public async Task После_публикации_результата_ИИ_ввод_разблокирован()
    {
        var fixture = NoviceFixture();
        fixture.PlayHumanTurn();
        await fixture.Dispatcher.WaitForPostAsync(AiWait);

        fixture.Dispatcher.RunAll();

        Assert.False(fixture.ViewModel.IsAiThinking);
    }

    [Fact]
    public async Task Результат_ИИ_прошлой_партии_после_новой_партии_игнорируется()
    {
        var fixture = NoviceFixture();
        fixture.PlayHumanTurn();
        fixture.ViewModel.NewGame();
        await fixture.Dispatcher.WaitForPostAsync(AiWait);
        var fresh = fixture.ViewModel.Game.Board;

        fixture.Dispatcher.RunAll();

        Assert.Equal(fresh, fixture.ViewModel.Game.Board);
    }

    [Fact]
    public void Выбор_нейроуровня_без_модели_невозможен_в_списке()
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble);

        Assert.DoesNotContain(fixture.ViewModel.Levels, option => option.Level.NeuralNetworkRequired);
    }

    [Fact]
    public void Смена_варианта_сбрасывает_недоступный_нейроуровень_на_10_кю()
    {
        var evaluators = Evaluators.For(NardyVariant.Short, isReady: true);
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble, evaluators);
        fixture.ViewModel.SelectedLevel = fixture.ViewModel.Levels.First(option => option.Level == DifficultyLevel.Master);

        fixture.ViewModel.SelectedVariant = fixture.ViewModel.Variants.First(option => option.Variant == NardyVariant.Long);

        Assert.Equal(DifficultyLevel.Intermediate, fixture.ViewModel.SelectedLevel.Level);
    }

    [Fact]
    public void Присвоение_пустого_уровня_игнорируется()
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble);
        var before = fixture.ViewModel.SelectedLevel;

        fixture.ViewModel.SelectedLevel = null!;

        Assert.Equal(before, fixture.ViewModel.SelectedLevel);
    }

    [Fact]
    public void Пока_ИИ_думает_статус_сообщает_об_этом()
    {
        var fixture = NoviceFixture();

        fixture.PlayHumanTurn();

        Assert.Equal("Соперник думает…", fixture.ViewModel.StatusText);
    }

    [Fact]
    public async Task После_хода_ИИ_статус_приглашает_человека_бросить_кубики()
    {
        var fixture = NoviceFixture();
        fixture.PlayHumanTurn();
        await fixture.Dispatcher.WaitForPostAsync(AiWait);

        fixture.Dispatcher.RunAll();

        Assert.Contains("Ваш ход — бросьте кубики.", fixture.ViewModel.StatusText);
    }

    [Fact]
    public async Task После_хода_ИИ_очередь_человека_и_бросок_доступен()
    {
        var fixture = NoviceFixture();
        fixture.PlayHumanTurn();
        await fixture.Dispatcher.WaitForPostAsync(AiWait);

        fixture.Dispatcher.RunAll();

        Assert.True(fixture.ViewModel.CanRoll && fixture.ViewModel.CurrentPlayerText == "Ходят: Белые");
    }

    [Fact]
    public void На_старте_статистика_показывает_пипсы_и_шашки_в_доме()
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble);

        Assert.Contains("167", fixture.ViewModel.StatsPipText);
        Assert.Contains("5", fixture.ViewModel.StatsHouseText);
    }

    [Fact]
    public void После_хода_человека_счётчик_ходов_растёт()
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble);
        fixture.ViewModel.Roll();
        var move = fixture.ViewModel.Game.GetLegalMoves()[0];

        fixture.ViewModel.PlayMove(move);

        Assert.Contains("1", fixture.ViewModel.StatsMovesText);
    }

    [Fact]
    public void Отмена_хода_возвращает_счётчик_ходов()
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble);
        fixture.ViewModel.Roll();
        fixture.ViewModel.PlayMove(fixture.ViewModel.Game.GetLegalMoves()[0]);

        fixture.ViewModel.Undo();

        Assert.Contains("0", fixture.ViewModel.StatsMovesText);
    }

    [Fact]
    public void Сбитая_шашка_увеличивает_счётчики_сбитых_и_бара()
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble);
        var board = Board.CreateEmpty()
            .WithPoint(Point.FromNumber(24), PlayerColor.White, 1)
            .WithPoint(Point.FromNumber(22), PlayerColor.Black, 1);
        fixture.ViewModel.LoadPosition(board, PlayerColor.White, Dice.Of(2, 5));
        var hit = fixture.ViewModel.Game.GetLegalMoves()
            .First(move => !move.IsBarEntry && move.From == Point.FromNumber(24) && move.To == Point.FromNumber(22));

        fixture.ViewModel.PlayMove(hit);

        Assert.Contains("Белые 1", fixture.ViewModel.StatsHitsText);
        Assert.Contains("Чёрные 1", fixture.ViewModel.StatsBarText);
    }

    [Fact]
    public void Сведения_о_сопернике_содержат_уровень_вариант_и_цвет()
    {
        var fixture = NoviceFixture();

        Assert.Contains("Без разряда / Новичок", fixture.ViewModel.OpponentInfoText);
        Assert.DoesNotContain("Случайные ходы", fixture.ViewModel.OpponentInfoText);
        Assert.DoesNotContain("MCTS", fixture.ViewModel.OpponentInfoText);
        Assert.Contains("Короткие нарды", fixture.ViewModel.OpponentInfoText);
        Assert.Contains("вы: Белые", fixture.ViewModel.OpponentInfoText);
    }

    [Fact]
    public void Смена_уровня_уведомляет_о_механике()
    {
        var fixture = NoviceFixture();
        var changed = new List<string?>();
        fixture.ViewModel.PropertyChanged += (_, args) => changed.Add(args.PropertyName);

        fixture.ViewModel.SelectedLevel = fixture.ViewModel.Levels.First(option => option.Level == DifficultyLevel.Intermediate);

        Assert.Contains(nameof(MainViewModel.LevelMechanismText), changed);
    }

    [Fact]
    public void Уровень_показывает_разряд_и_механику()
    {
        var fixture = NoviceFixture();

        Assert.Equal("Без разряда", fixture.ViewModel.OpponentLevelText);
        Assert.Equal("Случайные ходы: ход выбирается наугад.", fixture.ViewModel.LevelMechanismText);
    }

    [Fact]
    public void Пока_партия_идёт_показываются_игровые_действия()
    {
        var fixture = new ViewModelFixture(ViewModelFixture.SeedWithoutDouble);

        Assert.True(fixture.ViewModel.IsPlaying);
    }
}
