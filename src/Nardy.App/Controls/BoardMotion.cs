using Nardy.App.ViewModels;

namespace Nardy.App.Controls;

/// <summary>Куда летит шашка при анимации хода.</summary>
public enum FlightPlace
{
    /// <summary>Пункт доски 1..24.</summary>
    Point,

    /// <summary>Бар.</summary>
    Bar,

    /// <summary>Дом (выброшенная шашка).</summary>
    Home,
}

/// <summary>Начало или конец полёта шашки.</summary>
/// <param name="Place">Пункт, бар или дом.</param>
/// <param name="PointNumber">Номер пункта 1..24 (для <see cref="FlightPlace.Point"/>).</param>
/// <param name="StackIndex">Номер шашки в стопке: 0 — у края поля.</param>
public readonly record struct FlightEndpoint(FlightPlace Place, int PointNumber, int StackIndex)
{
    /// <summary>Бар.</summary>
    public static FlightEndpoint Bar { get; } = new(FlightPlace.Bar, 0, 0);

    /// <summary>Дом.</summary>
    public static FlightEndpoint Home { get; } = new(FlightPlace.Home, 0, 0);

    /// <summary>Точка на пункте.</summary>
    /// <param name="number">Номер пункта 1..24.</param>
    /// <param name="stackIndex">Номер шашки в стопке.</param>
    /// <returns>Конечная точка.</returns>
    public static FlightEndpoint Point(int number, int stackIndex) => new(FlightPlace.Point, number, stackIndex);
}

/// <summary>Летящая шашка в кадре анимации хода.</summary>
/// <param name="IsWhite">Шашка белая.</param>
/// <param name="From">Откуда летит.</param>
/// <param name="To">Куда летит.</param>
/// <param name="Progress">Прогресс полёта 0..1.</param>
public sealed record CheckerFlight(bool IsWhite, FlightEndpoint From, FlightEndpoint To, float Progress);

/// <summary>Шаг анимации хода: летящая шашка, доска под ней и состояние после приземления.</summary>
/// <param name="Flight">Полёт шашки.</param>
/// <param name="DrawSnapshot">Доска без летящей шашки.</param>
/// <param name="AfterSnapshot">Доска после приземления.</param>
public sealed record FlightStep(CheckerFlight Flight, BoardSnapshot DrawSnapshot, BoardSnapshot AfterSnapshot);

/// <summary>Строит шаги анимации хода по разнице двух снимков доски.</summary>
public static class BoardMotion
{
    /// <summary>Длительность полёта одной шашки, мс.</summary>
    public const int FlightDurationMs = 240;

    /// <summary>Разбирает разницу снимков на последовательные полёты шашек.</summary>
    /// <param name="from">Показанное состояние до хода.</param>
    /// <param name="to">Новое состояние.</param>
    /// <returns>Шаги анимации; пусто, если шашки не двигались.</returns>
    public static IReadOnlyList<FlightStep> BuildSteps(BoardSnapshot from, BoardSnapshot to)
    {
        ArgumentNullException.ThrowIfNull(from);
        ArgumentNullException.ThrowIfNull(to);
        var state = new WorkingState(from);
        var steps = new List<FlightStep>();
        while (true)
        {
            if (TryTransfer(state, to, isWhite: true, out var whiteStep))
            {
                steps.Add(whiteStep);
                continue;
            }

            if (TryTransfer(state, to, isWhite: false, out var blackStep))
            {
                steps.Add(blackStep);
                continue;
            }

            break;
        }

        return steps.AsReadOnly();
    }

    private static bool TryTransfer(WorkingState state, BoardSnapshot to, bool isWhite, out FlightStep step)
    {
        var counts = isWhite ? state.White : state.Black;
        var targetCounts = isWhite ? to.WhiteCheckers : to.BlackCheckers;
        var bar = isWhite ? state.WhiteBar : state.BlackBar;
        var targetBar = isWhite ? to.WhiteBar : to.BlackBar;

        FlightEndpoint from;
        if (bar > targetBar)
        {
            from = FlightEndpoint.Bar;
        }
        else
        {
            var source = FindSource(counts, targetCounts, isWhite);
            if (source == 0)
            {
                step = null!;
                return false;
            }

            var index = Math.Clamp(counts[source - 1] - 1, 0, BoardLayout.MaxVisibleStack - 1);
            from = FlightEndpoint.Point(source, index);
        }

        if (from.Place == FlightPlace.Bar)
        {
            if (isWhite)
            {
                state.WhiteBar--;
            }
            else
            {
                state.BlackBar--;
            }
        }
        else
        {
            counts[from.PointNumber - 1]--;
        }

        var drawSnapshot = SnapshotWith(to, state);
        var currentBar = isWhite ? state.WhiteBar : state.BlackBar;
        var home = isWhite ? state.WhiteHome : state.BlackHome;
        var targetHome = isWhite ? to.WhiteHome : to.BlackHome;

        FlightEndpoint destination;
        if (currentBar < targetBar)
        {
            destination = FlightEndpoint.Bar;
        }
        else
        {
            var place = FindDestination(counts, targetCounts, isWhite);
            if (place > 0)
            {
                var index = Math.Clamp(counts[place - 1], 0, BoardLayout.MaxVisibleStack - 1);
                destination = FlightEndpoint.Point(place, index);
            }
            else if (home < targetHome)
            {
                destination = FlightEndpoint.Home;
            }
            else
            {
                step = null!;
                return false;
            }
        }

        if (destination.Place == FlightPlace.Bar)
        {
            if (isWhite)
            {
                state.WhiteBar++;
            }
            else
            {
                state.BlackBar++;
            }
        }
        else if (destination.Place == FlightPlace.Home)
        {
            if (isWhite)
            {
                state.WhiteHome++;
            }
            else
            {
                state.BlackHome++;
            }
        }
        else
        {
            counts[destination.PointNumber - 1]++;
        }

        step = new FlightStep(
            new CheckerFlight(isWhite, from, destination, 0f),
            drawSnapshot,
            SnapshotWith(to, state));
        return true;
    }

    private static int FindSource(int[] counts, IReadOnlyList<int> target, bool isWhite)
    {
        if (isWhite)
        {
            for (var number = Point.Count; number >= 1; number--)
            {
                if (counts[number - 1] > target[number - 1])
                {
                    return number;
                }
            }
        }
        else
        {
            for (var number = 1; number <= Point.Count; number++)
            {
                if (counts[number - 1] > target[number - 1])
                {
                    return number;
                }
            }
        }

        return 0;
    }

    private static int FindDestination(int[] counts, IReadOnlyList<int> target, bool isWhite)
    {
        if (isWhite)
        {
            for (var number = Point.Count; number >= 1; number--)
            {
                if (counts[number - 1] < target[number - 1])
                {
                    return number;
                }
            }
        }
        else
        {
            for (var number = 1; number <= Point.Count; number++)
            {
                if (counts[number - 1] < target[number - 1])
                {
                    return number;
                }
            }
        }

        return 0;
    }

    private static BoardSnapshot SnapshotWith(BoardSnapshot template, WorkingState state) => template with
    {
        WhiteCheckers = Array.AsReadOnly((int[])state.White.Clone()),
        BlackCheckers = Array.AsReadOnly((int[])state.Black.Clone()),
        WhiteBar = state.WhiteBar,
        BlackBar = state.BlackBar,
        WhiteHome = state.WhiteHome,
        BlackHome = state.BlackHome,
    };

    private sealed class WorkingState
    {
        public WorkingState(BoardSnapshot snapshot)
        {
            White = snapshot.WhiteCheckers.ToArray();
            Black = snapshot.BlackCheckers.ToArray();
            WhiteBar = snapshot.WhiteBar;
            BlackBar = snapshot.BlackBar;
            WhiteHome = snapshot.WhiteHome;
            BlackHome = snapshot.BlackHome;
        }

        public int[] White { get; }

        public int[] Black { get; }

        public int WhiteBar { get; set; }

        public int BlackBar { get; set; }

        public int WhiteHome { get; set; }

        public int BlackHome { get; set; }
    }
}

/// <summary>Анимация броска кубиков: пока идёт бросок, грани детерминированно меняются.</summary>
public static partial class DiceRollAnimation
{
    /// <summary>Длительность анимации броска, мс.</summary>
    public const int DurationMs = 650;

    /// <summary>Шаг кадров, мс.</summary>
    public const int FrameMs = 16;

    private const int MinFace = 1;
    private const int MaxFace = 6;
    private const int DiePhaseStep = 5;

    /// <summary>Значение грани кубика в кадре анимации.</summary>
    /// <param name="dieIndex">Номер кубика слева направо.</param>
    /// <param name="frame">Номер кадра.</param>
    /// <returns>Значение 1..6.</returns>
    public static int Face(int dieIndex, int frame) => ((frame + (dieIndex * DiePhaseStep)) % MaxFace) + MinFace;

    /// <summary>Грани, которые нужно показать в данный момент броска.</summary>
    /// <param name="snapshot">Текущий снимок доски с фактическими кубиками.</param>
    /// <param name="elapsedMs">Время с начала броска, мс.</param>
    /// <returns>Временные грани или <see langword="null"/>, если бросок уже завершён.</returns>
    public static IReadOnlyList<DieView>? FrameDice(BoardSnapshot snapshot, int elapsedMs)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        if (snapshot.Dice.Count == 0 || elapsedMs >= DurationMs)
        {
            return null;
        }

        var frame = Math.Max(0, elapsedMs) / FrameMs;
        var faces = new List<DieView>(snapshot.Dice.Count);
        for (var index = 0; index < snapshot.Dice.Count; index++)
        {
            faces.Add(new DieView(Face(index, frame), false));
        }

        return faces.AsReadOnly();
    }
}
