using SkiaSharp;

namespace Nardy.App.Controls;

/// <summary>Цвета доски и интерфейса для светлой и тёмной темы. Единственный источник цветов: рисует доску <see cref="BoardPainter"/>, кисти окон и панелей строит <see cref="ThemeBrushes"/>.</summary>
/// <param name="Background">Фон доски; совпадает с фоном окна, чтобы доска не выделялась прямоугольником.</param>
/// <param name="Field">Игровое поле.</param>
/// <param name="DarkTriangle">Тёмные пункты.</param>
/// <param name="LightTriangle">Светлые пункты.</param>
/// <param name="Bar">Бар.</param>
/// <param name="Tray">Лоток дома.</param>
/// <param name="WhiteChecker">Белая шашка.</param>
/// <param name="BlackChecker">Чёрная шашка.</param>
/// <param name="CheckerOutline">Контур шашки.</param>
/// <param name="Label">Подписи (номера пунктов, счётчики на лотке).</param>
/// <param name="Selected">Выбранная шашка и пункт.</param>
/// <param name="Target">Пункты, куда можно сходить.</param>
/// <param name="LastMove">Пункты последнего хода.</param>
/// <param name="DieFace">Грань кубика.</param>
/// <param name="DiePip">Точка на кубике.</param>
/// <param name="DieOutline">Контур кубика.</param>
/// <param name="WindowBackground">Фон окна и доски вокруг поля.</param>
/// <param name="PanelBackground">Фон панели управления.</param>
/// <param name="PanelBorder">Рамка панели управления.</param>
/// <param name="PrimaryText">Основной текст интерфейса.</param>
/// <param name="MutedText">Второстепенный текст интерфейса.</param>
/// <param name="Accent">Акцент: главная кнопка и индикатор хода ИИ.</param>
/// <param name="AccentText">Текст на акцентном фоне.</param>
public sealed record BoardPalette(
    SKColor Background,
    SKColor Field,
    SKColor DarkTriangle,
    SKColor LightTriangle,
    SKColor Bar,
    SKColor Tray,
    SKColor WhiteChecker,
    SKColor BlackChecker,
    SKColor CheckerOutline,
    SKColor Label,
    SKColor Selected,
    SKColor Target,
    SKColor LastMove,
    SKColor DieFace,
    SKColor DiePip,
    SKColor DieOutline,
    SKColor WindowBackground,
    SKColor PanelBackground,
    SKColor PanelBorder,
    SKColor PrimaryText,
    SKColor MutedText,
    SKColor Accent,
    SKColor AccentText)
{
    /// <summary>Светлая тема: тёплый светлый фон окна, песочное поле доски, зелёный акцент.</summary>
    public static BoardPalette Light { get; } = new(
        new SKColor(0xF5, 0xEF, 0xE3),
        new SKColor(0xD9, 0xBF, 0x8C),
        new SKColor(0x8B, 0x4A, 0x2B),
        new SKColor(0xE9, 0xD8, 0xB0),
        new SKColor(0x5A, 0x3E, 0x2A),
        new SKColor(0x6B, 0x4E, 0x36),
        new SKColor(0xF6, 0xF1, 0xE3),
        new SKColor(0x26, 0x26, 0x2B),
        new SKColor(0x20, 0x20, 0x20),
        new SKColor(0x4A, 0x3E, 0x30),
        new SKColor(0xFF, 0xD5, 0x2E),
        new SKColor(0x2E, 0xC4, 0x5A),
        new SKColor(0x3D, 0x8B, 0xFF),
        new SKColor(0xFA, 0xFA, 0xF5),
        new SKColor(0x1B, 0x1B, 0x1F),
        new SKColor(0x20, 0x20, 0x20),
        new SKColor(0xF5, 0xEF, 0xE3),
        new SKColor(0xFF, 0xFF, 0xFF),
        new SKColor(0xD8, 0xCD, 0xBB),
        new SKColor(0x1F, 0x1B, 0x16),
        new SKColor(0x5E, 0x56, 0x48),
        new SKColor(0x1B, 0x5E, 0x20),
        new SKColor(0xFF, 0xFF, 0xFF));

    /// <summary>Тёмная тема: графит, холодное поле доски, светлый контур у шашек и зелёный акцент.</summary>
    public static BoardPalette Dark { get; } = new(
        new SKColor(0x15, 0x17, 0x1C),
        new SKColor(0x2B, 0x33, 0x45),
        new SKColor(0x5B, 0x6B, 0x8C),
        new SKColor(0x3E, 0x4A, 0x66),
        new SKColor(0x1D, 0x22, 0x2E),
        new SKColor(0x23, 0x29, 0x38),
        new SKColor(0xF1, 0xF1, 0xEC),
        new SKColor(0x0C, 0x0C, 0x10),
        new SKColor(0xB4, 0xBE, 0xD2),
        new SKColor(0xD5, 0xDC, 0xEA),
        new SKColor(0xFF, 0xD5, 0x2E),
        new SKColor(0x3E, 0xD9, 0x73),
        new SKColor(0x58, 0xA6, 0xFF),
        new SKColor(0xF4, 0xF4, 0xEE),
        new SKColor(0x1B, 0x1B, 0x1F),
        new SKColor(0xB4, 0xBE, 0xD2),
        new SKColor(0x15, 0x17, 0x1C),
        new SKColor(0x1E, 0x22, 0x2B),
        new SKColor(0x34, 0x3B, 0x4A),
        new SKColor(0xEC, 0xEF, 0xF4),
        new SKColor(0xA7, 0xB0, 0xC0),
        new SKColor(0x66, 0xBB, 0x6A),
        new SKColor(0x08, 0x13, 0x0A))
    {
        DieSide = new SKColor(0xCF, 0xCF, 0xC8),
        DieShade = new SKColor(0x8E, 0x92, 0x9C),
        DieShadow = new SKColor(0x00, 0x00, 0x00, 0x8C),
        FrameLight = new SKColor(0x3A, 0x30, 0x29),
        FrameDark = new SKColor(0x1E, 0x18, 0x14),
        FrameBevelDark = new SKColor(0x00, 0x00, 0x00, 0xA0),
        FrameLabel = new SKColor(0xD5, 0xDC, 0xEA),
        FieldLight = new SKColor(0x36, 0x40, 0x5A),
        FieldShade = new SKColor(0x1F, 0x25, 0x33),
        CheckerShadow = new SKColor(0x00, 0x00, 0x00, 0xA0),
        PointEdge = new SKColor(0x00, 0x00, 0x00, 0x50),
        CardBackground = new SKColor(0x25, 0x2A, 0x35),
        ControlHover = new SKColor(0x2A, 0x30, 0x3C),
        ControlPressed = new SKColor(0x33, 0x3A, 0x48),
        AccentHover = new SKColor(0x7C, 0xC9, 0x7F),
        Hint = new SKColor(0x64, 0xB5, 0xF6),
    };

    /// <summary>Палитра для темы.</summary>
    /// <param name="dark">Тема тёмная.</param>
    /// <returns>Светлая или тёмная палитра.</returns>
    public static BoardPalette For(bool dark) => dark ? Dark : Light;

    /// <summary>Палитра темы с отделкой доски: окно и панели — от темы, поле, пункты и рамка — от отделки (спека 20).</summary>
    /// <param name="dark">Тёмная тема.</param>
    /// <param name="style">Отделка доски.</param>
    /// <returns>Палитра.</returns>
    public static BoardPalette For(bool dark, Nardy.App.Services.BoardStyle style)
    {
        ArgumentNullException.ThrowIfNull(style);
        var theme = For(dark);
        if (style == Nardy.App.Services.BoardStyle.Felt)
        {
            return theme with
            {
                Field = dark ? new SKColor(0x1D, 0x4A, 0x33) : new SKColor(0x2E, 0x6B, 0x45),
                FieldLight = dark ? new SKColor(0x27, 0x5E, 0x42) : new SKColor(0x3C, 0x84, 0x58),
                FieldShade = dark ? new SKColor(0x12, 0x33, 0x22) : new SKColor(0x1F, 0x4D, 0x33),
                DarkTriangle = new SKColor(0x8E, 0x2A, 0x2A),
                LightTriangle = new SKColor(0xED, 0xE3, 0xC8),
            };
        }

        if (style == Nardy.App.Services.BoardStyle.Walnut)
        {
            return theme with
            {
                Field = new SKColor(0x4A, 0x34, 0x26),
                FieldLight = new SKColor(0x5C, 0x42, 0x32),
                FieldShade = new SKColor(0x33, 0x24, 0x1A),
                DarkTriangle = new SKColor(0xA2, 0x3E, 0x1F),
                LightTriangle = new SKColor(0xD8, 0xC3, 0x9A),
                Bar = new SKColor(0x2E, 0x1F, 0x15),
                Tray = new SKColor(0x3A, 0x28, 0x1B),
                FrameLight = new SKColor(0x4A, 0x30, 0x1E),
                FrameDark = new SKColor(0x22, 0x16, 0x0E),
            };
        }

        return theme;
    }

    /// <summary>Стрелки подсказки наставника (спека 18): синий, не путается с зелёным акцентом и жёлтым последним ходом.</summary>
    public SKColor Hint { get; init; } = new(0x1E, 0x88, 0xE5);

    /// <summary>Светлая боковая грань кубика (ближе к свету).</summary>
    public SKColor DieSide { get; init; } = new(0xDA, 0xD4, 0xC6);

    /// <summary>Тёмный край боковой грани кубика (дальше от света).</summary>
    public SKColor DieShade { get; init; } = new(0xA8, 0xA0, 0x90);

    /// <summary>Тень кубика на сукне; альфа задаёт силу тени.</summary>
    public SKColor DieShadow { get; init; } = new(0x00, 0x00, 0x00, 0x60);

    /// <summary>Светлая сторона деревянной рамы (ближе к свету сверху-слева).</summary>
    public SKColor FrameLight { get; init; } = new(0x8A, 0x5A, 0x36);

    /// <summary>Тёмная сторона деревянной рамы.</summary>
    public SKColor FrameDark { get; init; } = new(0x4E, 0x2F, 0x1B);

    /// <summary>Светлая фаска рамы: блик на кромке, обращённой к свету; альфа задаёт силу.</summary>
    public SKColor FrameBevelLight { get; init; } = new(0xFF, 0xFF, 0xFF, 0x60);

    /// <summary>Тёмная фаска рамы и внутренняя тень у краёв сукна и лотка.</summary>
    public SKColor FrameBevelDark { get; init; } = new(0x00, 0x00, 0x00, 0x5A);

    /// <summary>Номера пунктов на деревянной раме и счётчики лотка.</summary>
    public SKColor FrameLabel { get; init; } = new(0xF3, 0xE6, 0xCF);

    /// <summary>Сукно в пятне света (левый верхний угол поля).</summary>
    public SKColor FieldLight { get; init; } = new(0xE9, 0xD3, 0xA3);

    /// <summary>Сукно вдали от света (правый нижний угол поля).</summary>
    public SKColor FieldShade { get; init; } = new(0xB9, 0x9B, 0x67);

    /// <summary>Тень шашки на доске; альфа задаёт силу тени.</summary>
    public SKColor CheckerShadow { get; init; } = new(0x00, 0x00, 0x00, 0x70);

    /// <summary>Тонкая кромка пунктов, отделяющая их от сукна.</summary>
    public SKColor PointEdge { get; init; } = new(0x00, 0x00, 0x00, 0x30);

    /// <summary>Фон карточек панели (статус, действия, разделы настроек).</summary>
    public SKColor CardBackground { get; init; } = new(0xFB, 0xF8, 0xF2);

    /// <summary>Фон обычной кнопки и поля выбора под указателем.</summary>
    public SKColor ControlHover { get; init; } = new(0xF1, 0xEA, 0xDC);

    /// <summary>Фон обычной кнопки в момент нажатия.</summary>
    public SKColor ControlPressed { get; init; } = new(0xE6, 0xDC, 0xC9);

    /// <summary>Акцентная кнопка под указателем.</summary>
    public SKColor AccentHover { get; init; } = new(0x2E, 0x7D, 0x32);
}
