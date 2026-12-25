namespace Nardy.App.Views;

/// <summary>
/// Чистые правила раскладки экрана-арены (спека 16, D-021): широкий экран — верхняя строка с плашками и доска,
/// панель действий плавает справа внизу; портрет — верхняя строка, плашки, доска, панель действий внизу.
/// </summary>
public static class GameLayout
{
    /// <summary>Минимальная ширина широкой раскладки; ниже — портретная.</summary>
    public const double WideMinWidth = 640;

    /// <summary>Высота верхней строки арены (иконки; в широкой раскладке и плашки), точки.</summary>
    public const double ArenaTopBarHeight = 56;

    /// <summary>Высота строки плашек игроков в портрете, точки.</summary>
    public const double ArenaPlatesHeight = 64;

    /// <summary>Высота плавающей панели действий в портрете, точки.</summary>
    public const double ArenaActionBarHeight = 76;

    /// <summary>Ширина полосы под плавающую панель действий в широкой раскладке, точки.</summary>
    public const double ArenaActionRailWidth = 200;

    /// <summary>Ширина компактной шторки в широкой раскладке, точки (спека 37).</summary>
    public const double SheetWidth = 360;

    /// <summary>Отношение ширины доски к высоте (поле нард вытянуто по горизонтали).</summary>
    public const double BoardAspect = 1.5;

    /// <summary>Высота телефона в ландшафте: ниже неё журнал ходов уступает место панели действий.</summary>
    public const double ShortLandscapeMaxHeight = 520;

    /// <summary>Высота верхней строки портретной арены: иконки 48 dp и тонкие поля.</summary>
    public const double PortraitTopBarHeight = 52;

    /// <summary>Фиксированная высота нижнего дока портрета: подсказка, главная кнопка и ряд второстепенных.</summary>
    public const double PortraitActionDockHeight = 128;

    /// <summary>Минимальная высота карточки журнала ходов в портрете.</summary>
    public const double PortraitMoveLogMinHeight = 96;

    /// <summary>Максимальная высота карточки журнала ходов в портрете.</summary>
    public const double PortraitMoveLogMaxHeight = 220;

    /// <summary>Поле между блоком доски/журнала и краями портретного экрана, точки.</summary>
    public const double PortraitRailMargin = 8;

    /// <summary>Отступ доски от верхней строки и плашек, точки.</summary>
    public const double PortraitBoardTopMargin = 8;

    /// <summary>Зазор между карточкой журнала и доком действий, точки.</summary>
    public const double PortraitMoveLogGap = 8;

    /// <summary>Свободное поле вокруг доски в портрете (сверху и снизу суммарно), точки.</summary>
    public const double PortraitBoardBreathing = 32;

    /// <summary>Боковое поле доски в портрете, точки.</summary>
    public const double PortraitBoardSideMargin = 8;

    /// <summary>Доля высоты экрана, отводимая под высоту доски при вписывании в портрет.</summary>
    public const double PortraitBoardAreaHeightShare = 0.55;

    /// <summary>Широкая ли раскладка для размера вида.</summary>
    /// <param name="width">Ширина вида, точки.</param>
    /// <param name="height">Высота вида, точки.</param>
    /// <returns><see langword="true"/> — широкая раскладка; <see langword="false"/> — портретная.</returns>
    public static bool IsWide(double width, double height) => width >= WideMinWidth && width > height;

    /// <summary>Короткий широкий экран (телефон в ландшафте): журнал ходов скрывается, чтобы док действий поместился.</summary>
    /// <param name="width">Ширина вида, точки.</param>
    /// <param name="height">Высота вида, точки.</param>
    /// <returns><see langword="true"/> — широкая раскладка с ограниченной высотой.</returns>
    public static bool IsShortLandscape(double width, double height) =>
        IsWide(width, height) && height < ShortLandscapeMaxHeight;

    /// <summary>Прямоугольник под доску на арене: всё, кроме строк (портрет) или верхней строки и полосы действий (широкая).</summary>
    /// <param name="width">Ширина вида, точки.</param>
    /// <param name="height">Высота вида, точки.</param>
    /// <param name="wide">Широкая раскладка.</param>
    /// <returns>Ширина и высота области, точки; не меньше нуля.</returns>
    public static (double Width, double Height) ArenaBoardArea(double width, double height, bool wide)
    {
        var areaWidth = wide ? width - ArenaActionRailWidth : width;
        var areaHeight = wide
            ? height - ArenaTopBarHeight
            : height - ArenaTopBarHeight - ArenaPlatesHeight - ArenaActionBarHeight;
        return (Math.Max(0, areaWidth), Math.Max(0, areaHeight));
    }

    /// <summary>Вписывает доску с отношением 3:2 в доступный прямоугольник, чтобы поле не вытягивалось.</summary>
    /// <param name="availableWidth">Доступная ширина, точки.</param>
    /// <param name="availableHeight">Доступная высота, точки.</param>
    /// <returns>Размер доски, точки; нули, если места нет.</returns>
    public static (double Width, double Height) FitBoard(double availableWidth, double availableHeight)
    {
        if (availableWidth <= 0 || availableHeight <= 0)
        {
            return (0, 0);
        }

        var width = Math.Min(availableWidth, availableHeight * BoardAspect);
        return (width, width / BoardAspect);
    }

    /// <summary>
    /// Размер горизонтальной доски 3:2 в портрете: считается только от размера экрана, а не от панели действий,
    /// поэтому поле не «прыгает» при появлении подсказок и кнопок.
    /// </summary>
    /// <param name="width">Ширина вида, точки.</param>
    /// <param name="height">Высота вида, точки.</param>
    /// <returns>Размер доски на экране, точки; нули, если места нет.</returns>
    public static (double Width, double Height) FitPortraitBoard(double width, double height) =>
        FitBoard(
            Math.Max(0, width - (2 * PortraitBoardSideMargin)),
            Math.Max(0, height * PortraitBoardAreaHeightShare));

    /// <summary>
    /// Высота журнала ходов в портрете: добирает свободное место между доской и доком действий,
    /// но в разумных пределах, чтобы экран был заполнен без пустых полос и без обрезки доски.
    /// </summary>
    /// <param name="width">Ширина вида, точки.</param>
    /// <param name="height">Высота вида, точки.</param>
    /// <returns>Высота карточки журнала, точки.</returns>
    public static double PortraitMoveLogHeight(double width, double height)
    {
        var (_, boardHeight) = FitPortraitBoard(width, height);
        var free = height
            - PortraitTopBarHeight
            - ArenaPlatesHeight
            - PortraitActionDockHeight
            - (2 * PortraitRailMargin)
            - PortraitMoveLogGap
            - PortraitBoardTopMargin
            - boardHeight
            - PortraitBoardBreathing;
        return Math.Clamp(free, PortraitMoveLogMinHeight, PortraitMoveLogMaxHeight);
    }
}
