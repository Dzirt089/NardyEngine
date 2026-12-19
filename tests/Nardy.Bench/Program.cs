using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Nardy.Bench;

/// <summary>Инструмент калибровки ИИ: позиции, ER, Elo, матчи и random-decay. Вне решения и вне продакшн-слоёв.</summary>
public static class Program
{
    /// <summary>Точка входа CLI.</summary>
    public static int Main(string[] args)
    {
        if (args.Length == 0)
        {
            PrintUsage();
            return 2;
        }

        try
        {
            return args[0] switch
            {
                "elo-check" => EloCheck(),
                "generate-positions" => GeneratePositions(args),
                "compute-expected" => ComputeExpected(args),
                "er" => ComputeEr(args),
                "match" => RunMatch(args),
                "decay" => RunDecay(args),
                _ => UnknownCommand(args[0]),
            };
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("ОШИБКА: " + ex.Message);
            return 1;
        }
    }

    private static int UnknownCommand(string command)
    {
        Console.Error.WriteLine($"Неизвестная команда: {command}");
        PrintUsage();
        return 2;
    }

    private static void PrintUsage()
    {
        Console.WriteLine("Nardy.Bench — калибровка ИИ:");
        Console.WriteLine("  elo-check");
        Console.WriteLine("  generate-positions --out <json> [--seed 20261216]");
        Console.WriteLine("  compute-expected --positions <json> --out <json> [--models models]");
        Console.WriteLine("  er --positions <json> --expected <json> --levels 30,25,... --out <csv> [--models models] [--seed 4242]");
        Console.WriteLine("  match --variant short|long --a 30 --b 25 --games 40 --seed 20261216 --out <csv> [--a-decay 0] [--b-decay 0]");
        Console.WriteLine("  decay --variant short|long --levels 30,25,... --reference heuristic0|random|<level> --grid 0,10,... --games 10 --seed 900001 --out <csv>");
    }

    private static int EloCheck()
    {
        var ok = EloCalculator.SelfCheck(out var report);
        Console.WriteLine(report);
        return ok ? 0 : 1;
    }

    private static int GeneratePositions(string[] args)
    {
        var options = ParseOptions(args);
        var seed = OptInt(options, "seed", 20261216);
        var outPath = Required(options, "out");
        var modelsDir = Opt(options, "models", "models");
        using var evaluator = LoadModels(modelsDir);
        var file = PositionGenerator.Generate(seed, evaluator);
        WriteJson(outPath, file);
        Console.WriteLine($"POSITIONS: {file.Positions.Length} -> {outPath}");
        foreach (var group in file.Positions.GroupBy(position => position.Stage))
        {
            Console.WriteLine($"  {group.Key}: {group.Count()}");
        }

        return 0;
    }

    private static int ComputeExpected(string[] args)
    {
        var options = ParseOptions(args);
        var positionsPath = Required(options, "positions");
        var outPath = Required(options, "out");
        var modelsDir = Opt(options, "models", "models");
        var file = ReadJson<PositionFile>(positionsPath);
        using var evaluator = LoadModels(modelsDir);
        var results = new List<ExpectedPosition>(file.Positions.Length);
        foreach (var position in file.Positions)
        {
            var board = BoardCodec.FromState(position.Board);
            var player = BoardCodec.ParsePlayer(position.Player);
            var dice = Dice.Of(position.Dice[0], position.Dice[1]);
            var state = new GameState(BoardCodec.ShortInternational, board, player);
            var roll = state.Roll(dice);
            if (roll.IsFailure)
            {
                throw new InvalidOperationException($"Позиция {position.Id}: {roll.Error}");
            }

            var analysis = TurnEquity.Analyze(state.Board, state.RemainingDice, state.CurrentPlayer, BoardCodec.ShortInternational, evaluator);
            var moves = analysis.FirstMoves
                .Select(item => new MoveEquity(BoardCodec.MoveKey(item.Move), Math.Round(item.Equity, 6)))
                .ToArray();
            results.Add(new ExpectedPosition(
                position.Id,
                BoardCodec.MoveKey(analysis.BestMove),
                Math.Round(analysis.BestEquity, 6),
                moves.Length,
                moves));
            Console.WriteLine($"EXPECTED {position.Id}: best={BoardCodec.MoveKey(analysis.BestMove)} equity={analysis.BestEquity:F6} moves={moves.Length}");
        }

        WriteJson(outPath, new ExpectedFile("wildbg-pair (contact+race)", results.ToArray()));
        Console.WriteLine($"EXPECTED WRITTEN: {results.Count} -> {outPath}");
        return 0;
    }

    private static int ComputeEr(string[] args)
    {
        var options = ParseOptions(args);
        var positionsPath = Required(options, "positions");
        var expectedPath = Required(options, "expected");
        var levelsText = Required(options, "levels");
        var outPath = Required(options, "out");
        var modelsDir = Opt(options, "models", "models");
        var seed = OptInt(options, "seed", 4242);
        var runs = OptInt(options, "runs", 1);
        var positions = ReadJson<PositionFile>(positionsPath);
        var expectedFile = ReadJson<ExpectedFile>(expectedPath);
        var expectedById = expectedFile.Positions.ToDictionary(item => item.Id, StringComparer.Ordinal);
        using var evaluator = LoadModels(modelsDir);
        const string header = "level,levelKey,mechanism,positions,decisions,avgER,totalER,bestMatches,seed,runs";

        foreach (var token in levelsText.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var level = MatchLab.ParseLevel(token);
            double totalEr = 0;
            var decisions = 0;
            var bestMatches = 0;
            for (var run = 0; run < runs; run++)
            {
                for (var index = 0; index < positions.Positions.Length; index++)
                {
                    var position = positions.Positions[index];
                    if (!expectedById.TryGetValue(position.Id, out var expected))
                    {
                        throw new InvalidOperationException($"Нет эталона для позиции {position.Id}.");
                    }

                    var board = BoardCodec.FromState(position.Board);
                    var player = BoardCodec.ParsePlayer(position.Player);
                    var dice = Dice.Of(position.Dice[0], position.Dice[1]);
                    var state = new GameState(BoardCodec.ShortInternational, board, player);
                    var roll = state.Roll(dice);
                    if (roll.IsFailure)
                    {
                        throw new InvalidOperationException($"Позиция {position.Id}: {roll.Error}");
                    }

                    if (state.GetLegalMoves().Count == 0)
                    {
                        continue;
                    }

                    var selector = MatchLab.CreateSelector(level, evaluator, new Random(seed + (run * 1009) + (index * 97)), 0, BoardCodec.ShortInternational);
                    var chosen = selector.SelectMove(state.Board, state.RemainingDice, state.CurrentPlayer);
                    var key = BoardCodec.MoveKey(chosen);
                    var option = expected.LegalMoves.FirstOrDefault(item => item.Move == key)
                        ?? throw new InvalidOperationException($"Позиция {position.Id}: уровень {level.RankLabel} вернул неизвестный ход {key}.");
                    totalEr += Math.Max(0.0, expected.BestEquity - option.Equity) * 1000.0;
                    decisions++;
                    if (key == expected.BestMove)
                    {
                        bestMatches++;
                    }
                }
            }

            var average = decisions == 0 ? 0 : totalEr / decisions;
            Console.WriteLine($"ER {level.RankLabel} ({MatchLab.DescribeMechanism(level)}): decisions={decisions} avgER={average:F3} best={bestMatches}/{decisions}");
            AppendCsv(outPath, header, [
                level.RankLabel,
                token,
                MatchLab.DescribeMechanism(level),
                positions.Positions.Length.ToString(CultureInfo.InvariantCulture),
                decisions.ToString(CultureInfo.InvariantCulture),
                average.ToString("F4", CultureInfo.InvariantCulture),
                totalEr.ToString("F4", CultureInfo.InvariantCulture),
                bestMatches.ToString(CultureInfo.InvariantCulture),
                seed.ToString(CultureInfo.InvariantCulture),
                runs.ToString(CultureInfo.InvariantCulture),
            ]);
        }

        return 0;
    }

    private static int RunMatch(string[] args)
    {
        var options = ParseOptions(args);
        var variant = Opt(options, "variant", "short");
        var levelA = MatchLab.ParseLevel(Required(options, "a"));
        var levelB = MatchLab.ParseLevel(Required(options, "b"));
        var games = OptInt(options, "games", 40);
        var seed = OptInt(options, "seed", 20261216);
        var decayA = OptInt(options, "a-decay", 0);
        var decayB = OptInt(options, "b-decay", 0);
        var rules = CreateRules(variant);
        var needEvaluator = levelA.NeuralNetworkRequired || levelB.NeuralNetworkRequired;
        var evaluator = needEvaluator ? LoadEvaluator(variant, Opt(options, "models", "models")) : null;
        try
        {
            var outcome = MatchLab.PlaySeries(levelA, levelB, games, seed, rules, evaluator, decayA, decayB);
            var decisive = outcome.WinsA + outcome.WinsB;
            var winRate = decisive == 0 ? 0.5 : outcome.WinsA / (double)decisive;
            var eloTable = EloCalculator.EstimateDiffFromWinRate(winRate, 1);
            var eloClassic = EloCalculator.ClassicalDiffFromWinRate(winRate);
            Console.WriteLine(
                $"MATCH {variant} {levelA.RankLabel} (decay {decayA}) vs {levelB.RankLabel} (decay {decayB}): games={games} seed={seed} " +
                $"A={outcome.WinsA} B={outcome.WinsB} unfinished={outcome.Unfinished} rateA={winRate:P2} " +
                $"eloDiffTable1pt={eloTable:F0} eloDiffClassic={eloClassic:F0} ratingA={outcome.RatingAEnd:F1} ratingB={outcome.RatingBEnd:F1}");
            if (options.TryGetValue("out", out var outPath))
            {
                AppendCsv(outPath, "variant,levelA,levelB,games,seed,decayA,decayB,winsA,winsB,unfinished,winRateA,eloDiffTable1pt,eloDiffClassic,ratingAStart,ratingAEnd,ratingBStart,ratingBEnd", [
                    variant,
                    levelA.RankLabel,
                    levelB.RankLabel,
                    games.ToString(CultureInfo.InvariantCulture),
                    seed.ToString(CultureInfo.InvariantCulture),
                    decayA.ToString(CultureInfo.InvariantCulture),
                    decayB.ToString(CultureInfo.InvariantCulture),
                    outcome.WinsA.ToString(CultureInfo.InvariantCulture),
                    outcome.WinsB.ToString(CultureInfo.InvariantCulture),
                    outcome.Unfinished.ToString(CultureInfo.InvariantCulture),
                    winRate.ToString("F4", CultureInfo.InvariantCulture),
                    eloTable.ToString("F1", CultureInfo.InvariantCulture),
                    eloClassic.ToString("F1", CultureInfo.InvariantCulture),
                    outcome.RatingAStart.ToString("F1", CultureInfo.InvariantCulture),
                    outcome.RatingAEnd.ToString("F1", CultureInfo.InvariantCulture),
                    outcome.RatingBStart.ToString("F1", CultureInfo.InvariantCulture),
                    outcome.RatingBEnd.ToString("F1", CultureInfo.InvariantCulture),
                ]);
            }

            return 0;
        }
        finally
        {
            (evaluator as IDisposable)?.Dispose();
        }
    }

    private static int RunDecay(string[] args)
    {
        var options = ParseOptions(args);
        var variant = Opt(options, "variant", "short");
        var levelsText = Opt(options, "levels", "30,25,20,15,10,9,5,1d,5d");
        var reference = Opt(options, "reference", "heuristic0");
        var grid = Opt(options, "grid", "0,10,20,30,40,50,60,70,80,90,100")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(value => int.Parse(value, CultureInfo.InvariantCulture))
            .ToArray();
        var games = OptInt(options, "games", 10);
        var seed = OptInt(options, "seed", 900001);
        var outPath = Required(options, "out");
        var rules = CreateRules(variant);
        var levels = levelsText
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(MatchLab.ParseLevel)
            .ToArray();
        var needEvaluator = levels.Any(level => level.NeuralNetworkRequired);
        var evaluator = needEvaluator ? LoadEvaluator(variant, Opt(options, "models", "models")) : null;
        const string header = "variant,level,decay,reference,games,seed,wins,losses,unfinished,winRate,eloDiffTable1pt,eloDiffClassic,ratingEnd";
        try
        {
            foreach (var level in levels)
            {
                foreach (var decay in grid)
                {
                    var outcome = MatchLab.PlayAgainstReference(level, reference, decay, games, seed, rules, evaluator);
                    var decisive = outcome.WinsA + outcome.WinsB;
                    var winRate = decisive == 0 ? 0.5 : outcome.WinsA / (double)decisive;
                    var eloTable = EloCalculator.EstimateDiffFromWinRate(winRate, 1);
                    var eloClassic = EloCalculator.ClassicalDiffFromWinRate(winRate);
                    Console.WriteLine(
                        $"DECAY {variant} {level.RankLabel} decay={decay} vs {reference}: wins={outcome.WinsA} losses={outcome.WinsB} " +
                        $"unfinished={outcome.Unfinished} rate={winRate:P2} eloDiffTable1pt={eloTable:F0} rating={outcome.RatingAEnd:F1}");
                    Console.Out.Flush();
                    AppendCsv(outPath, header, [
                        variant,
                        level.RankLabel,
                        decay.ToString(CultureInfo.InvariantCulture),
                        reference,
                        games.ToString(CultureInfo.InvariantCulture),
                        seed.ToString(CultureInfo.InvariantCulture),
                        outcome.WinsA.ToString(CultureInfo.InvariantCulture),
                        outcome.WinsB.ToString(CultureInfo.InvariantCulture),
                        outcome.Unfinished.ToString(CultureInfo.InvariantCulture),
                        winRate.ToString("F4", CultureInfo.InvariantCulture),
                        eloTable.ToString("F1", CultureInfo.InvariantCulture),
                        eloClassic.ToString("F1", CultureInfo.InvariantCulture),
                        outcome.RatingAEnd.ToString("F1", CultureInfo.InvariantCulture),
                    ]);
                }
            }

            return 0;
        }
        finally
        {
            (evaluator as IDisposable)?.Dispose();
        }
    }

    private static IRules CreateRules(string variant) =>
        string.Equals(variant, "long", StringComparison.OrdinalIgnoreCase)
            ? new LongRules()
            : BoardCodec.ShortInternational;

    private static IPositionEvaluator LoadEvaluator(string variant, string modelsDir) =>
        string.Equals(variant, "long", StringComparison.OrdinalIgnoreCase)
            ? LoadLongModel(modelsDir)
            : LoadModels(modelsDir);

    private static WildbgOnnxEvaluator LoadModels(string modelsDir)
    {
        var evaluator = new WildbgOnnxEvaluator();
        var result = evaluator.LoadFromDirectory(modelsDir);
        if (result.IsFailure)
        {
            evaluator.Dispose();
            throw new InvalidOperationException($"Не удалось загрузить модели из «{modelsDir}»: {result.Error}");
        }

        return evaluator;
    }

    private static OnnxEvaluator LoadLongModel(string modelsDir)
    {
        var evaluator = new OnnxEvaluator(NardyVariant.Long);
        var path = Path.Combine(modelsDir, ModelProfile.Long.FileName);
        var result = evaluator.LoadModel(path);
        if (result.IsFailure)
        {
            evaluator.Dispose();
            throw new InvalidOperationException($"Не удалось загрузить модель длинных нард из «{path}»: {result.Error}");
        }

        return evaluator;
    }

    private static Dictionary<string, string> ParseOptions(string[] args)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        for (var i = 1; i < args.Length; i++)
        {
            var key = args[i];
            if (!key.StartsWith("--", StringComparison.Ordinal))
            {
                throw new ArgumentException($"Неожиданный аргумент: {key}.");
            }

            if (i + 1 >= args.Length)
            {
                throw new ArgumentException($"Нет значения для {key}.");
            }

            result[key[2..]] = args[++i];
        }

        return result;
    }

    private static string Required(Dictionary<string, string> options, string key) =>
        options.TryGetValue(key, out var value) ? value : throw new ArgumentException($"Не задан параметр --{key}.");

    private static string Opt(Dictionary<string, string> options, string key, string fallback) =>
        options.TryGetValue(key, out var value) ? value : fallback;

    private static int OptInt(Dictionary<string, string> options, string key, int fallback) =>
        int.Parse(Opt(options, key, fallback.ToString(CultureInfo.InvariantCulture)), CultureInfo.InvariantCulture);

    private static void WriteJson<T>(string path, T value)
    {
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        File.WriteAllText(path, JsonSerializer.Serialize(value, BoardCodec.JsonOptions), new UTF8Encoding(false));
    }

    private static T ReadJson<T>(string path) =>
        JsonSerializer.Deserialize<T>(File.ReadAllText(path, Encoding.UTF8), BoardCodec.JsonOptions)
        ?? throw new InvalidOperationException($"Пустой JSON: {path}.");

    private static void AppendCsv(string path, string header, IEnumerable<string> cells)
    {
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var exists = File.Exists(path);
        using var writer = new StreamWriter(path, append: true, new UTF8Encoding(false));
        if (!exists)
        {
            writer.WriteLine(header);
        }

        writer.WriteLine(string.Join(",", cells.Select(EscapeCsv)));
    }

    private static string EscapeCsv(string value) =>
        value.Contains(',') || value.Contains('"') ? "\"" + value.Replace("\"", "\"\"") + "\"" : value;
}
