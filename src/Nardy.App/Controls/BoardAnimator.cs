using Nardy.App.ViewModels;

namespace Nardy.App.Controls;

/// <summary>
/// Часы анимаций доски: бросок кубиков и полёты шашек. Не знает об Avalonia и о времени системы — время приходит
/// снаружи через <see cref="Advance"/>, поэтому порядок «сначала кубики, потом шашки» проверяется тестами.
/// Состояния партии не хранит: показывает только снимки, присланные моделью (backend.md §6).
/// </summary>
public sealed class BoardAnimator
{
    private readonly Queue<FlightStep> _steps = new();
    private BoardSnapshot _resting = BoardSnapshot.Empty;
    private BoardSnapshot _target = BoardSnapshot.Empty;
    private FlightStep? _activeStep;
    private int _flightElapsedMs;
    private DiceThrowState? _diceThrow;
    private BoardSnapshot? _diceSnapshot;
    private bool _initialized;

    /// <summary>Анимации уменьшены: каждый снимок показывается сразу в покое.</summary>
    public bool ReduceMotion { get; set; }

    /// <summary>Снимок, который рисуется сейчас.</summary>
    public BoardSnapshot Display { get; private set; } = BoardSnapshot.Empty;

    /// <summary>Идущий бросок или <see langword="null"/>, если кубики лежат.</summary>
    public DiceThrowState? DiceThrow => _diceThrow;

    /// <summary>Летящая шашка с текущим прогрессом или <see langword="null"/>.</summary>
    public CheckerFlight? Flight => _activeStep is null
        ? null
        : _activeStep.Flight with { Progress = Math.Clamp((float)_flightElapsedMs / BoardMotion.FlightDurationMs, 0f, 1f) };

    /// <summary>Анимация идёт: нужен таймер кадров.</summary>
    public bool IsActive => _diceThrow is not null || _activeStep is not null || _steps.Count > 0;

    /// <summary>Принимает новый снимок модели и строит переход к нему.</summary>
    /// <param name="snapshot">Снимок.</param>
    public void SetTarget(BoardSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        if (!_initialized || ReduceMotion)
        {
            _initialized = true;
            ShowAtRest(snapshot);
            return;
        }

        var previousTarget = _target;
        var previousRollId = previousTarget.RollId;
        _target = snapshot;
        _steps.Clear();
        _activeStep = null;
        _flightElapsedMs = 0;
        foreach (var step in BoardMotion.BuildSteps(_resting, snapshot))
        {
            _steps.Enqueue(step);
        }

        if (DiceRollAnimation.ShouldStart(previousRollId, snapshot.RollId, snapshot.Dice.Count))
        {
            _diceThrow = new DiceThrowState(snapshot.RollByHuman ? DieThrow.Human : DieThrow.Opponent, 0);
            _diceSnapshot = snapshot;
        }
        else if (_diceThrow is not null && snapshot.Dice.Count == 0)
        {
            if (snapshot.RollId == previousRollId)
            {
                // Ход ИИ приходит без кубиков с тем же номером броска: бросок соперника доигрывается, а кубики
                // для показа берутся из предыдущего снимка.
                _diceSnapshot = WithDiceOf(snapshot, _diceSnapshot ?? previousTarget);
            }
            else
            {
                // Новый номер броска без кубиков (новая партия, сброс) — бросок обрывается.
                _diceThrow = null;
                _diceSnapshot = null;
            }
        }
        else if (_diceThrow is null)
        {
            _diceSnapshot = null;
        }

        if (_steps.Count == 0)
        {
            _resting = snapshot;
            Display = _diceThrow is null ? snapshot : WithCheckersOf(WithDiceOf(snapshot, _diceSnapshot ?? snapshot), _resting);
        }
        else if (_diceThrow is null)
        {
            BeginNextStep();
        }
        else
        {
            // Ход соперника пришёл раньше, чем легли его кубики: шашки ждут на прежних местах, кубики катятся.
            Display = WithCheckersOf(WithDiceOf(snapshot, _diceSnapshot ?? snapshot), _resting);
        }
    }

    /// <summary>Продвигает анимации на прошедшее время.</summary>
    /// <param name="elapsedMs">Прошедшее время, мс; неположительное игнорируется.</param>
    public void Advance(int elapsedMs)
    {
        if (elapsedMs <= 0)
        {
            return;
        }

        var remaining = elapsedMs;
        if (_diceThrow is { } current)
        {
            var duration = DiceRollAnimation.ThrowDurationMs(current.Side);
            var next = current.ElapsedMs + remaining;
            if (next < duration)
            {
                _diceThrow = current with { ElapsedMs = next };
                return;
            }

            _diceThrow = null;
            _diceSnapshot = null;
            remaining = next - duration;
            if (_activeStep is null && _steps.Count > 0)
            {
                BeginNextStep();
            }
            else if (_steps.Count == 0)
            {
                // Полётов нет (пропуск хода соперника): после посадки кубиков показываем покой целевого снимка.
                _resting = _target;
                Display = _target;
            }
        }

        if (_activeStep is null)
        {
            return;
        }

        _flightElapsedMs += remaining;
        while (_activeStep is not null && _flightElapsedMs >= BoardMotion.FlightDurationMs)
        {
            var overflow = _flightElapsedMs - BoardMotion.FlightDurationMs;
            Display = _activeStep.AfterSnapshot;
            _activeStep = null;
            if (_steps.Count > 0)
            {
                BeginNextStep();
                _flightElapsedMs = overflow;
            }
            else
            {
                _resting = _target;
                Display = _target;
                _flightElapsedMs = 0;
            }
        }
    }

    /// <summary>Обрывает анимации и показывает последний снимок в покое (сворачивание, отсоединение вида).</summary>
    public void Settle() => ShowAtRest(_target);

    private void ShowAtRest(BoardSnapshot snapshot)
    {
        _steps.Clear();
        _activeStep = null;
        _flightElapsedMs = 0;
        _diceThrow = null;
        _diceSnapshot = null;
        _resting = snapshot;
        _target = snapshot;
        Display = snapshot;
    }

    private void BeginNextStep()
    {
        _activeStep = _steps.Dequeue();
        _flightElapsedMs = 0;
        Display = _activeStep.DrawSnapshot;
    }

    private static BoardSnapshot WithCheckersOf(BoardSnapshot target, BoardSnapshot source) => target with
    {
        WhiteCheckers = source.WhiteCheckers,
        BlackCheckers = source.BlackCheckers,
        WhiteBar = source.WhiteBar,
        BlackBar = source.BlackBar,
        WhiteHome = source.WhiteHome,
        BlackHome = source.BlackHome,
    };

    private static BoardSnapshot WithDiceOf(BoardSnapshot target, BoardSnapshot source) => target with
    {
        Dice = source.Dice,
        RollId = source.RollId,
        RollByHuman = source.RollByHuman,
    };
}
