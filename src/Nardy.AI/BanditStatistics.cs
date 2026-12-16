namespace Nardy.AI;

/// <summary>Выбор рукава по UCB1 и итоговый выбор по числу посещений — общая часть MCTS-селекторов.</summary>
internal static class BanditStatistics
{
    /// <summary>Константа исследования UCB1: корень из двух.</summary>
    private const float ExplorationConstant = 1.41421356f;

    /// <summary>Рукав с наибольшей верхней доверительной границей.</summary>
    /// <param name="visits">Число посещений каждого рукава (все больше нуля).</param>
    /// <param name="totals">Сумма значений каждого рукава.</param>
    /// <param name="done">Число уже выполненных симуляций.</param>
    internal static int ChooseArm(int[] visits, float[] totals, int done)
    {
        var best = 0;
        var bestValue = float.NegativeInfinity;
        var logTotal = MathF.Log(done);
        for (var arm = 0; arm < visits.Length; arm++)
        {
            var value = (totals[arm] / visits[arm]) + (ExplorationConstant * MathF.Sqrt(logTotal / visits[arm]));
            if (value > bestValue)
            {
                bestValue = value;
                best = arm;
            }
        }

        return best;
    }

    /// <summary>Самый посещаемый рукав; при равенстве — с большей суммой значений.</summary>
    internal static int MostVisited(int[] visits, float[] totals)
    {
        var best = 0;
        for (var arm = 1; arm < visits.Length; arm++)
        {
            var moreVisits = visits[arm] > visits[best];
            var sameButBetter = visits[arm] == visits[best] && totals[arm] > totals[best];
            if (moreVisits || sameButBetter)
            {
                best = arm;
            }
        }

        return best;
    }
}
