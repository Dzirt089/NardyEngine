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
}
