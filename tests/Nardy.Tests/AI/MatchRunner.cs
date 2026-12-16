namespace Nardy.Tests;

/// <summary>Итог серии партий с точки зрения «сильного» игрока.</summary>
internal readonly record struct SeriesResult(int StrongWins, int WeakWins, int Unfinished);

/// <summary>Проводит партии между двумя селекторами через <see cref="GameState"/>; детерминировано при фиксированных seed.</summary>
internal static class MatchRunner
{
    /// <summary>Лимит ходов на партию; при взаимной блокировке партия считается неоконченной.</summary>
    public const int MaxTurns = 4000;

    public static PlayerColor? PlayGame(IMoveSelector white, IMoveSelector black, IRules rules, Random diceRandom, PlayerColor first)
    {
        var state = new GameState(rules, first);
        for (var turn = 0; turn < MaxTurns && !state.Status.IsFinished; turn++)
        {
            var roll = state.Roll(diceRandom);
            if (roll.IsFailure)
            {
                throw new InvalidOperationException(roll.Error);
            }

            var selector = ReferenceEquals(state.CurrentPlayer, PlayerColor.White) ? white : black;
            while (state.Dice is not null)
            {
                var move = state.GetLegalMoves().Count == 0
                    ? Move.Pass()
                    : selector.SelectMove(state.Board, state.RemainingDice, state.CurrentPlayer);
                var result = state.ApplyMove(move);
                if (!result.IsSuccess)
                {
                    throw new InvalidOperationException(result.Error);
                }
            }
        }

        return state.Winner;
    }

    /// <summary>Серия партий; сильный играет белыми в чётных партиях и чёрными в нечётных, первым ходит белый.</summary>
    public static SeriesResult PlaySeries(DifficultyLevel strong, DifficultyLevel weak, int games, int seed, IRules rules,
        IPositionEvaluator? strongEvaluator = null)
    {
        int strongWins = 0, weakWins = 0, unfinished = 0;
        for (var game = 0; game < games; game++)
        {
            var strongSelector = AiFactory.Create(strong, strongEvaluator, new Random(seed + game), rules);
            var weakSelector = AiFactory.Create(weak, null, new Random(seed + 1000 + game), rules);
            var strongIsWhite = game % 2 == 0;
            var white = strongIsWhite ? strongSelector : weakSelector;
            var black = strongIsWhite ? weakSelector : strongSelector;

            var winner = PlayGame(white, black, rules, new Random(seed + 2000 + game), PlayerColor.White);
            if (winner is null)
            {
                unfinished++;
            }
            else if (ReferenceEquals(winner, PlayerColor.White) == strongIsWhite)
            {
                strongWins++;
            }
            else
            {
                weakWins++;
            }
        }

        return new SeriesResult(strongWins, weakWins, unfinished);
    }
}
