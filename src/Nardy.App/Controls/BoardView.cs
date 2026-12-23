using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Rendering.SceneGraph;
using Avalonia.Skia;
using Nardy.App.ViewModels;
using AvaloniaPoint = Avalonia.Point;

namespace Nardy.App.Controls;

/// <summary>
/// Доска на SkiaSharp. Состояние партии не хранит: рисует снимок модели, а переходы между снимками (бросок, полёты)
/// ведёт <see cref="BoardAnimator"/>. Клик переводится в <see cref="BoardHit"/> и уходит командой.
/// </summary>
public sealed class BoardView : Control
{
    // Ограничение шага анимации после паузы (сворачивание приложения): не даём одному кадру «проглотить» всё время.
    private const int MaxFrameMs = 100;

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

    private readonly BoardAnimator _animator = new();
    private readonly BoardDrag _drag = new();
    private IPointer? _dragPointer;
    private TopLevel? _frameSource;
    private bool _frameRequested;
    private long _lastTick;
#if DEBUG
    // fps измеряется в отладочной сборке, но на доске не рисуется: плашка перекрывала пункты и дёргалась (этап 32).
    private readonly FrameMeter _fpsMeter = new();
    private double _fpsSeconds;
#endif

    static BoardView()
    {
        AffectsRender<BoardView>(SnapshotProperty, IsDarkProperty);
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
        var snapshot = _animator.Display;
        DragPreview? preview = _drag.IsActive ? new DragPreview((float)_drag.X, (float)_drag.Y, snapshot.HumanIsWhite) : null;
        // Плашка fps намеренно не рисуется: она перекрывала пункты и отвлекала в игре (этап 32).
        context.Custom(new BoardDrawOperation(
            new Rect(0, 0, Bounds.Width, Bounds.Height),
            snapshot,
            BoardPalette.For(IsDark, snapshot.Style),
            _animator.Flight,
            _animator.DiceThrow,
            preview));
    }

    /// <inheritdoc />
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        var position = e.GetPosition(this);
        var layout = new BoardLayout((float)Bounds.Width, (float)Bounds.Height);
        var hit = layout.HitTest((float)position.X, (float)position.Y);
        if (hit is { } value && LocationCommand?.CanExecute(value) == true)
        {
            LocationCommand.Execute(value);
        }

        // Спека 21, §3: клик мог выбрать шашку или бар — снимок уже обновлён, теперь можно ждать сдвига указателя.
        if (hit is { } source && _drag.Press(source, position.X, position.Y, Snapshot ?? BoardSnapshot.Empty))
        {
            _dragPointer = e.Pointer;
            e.Pointer.Capture(this);
        }
    }

    /// <inheritdoc />
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        var position = e.GetPosition(this);
        if (_drag.Move(position.X, position.Y))
        {
            InvalidateVisual();
        }
    }

    /// <inheritdoc />
    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        var position = e.GetPosition(this);
        var layout = new BoardLayout((float)Bounds.Width, (float)Bounds.Height);
        var target = _drag.Release(position.X, position.Y, layout);
        _dragPointer?.Capture(null);
        _dragPointer = null;
        if (target is { } hit && LocationCommand?.CanExecute(hit) == true)
        {
            LocationCommand.Execute(hit);
        }

        InvalidateVisual();
    }

    /// <inheritdoc />
    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        _dragPointer = null;
        _drag.Reset();
        InvalidateVisual();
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
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _frameSource = TopLevel.GetTopLevel(this);
        UpdateTimer();
    }

    /// <inheritdoc />
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        // Вид пересоздаётся при повороте и сворачивании: недоигранная анимация не должна «зависнуть» в кадровом колбэке.
        _animator.Settle();
        _frameSource = null;
        _frameRequested = false;
        _drag.Reset();
        _dragPointer = null;
        base.OnDetachedFromVisualTree(e);
    }

    private void UpdateTimer()
    {
        if (_animator.IsActive && !_frameRequested)
        {
            RequestFrame();
        }
    }

    private void RequestFrame()
    {
        var top = _frameSource ?? TopLevel.GetTopLevel(this);
        if (top is null)
        {
            return;
        }

        _frameSource = top;
        _frameRequested = true;
        _lastTick = Time.GetTimestamp();
        // Кадр дисплея (60/90/120 Гц): анимация синхронизирована с вертикальной синхронизацией и не пропускает кадры.
        top.RequestAnimationFrame(OnAnimationFrame);
    }

    private void OnAnimationFrame(TimeSpan _)
    {
        _frameRequested = false;
        if (_frameSource is null)
        {
            return;
        }

        var now = Time.GetTimestamp();
        var elapsed = (int)Time.GetElapsedTime(_lastTick, now).TotalMilliseconds;
        _lastTick = now;
        if (elapsed > MaxFrameMs)
        {
            elapsed = MaxFrameMs;
        }

#if DEBUG
        _fpsSeconds += elapsed / 1000.0;
        _fpsMeter.Record(_fpsSeconds);
#endif
        _animator.Advance(elapsed);
        if (_animator.IsActive)
        {
            RequestFrame();
        }

        InvalidateVisual();
    }

    private sealed class BoardDrawOperation : ICustomDrawOperation
    {
        private readonly BoardSnapshot _snapshot;
        private readonly BoardPalette _palette;
        private readonly CheckerFlight? _flight;
        private readonly DiceThrowState? _diceThrow;
        private readonly DragPreview? _dragPreview;

        public BoardDrawOperation(
            Rect bounds,
            BoardSnapshot snapshot,
            BoardPalette palette,
            CheckerFlight? flight,
            DiceThrowState? diceThrow,
            DragPreview? dragPreview)
        {
            Bounds = bounds;
            _snapshot = snapshot;
            _palette = palette;
            _flight = flight;
            _diceThrow = diceThrow;
            _dragPreview = dragPreview;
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
            BoardPainter.Paint(lease.SkCanvas, (float)Bounds.Width, (float)Bounds.Height, _snapshot, _palette, _flight, _diceThrow, _dragPreview);
        }

        public void Dispose()
        {
        }
    }
}
