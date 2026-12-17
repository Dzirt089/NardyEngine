namespace Nardy.App.Services;

/// <summary>Статистика позиции: пипсы и шашки в домашней зоне. Чистые функции без состояния партии.</summary>
public static class GameStatistics
{
    private const int WhiteHomeFirst = 1;
    private const int WhiteHomeLast = 6;
    private const int BlackShortHomeFirst = 19;
    private const int BlackShortHomeLast = 24;
    private const int BlackLongHomeFirst = 13;
    private const int BlackLongHomeLast = 18;
    private const int BarPips = 25;

    /// <summary>Сколько очков осталось пройти шашкам цвета до выброса (пипсы). Меньше — ближе к победе.</summary>
    /// <param name="board">Доска.</param>
    /// <param name="color">Цвет.</param>
    /// <param name="variant">Вариант нард.</param>
    /// <returns>Сумма оставшихся очков; шашка на баре — 25, выброшенные не учитываются.</returns>
    public static int PipCount(Board board, PlayerColor color, NardyVariant variant)
    {
        ArgumentNullException.ThrowIfNull(board);
        ArgumentNullException.ThrowIfNull(color);
        ArgumentNullException.ThrowIfNull(variant);
        var total = board.BarCount(color) * BarPips;
        for (var number = 1; number <= Point.Count; number++)
        {
            var count = board.GetCheckers(Point.FromNumber(number), color);
            if (count == 0)
            {
                continue;
            }

            var distance = Distance(color, number, variant);
            total += count * distance;
        }

        return total;
    }

    /// <summary>Сколько шашек цвета стоит в домашней зоне на доске (без выброшенных).</summary>
    /// <param name="board">Доска.</param>
    /// <param name="color">Цвет.</param>
    /// <param name="variant">Вариант нард.</param>
    /// <returns>Количество шашек в домашней зоне.</returns>
    public static int HouseCount(Board board, PlayerColor color, NardyVariant variant)
    {
        ArgumentNullException.ThrowIfNull(board);
        ArgumentNullException.ThrowIfNull(color);
        ArgumentNullException.ThrowIfNull(variant);
        var (first, last) = HomeRange(color, variant);
        var total = 0;
        for (var number = first; number <= last; number++)
        {
            total += board.GetCheckers(Point.FromNumber(number), color);
        }

        return total;
    }

    private static int Distance(PlayerColor color, int pointNumber, NardyVariant variant)
    {
        if (ReferenceEquals(color, PlayerColor.White))
        {
            return pointNumber;
        }

        return ReferenceEquals(variant, NardyVariant.Long)
            ? LongRules.OwnNumber(color, Point.FromNumber(pointNumber))
            : Point.Count + 1 - pointNumber;
    }

    private static (int First, int Last) HomeRange(PlayerColor color, NardyVariant variant)
    {
        if (ReferenceEquals(color, PlayerColor.White))
        {
            return (WhiteHomeFirst, WhiteHomeLast);
        }

        return ReferenceEquals(variant, NardyVariant.Long)
            ? (BlackLongHomeFirst, BlackLongHomeLast)
            : (BlackShortHomeFirst, BlackShortHomeLast);
    }
}
