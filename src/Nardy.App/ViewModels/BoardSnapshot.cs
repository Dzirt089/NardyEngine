namespace Nardy.App.ViewModels;

/// <summary>
/// Неизменяемый снимок того, что нужно нарисовать. Строится моделью представления из <see cref="GameState"/>;
/// представление правил не знает (backend.md §6).
/// </summary>
/// <param name="WhiteCheckers">Белые шашки по пунктам: индекс 0 — пункт 1.</param>
/// <param name="BlackCheckers">Чёрные шашки по пунктам: индекс 0 — пункт 1.</param>
/// <param name="WhiteBar">Белых шашек на баре.</param>
/// <param name="BlackBar">Чёрных шашек на баре.</param>
/// <param name="WhiteHome">Белых шашек в доме (выброшено).</param>
/// <param name="BlackHome">Чёрных шашек в доме (выброшено).</param>
/// <param name="Dice">Кубики текущей очереди.</param>
/// <param name="SelectedPoint">Номер выбранного пункта (1..24) или <see langword="null"/>.</param>
/// <param name="BarSelected">Выбран бар как источник хода.</param>
/// <param name="TargetPoints">Номера пунктов, куда выбранной шашкой можно сходить.</param>
/// <param name="HomeIsTarget">Выбранной шашкой можно выйти в дом.</param>
/// <param name="LastMovePoints">Номера пунктов последнего сыгранного хода (откуда и куда), для подсветки.</param>
/// <param name="HumanIsWhite">Человек играет Белыми (нужно, чтобы подсветить выбранную шашку на баре).</param>
public sealed record BoardSnapshot(
    IReadOnlyList<int> WhiteCheckers,
    IReadOnlyList<int> BlackCheckers,
    int WhiteBar,
    int BlackBar,
    int WhiteHome,
    int BlackHome,
    IReadOnlyList<DieView> Dice,
    int? SelectedPoint,
    bool BarSelected,
    IReadOnlyList<int> TargetPoints,
    bool HomeIsTarget,
    IReadOnlyList<int> LastMovePoints,
    bool HumanIsWhite)
{
    /// <summary>
    /// Номер броска в партии. Вид запускает анимацию броска при смене номера, а не значений: повтор тех же чисел
    /// тоже должен быть виден. По умолчанию 0 — броска ещё не было.
    /// </summary>
    public long RollId { get; init; }

    /// <summary>Кубики на доске бросил человек (иначе — соперник): от этого зависит сторона, с которой они влетают.</summary>
    public bool RollByHuman { get; init; } = true;

    /// <summary>Пункты, верхней шашкой которых человек может сходить сейчас (кольцо подсветки, спека 17, §3.3).</summary>
    public IReadOnlyList<int> MovablePoints { get; init; } = Array.Empty<int>();

    /// <summary>Человек может ввести шашку с бара.</summary>
    public bool BarMovable { get; init; }

    /// <summary>Стрелки подсказки наставника (спека 18).</summary>
    public IReadOnlyList<HintArrow> HintArrows { get; init; } = Array.Empty<HintArrow>();

    /// <summary>Стрелки последнего хода соперника (спека 20); пусто, если последним ходил человек.</summary>
    public IReadOnlyList<HintArrow> OpponentArrows { get; init; } = Array.Empty<HintArrow>();

    /// <summary>Стрелки запланированного хода ИИ: показываются после броска кубиков и до полёта шашек (спека 44).</summary>
    public IReadOnlyList<HintArrow> PlannedArrows { get; init; } = Array.Empty<HintArrow>();

    /// <summary>Отделка доски.</summary>
    public Nardy.App.Services.BoardStyle Style { get; init; } = Nardy.App.Services.BoardStyle.Wood;

    /// <summary>Скорость анимаций.</summary>
    public Nardy.App.Services.AnimationSpeed Speed { get; init; } = Nardy.App.Services.AnimationSpeed.Normal;

    /// <summary>Показывать номера пунктов.</summary>
    public bool ShowPointNumbers { get; init; } = true;

    /// <summary>Пустая доска без шашек и кубиков.</summary>
    public static BoardSnapshot Empty { get; } = new(
        new int[Point.Count],
        new int[Point.Count],
        0,
        0,
        0,
        0,
        Array.Empty<DieView>(),
        null,
        false,
        Array.Empty<int>(),
        false,
        Array.Empty<int>(),
        true);
}
