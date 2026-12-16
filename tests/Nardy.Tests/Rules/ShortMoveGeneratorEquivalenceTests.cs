namespace Nardy.Tests;

/// <summary>
/// Быстрый <c>GenerateLegalMoves</c> (с запоминанием позиций) обязан давать те же первые ходы, что и полный перебор
/// <c>GenerateSequences</c>, на позициях реальной партии.
/// </summary>
public sealed class ShortMoveGeneratorEquivalenceTests
{
    private const int Seed = 99;
    private const int MaxTurns = 300;

    private static int CountMismatches(IRules rules)
    {
        var random = new Random(Seed);
        var state = new GameState(rules, Pos.White);
        var mismatches = 0;
        for (var turn = 0; turn < MaxTurns && !state.Status.IsFinished; turn++)
        {
            var dice = Dice.Roll(random);
            state.Roll(dice);
            var player = state.CurrentPlayer;
            var board = state.Board;

            var fast = rules.MoveGenerator.GenerateLegalMoves(board, player, dice.Values()).ToHashSet();
            var full = rules.MoveGenerator.GenerateSequences(board, player, dice).Select(sequence => sequence[0]).ToHashSet();
            if (!fast.SetEquals(full))
            {
                mismatches++;
            }

            while (state.Dice is not null)
            {
                var moves = state.GetLegalMoves();
                state.ApplyMove(moves.Count == 0 ? Move.Pass() : moves[random.Next(moves.Count)]);
            }
        }

        return mismatches;
    }

    [Fact]
    public void Быстрый_генератор_совпадает_с_полным_перебором_на_партии_с_международным_проходом()
    {
        Assert.Equal(0, CountMismatches(new ShortRules(closedPointBlocksPassage: false)));
    }

    [Fact]
    public void Быстрый_генератор_совпадает_с_полным_перебором_на_партии_со_строгим_проходом()
    {
        Assert.Equal(0, CountMismatches(new ShortRules()));
    }
}
