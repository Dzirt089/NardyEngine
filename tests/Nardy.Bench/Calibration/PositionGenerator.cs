using System.Globalization;

namespace Nardy.Bench;

/// <summary>
/// Детерминированный генератор фиксированного набора позиций коротких нард из партий эвристических уровней.
/// Отбирает позиции разных стадий (начало, контакт, гонка, бар, дом) с не менее чем двумя легальными ходами.
/// </summary>
public static class PositionGenerator
{
    private static readonly Dictionary<string, int> Targets = new()
    {
        ["opening"] = 4,
        ["contact"] = 8,
        ["race"] = 6,
        ["bar"] = 5,
        ["home"] = 5,
    };

    /// <summary>Создаёт набор из 28 позиций (4 начала, 8 контакта, 6 гонки, 5 бара, 5 дома); с оценщиком отбирает информативные.</summary>
    public static PositionFile Generate(int seed, IPositionEvaluator? evaluator = null)
    {
        var rules = BoardCodec.ShortInternational;
        var buckets = Targets.Keys.ToDictionary(stage => stage, _ => new List<Position>());
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var wanted = Targets.Values.Sum();
        var maxCandidates = wanted * 10;

        for (var game = 0; game < 300 && buckets.Values.Sum(list => list.Count) < maxCandidates; game++)
        {
            var white = AiFactory.Create(DifficultyLevel.Beginner, null, new Random(seed + (game * 17)), rules);
            var black = AiFactory.Create(DifficultyLevel.Learner, null, new Random(seed + 1000 + (game * 17)), rules);
            var diceRandom = new Random(seed + 2000 + (game * 17));
            var state = new GameState(rules, PlayerColor.White);
            for (var turn = 0; turn < 4000 && !state.Status.IsFinished && buckets.Values.Sum(list => list.Count) < maxCandidates; turn++)
            {
                var roll = state.Roll(diceRandom);
                if (roll.IsFailure)
                {
                    break;
                }

                var legal = state.GetLegalMoves();
                if (legal.Count >= 2)
                {
                    var stage = Classify(state.Board, turn);
                    if (buckets.TryGetValue(stage, out var bucket) && bucket.Count < Targets[stage] * 10)
                    {
                        var board = BoardCodec.ToState(state.Board);
                        var dice = new[] { state.Dice!.Value.First, state.Dice!.Value.Second };
                        var key = $"{stage}|{PlayerKey(board, dice, state.CurrentPlayer)}";
                        if (seen.Add(key))
                        {
                            bucket.Add(new Position($"{stage}-{bucket.Count + 1:00}", stage, state.CurrentPlayer.Name, dice, board));
                        }
                    }
                }

                while (state.Dice is not null)
                {
                    var selector = ReferenceEquals(state.CurrentPlayer, PlayerColor.White) ? white : black;
                    var move = state.GetLegalMoves().Count == 0
                        ? Move.Pass()
                        : selector.SelectMove(state.Board, state.RemainingDice, state.CurrentPlayer);
                    var applied = state.ApplyMove(move);
                    if (!applied.IsSuccess)
                    {
                        throw new InvalidOperationException(applied.Error);
                    }
                }
            }
        }

        var selected = new List<Position>();
        foreach (var (stage, target) in Targets)
        {
            var bucket = buckets[stage];
            if (bucket.Count == 0)
            {
                continue;
            }

            var accepted = bucket.Where(position => IsInformative(position, evaluator)).ToList();
            if (stage == "race" && accepted.Count < target)
            {
                accepted.AddRange(GenerateSyntheticRace(seed, target - accepted.Count, evaluator));
            }

            if (accepted.Count < target)
            {
                accepted = bucket;
            }

            var indices = PickIndices(accepted.Count, target);
            var number = 1;
            foreach (var index in indices)
            {
                var position = accepted[index];
                selected.Add(position with { Id = $"{stage}-{number.ToString("00", CultureInfo.InvariantCulture)}", Stage = stage });
                number++;
            }
        }

        return new PositionFile("short-international", selected.ToArray());
    }

    private static List<Position> GenerateSyntheticRace(int seed, int count, IPositionEvaluator? evaluator)
    {
        var produced = new List<Position>();
        var random = new Random(seed ^ 0x5A5A);
        var attempts = 0;
        while (produced.Count < count && attempts < 50000)
        {
            attempts++;
            var board = Board.CreateEmpty();
            for (var i = 0; i < Board.CheckersPerPlayer; i++)
            {
                var whitePoint = random.Next(1, 13);
                board = board.WithPoint(Point.FromNumber(whitePoint), PlayerColor.White, board.GetCheckers(Point.FromNumber(whitePoint), PlayerColor.White) + 1);
                var blackPoint = random.Next(13, 25);
                board = board.WithPoint(Point.FromNumber(blackPoint), PlayerColor.Black, board.GetCheckers(Point.FromNumber(blackPoint), PlayerColor.Black) + 1);
            }

            if (!WildbgPositionEncoder.IsRace(board, PlayerColor.White) || !WildbgPositionEncoder.IsRace(board, PlayerColor.Black))
            {
                continue;
            }

            var player = random.Next(2) == 0 ? PlayerColor.White : PlayerColor.Black;
            var candidate = new Position(
                "race-x",
                "race",
                player.Name,
                [random.Next(Dice.MinValue, Dice.MaxValue + 1), random.Next(Dice.MinValue, Dice.MaxValue + 1)],
                BoardCodec.ToState(board));
            if (IsInformative(candidate, evaluator))
            {
                produced.Add(candidate);
            }
        }

        return produced;
    }

    private static bool IsInformative(Position position, IPositionEvaluator? evaluator)
    {
        if (evaluator is null)
        {
            return true;
        }

        var board = BoardCodec.FromState(position.Board);
        var player = BoardCodec.ParsePlayer(position.Player);
        var dice = Dice.Of(position.Dice[0], position.Dice[1]);
        var state = new GameState(BoardCodec.ShortInternational, board, player);
        if (state.Roll(dice).IsFailure)
        {
            return false;
        }

        var legal = state.GetLegalMoves();
        if (legal.Count < 2)
        {
            return false;
        }

        var min = float.PositiveInfinity;
        var max = float.NegativeInfinity;
        foreach (var move in legal)
        {
            var after = state.Board.ApplyMove(move, player);
            var equity = BoardCodec.ShortInternational.HasWon(after, player) ? 1f : evaluator.Evaluate(after, player);
            if (equity < min)
            {
                min = equity;
            }

            if (equity > max)
            {
                max = equity;
            }
        }

        return max - min >= 0.02f && min > 0.03f && max < 0.97f;
    }

    private static List<int> PickIndices(int count, int target)
    {
        var result = new List<int>();
        if (count <= target)
        {
            for (var i = 0; i < count; i++)
            {
                result.Add(i);
            }

            return result;
        }

        for (var i = 0; i < target; i++)
        {
            var index = (int)Math.Round(i * (count - 1) / (double)(target - 1));
            if (!result.Contains(index))
            {
                result.Add(index);
            }
        }

        return result;
    }

    private static string Classify(Board board, int turn)
    {
        var bar = board.BarCount(PlayerColor.White) + board.BarCount(PlayerColor.Black);
        if (bar > 0)
        {
            return "bar";
        }

        if (turn < 8)
        {
            return "opening";
        }

        var race = WildbgPositionEncoder.IsRace(board, PlayerColor.White) && WildbgPositionEncoder.IsRace(board, PlayerColor.Black);
        if (race)
        {
            return "race";
        }

        if (AllInHome(board, PlayerColor.White) || AllInHome(board, PlayerColor.Black)
            || board.HomeCount(PlayerColor.White) > 0 || board.HomeCount(PlayerColor.Black) > 0)
        {
            return "home";
        }

        return "contact";
    }

    private static bool AllInHome(Board board, PlayerColor color)
    {
        var first = ReferenceEquals(color, PlayerColor.White) ? 1 : 19;
        var last = first + 5;
        var inHome = 0;
        for (var number = first; number <= last; number++)
        {
            inHome += board.GetCheckers(Point.FromNumber(number), color);
        }

        var remaining = Board.CheckersPerPlayer - board.BarCount(color) - board.HomeCount(color);
        return inHome > 0 && inHome == remaining;
    }

    private static string PlayerKey(BoardState board, int[] dice, PlayerColor player) =>
        $"{player.Name}|{dice[0]}-{dice[1]}|{string.Join(',', board.Points)}|{board.Bar.White},{board.Bar.Black}|{board.Home.White},{board.Home.Black}";
}
