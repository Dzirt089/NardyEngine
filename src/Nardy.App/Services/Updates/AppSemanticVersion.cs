using System.Globalization;

namespace Nardy.App.Services.Updates;

/// <summary>Версия приложения в формате SemVer: major.minor.patch с необязательными prerelease и build.</summary>
public readonly record struct AppSemanticVersion : IComparable<AppSemanticVersion>
{
    /// <summary>Создаёт версию.</summary>
    /// <param name="major">Старшая часть.</param>
    /// <param name="minor">Младшая часть.</param>
    /// <param name="patch">Патч.</param>
    /// <param name="prerelease">Префикс предварительной версии без ведущего дефиса.</param>
    public AppSemanticVersion(int major, int minor, int patch, string? prerelease = null)
    {
        Major = major;
        Minor = minor;
        Patch = patch;
        Prerelease = string.IsNullOrWhiteSpace(prerelease) ? null : prerelease;
    }

    /// <summary>Старшая часть версии.</summary>
    public int Major { get; }

    /// <summary>Младшая часть версии.</summary>
    public int Minor { get; }

    /// <summary>Патч.</summary>
    public int Patch { get; }

    /// <summary>Префикс предварительной версии, например <c>preview.10</c>; <see langword="null"/> для стабильной.</summary>
    public string? Prerelease { get; }

    /// <summary>Разбирает строку версии; допускается ведущая <c>v</c>/<c>V</c> и метаданные <c>+...</c>.</summary>
    /// <param name="text">Строка версии.</param>
    /// <returns>Версия или отказ с русским текстом.</returns>
    public static Result<AppSemanticVersion> Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return Result<AppSemanticVersion>.Fail("Версия не задана.");
        }

        var value = text.Trim();
        if (value.StartsWith('v') || value.StartsWith('V'))
        {
            value = value[1..];
        }

        var plus = value.IndexOf('+', StringComparison.Ordinal);
        if (plus >= 0)
        {
            value = value[..plus];
        }

        string? prerelease = null;
        var dash = value.IndexOf('-', StringComparison.Ordinal);
        if (dash >= 0)
        {
            prerelease = value[(dash + 1)..];
            value = value[..dash];
            if (prerelease.Length == 0)
            {
                return Result<AppSemanticVersion>.Fail($"Некорректная версия: {text}.");
            }
        }

        var parts = value.Split('.', StringSplitOptions.None);
        if (parts.Length is < 1 or > 3)
        {
            return Result<AppSemanticVersion>.Fail($"Некорректная версия: {text}.");
        }

        var numbers = new int[3];
        for (var index = 0; index < parts.Length; index++)
        {
            if (!int.TryParse(parts[index], NumberStyles.None, CultureInfo.InvariantCulture, out var number) || number < 0)
            {
                return Result<AppSemanticVersion>.Fail($"Некорректная версия: {text}.");
            }

            numbers[index] = number;
        }

        return Result<AppSemanticVersion>.Ok(new AppSemanticVersion(numbers[0], numbers[1], numbers[2], prerelease));
    }

    /// <inheritdoc />
    public int CompareTo(AppSemanticVersion other)
    {
        var core = Major.CompareTo(other.Major);
        if (core != 0)
        {
            return core;
        }

        core = Minor.CompareTo(other.Minor);
        if (core != 0)
        {
            return core;
        }

        core = Patch.CompareTo(other.Patch);
        if (core != 0)
        {
            return core;
        }

        if (Prerelease is null && other.Prerelease is null)
        {
            return 0;
        }

        if (Prerelease is null)
        {
            return 1;
        }

        if (other.Prerelease is null)
        {
            return -1;
        }

        var left = Prerelease.Split('.');
        var right = other.Prerelease.Split('.');
        for (var index = 0; index < Math.Min(left.Length, right.Length); index++)
        {
            var leftNumeric = int.TryParse(left[index], NumberStyles.None, CultureInfo.InvariantCulture, out var leftNumber);
            var rightNumeric = int.TryParse(right[index], NumberStyles.None, CultureInfo.InvariantCulture, out var rightNumber);
            int result;
            if (leftNumeric && rightNumeric)
            {
                result = leftNumber.CompareTo(rightNumber);
            }
            else if (leftNumeric != rightNumeric)
            {
                result = leftNumeric ? -1 : 1;
            }
            else
            {
                result = string.Compare(left[index], right[index], StringComparison.Ordinal);
            }

            if (result != 0)
            {
                return Math.Sign(result);
            }
        }

        return left.Length.CompareTo(right.Length);
    }

    /// <summary>Оператор «больше».</summary>
    /// <param name="left">Левая версия.</param>
    /// <param name="right">Правая версия.</param>
    /// <returns>Истина, если левая версия новее.</returns>
    public static bool operator >(AppSemanticVersion left, AppSemanticVersion right) => left.CompareTo(right) > 0;

    /// <summary>Оператор «меньше».</summary>
    /// <param name="left">Левая версия.</param>
    /// <param name="right">Правая версия.</param>
    /// <returns>Истина, если левая версия старее.</returns>
    public static bool operator <(AppSemanticVersion left, AppSemanticVersion right) => left.CompareTo(right) < 0;

    /// <summary>Оператор «больше или равно».</summary>
    /// <param name="left">Левая версия.</param>
    /// <param name="right">Правая версия.</param>
    /// <returns>Истина, если левая версия не старее правой.</returns>
    public static bool operator >=(AppSemanticVersion left, AppSemanticVersion right) => left.CompareTo(right) >= 0;

    /// <summary>Оператор «меньше или равно».</summary>
    /// <param name="left">Левая версия.</param>
    /// <param name="right">Правая версия.</param>
    /// <returns>Истина, если левая версия не новее правой.</returns>
    public static bool operator <=(AppSemanticVersion left, AppSemanticVersion right) => left.CompareTo(right) <= 0;

    /// <inheritdoc />
    public override string ToString()
    {
        var core = Patch == 0
            ? string.Create(CultureInfo.InvariantCulture, $"{Major}.{Minor}")
            : string.Create(CultureInfo.InvariantCulture, $"{Major}.{Minor}.{Patch}");
        return Prerelease is null ? core : string.Create(CultureInfo.InvariantCulture, $"{core}-{Prerelease}");
    }
}
