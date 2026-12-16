namespace Nardy.Tests;

public sealed class BoardTests
{
    private static Board OneWhiteOn13() => Board.CreateEmpty().WithPoint(Pos.P(13), Pos.White, 1);

    [Fact]
    public void Пустая_доска_не_содержит_белых_шашек()
    {
        Assert.Equal(0, Board.CreateEmpty().TotalCheckers(Pos.White));
    }

    [Fact]
    public void Пустой_пункт_не_имеет_владельца()
    {
        Assert.Null(Board.CreateEmpty().GetOwner(Pos.P(5)));
    }

    [Fact]
    public void Шашка_на_пункте_определяет_владельца()
    {
        Assert.Equal<PlayerColor?>(PlayerColor.White, OneWhiteOn13().GetOwner(Pos.P(13)));
    }

    [Fact]
    public void ApplyMove_возвращает_новую_доску()
    {
        var board = OneWhiteOn13();
        Assert.NotSame(board, board.ApplyMove(Move.Play(Pos.P(13), Pos.P(10), 3), Pos.White));
    }

    [Fact]
    public void ApplyMove_не_меняет_исходную_доску()
    {
        var board = OneWhiteOn13();
        board.ApplyMove(Move.Play(Pos.P(13), Pos.P(10), 3), Pos.White);
        Assert.Equal(1, board.GetCheckers(Pos.P(13), Pos.White));
    }

    [Fact]
    public void ApplyMove_переносит_шашку_на_пункт_назначения()
    {
        var moved = OneWhiteOn13().ApplyMove(Move.Play(Pos.P(13), Pos.P(10), 3), Pos.White);
        Assert.Equal(1, moved.GetCheckers(Pos.P(10), Pos.White));
    }

    [Fact]
    public void Клон_равен_исходной_доске()
    {
        var board = OneWhiteOn13();
        Assert.Equal(board, board.Clone());
    }

    [Fact]
    public void Клон_это_другой_объект()
    {
        var board = OneWhiteOn13();
        Assert.NotSame(board, board.Clone());
    }

    [Fact]
    public void MakeMove_на_клоне_не_меняет_оригинал()
    {
        var board = OneWhiteOn13();
        board.Clone().MakeMove(Move.Play(Pos.P(13), Pos.P(10), 3), Pos.White);
        Assert.Equal(1, board.GetCheckers(Pos.P(13), Pos.White));
    }

    [Fact]
    public void MakeMove_меняет_клон_на_месте()
    {
        var clone = OneWhiteOn13().Clone();
        clone.MakeMove(Move.Play(Pos.P(13), Pos.P(10), 3), Pos.White);
        Assert.Equal(0, clone.GetCheckers(Pos.P(13), Pos.White));
    }

    [Fact]
    public void Равные_доски_имеют_равные_хеш_коды()
    {
        Assert.Equal(OneWhiteOn13().GetHashCode(), OneWhiteOn13().GetHashCode());
    }

    [Fact]
    public void Разные_доски_не_равны()
    {
        Assert.NotEqual(OneWhiteOn13(), Board.CreateEmpty());
    }

    [Fact]
    public void Взятие_одиночной_шашки_отправляет_её_на_бар()
    {
        var board = OneWhiteOn13().WithPoint(Pos.P(10), Pos.Black, 1);
        Assert.Equal(1, board.ApplyMove(Move.Play(Pos.P(13), Pos.P(10), 3), Pos.White).BarCount(Pos.Black));
    }

    [Fact]
    public void Ход_в_закрытый_пункт_нарушает_инвариант_доски()
    {
        var board = OneWhiteOn13().WithPoint(Pos.P(10), Pos.Black, 2);
        Assert.Throws<DomainException>(() => board.ApplyMove(Move.Play(Pos.P(13), Pos.P(10), 3), Pos.White));
    }

    [Fact]
    public void Ход_не_заданный_нарушает_инвариант_доски()
    {
        Assert.Throws<DomainException>(() => OneWhiteOn13().ApplyMove(Move.None, Pos.White));
    }

    [Fact]
    public void Пропуск_не_меняет_доску()
    {
        var board = OneWhiteOn13();
        Assert.Equal(board, board.ApplyMove(Move.Pass(), Pos.White));
    }

    [Fact]
    public void Ввод_с_бара_уменьшает_бар()
    {
        var board = Board.CreateEmpty().WithBar(Pos.White, 1);
        Assert.Equal(0, board.ApplyMove(Move.BarEntry(Pos.P(22), 3), Pos.White).BarCount(Pos.White));
    }

    [Fact]
    public void Выбрасывание_увеличивает_дом()
    {
        var board = Board.CreateEmpty().WithPoint(Pos.P(3), Pos.White, 1);
        Assert.Equal(1, board.ApplyMove(Move.BearOff(Pos.P(3), 3), Pos.White).HomeCount(Pos.White));
    }

    [Fact]
    public void IsLegal_без_шашки_на_пункте_возвращает_отказ()
    {
        Assert.True(Board.CreateEmpty().IsLegal(Move.Play(Pos.P(13), Pos.P(10), 3), Pos.White).IsFailure);
    }

    [Fact]
    public void IsLegal_без_шашек_на_баре_возвращает_отказ()
    {
        Assert.True(Board.CreateEmpty().IsLegal(Move.BarEntry(Pos.P(22), 3), Pos.White).IsFailure);
    }

    [Fact]
    public void IsLegal_в_закрытый_пункт_возвращает_отказ_на_русском()
    {
        var board = OneWhiteOn13().WithPoint(Pos.P(10), Pos.Black, 2);
        Assert.Contains("закрыт", board.IsLegal(Move.Play(Pos.P(13), Pos.P(10), 3), Pos.White).Error);
    }

    [Fact]
    public void IsLegal_для_допустимого_хода_возвращает_успех()
    {
        Assert.True(OneWhiteOn13().IsLegal(Move.Play(Pos.P(13), Pos.P(10), 3), Pos.White).IsSuccess);
    }

    [Fact]
    public void Больше_пятнадцати_шашек_цвета_нарушает_инвариант()
    {
        Assert.Throws<DomainException>(() => Board.CreateEmpty().WithPoint(Pos.P(1), Pos.White, 16));
    }

    [Fact]
    public void Сумма_шашек_по_пунктам_и_бару_выше_пятнадцати_нарушает_инвариант()
    {
        var board = Board.CreateEmpty().WithPoint(Pos.P(1), Pos.White, 15);
        Assert.Throws<DomainException>(() => board.WithBar(Pos.White, 1));
    }
}
