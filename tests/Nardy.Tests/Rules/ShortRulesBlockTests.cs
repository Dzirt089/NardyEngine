namespace Nardy.Tests;

/// <summary>Позиция 2 из NARDY_RULES.md: блокировка пункта с двумя шашками.</summary>
public sealed class ShortRulesBlockTests
{
    private static Board WhiteOn13() => Board.CreateEmpty().WithPoint(Pos.P(13), Pos.White, 1);

    [Fact]
    public void Ход_в_пункт_с_двумя_шашками_противника_в_коротких_нардах_запрещён()
    {
        var board = WhiteOn13().WithPoint(Pos.P(10), Pos.Black, 2);
        Assert.Empty(Pos.Rules().GetStepMoves(board, Pos.White, 3));
    }

    [Fact]
    public void Ход_в_пункт_с_пятью_шашками_противника_запрещён()
    {
        var board = WhiteOn13().WithPoint(Pos.P(10), Pos.Black, 5);
        Assert.Empty(Pos.Rules().GetStepMoves(board, Pos.White, 3));
    }

    [Fact]
    public void Проход_через_закрытый_пункт_запрещён()
    {
        var board = WhiteOn13().WithPoint(Pos.P(11), Pos.Black, 2);
        Assert.Empty(Pos.Rules().GetStepMoves(board, Pos.White, 3));
    }

    [Fact]
    public void По_умолчанию_закрытый_пункт_непроходим()
    {
        Assert.True(Pos.Rules().ClosedPointBlocksPassage);
    }

    [Fact]
    public void При_международном_проходе_через_закрытый_пункт_можно_перепрыгнуть()
    {
        var board = WhiteOn13().WithPoint(Pos.P(11), Pos.Black, 2);
        var rules = new ShortRules(closedPointBlocksPassage: false);
        Assert.Contains(Move.Play(Pos.P(13), Pos.P(10), 3), rules.GetStepMoves(board, Pos.White, 3));
    }

    [Fact]
    public void При_международном_проходе_остановка_на_закрытом_пункте_всё_равно_запрещена()
    {
        var board = WhiteOn13().WithPoint(Pos.P(10), Pos.Black, 2);
        var rules = new ShortRules(closedPointBlocksPassage: false);
        Assert.Empty(rules.GetStepMoves(board, Pos.White, 3));
    }

    [Fact]
    public void Проход_через_пункт_с_одной_шашкой_противника_разрешён()
    {
        var board = WhiteOn13().WithPoint(Pos.P(11), Pos.Black, 1);
        Assert.Contains(Move.Play(Pos.P(13), Pos.P(10), 3), Pos.Rules().GetStepMoves(board, Pos.White, 3));
    }

    [Fact]
    public void Закрытый_пункт_за_пунктом_назначения_ход_не_блокирует()
    {
        var board = WhiteOn13().WithPoint(Pos.P(9), Pos.Black, 2);
        Assert.Contains(Move.Play(Pos.P(13), Pos.P(10), 3), Pos.Rules().GetStepMoves(board, Pos.White, 3));
    }

    [Fact]
    public void Отказ_при_закрытом_пункте_назначения_объясняет_причину()
    {
        var board = WhiteOn13().WithPoint(Pos.P(10), Pos.Black, 2);
        var result = Pos.Rules().ValidateStep(board, Pos.White, Move.Play(Pos.P(13), Pos.P(10), 3));
        Assert.Contains("закрыт", result.Error);
    }

    [Fact]
    public void Отказ_при_закрытом_пути_объясняет_причину()
    {
        var board = WhiteOn13().WithPoint(Pos.P(11), Pos.Black, 2);
        var result = Pos.Rules().ValidateStep(board, Pos.White, Move.Play(Pos.P(13), Pos.P(10), 3));
        Assert.Contains("Путь закрыт", result.Error);
    }

    [Fact]
    public void Допустимый_шаг_проходит_проверку()
    {
        Assert.True(Pos.Rules().ValidateStep(WhiteOn13(), Pos.White, Move.Play(Pos.P(13), Pos.P(10), 3)).IsSuccess);
    }

    [Fact]
    public void Пропуск_не_является_одиночным_шагом()
    {
        Assert.True(Pos.Rules().ValidateStep(WhiteOn13(), Pos.White, Move.Pass()).IsFailure);
    }

    [Fact]
    public void Ход_шашкой_которой_нет_отклоняется()
    {
        var result = Pos.Rules().ValidateStep(WhiteOn13(), Pos.White, Move.Play(Pos.P(20), Pos.P(17), 3));
        Assert.Contains("нет шашки", result.Error);
    }

    [Fact]
    public void Ход_не_на_значение_кубика_отклоняется()
    {
        var result = Pos.Rules().ValidateStep(WhiteOn13(), Pos.White, Move.Play(Pos.P(13), Pos.P(9), 3));
        Assert.Contains("не соответствует", result.Error);
    }

    [Fact]
    public void Чёрные_блокируются_закрытым_пунктом_белых()
    {
        var board = Board.CreateEmpty()
            .WithPoint(Pos.P(10), Pos.Black, 1)
            .WithPoint(Pos.P(13), Pos.White, 2);
        Assert.Empty(Pos.Rules().GetStepMoves(board, Pos.Black, 3));
    }
}
