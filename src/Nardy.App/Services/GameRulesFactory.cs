namespace Nardy.App.Services;

/// <summary>
/// Создаёт правила варианта для партии в приложении. Короткие нарды — с проходом через закрытый пункт (D-010);
/// длинные — геометрия D-008. Вариант выбирается по таблице, без ветвлений.
/// </summary>
public sealed class GameRulesFactory
{
    private static readonly Dictionary<NardyVariant, Func<IRules>> Factories = new()
    {
        [NardyVariant.Short] = () => new ShortRules(closedPointBlocksPassage: false),
        [NardyVariant.Long] = () => new LongRules(),
    };

    /// <summary>Создаёт правила для варианта.</summary>
    /// <param name="variant">Вариант нард.</param>
    /// <returns>Правила варианта.</returns>
    /// <exception cref="DomainException">Для варианта нет правил.</exception>
    public IRules Create(NardyVariant variant)
    {
        ArgumentNullException.ThrowIfNull(variant);
        return Factories.TryGetValue(variant, out var factory)
            ? factory()
            : throw new DomainException($"Для варианта нард «{variant.Name}» нет правил в приложении.");
    }
}
