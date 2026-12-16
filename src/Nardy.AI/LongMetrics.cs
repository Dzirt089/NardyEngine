namespace Nardy.AI;

/// <summary>Признаки позиции длинных нард в собственных номерах игрока (24 — голова, 1..6 — дом).</summary>
internal static class LongMetrics
{
    private const int OwnPointCount = Point.Count;

    /// <summary>Сумма расстояний шашек до края доски; меньше — лучше.</summary>
    public static int PipCount(Board board, PlayerColor player)
    {
        var pips = 0;
        for (var own = 1; own <= OwnPointCount; own++)
        {
            pips += own * board.GetCheckers(LongRules.ToPoint(player, own), player);
        }

        return pips;
    }

    /// <summary>Сколько шашек игрока ещё стоит на голове.</summary>
    public static int HeadCheckers(Board board, PlayerColor player) =>
        board.GetCheckers(LongRules.ToPoint(player, LongRules.HeadOwnNumber), player);

    /// <summary>Сколько шашек игрока заперто: все шесть пунктов перед ними заняты соперником.</summary>
    public static int LockedCheckers(Board board, PlayerColor player)
    {
        var opponent = player.Opponent();
        var locked = 0;
        for (var own = LongRules.HomeSize + 1; own <= OwnPointCount; own++)
        {
            var checkers = board.GetCheckers(LongRules.ToPoint(player, own), player);
            if (checkers == 0)
            {
                continue;
            }

            var blocked = true;
            for (var step = 1; step <= LongRules.BlockLength && blocked; step++)
            {
                blocked = board.GetCheckers(LongRules.ToPoint(player, own - step), opponent) > 0;
            }

            if (blocked)
            {
                locked += checkers;
            }
        }

        return locked;
    }

    /// <summary>Самая длинная цепочка подряд занятых пунктов игрока.</summary>
    public static int LongestWall(Board board, PlayerColor player)
    {
        var best = 0;
        var run = 0;
        for (var own = 1; own <= OwnPointCount; own++)
        {
            run = board.GetCheckers(LongRules.ToPoint(player, own), player) > 0 ? run + 1 : 0;
            best = Math.Max(best, run);
        }

        return best;
    }
}
