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
/// Доска на SkiaSharp. Состояние партии не хранит: рисует снимок модели, а переходы между снимками (бросок, полёты)
/// ведёт <see cref="BoardAnimator"/>. Клик переводится в <see cref="BoardHit"/> и уходит командой.
/// </summary>
public sealed class BoardView : Control
{
    // Интервал таймера — желаемая частота (~60 кадров/с); само время берётся из TimeProvider,
    // поэтому пропуск кадров на телефоне не замедляет анимацию.
    private const int FrameMs = 16;

    /// <summary>Снимок доски для отрисовки.</summary>
    public static readonly StyledProperty<BoardSnapshot?> SnapshotProperty =
        AvaloniaProperty.Register<BoardView, BoardSnapshot?>(nameof(Snapshot));

    /// <summary>Команда клика по месту доски; параметр — <see cref="BoardHit"/>.</summary>
    public static readonly StyledProperty<ICommand?> LocationCommandProperty =
        AvaloniaProperty.Register<BoardView, ICommand?>(nameof(LocationCommand));

    /// <summary>Тёмная тема.</summary>
    public static readonly StyledProperty<bool> IsDarkProperty =
        AvaloniaProperty.Register<BoardView, bool>(nameof(IsDark));

    /// <summary>Уменьшить анимации: снимки показываются сразу в покое.</summary>
    public static readonly StyledProperty<bool> ReduceMotionProperty =
        AvaloniaProperty.Register<BoardView, bool>(nameof(ReduceMotion));

    private readonly DispatcherTimer _timer;
    private readonly BoardAnimator _animator = new();
    private long _lastTick;

    static BoardView()
    {
        AffectsRender<BoardView>(SnapshotProperty, IsDarkProperty);
    }

    /// <summary>Создаёт доску.</summary>
    public BoardView()
    {
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(FrameMs) };
        _timer.Tick += OnTimerTick;
    }

    /// <summary>Снимок доски для отрисовки.</summary>
    public BoardSnapshot? Snapshot
    {
        get => GetValue(SnapshotProperty);
        set => SetValue(SnapshotProperty, value);
    }

    /// <summary>Команда клика по месту доски.</summary>
    public ICommand? LocationCommand
    {
        get => GetValue(LocationCommandProperty);
        set => SetValue(LocationCommandProperty, value);
    }

    /// <summary>Тёмная тема.</summary>
    public bool IsDark
    {
        get => GetValue(IsDarkProperty);
        set => SetValue(IsDarkProperty, value);
    }

    /// <summary>Уменьшить анимации.</summary>
    public bool ReduceMotion
    {
        get => GetValue(ReduceMotionProperty);
        set => SetValue(ReduceMotionProperty, value);
    }

    /// <summary>Источник времени анимаций (backend.md §7). В тестах подменяется.</summary>
    public TimeProvider Time { get; set; } = TimeProvider.System;

    /// <inheritdoc />
    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.Custom(new BoardDrawOperation(
            new Rect(0, 0, Bounds.Width, Bounds.Height),
            _animator.Display,
            BoardPalette.For(IsDark, _animator.Display.Style),
            _animator.Flight,
            _animator.DiceThrow));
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
            _animator.SetTarget(change.GetNewValue<BoardSnapshot?>() ?? BoardSnapshot.Empty);
            UpdateTimer();
            InvalidateVisual();
        }
        else if (change.Property == ReduceMotionProperty)
        {
            _animator.ReduceMotion = change.GetNewValue<bool>();
            if (_animator.ReduceMotion)
            {
                _animator.Settle();
                UpdateTimer();
                InvalidateVisual();
            }
        }
    }

    /// <inheritdoc />
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        // Вид пересоздаётся при повороте и сворачивании: недоигранная анимация не должна «зависнуть» в таймере.
        _animator.Settle();
        _timer.Stop();
        base.OnDetachedFromVisualTree(e);
    }

    private void OnTimerTick(object? sender, EventArgs e)
    {
        var now = Time.GetTimestamp();
        var elapsed = (int)Time.GetElapsedTime(_lastTick, now).TotalMilliseconds;
        _lastTick = now;
        _animator.Advance(elapsed);
        UpdateTimer();
        InvalidateVisual();
    }

    private void UpdateTimer()
    {
        if (_animator.IsActive && !_timer.IsEnabled)
        {
            _lastTick = Time.GetTimestamp();
            _timer.Start();
        }
        else if (!_animator.IsActive && _timer.IsEnabled)
        {
            _timer.Stop();
        }
    }

    private sealed class BoardDrawOperation : ICustomDrawOperation
    {
        private readonly BoardSnapshot _snapshot;
        private readonly BoardPalette _palette;
        private readonly CheckerFlight? _flight;
        private readonly DiceThrowState? _diceThrow;

        public BoardDrawOperation(Rect bounds, BoardSnapshot snapshot, BoardPalette palette, CheckerFlight? flight, DiceThrowState? diceThrow)
        {
            Bounds = bounds;
            _snapshot = snapshot;
            _palette = palette;
            _flight = flight;
            _diceThrow = diceThrow;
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
            BoardPainter.Paint(lease.SkCanvas, (float)Bounds.Width, (float)Bounds.Height, _snapshot, _palette, _flight, _diceThrow);
        }

        public void Dispose()
        {
        }
    }
}
