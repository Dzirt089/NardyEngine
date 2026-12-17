namespace Nardy.App.Views;

/// <summary>Чистые правила раскладки вида партии: широкий экран (доска слева, панель справа) или телефон (доска сверху, действия снизу).</summary>
public static class GameLayout
{
    /// <summary>Минимальная ширина для двухколоночной раскладки; ниже — мобильная, как в Go-Engine.</summary>
    public const double WideMinWidth = 640;

    /// <summary>Ширина боковой панели в широкой раскладке; на телефоне в ландшафте доске остаётся больше половины экрана.</summary>
    public const double PanelWidth = 300;

    private const double PanelWidthRatio = 0.4;

    /// <summary>Высота компактной шапки в портретной раскладке, точки.</summary>
    public const double MobileHeaderHeight = 48;

    /// <summary>Минимальная высота панели под доской в портрете, точки: ниже панель перестаёт быть пригодной.</summary>
    public const double MinPanelHeight = 140;

    /// <summary>Отношение ширины доски к высоте (поле нард вытянуто по горизонтали).</summary>
    public const double BoardAspect = 1.5;

    /// <summary>Широкая ли раскладка для размера вида.</summary>
    /// <param name="width">Ширина вида, точки.</param>
    /// <param name="height">Высота вида, точки.</param>
    /// <returns><see langword="true"/> — доска слева и панель справа; <see langword="false"/> — мобильная раскладка.</returns>
    public static bool IsWide(double width, double height) => width >= WideMinWidth && width > height;

    /// <summary>Высота доски в мобильной раскладке: по ширине, но не выше доступного места.</summary>
    /// <param name="width">Ширина вида.</param>
    /// <param name="availableHeight">Сколько высоты отведено под доску.</param>
    /// <returns>Высота доски, точки.</returns>
    public static double MobileBoardHeight(double width, double availableHeight)
    {
        if (width <= 0 || availableHeight <= 0)
        {
            return 0;
        }

        return Math.Min(width / BoardAspect, availableHeight);
    }

    /// <summary>Ширина боковой панели в широкой раскладке: фиксированная, но не шире 40% окна.</summary>
    /// <param name="width">Ширина вида.</param>
    /// <returns>Ширина панели, точки.</returns>
    public static double SidePanelWidth(double width) => Math.Min(PanelWidth, Math.Max(0, width * PanelWidthRatio));

    /// <summary>Вписывает доску с отношением 3:2 в доступный прямоугольник широкой раскладки, чтобы поле не вытягивалось по высоте.</summary>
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
    /// Строки портретной раскладки: шапка, доска на всю ширину, панель под ней. Панель не ужимается ниже
    /// <see cref="MinPanelHeight"/> — при нехватке высоты ужимается доска.
    /// </summary>
    /// <param name="viewHeight">Высота вида, точки.</param>
    /// <param name="boardHeight">Желаемая высота доски (ширина / 1.5), точки.</param>
    /// <returns>Высоты строк шапки, доски и панели, точки.</returns>
    public static (double Header, double Board, double Panel) PortraitRows(double viewHeight, double boardHeight)
    {
        var header = MobileHeaderHeight;
        if (viewHeight <= header)
        {
            return (header, 0, 0);
        }

        var board = Math.Min(Math.Max(0, boardHeight), Math.Max(0, viewHeight - header - MinPanelHeight));
        return (header, board, viewHeight - header - board);
    }
}
