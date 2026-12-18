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

    /// <summary>Ширина боковой шторки в широкой раскладке, точки.</summary>
    public const double SheetWidth = 380;

    /// <summary>Отношение ширины доски к высоте (поле нард вытянуто по горизонтали).</summary>
    public const double BoardAspect = 1.5;

    /// <summary>Широкая ли раскладка для размера вида.</summary>
    /// <param name="width">Ширина вида, точки.</param>
    /// <param name="height">Высота вида, точки.</param>
    /// <returns><see langword="true"/> — широкая раскладка; <see langword="false"/> — портретная.</returns>
    public static bool IsWide(double width, double height) => width >= WideMinWidth && width > height;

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
}
