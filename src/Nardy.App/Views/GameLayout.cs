namespace Nardy.App.Views;

/// <summary>Чистые правила раскладки вида партии: широкий экран (доска слева, панель справа) или телефон (доска сверху, действия снизу).</summary>
public static class GameLayout
{
    /// <summary>Минимальная ширина для двухколоночной раскладки; ниже — мобильная, как в Go-Engine.</summary>
    public const double WideMinWidth = 640;

    /// <summary>Ширина боковой панели в широкой раскладке.</summary>
    public const double PanelWidth = 360;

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

    /// <summary>Ширина боковой панели в широкой раскладке: фиксированная, но не шире трети окна.</summary>
    /// <param name="width">Ширина вида.</param>
    /// <returns>Ширина панели, точки.</returns>
    public static double SidePanelWidth(double width) => Math.Min(PanelWidth, Math.Max(0, width * 0.45));
}
