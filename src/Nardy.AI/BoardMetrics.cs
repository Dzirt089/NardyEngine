namespace Nardy.AI;

/// <summary>
/// Измерения позиции для эвристик. Пункты — абсолютная нумерация 1..24; белые идут к меньшим номерам,
/// чёрные — к большим (docs/superpowers/specs/01-short-core-spec.md).
/// </summary>
internal static class BoardMetrics
{
    /// <summary>Расстояние до выбрасывания шашки на баре.</summary>
    internal const int BarPip = 25;

    /// <summary>Размер дома в пунктах.</summary>
    internal const int HomeSize = 6;

    /// <summary>Наибольшая дистанция прямого удара одним кубиком.</summary>
    private const int MaxShotDistance = 6;

    private const int LastPoint = Point.Count;
    private const int WhiteDirection = -1;
    private const int BlackDirection = 1;

    /// <summary>Номер пункта в системе игрока: 1 — ближайший к выбрасыванию.</summary>
    internal static int OwnNumber(PlayerColor player, Point point) =>
        ReferenceEquals(player, PlayerColor.White) ? point.Number : LastPoint + 1 - point.Number;

    /// <summary>Сумма расстояний всех шашек игрока до выбрасывания.</summary>
    internal static int PipCount(Board board, PlayerColor player)
    {
        var pips = board.BarCount(player) * BarPip;
        for (var number = 1; number <= LastPoint; number++)
        {
            var point = Point.FromNumber(number);
            pips += board.GetCheckers(point, player) * OwnNumber(player, point);
        }

        return pips;
    }

    /// <summary>Число пунктов, где у игрока две и больше шашек.</summary>
    internal static int ClosedPoints(Board board, PlayerColor player)
    {
        var closed = 0;
        for (var number = 1; number <= LastPoint; number++)
        {
            if (board.GetCheckers(Point.FromNumber(number), player) >= 2)
            {
                closed++;
            }
        }

        return closed;
    }

    /// <summary>Число одиночных шашек игрока, по которым противник может попасть прямым ударом.</summary>
    internal static int ExposedBlots(Board board, PlayerColor player)
    {
        var exposed = 0;
        for (var number = 1; number <= LastPoint; number++)
        {
            if (board.GetCheckers(Point.FromNumber(number), player) == 1 && IsExposed(board, player, number))
            {
                exposed++;
            }
        }

        return exposed;
    }

    private static bool IsExposed(Board board, PlayerColor player, int number)
    {
        var opponent = player.Opponent();
        var direction = Direction(opponent);

        // Шашки на баре «стоят» за краем доски, откуда противник начинает путь.
        if (board.BarCount(opponent) > 0)
        {
            var barNumber = direction == WhiteDirection ? BarPip : 0;
            if (IsWithinShot(barNumber, number, direction))
            {
                return true;
            }
        }

        for (var source = 1; source <= LastPoint; source++)
        {
            if (IsWithinShot(source, number, direction) && board.GetCheckers(Point.FromNumber(source), opponent) > 0)
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsWithinShot(int source, int target, int direction)
    {
        var distance = (target - source) * direction;
        return distance >= 1 && distance <= MaxShotDistance;
    }

    private static int Direction(PlayerColor player) =>
        ReferenceEquals(player, PlayerColor.White) ? WhiteDirection : BlackDirection;
}
