using Nardy.App.ViewModels;

namespace Nardy.App.Controls;

/// <summary>
/// Часы анимаций доски: бросок кубиков, паузы и полёты шашек. Не знает об Avalonia и о времени системы — время приходит
/// снаружи через <see cref="Advance"/>, поэтому порядок «кубики, пауза, шашки» проверяется тестами.
/// Состояния партии не хранит: показывает только снимки, присланные моделью (backend.md §6). Темп — <see cref="MotionPacing"/>.
/// </summary>
public sealed class BoardAnimator
{
    private readonly Queue<FlightStep> _steps = new();
    private readonly List<BoardSnapshot> _pending = new();
    private BoardSnapshot _resting = BoardSnapshot.Empty;
    private BoardSnapshot _target = BoardSnapshot.Empty;
    private FlightStep? _activeStep;
    private int _flightElapsedMs;
    private int _waitMs;
    private DiceThrowState? _diceThrow;
    private BoardSnapshot? _diceSnapshot;
    private IReadOnlyList<HintArrow> _intentArrows = Array.Empty<HintArrow>();
    private bool _initialized;

    /// <summary>Анимации уменьшены: каждый снимок показывается сразу в покое.</summary>
    public bool ReduceMotion { get; set; }

    /// <summary>Снимок, который рисуется сейчас.</summary>
    public BoardSnapshot Display { get; private set; } = BoardSnapshot.Empty;

    /// <summary>Идущий бросок или <see langword="null"/>, если кубики лежат.</summary>
    public DiceThrowState? DiceThrow => _diceThrow;

    /// <summary>Летящая шашка с текущим прогрессом (доля времени полёта) или <see langword="null"/>.</summary>
    public CheckerFlight? Flight => _activeStep is null
        ? null
        : _activeStep.Flight with { Progress = Math.Clamp((float)_flightElapsedMs / CurrentFlightMs, 0f, 1f) };

    /// <summary>Анимация идёт: нужен таймер кадров.</summary>
    public bool IsActive => _diceThrow is not null || _activeStep is not null || _steps.Count > 0;

    private int CurrentFlightMs => MotionPacing.FlightMs(_target.RollByHuman, _target.Speed);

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

        if (_pending.Count > 0)
        {
            if (snapshot.RollId == _pending[0].RollId)
            {
                // Снимки отложенного броска ждут конца текущих полётов (спека 17, §3.1).
                _pending.Add(snapshot);
                return;
            }

            _pending.Clear();
        }

        if (snapshot.PlannedArrows.Count > 0)
        {
            _intentArrows = snapshot.PlannedArrows;
        }

        var previousTarget = _target;
        var previousRollId = previousTarget.RollId;
        var movementActive = _activeStep is not null || _steps.Count > 0;

        if (movementActive && snapshot.RollId == previousRollId)
        {
            // Тот же бросок (например, выбор следующей шашки или следующий ход дубля): доигрываем текущую очередь
            // и добавляем только новые шаги от _target. Пересборка от _resting повторила бы уже сыгранный удар.
            foreach (var step in BoardMotion.BuildSteps(previousTarget, WithoutInteractiveHighlights(snapshot)))
            {
                _steps.Enqueue(step);
            }

            _target = snapshot;
            if (_diceThrow is not null)
            {
                _diceSnapshot = snapshot;
                Display = WithCheckersOf(WithDiceOf(WithoutInteractiveHighlights(snapshot), _diceSnapshot), _resting);
            }

            return;
        }

        if (movementActive && DiceRollAnimation.ShouldStart(previousRollId, snapshot.RollId, snapshot.Dice.Count))
        {
            // Новый бросок пришёл во время анимации движения: доигрываем её, добавляя шаги от _target,
            // а новый бросок откладываем до последней посадки (спека 17, §3.1; спека 30).
            var movementSnapshot = WithoutInteractiveHighlights(WithDiceOf(snapshot, previousTarget));
            var additional = BoardMotion.BuildSteps(previousTarget, movementSnapshot);
            if (additional.Count > 0)
            {
                foreach (var step in additional)
                {
                    _steps.Enqueue(step);
                }

                _target = movementSnapshot;
                if (_diceThrow is not null)
                {
                    _diceSnapshot = movementSnapshot;
                    Display = WithCheckersOf(WithDiceOf(movementSnapshot, _diceSnapshot), _resting);
                }
            }

            _pending.Add(snapshot);
            return;
        }

        if (DiceRollAnimation.ShouldStart(previousRollId, snapshot.RollId, snapshot.Dice.Count)
            && BoardMotion.BuildSteps(_resting, snapshot).Count > 0)
        {
            // Новый бросок пришёл вместе с ходом прошлой стороны: сначала долетают шашки в темпе прошлого хода,
            // бросок откладывается до последней посадки (спека 17, §3.1).
            _pending.Add(snapshot);
            snapshot = WithoutInteractiveHighlights(WithDiceOf(snapshot, previousTarget));
        }

        _target = snapshot;
        _steps.Clear();
        _activeStep = null;
        _flightElapsedMs = 0;
        _waitMs = 0;
        foreach (var step in BoardMotion.BuildSteps(_resting, WithoutInteractiveHighlights(snapshot)))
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
        else if (_diceThrow is not null && snapshot.RollId == previousRollId)
        {
            // Тот же бросок, кубики есть (например, отмечен использованный): показываем свежие кубики.
            _diceSnapshot = snapshot;
        }
        else if (_diceThrow is null)
        {
            _diceSnapshot = null;
        }

        if (_steps.Count == 0)
        {
            _resting = snapshot;
            if (snapshot.PlannedArrows.Count == 0)
            {
                _intentArrows = Array.Empty<HintArrow>();
            }

            Display = _diceThrow is null
                ? snapshot
                : WithCheckersOf(WithDiceOf(WithoutInteractiveHighlights(snapshot), _diceSnapshot ?? snapshot), _resting);
        }
        else if (_diceThrow is null)
        {
            if (_intentArrows.Count > 0)
            {
                _waitMs = MotionPacing.IntentPauseMs(_target.RollByHuman, _target.Speed);
                Display = IntentDisplay();
            }
            else
            {
                BeginNextStep();
            }
        }
        else
        {
            // Ход соперника пришёл раньше, чем легли его кубики: шашки ждут на прежних местах, кубики катятся.
            // Подсветку будущего хода человека на кадрах анимации не показываем — она появится в покое.
            Display = WithCheckersOf(WithDiceOf(WithoutInteractiveHighlights(snapshot), _diceSnapshot ?? snapshot), _resting);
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
                // Кубики соперника легли: пауза, чтобы было видно выпавшие значения и стрелки намерения, затем первый полёт.
                if (_intentArrows.Count > 0)
                {
                    _waitMs = MotionPacing.IntentPauseMs(_target.RollByHuman, _target.Speed);
                    Display = IntentDisplay();
                }
                else
                {
                    _waitMs = MotionPacing.PauseAfterDiceMs(_target.RollByHuman, _target.Speed);
                }
            }
            else if (_steps.Count == 0)
            {
                // Полётов нет (пропуск хода соперника): после посадки кубиков показываем покой целевого снимка.
                _resting = _target;
                Display = _target;
                if (_target.PlannedArrows.Count == 0)
                {
                    _intentArrows = Array.Empty<HintArrow>();
                }
            }
        }

        RunSteps(remaining);
    }

    /// <summary>Обрывает анимации и показывает последний снимок в покое (сворачивание, отсоединение вида).</summary>
    public void Settle() => ShowAtRest(_pending.Count > 0 ? _pending[^1] : _target);

    private void RunSteps(int elapsedMs)
    {
        var remaining = elapsedMs;
        while (true)
        {
            if (_activeStep is null)
            {
                if (_steps.Count == 0)
                {
                    return;
                }

                if (remaining < _waitMs)
                {
                    _waitMs -= remaining;
                    return;
                }

                remaining -= _waitMs;
                _waitMs = 0;
                BeginNextStep();
            }

            var flightMs = CurrentFlightMs;
            var next = _flightElapsedMs + remaining;
            if (next < flightMs)
            {
                _flightElapsedMs = next;
                return;
            }

            remaining = next - flightMs;
            Display = _activeStep!.AfterSnapshot;
            _activeStep = null;
            _flightElapsedMs = 0;
            if (_steps.Count == 0)
            {
                _intentArrows = Array.Empty<HintArrow>();
                _resting = _target;
                Display = _target;
                ReplayPending();
                return;
            }

            _waitMs = MotionPacing.PauseBetweenStepsMs(_target.RollByHuman, _target.Speed);
        }
    }

    private void ReplayPending()
    {
        if (_pending.Count == 0)
        {
            return;
        }

        var pending = _pending.ToList();
        _pending.Clear();
        foreach (var snapshot in pending)
        {
            SetTarget(snapshot);
        }
    }

    private void ShowAtRest(BoardSnapshot snapshot)
    {
        _pending.Clear();
        _steps.Clear();
        _activeStep = null;
        _flightElapsedMs = 0;
        _waitMs = 0;
        _diceThrow = null;
        _diceSnapshot = null;
        _intentArrows = Array.Empty<HintArrow>();
        _resting = snapshot;
        _target = snapshot;
        Display = snapshot;
    }

    private void BeginNextStep()
    {
        _activeStep = _steps.Dequeue();
        _flightElapsedMs = 0;
        _intentArrows = Array.Empty<HintArrow>();
        Display = _activeStep.DrawSnapshot;
    }

    private BoardSnapshot IntentDisplay() => WithoutInteractiveHighlights(_resting) with
    {
        PlannedArrows = _intentArrows,
    };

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

    private static BoardSnapshot WithoutInteractiveHighlights(BoardSnapshot snapshot) => snapshot with
    {
        SelectedPoint = null,
        BarSelected = false,
        TargetPoints = Array.Empty<int>(),
        HomeIsTarget = false,
        MovablePoints = Array.Empty<int>(),
        BarMovable = false,
        HintArrows = Array.Empty<HintArrow>(),
        OpponentArrows = Array.Empty<HintArrow>(),
        PlannedArrows = Array.Empty<HintArrow>(),
        LastMovePoints = Array.Empty<int>(),
    };
}
