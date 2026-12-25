namespace Nardy.App.ViewModels;

/// <summary>Стрелка подсказки наставника на доске: откуда и куда идёт шаг (спека 18, §2.1).</summary>
/// <param name="FromNumber">Номер пункта или <see cref="Bar"/>.</param>
/// <param name="ToNumber">Номер пункта или <see cref="Home"/>.</param>
public sealed record HintArrow(int FromNumber, int ToNumber)
{
    /// <summary>Шаг начинается с бара.</summary>
    public const int Bar = -1;

    /// <summary>Шаг выбрасывает шашку в дом.</summary>
    public const int Home = 0;

    /// <summary>Стрелка для шага хода.</summary>
    /// <param name="move">Шаг.</param>
    /// <returns>Стрелка.</returns>
    public static HintArrow From(Move move) =>
        new(move.IsBarEntry ? Bar : move.From.Number, move.IsBearOff ? Home : move.To.Number);

    /// <summary>
    /// Сливает последовательные шаги одной шашки в одну стрелку (спека 38): если конец предыдущей стрелки
    /// совпадает с началом следующей, остаётся стрелка от исходного пункта до конечного. Разные шашки не сливаются.
    /// </summary>
    /// <param name="arrows">Стрелки шагов по порядку.</param>
    /// <returns>Стрелки без лишних промежуточных точек.</returns>
    public static IReadOnlyList<HintArrow> Chain(IReadOnlyList<HintArrow> arrows)
    {
        ArgumentNullException.ThrowIfNull(arrows);
        if (arrows.Count == 0)
        {
            return Array.Empty<HintArrow>();
        }

        var result = new List<HintArrow>(arrows.Count) { arrows[0] };
        for (var index = 1; index < arrows.Count; index++)
        {
            var next = arrows[index];
            var last = result[^1];
            if (last.ToNumber != Home && next.FromNumber != Bar && last.ToNumber == next.FromNumber)
            {
                result[^1] = new HintArrow(last.FromNumber, next.ToNumber);
            }
            else
            {
                result.Add(next);
            }
        }

        return result.AsReadOnly();
    }
}
