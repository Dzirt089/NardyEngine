using Avalonia.Media;
using SkiaSharp;

namespace Nardy.App.Controls;

/// <summary>Кисти интерфейса из <see cref="BoardPalette"/>: контролы и доска берут цвета из одного источника.</summary>
public static class ThemeBrushes
{
    /// <summary>Ключ кисти фона окна.</summary>
    public const string WindowBackgroundKey = "AppWindowBackgroundBrush";

    /// <summary>Ключ кисти фона панели.</summary>
    public const string PanelBackgroundKey = "AppPanelBackgroundBrush";

    /// <summary>Ключ кисти рамки панели.</summary>
    public const string PanelBorderKey = "AppPanelBorderBrush";

    /// <summary>Ключ кисти основного текста.</summary>
    public const string PrimaryTextKey = "AppPrimaryTextBrush";

    /// <summary>Ключ кисти второстепенного текста.</summary>
    public const string MutedTextKey = "AppMutedTextBrush";

    /// <summary>Ключ кисти акцента.</summary>
    public const string AccentKey = "AppAccentBrush";

    /// <summary>Ключ кисти текста на акценте.</summary>
    public const string AccentTextKey = "AppAccentTextBrush";

    /// <summary>Ключ кисти фона карточки.</summary>
    public const string CardBackgroundKey = "AppCardBackgroundBrush";

    /// <summary>Ключ кисти кнопки под указателем.</summary>
    public const string ControlHoverKey = "AppControlHoverBrush";

    /// <summary>Ключ кисти нажатой кнопки.</summary>
    public const string ControlPressedKey = "AppControlPressedBrush";

    /// <summary>Ключ кисти акцентной кнопки под указателем.</summary>
    public const string AccentHoverKey = "AppAccentHoverBrush";

    /// <summary>Ключ кисти белой шашки (плашки игроков).</summary>
    public const string WhiteCheckerKey = "AppWhiteCheckerBrush";

    /// <summary>Ключ кисти чёрной шашки (плашки игроков).</summary>
    public const string BlackCheckerKey = "AppBlackCheckerBrush";

    /// <summary>Переводит цвет палитры в цвет Avalonia.</summary>
    /// <param name="color">Цвет палитры.</param>
    /// <returns>Цвет Avalonia.</returns>
    public static Color ToColor(SKColor color) => Color.FromArgb(color.Alpha, color.Red, color.Green, color.Blue);

    /// <summary>Строит цвета кистей интерфейса по палитре.</summary>
    /// <param name="palette">Палитра темы.</param>
    /// <returns>Цвета по ключам ресурсов приложения.</returns>
    public static IReadOnlyDictionary<string, Color> BrushColors(BoardPalette palette)
    {
        ArgumentNullException.ThrowIfNull(palette);
        return new Dictionary<string, Color>
        {
            [WindowBackgroundKey] = ToColor(palette.WindowBackground),
            [PanelBackgroundKey] = ToColor(palette.PanelBackground),
            [PanelBorderKey] = ToColor(palette.PanelBorder),
            [PrimaryTextKey] = ToColor(palette.PrimaryText),
            [MutedTextKey] = ToColor(palette.MutedText),
            [AccentKey] = ToColor(palette.Accent),
            [AccentTextKey] = ToColor(palette.AccentText),
            [CardBackgroundKey] = ToColor(palette.CardBackground),
            [ControlHoverKey] = ToColor(palette.ControlHover),
            [ControlPressedKey] = ToColor(palette.ControlPressed),
            [AccentHoverKey] = ToColor(palette.AccentHover),
            [WhiteCheckerKey] = ToColor(palette.WhiteChecker),
            [BlackCheckerKey] = ToColor(palette.BlackChecker),
        };
    }
}
