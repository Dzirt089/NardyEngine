namespace Nardy.Tests;

public sealed class GameStateTests
{
    private const int Seed = 12345;

    private static GameState NewGame() => new(Pos.Rules(), Pos.White);

    [Fact]
    public void Новая_партия_идёт()
    {
        Assert.Same(GameStatus.InProgress, NewGame().Status);
    }

    [Fact]
    public void Первым_ходит_заданный_игрок()
    {
        Assert.Same(PlayerColor.Black, new GameState(Pos.Rules(), Pos.Black).CurrentPlayer);
    }

    [Fact]
    public void Новая_партия_начинается_со_стартовой_расстановки()
    {
        Assert.Equal(Pos.Rules().CreateInitialBoard(), NewGame().Board);
    }

    [Fact]
    public void До_броска_кубиков_нет()
    {
        Assert.Null(NewGame().Dice);
    }

    [Fact]
    public void Бросок_с_seed_воспроизводим()
    {
        var state = NewGame();
        state.Roll(new Random(Seed));
        Assert.Equal(Dice.Roll(new Random(Seed)), state.Dice);
    }

    [Fact]
    public void Повторный_бросок_до_хода_отклоняется()
    {
        var state = NewGame();
        state.Roll(Dice.Of(3, 1));
        Assert.True(state.Roll(Dice.Of(4, 2)).IsFailure);
    }

    [Fact]
    public void Невалидный_бросок_отклоняется()
    {
        Assert.True(NewGame().Roll(default(Dice)).IsFailure);
    }

    [Fact]
    public void Ход_до_броска_отклоняется_без_исключения()
    {
        Assert.False(NewGame().ApplyMove(Move.Play(Pos.P(8), Pos.P(5), 3)).IsSuccess);
    }

    [Fact]
    public void Ход_до_броска_объясняет_причину()
    {
        Assert.Contains("бросить кубики", NewGame().ApplyMove(Move.Play(Pos.P(8), Pos.P(5), 3)).Error);
    }

    [Fact]
    public void Ход_не_на_выпавшее_значение_отклоняется()
    {
        var state = NewGame();
        state.Roll(Dice.Of(3, 1));
        Assert.False(state.ApplyMove(Move.Play(Pos.P(8), Pos.P(3), 5)).IsSuccess);
    }

    [Fact]
    public void Отклонённый_ход_не_меняет_игрока()
    {
        var state = NewGame();
        state.Roll(Dice.Of(3, 1));
        state.ApplyMove(Move.Play(Pos.P(8), Pos.P(3), 5));
        Assert.Same(PlayerColor.White, state.CurrentPlayer);
    }

    [Fact]
    public void Незаданный_ход_отклоняется()
    {
        var state = NewGame();
        state.Roll(Dice.Of(3, 1));
        Assert.False(state.ApplyMove(Move.None).IsSuccess);
    }

    [Fact]
    public void Допустимый_ход_применяется()
    {
        var state = NewGame();
        state.Roll(Dice.Of(3, 1));
        Assert.True(state.ApplyMove(Move.Play(Pos.P(8), Pos.P(5), 3)).IsSuccess);
    }

    [Fact]
    public void После_первого_из_двух_ходов_очередь_не_заканчивается()
    {
        var state = NewGame();
        state.Roll(Dice.Of(3, 1));
        Assert.False(state.ApplyMove(Move.Play(Pos.P(8), Pos.P(5), 3)).TurnCompleted);
    }

    [Fact]
    public void После_первого_хода_остаётся_один_кубик()
    {
        var state = NewGame();
        state.Roll(Dice.Of(3, 1));
        state.ApplyMove(Move.Play(Pos.P(8), Pos.P(5), 3));
        Assert.Equal(1, Assert.Single(state.RemainingDice));
    }

    [Fact]
    public void После_двух_ходов_ход_переходит_к_сопернику()
    {
        var state = NewGame();
        state.Roll(Dice.Of(3, 1));
        state.ApplyMove(Move.Play(Pos.P(8), Pos.P(5), 3));
        state.ApplyMove(Move.Play(Pos.P(6), Pos.P(5), 1));
        Assert.Same(PlayerColor.Black, state.CurrentPlayer);
    }

    [Fact]
    public void После_двух_ходов_кубики_сброшены()
    {
        var state = NewGame();
        state.Roll(Dice.Of(3, 1));
        state.ApplyMove(Move.Play(Pos.P(8), Pos.P(5), 3));
        state.ApplyMove(Move.Play(Pos.P(6), Pos.P(5), 1));
        Assert.Null(state.Dice);
    }

    [Fact]
    public void Дубль_даёт_четыре_кубика_для_ходов()
    {
        var state = NewGame();
        state.Roll(Dice.Of(2, 2));
        Assert.Equal(4, state.RemainingDice.Count);
    }

    [Fact]
    public void После_третьего_хода_дубля_очередь_не_заканчивается()
    {
        var state = DoubleTwosOnFourCheckers();
        PlayTwoFromTwenty(state, 3);
        Assert.Same(PlayerColor.White, state.CurrentPlayer);
    }

    [Fact]
    public void После_четвёртого_хода_дубля_очередь_переходит_к_сопернику()
    {
        var state = DoubleTwosOnFourCheckers();
        PlayTwoFromTwenty(state, 4);
        Assert.Same(PlayerColor.Black, state.CurrentPlayer);
    }

    [Fact]
    public void Все_четыре_хода_дубля_принимаются()
    {
        var state = DoubleTwosOnFourCheckers();
        var results = Enumerable.Range(0, 4)
            .Select(_ => state.ApplyMove(Move.Play(Pos.P(20), Pos.P(18), 2)))
            .ToList();
        Assert.All(results, result => Assert.True(result.IsSuccess));
    }

    [Fact]
    public void Пятый_ход_после_дубля_отклоняется_потому_что_кубики_израсходованы()
    {
        var state = DoubleTwosOnFourCheckers();
        PlayTwoFromTwenty(state, 4);
        Assert.False(state.ApplyMove(Move.Play(Pos.P(20), Pos.P(18), 2)).IsSuccess);
    }

    [Fact]
    public void При_отсутствии_легальных_ходов_пропуск_принимается()
    {
        var state = BlockedWhite();
        Assert.True(state.ApplyMove(Move.Pass()).IsSuccess);
    }

    [Fact]
    public void После_пропуска_ход_переходит_к_сопернику()
    {
        var state = BlockedWhite();
        state.ApplyMove(Move.Pass());
        Assert.Same(PlayerColor.Black, state.CurrentPlayer);
    }

    [Fact]
    public void При_отсутствии_легальных_ходов_список_ходов_пуст()
    {
        Assert.Empty(BlockedWhite().GetLegalMoves());
    }

    [Fact]
    public void Любой_обычный_ход_при_отсутствии_легальных_отклоняется()
    {
        Assert.False(BlockedWhite().ApplyMove(Move.Play(Pos.P(13), Pos.P(12), 1)).IsSuccess);
    }

    [Fact]
    public void Пропуск_при_наличии_легальных_ходов_отклоняется()
    {
        var state = NewGame();
        state.Roll(Dice.Of(3, 1));
        Assert.False(state.ApplyMove(Move.Pass()).IsSuccess);
    }

    [Fact]
    public void Пропуск_до_броска_отклоняется()
    {
        Assert.False(NewGame().ApplyMove(Move.Pass()).IsSuccess);
    }

    [Fact]
    public void Ход_автоматически_завершается_если_второй_кубик_сыграть_нельзя()
    {
        var board = Board.CreateEmpty()
            .WithPoint(Pos.P(8), Pos.White, 1)
            .WithPoint(Pos.P(5), Pos.Black, 2);
        var state = new GameState(Pos.Rules(), board, Pos.White);
        state.Roll(Dice.Of(1, 3));
        Assert.True(state.ApplyMove(Move.Play(Pos.P(8), Pos.P(7), 1)).TurnCompleted);
    }

    [Fact]
    public void Меньший_кубик_при_обязательном_большем_отклоняется_с_объяснением()
    {
        var board = Board.CreateEmpty()
            .WithPoint(Pos.P(10), Pos.White, 1)
            .WithPoint(Pos.P(5), Pos.Black, 2);
        var state = new GameState(Pos.Rules(), board, Pos.White);
        state.Roll(Dice.Of(2, 3));
        Assert.Contains("больший", state.ApplyMove(Move.Play(Pos.P(10), Pos.P(8), 2)).Error);
    }

    [Fact]
    public void Сдача_завершает_партию_со_статусом_сдачи()
    {
        var state = NewGame();
        state.Resign(Pos.White);
        Assert.Same(GameStatus.FinishedByResign, state.Status);
    }

    [Fact]
    public void После_сдачи_победителем_становится_соперник()
    {
        var state = NewGame();
        state.Resign(Pos.White);
        Assert.Equal<PlayerColor?>(PlayerColor.Black, state.Winner);
    }

    [Fact]
    public void Повторная_сдача_отклоняется()
    {
        var state = NewGame();
        state.Resign(Pos.White);
        Assert.True(state.Resign(Pos.Black).IsFailure);
    }

    [Fact]
    public void После_завершения_партии_бросок_отклоняется()
    {
        var state = NewGame();
        state.Resign(Pos.White);
        Assert.True(state.Roll(Dice.Of(1, 2)).IsFailure);
    }

    [Fact]
    public void После_завершения_партии_ход_отклоняется()
    {
        var state = NewGame();
        state.Resign(Pos.White);
        Assert.False(state.ApplyMove(Move.Pass()).IsSuccess);
    }

    [Fact]
    public void Партия_без_правил_не_создаётся()
    {
        Assert.Throws<ArgumentNullException>(() => new GameState(null!, Pos.White));
    }

    [Fact]
    public void Партия_двух_ботов_с_seed_завершает_несколько_ходов_без_отказов()
    {
        var random = new Random(Seed);
        var state = NewGame();
        var failures = 0;
        for (var turn = 0; turn < 200 && !state.Status.IsFinished; turn++)
        {
            state.Roll(random);
            while (state.Dice is not null)
            {
                var legal = state.GetLegalMoves();
                var move = legal.Count == 0 ? Move.Pass() : legal[random.Next(legal.Count)];
                if (!state.ApplyMove(move).IsSuccess)
                {
                    failures++;
                    break;
                }
            }
        }

        Assert.Equal(0, failures);
    }

    [Fact]
    public void Случайная_партия_с_seed_по_международному_проходу_заканчивается_победой()
    {
        var random = new Random(Seed);
        var state = new GameState(new ShortRules(closedPointBlocksPassage: false), Pos.White);
        for (var turn = 0; turn < 5000 && !state.Status.IsFinished; turn++)
        {
            state.Roll(random);
            while (state.Dice is not null)
            {
                var legal = state.GetLegalMoves();
                state.ApplyMove(legal.Count == 0 ? Move.Pass() : legal[random.Next(legal.Count)]);
            }
        }

        Assert.Same(GameStatus.FinishedByWin, state.Status);
    }

    private static GameState DoubleTwosOnFourCheckers()
    {
        var board = Board.CreateEmpty().WithPoint(Pos.P(20), Pos.White, 4);
        var state = new GameState(Pos.Rules(), board, Pos.White);
        state.Roll(Dice.Of(2, 2));
        return state;
    }

    private static void PlayTwoFromTwenty(GameState state, int count)
    {
        for (var i = 0; i < count; i++)
        {
            state.ApplyMove(Move.Play(Pos.P(20), Pos.P(18), 2));
        }
    }

    private static GameState BlockedWhite()
    {
        var board = Board.CreateEmpty()
            .WithPoint(Pos.P(13), Pos.White, 1)
            .WithPoint(Pos.P(12), Pos.Black, 2)
            .WithPoint(Pos.P(11), Pos.Black, 2);
        var state = new GameState(Pos.Rules(), board, Pos.White);
        state.Roll(Dice.Of(1, 2));
        return state;
    }
}
