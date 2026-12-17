using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Rendering.SceneGraph;
using Avalonia.Skia;
using Avalonia.Threading;
using Nardy.App.ViewModels;
using AvaloniaPoint = Avalonia.Point;

namespace Nardy.App.Controls;

/// <summary>
/// Элемент доски на SkiaSharp. Не хранит состояние партии: рисует <see cref="Snapshot"/> в палитре темы
/// и передаёт клики наружу командой <see cref="LocationCommand"/> (backend.md §6). Анимация броска кубиков
/// и полёта шашек идёт в этом же элементе по разнице снимков; логика шагов — в <see cref="BoardMotion"/>.
/// </summary>
public sealed class BoardView : Control
{
    private const int FrameMs = 16;

    /// <summary>Свойство <see cref="Snapshot"/>.</summary>
    public static readonly StyledProperty<BoardSnapshot?> SnapshotProperty =
        AvaloniaProperty.Register<BoardView, BoardSnapshot?>(nameof(Snapshot));

    /// <summary>Свойство <see cref="LocationCommand"/>.</summary>
    public static readonly StyledProperty<ICommand?> LocationCommandProperty =
        AvaloniaProperty.Register<BoardView, ICommand?>(nameof(LocationCommand));

    /// <summary>Свойство <see cref="IsDark"/>.</summary>
    public static readonly StyledProperty<bool> IsDarkProperty =
        AvaloniaProperty.Register<BoardView, bool>(nameof(IsDark));

    private readonly DispatcherTimer _timer;
    private readonly Queue<FlightStep> _steps = new();
    private BoardSnapshot _resting = BoardSnapshot.Empty;
    private BoardSnapshot _target = BoardSnapshot.Empty;
    private BoardSnapshot _display = BoardSnapshot.Empty;
    private FlightStep? _activeStep;
    private int _flightElapsedMs;
    private int _diceElapsedMs;
    private bool _diceRolling;
    private bool _initialized;

    static BoardView()
    {
        AffectsRender<BoardView>(SnapshotProperty, IsDarkProperty);
    }

    /// <summary>Создаёт элемент доски.</summary>
    public BoardView()
    {
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(FrameMs) };
        _timer.Tick += OnTimerTick;
    }

    /// <summary>Что рисовать.</summary>
    public BoardSnapshot? Snapshot
    {
        get => GetValue(SnapshotProperty);
        set => SetValue(SnapshotProperty, value);
    }

    /// <summary>Команда, вызываемая кликом по пункту, бару или дому; параметр — <see cref="BoardHit"/>.</summary>
    public ICommand? LocationCommand
    {
        get => GetValue(LocationCommandProperty);
        set => SetValue(LocationCommandProperty, value);
    }

    /// <summary>Тёмная палитра доски.</summary>
    public bool IsDark
    {
        get => GetValue(IsDarkProperty);
        set => SetValue(IsDarkProperty, value);
    }

    /// <inheritdoc />
    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var snapshot = _initialized ? _display : Snapshot ?? BoardSnapshot.Empty;
        if (_diceRolling)
        {
            var rolling = DiceRollAnimation.FrameDice(snapshot, _diceElapsedMs);
            if (rolling is not null)
            {
                snapshot = snapshot with { Dice = rolling };
            }
        }

        CheckerFlight? flight = null;
        if (_activeStep is not null)
        {
            var progress = Math.Clamp((float)_flightElapsedMs / BoardMotion.FlightDurationMs, 0f, 1f);
            flight = _activeStep.Flight with { Progress = progress };
        }

        context.Custom(new BoardDrawOperation(new Rect(0, 0, Bounds.Width, Bounds.Height), snapshot, BoardPalette.For(IsDark), flight));
    }

    /// <inheritdoc />
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        var position = e.GetPosition(this);
        var hit = new BoardLayout((float)Bounds.Width, (float)Bounds.Height).HitTest((float)position.X, (float)position.Y);
        if (hit is { } value && LocationCommand?.CanExecute(value) == true)
        {
            LocationCommand.Execute(value);
        }
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == SnapshotProperty)
        {
            StartTransition(change.GetNewValue<BoardSnapshot?>() ?? BoardSnapshot.Empty);
        }
    }

    private void StartTransition(BoardSnapshot snapshot)
    {
        if (!_initialized)
        {
            _initialized = true;
            _resting = snapshot;
            _target = snapshot;
            _display = snapshot;
            InvalidateVisual();
            return;
        }

        _target = snapshot;
        var diceChanged = !DiceValuesEqual(_resting.Dice, snapshot.Dice);
        _steps.Clear();
        _activeStep = null;
        _flightElapsedMs = 0;
        foreach (var step in BoardMotion.BuildSteps(_resting, snapshot))
        {
            _steps.Enqueue(step);
        }

        if (_steps.Count > 0)
        {
            BeginNextStep();
        }
        else
        {
            _resting = snapshot;
            _display = snapshot;
        }

        if (diceChanged && snapshot.Dice.Count > 0)
        {
            _diceRolling = true;
            _diceElapsedMs = 0;
        }

        UpdateTimer();
        InvalidateVisual();
    }

    private void BeginNextStep()
    {
        _activeStep = _steps.Dequeue();
        _flightElapsedMs = 0;
        _display = _activeStep.DrawSnapshot;
    }

    private void OnTimerTick(object? sender, EventArgs e)
    {
        if (_diceRolling)
        {
            _diceElapsedMs += FrameMs;
            if (_diceElapsedMs >= DiceRollAnimation.DurationMs)
            {
                _diceRolling = false;
                _diceElapsedMs = DiceRollAnimation.DurationMs;
            }
        }

        if (_activeStep is not null)
        {
            _flightElapsedMs += FrameMs;
            if (_flightElapsedMs >= BoardMotion.FlightDurationMs)
            {
                _display = _activeStep.AfterSnapshot;
                _activeStep = null;
                if (_steps.Count > 0)
                {
                    BeginNextStep();
                }
                else
                {
                    _resting = _target;
                    _display = _target;
                }
            }
        }

        if (!_diceRolling && _activeStep is null && _steps.Count == 0)
        {
            _timer.Stop();
        }

        InvalidateVisual();
    }

    private void UpdateTimer()
    {
        var active = _diceRolling || _activeStep is not null || _steps.Count > 0;
        if (active && !_timer.IsEnabled)
        {
            _timer.Start();
        }
        else if (!active && _timer.IsEnabled)
        {
            _timer.Stop();
        }
    }

    private static bool DiceValuesEqual(IReadOnlyList<DieView> first, IReadOnlyList<DieView> second)
    {
        if (first.Count != second.Count)
        {
            return false;
        }

        for (var index = 0; index < first.Count; index++)
        {
            if (first[index].Value != second[index].Value)
            {
                return false;
            }
        }

        return true;
    }

    private sealed class BoardDrawOperation : ICustomDrawOperation
    {
        private readonly BoardSnapshot _snapshot;
        private readonly BoardPalette _palette;
        private readonly CheckerFlight? _flight;

        public BoardDrawOperation(Rect bounds, BoardSnapshot snapshot, BoardPalette palette, CheckerFlight? flight)
        {
            Bounds = bounds;
            _snapshot = snapshot;
            _palette = palette;
            _flight = flight;
        }

        public Rect Bounds { get; }

        public bool HitTest(AvaloniaPoint p) => Bounds.Contains(p);

        public bool Equals(ICustomDrawOperation? other) => false;

        public void Render(ImmediateDrawingContext context)
        {
            var feature = context.TryGetFeature<ISkiaSharpApiLeaseFeature>();
            if (feature is null)
            {
                return;
            }

            using var lease = feature.Lease();
            BoardPainter.Paint(lease.SkCanvas, (float)Bounds.Width, (float)Bounds.Height, _snapshot, _palette, _flight);
        }

        public void Dispose()
        {
        }
    }
}
