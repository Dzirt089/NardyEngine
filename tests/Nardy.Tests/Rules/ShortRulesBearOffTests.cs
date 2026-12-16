namespace Nardy.Tests;

/// <summary>Позиция 5 из NARDY_RULES.md: выбрасывание точное и «с большего».</summary>
public sealed class ShortRulesBearOffTests
{
    /// <summary>Белые: три шашки на пункте 6, две на пункте 3, десять уже выброшены.</summary>
    private static Board AllHome() => Board.CreateEmpty()
        .WithPoint(Pos.P(6), Pos.White, 3)
        .WithPoint(Pos.P(3), Pos.White, 2)
        .WithHome(Pos.White, 10);

    [Fact]
    public void Точный_бросок_выбрасывает_шашку_с_шестого_пункта()
    {
        Assert.Contains(Move.BearOff(Pos.P(6), 6), Pos.Rules().GetStepMoves(AllHome(), Pos.White, 6));
    }

    [Fact]
    public void Точный_бросок_выбрасывает_шашку_с_третьего_пункта()
    {
        Assert.Contains(Move.BearOff(Pos.P(3), 3), Pos.Rules().GetStepMoves(AllHome(), Pos.White, 3));
    }

    [Fact]
    public void Выбрасывание_с_большего_допускается_когда_точного_пункта_нет_и_дальше_шашек_нет()
    {
        var board = Board.CreateEmpty()
            .WithPoint(Pos.P(3), Pos.White, 1)
            .WithPoint(Pos.P(2), Pos.White, 1)
            .WithHome(Pos.White, 13);
        Assert.Contains(Move.BearOff(Pos.P(3), 5), Pos.Rules().GetStepMoves(board, Pos.White, 5));
    }

    [Fact]
    public void Выбрасывание_с_большего_не_допускает_ближней_шашки_пока_есть_дальняя()
    {
        var board = Board.CreateEmpty()
            .WithPoint(Pos.P(3), Pos.White, 1)
            .WithPoint(Pos.P(2), Pos.White, 1)
            .WithHome(Pos.White, 13);
        Assert.DoesNotContain(Move.BearOff(Pos.P(2), 5), Pos.Rules().GetStepMoves(board, Pos.White, 5));
    }

    [Fact]
    public void Меньшим_кубиком_нельзя_выбросить_если_есть_шашка_дальше()
    {
        Assert.DoesNotContain(Move.BearOff(Pos.P(3), 4), Pos.Rules().GetStepMoves(AllHome(), Pos.White, 4));
    }

    [Fact]
    public void Меньшим_кубиком_шашка_ходит_внутри_дома()
    {
        Assert.Contains(Move.Play(Pos.P(6), Pos.P(2), 4), Pos.Rules().GetStepMoves(AllHome(), Pos.White, 4));
    }

    [Fact]
    public void Выбрасывание_запрещено_если_одна_шашка_вне_дома()
    {
        var board = Board.CreateEmpty()
            .WithPoint(Pos.P(7), Pos.White, 1)
            .WithPoint(Pos.P(6), Pos.White, 1)
            .WithHome(Pos.White, 13);
        Assert.DoesNotContain(Move.BearOff(Pos.P(6), 6), Pos.Rules().GetStepMoves(board, Pos.White, 6));
    }

    [Fact]
    public void Выбрасывание_запрещено_если_шашка_на_баре()
    {
        var board = Board.CreateEmpty()
            .WithBar(Pos.White, 1)
            .WithPoint(Pos.P(6), Pos.White, 1)
            .WithHome(Pos.White, 13);
        Assert.DoesNotContain(Move.BearOff(Pos.P(6), 6), Pos.Rules().GetStepMoves(board, Pos.White, 6));
    }

    [Fact]
    public void Отказ_в_выбрасывании_вне_дома_объясняет_причину()
    {
        var board = Board.CreateEmpty()
            .WithPoint(Pos.P(7), Pos.White, 1)
            .WithPoint(Pos.P(6), Pos.White, 1)
            .WithHome(Pos.White, 13);
        var result = Pos.Rules().ValidateStep(board, Pos.White, Move.BearOff(Pos.P(6), 6));
        Assert.Contains("все они в доме", result.Error);
    }

    [Fact]
    public void Чёрные_выбрасывают_шашку_с_пункта_24_кубиком_1()
    {
        var board = Board.CreateEmpty().WithPoint(Pos.P(24), Pos.Black, 1).WithHome(Pos.Black, 14);
        Assert.Contains(Move.BearOff(Pos.P(24), 1), Pos.Rules().GetStepMoves(board, Pos.Black, 1));
    }

    [Fact]
    public void Чёрные_выбрасывают_шашку_с_пункта_19_кубиком_6()
    {
        var board = Board.CreateEmpty().WithPoint(Pos.P(19), Pos.Black, 1).WithHome(Pos.Black, 14);
        Assert.Contains(Move.BearOff(Pos.P(19), 6), Pos.Rules().GetStepMoves(board, Pos.Black, 6));
    }

    [Fact]
    public void Выброшенная_пятнадцатая_шашка_завершает_партию_победой()
    {
        var board = Board.CreateEmpty().WithPoint(Pos.P(1), Pos.White, 1).WithHome(Pos.White, 14);
        var state = new GameState(Pos.Rules(), board, Pos.White);
        state.Roll(Dice.Of(1, 1));
        state.ApplyMove(Move.BearOff(Pos.P(1), 1));
        Assert.Same(GameStatus.FinishedByWin, state.Status);
    }

    [Fact]
    public void Победителем_становится_выбросивший_все_шашки()
    {
        var board = Board.CreateEmpty().WithPoint(Pos.P(1), Pos.White, 1).WithHome(Pos.White, 14);
        var state = new GameState(Pos.Rules(), board, Pos.White);
        state.Roll(Dice.Of(1, 1));
        state.ApplyMove(Move.BearOff(Pos.P(1), 1));
        Assert.Equal<PlayerColor?>(PlayerColor.White, state.Winner);
    }

    [Fact]
    public void При_броске_1_и_2_единственной_шашкой_в_доме_обязателен_больший_кубик()
    {
        var board = Board.CreateEmpty().WithPoint(Pos.P(1), Pos.White, 1).WithHome(Pos.White, 14);
        var moves = Pos.Rules().MoveGenerator.GenerateLegalMoves(board, Pos.White, Dice.Of(1, 2).Values());
        Assert.Equal(Move.BearOff(Pos.P(1), 2), Assert.Single(moves));
    }

    [Fact]
    public void Правила_считают_победителем_того_у_кого_все_пятнадцать_в_доме()
    {
        var board = Board.CreateEmpty().WithHome(Pos.Black, 15);
        Assert.True(Pos.Rules().HasWon(board, Pos.Black));
    }
}
