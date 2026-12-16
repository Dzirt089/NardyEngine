namespace Nardy.Bench;

/// <summary>
/// Расчёт ожидаемого счёта и рейтинга Elo с поправкой на длину матча в нардах (таблица OpenGammon).
/// Классическая формула используется для произвольных длин; для 1, 3, 7 и 11 очков — таблица с линейной интерполяцией.
/// </summary>
public static class EloCalculator
{
    /// <summary>Начальный рейтинг уровня.</summary>
    public const double InitialRating = 1500;

    /// <summary>K-фактор обновления рейтинга.</summary>
    public const int KFactor = 32;

    private static readonly int[] MatchLengths = [1, 3, 7, 11];

    private static readonly int[] Diffs = [0, 100, 200, 300, 500, 750, 1000];

    // Проценты из таблицы OpenGammon: строки — разница рейтингов, столбцы — 1, 3, 7, 11 очков.
    private static readonly double[] Table =
    [
        50, 50, 50, 50,
        51, 52, 54, 55,
        52, 55, 57, 59,
        53, 57, 61, 64,
        55, 61, 68, 72,
        58, 67, 76, 80,
        60, 71, 82, 87,
    ];

    /// <summary>Классическая ожидаемая доля побед A по разнице рейтингов.</summary>
    public static double ClassicalExpected(double ratingA, double ratingB) =>
        1.0 / (1.0 + Math.Pow(10, (ratingB - ratingA) / 400.0));

    /// <summary>Ожидаемая доля побед игрока с заданной разницей рейтингов (ratingA − ratingB) и длиной матча.</summary>
    public static double ExpectedFromDiff(double ratingDiff, int matchLength)
    {
        var column = Array.IndexOf(MatchLengths, matchLength);
        if (column < 0)
        {
            return ClassicalExpected(ratingDiff, 0);
        }

        var sign = ratingDiff < 0 ? -1 : 1;
        var probability = InterpolateForward(Math.Abs(ratingDiff), column) / 100.0;
        return sign > 0 ? probability : 1.0 - probability;
    }

    /// <summary>Ожидаемая доля побед A по рейтингам и длине матча.</summary>
    public static double Expected(double ratingA, double ratingB, int matchLength = 1) =>
        ExpectedFromDiff(ratingA - ratingB, matchLength);

    /// <summary>Обновляет рейтинг: R' = R + K·(S − E).</summary>
    public static double UpdateRating(double rating, double expected, double actual, double k = KFactor) =>
        rating + k * (actual - expected);

    /// <summary>Обратная задача: разница рейтингов по доле побед (для 1/3/7/11 — по таблице).</summary>
    public static double EstimateDiffFromWinRate(double winRate, int matchLength)
    {
        if (double.IsNaN(winRate) || winRate <= 0 || winRate >= 1)
        {
            return double.NaN;
        }

        var column = Array.IndexOf(MatchLengths, matchLength);
        if (column < 0)
        {
            return 400.0 * Math.Log10(winRate / (1.0 - winRate));
        }

        var above = winRate >= 0.5;
        var percent = (above ? winRate : 1.0 - winRate) * 100.0;
        var diff = InterpolateInverse(percent, column);
        return above ? diff : -diff;
    }

    /// <summary>Классическая разница рейтингов по доле побед.</summary>
    public static double ClassicalDiffFromWinRate(double winRate)
    {
        if (double.IsNaN(winRate) || winRate <= 0 || winRate >= 1)
        {
            return double.NaN;
        }

        return 400.0 * Math.Log10(winRate / (1.0 - winRate));
    }

    /// <summary>Проверка таблицы и формулы (используется командой elo-check).</summary>
    public static bool SelfCheck(out string report)
    {
        var errors = new List<string>();
        void Check(string name, double actual, double expected, double tolerance)
        {
            if (Math.Abs(actual - expected) > tolerance)
            {
                errors.Add($"{name}: получено {actual:F4}, ожидалось {expected:F4}");
            }
        }

        Check("100/1pt", ExpectedFromDiff(100, 1), 0.51, 1e-9);
        Check("500/7pt", ExpectedFromDiff(500, 7), 0.68, 1e-9);
        Check("1000/11pt", ExpectedFromDiff(1000, 11), 0.87, 1e-9);
        Check("0/3pt", ExpectedFromDiff(0, 3), 0.50, 1e-9);
        Check("-500/1pt", ExpectedFromDiff(-500, 1), 0.45, 1e-9);
        Check("classic 0", ClassicalExpected(1500, 1500), 0.5, 1e-12);
        Check("classic 400", ClassicalExpected(1900, 1500), 10.0 / 11.0, 1e-9);
        Check("update", UpdateRating(1500, 0.5, 1), 1516, 1e-9);
        Check("inverse 750/1pt", EstimateDiffFromWinRate(0.58, 1), 750, 1e-6);
        Check("inverse classic", ClassicalDiffFromWinRate(ClassicalExpected(1900, 1500)), 400, 1e-6);
        report = errors.Count == 0 ? "ELO SELF-CHECK: OK" : "ELO SELF-CHECK: FAIL\n" + string.Join('\n', errors);
        return errors.Count == 0;
    }

    private static double InterpolateForward(double diff, int column)
    {
        var count = Diffs.Length;
        if (diff <= Diffs[count - 1])
        {
            for (var i = 1; i < count; i++)
            {
                if (diff <= Diffs[i])
                {
                    var t = (diff - Diffs[i - 1]) / (Diffs[i] - Diffs[i - 1]);
                    var low = Table[((i - 1) * 4) + column];
                    var high = Table[(i * 4) + column];
                    return low + (t * (high - low));
                }
            }
        }

        var slope = (Table[((count - 1) * 4) + column] - Table[((count - 2) * 4) + column]) / (Diffs[count - 1] - Diffs[count - 2]);
        return Table[((count - 1) * 4) + column] + (slope * (diff - Diffs[count - 1]));
    }

    private static double InterpolateInverse(double percent, int column)
    {
        var count = Diffs.Length;
        if (percent <= Table[column])
        {
            return 0;
        }

        for (var i = 1; i < count; i++)
        {
            if (percent <= Table[(i * 4) + column])
            {
                var t = (percent - Table[((i - 1) * 4) + column]) / (Table[(i * 4) + column] - Table[((i - 1) * 4) + column]);
                return Diffs[i - 1] + (t * (Diffs[i] - Diffs[i - 1]));
            }
        }

        var slope = (Table[((count - 1) * 4) + column] - Table[((count - 2) * 4) + column]) / (Diffs[count - 1] - Diffs[count - 2]);
        return Diffs[count - 1] + ((percent - Table[((count - 1) * 4) + column]) / slope);
    }
}
