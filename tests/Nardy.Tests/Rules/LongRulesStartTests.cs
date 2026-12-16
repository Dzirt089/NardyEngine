namespace Nardy.Tests;

public sealed class LongRulesStartTests
{
    private readonly LongRules _rules = new();

    [Fact]
    public void Правила_длинных_нард_имеют_вариант_Long()
    {
        Assert.Same(NardyVariant.Long, _rules.Variant);
    }

    [Fact]
    public void На_старте_у_Белых_пятнадцать_шашек_на_голове_пункт_24()
    {
        Assert.Equal(15, _rules.CreateInitialBoard().GetCheckers(Pos.P(24), Pos.White));
    }

    [Fact]
    public void На_старте_у_Чёрных_пятнадцать_шашек_на_голове_пункт_12()
    {
        Assert.Equal(15, _rules.CreateInitialBoard().GetCheckers(Pos.P(12), Pos.Black));
    }

    [Fact]
    public void На_старте_у_каждого_игрока_ровно_пятнадцать_шашек()
    {
        var board = _rules.CreateInitialBoard();
        Assert.Equal(30, board.TotalCheckers(Pos.White) + board.TotalCheckers(Pos.Black));
    }

    [Fact]
    public void Собственные_номера_Чёрных_переводятся_туда_и_обратно_без_потерь()
    {
        var roundTrip = Enumerable.Range(1, 24)
            .All(own => LongRules.OwnNumber(Pos.Black, LongRules.ToPoint(Pos.Black, own)) == own);
        Assert.True(roundTrip);
    }

    [Fact]
    public void Дом_Чёрных_занимает_пункты_с_13_по_18()
    {
        var home = Enumerable.Range(1, 6).Select(own => LongRules.ToPoint(Pos.Black, own).Number).Order().ToList();
        Assert.Equal(new[] { 13, 14, 15, 16, 17, 18 }, home);
    }

    [Fact]
    public void Дом_Белых_занимает_пункты_с_1_по_6()
    {
        var home = Enumerable.Range(1, 6).Select(own => LongRules.ToPoint(Pos.White, own).Number).Order().ToList();
        Assert.Equal(new[] { 1, 2, 3, 4, 5, 6 }, home);
    }

    [Fact]
    public void Чёрные_ходят_с_головы_по_кругу_в_ту_же_сторону_что_и_Белые()
    {
        var steps = _rules.GetStepMoves(_rules.CreateInitialBoard(), Pos.Black, 5);
        Assert.Contains(Move.Play(Pos.P(12), Pos.P(7), 5), steps);
    }

    [Fact]
    public void Белые_ходят_с_головы_на_пункт_ниже()
    {
        var steps = _rules.GetStepMoves(_rules.CreateInitialBoard(), Pos.White, 5);
        Assert.Contains(Move.Play(Pos.P(24), Pos.P(19), 5), steps);
    }
}
