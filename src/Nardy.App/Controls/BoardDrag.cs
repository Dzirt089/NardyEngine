using Nardy.App.ViewModels;

namespace Nardy.App.Controls;

/// <summary>Поднятая шашка под указателем при перетаскивании (спека 21, §3).</summary>
/// <param name="X">Координата X в области доски.</param>
/// <param name="Y">Координата Y в области доски.</param>
/// <param name="IsWhite">Шашка белая (иначе чёрная).</param>
public readonly record struct DragPreview(float X, float Y, bool IsWhite);

/// <summary>
/// Жест перетаскивания шашки (спека 21, §3): без Avalonia и без правил. Перетаскивать можно только выбранную шашку
/// или выбранный бар; порог сдвига отделяет дрожание указателя от жеста. Цель на отпускании ищется по разметке доски;
/// сам ход выполняет та же команда клика, что и при тапе.
/// </summary>
public sealed class BoardDrag
{
    /// <summary>Порог сдвига указателя (dp), после которого нажатие становится перетаскиванием.</summary>
    public const double Threshold = 8;

    private bool _armed;
    private double _pressX;
    private double _pressY;

    /// <summary>Идёт перетаскивание: указатель ушёл дальше порога от выбранной шашки или бара.</summary>
    public bool IsActive { get; private set; }

    /// <summary>Координата X указателя в области доски.</summary>
    public double X { get; private set; }

    /// <summary>Координата Y указателя в области доски.</summary>
    public double Y { get; private set; }

    /// <summary>Запоминает нажатие. Перетаскивание возможно только с выбранной шашки или выбранного бара.</summary>
    /// <param name="hit">Что под указателем при нажатии.</param>
    /// <param name="x">Координата X.</param>
    /// <param name="y">Координата Y.</param>
    /// <param name="snapshot">Снимок доски после обработки нажатия.</param>
    /// <returns><see langword="true"/>, если нажатие взялось за выбранную шашку и можно ждать сдвига.</returns>
    public bool Press(BoardHit hit, double x, double y, BoardSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        _armed = IsSelectedSource(hit, snapshot);
        _pressX = x;
        _pressY = y;
        X = x;
        Y = y;
        IsActive = false;
        return _armed;
    }

    /// <summary>Двигает указатель; после порога включает перетаскивание.</summary>
    /// <param name="x">Координата X.</param>
    /// <param name="y">Координата Y.</param>
    /// <returns><see langword="true"/>, если жест активен или только что начался (нужна перерисовка).</returns>
    public bool Move(double x, double y)
    {
        if (!_armed)
        {
            return false;
        }

        X = x;
        Y = y;
        if (!IsActive)
        {
            var dx = x - _pressX;
            var dy = y - _pressY;
            IsActive = (dx * dx) + (dy * dy) >= Threshold * Threshold;
        }

        return IsActive;
    }

    /// <summary>Отпускание указателя: если перетаскивание шло, возвращает область доски под точкой отпускания и сбрасывает жест.</summary>
    /// <param name="x">Координата X.</param>
    /// <param name="y">Координата Y.</param>
    /// <param name="layout">Разметка доски.</param>
    /// <returns>Цель под указателем или <see langword="null"/>, если перетаскивания не было или точка вне доски.</returns>
    public BoardHit? Release(double x, double y, BoardLayout layout)
    {
        ArgumentNullException.ThrowIfNull(layout);
        var active = _armed && IsActive;
        Reset();
        return active ? layout.HitTest((float)x, (float)y) : null;
    }

    /// <summary>Сбрасывает жест (отпускание без перетаскивания, потеря захвата, отсоединение вида).</summary>
    public void Reset()
    {
        _armed = false;
        IsActive = false;
        X = 0;
        Y = 0;
    }

    /// <summary>Нажатие пришлось на выбранную шашку или выбранный бар.</summary>
    /// <param name="hit">Область доски.</param>
    /// <param name="snapshot">Снимок доски.</param>
    /// <returns><see langword="true"/>, если это источник перетаскивания.</returns>
    public static bool IsSelectedSource(BoardHit hit, BoardSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return hit.Kind switch
        {
            BoardHitKind.Point => snapshot.SelectedPoint == hit.PointNumber,
            BoardHitKind.Bar => snapshot.BarSelected,
            _ => false,
        };
    }
}
