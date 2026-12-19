using Nardy.AI;
using Nardy.AI.Onnx;
using Nardy.Core;

namespace Nardy.Tools.LongDataGen;

/// <summary>
/// Генератор датасета для обучения модели длинных нард: партии эвристических селекторов, позиции начала хода
/// кодируются <see cref="LongPositionEncoder"/> (198 входов), метка — победа ходящего в партии.
/// </summary>
internal static class Program
{
    private const int MaxTurnsPerGame = 4000;
    private const int MaxStepsPerTurn = 20;

    private static int Main(string[] args)
    {
        if (args.Length < 1)
        {
            Console.Error.WriteLine("Использование: LongDataGen <каталог-датасета> [игр=1200] [seed=20261219]");
            return 1;
        }

        var directory = args[0];
        var games = args.Length > 1 ? int.Parse(args[1]) : 1200;
        var seed = args.Length > 2 ? int.Parse(args[2]) : 20261219;
        Directory.CreateDirectory(directory);
        var rules = new LongRules();
        using var features = new BinaryWriter(File.Create(Path.Combine(directory, "features.bin")));
        using var labels = new BinaryWriter(File.Create(Path.Combine(directory, "labels.bin")));
        long rows = 0;
        var finished = 0;
        for (var game = 0; game < games; game++)
        {
            var random = new Random(seed + (game * 7919));
            var state = new GameState(rules, PlayerColor.White);
            var white = AiFactory.Create(NardyVariant.Long, DifficultyLevel.Beginner, null, new Random(seed + (game * 104729)));
            var black = AiFactory.Create(NardyVariant.Long, DifficultyLevel.Beginner, null, new Random(seed + (game * 15485863)));
            var samples = new List<(float[] Features, PlayerColor Mover)>();
            var turns = 0;
            while (!state.Status.IsFinished && turns < MaxTurnsPerGame)
            {
                turns++;
                var mover = state.CurrentPlayer;
                samples.Add((LongPositionEncoder.Encode(state.Board, mover), mover));
                state.Roll(Dice.Roll(random));
                var selector = mover == PlayerColor.White ? white : black;
                var guard = 0;
                while (!state.Status.IsFinished && state.CurrentPlayer == mover && guard++ < MaxStepsPerTurn)
                {
                    var legal = state.GetLegalMoves();
                    var move = legal.Count == 0 ? Move.Pass() : selector.SelectMove(state.Board, state.RemainingDice, mover);
                    if (!state.ApplyMove(move).IsSuccess)
                    {
                        break;
                    }
                }
            }

            if (!state.Status.IsFinished || state.Winner is null)
            {
                continue;
            }

            finished++;
            foreach (var sample in samples)
            {
                foreach (var value in sample.Features)
                {
                    features.Write(value);
                }

                labels.Write((byte)(sample.Mover == state.Winner ? 1 : 0));
                rows++;
            }
        }

        File.WriteAllText(Path.Combine(directory, "info.txt"), $"games={games} finished={finished} rows={rows}");
        Console.WriteLine($"games={games} finished={finished} rows={rows}");
        return rows > 0 ? 0 : 1;
    }
}
