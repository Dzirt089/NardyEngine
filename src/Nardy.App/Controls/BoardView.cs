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
/// Элемент доски на SkiaSharp. Не хранит состояние партии: рисует <see cref="Snapshot"/> в палитре темы
/// и передаёт клики наружу командой <see cref="LocationCommand"/> (backend.md §6).
/// </summary>
public sealed class BoardView : Control
{
    /// <summary>Свойство <see cref="Snapshot"/>.</summary>
    public static readonly StyledProperty<BoardSnapshot?> SnapshotProperty =
        AvaloniaProperty.Register<BoardView, BoardSnapshot?>(nameof(Snapshot));

    /// <summary>Свойство <see cref="LocationCommand"/>.</summary>
    public static readonly StyledProperty<ICommand?> LocationCommandProperty =
        AvaloniaProperty.Register<BoardView, ICommand?>(nameof(LocationCommand));

    /// <summary>Свойство <see cref="IsDark"/>.</summary>
    public static readonly StyledProperty<bool> IsDarkProperty =
        AvaloniaProperty.Register<BoardView, bool>(nameof(IsDark));

    static BoardView()
    {
        AffectsRender<BoardView>(SnapshotProperty, IsDarkProperty);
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
        var snapshot = Snapshot ?? BoardSnapshot.Empty;
        context.Custom(new BoardDrawOperation(new Rect(0, 0, Bounds.Width, Bounds.Height), snapshot, BoardPalette.For(IsDark)));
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

    private sealed class BoardDrawOperation : ICustomDrawOperation
    {
        private readonly BoardSnapshot _snapshot;
        private readonly BoardPalette _palette;

        public BoardDrawOperation(Rect bounds, BoardSnapshot snapshot, BoardPalette palette)
        {
            Bounds = bounds;
            _snapshot = snapshot;
            _palette = palette;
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
            BoardPainter.Paint(lease.SkCanvas, (float)Bounds.Width, (float)Bounds.Height, _snapshot, _palette);
        }

        public void Dispose()
        {
        }
    }
}
