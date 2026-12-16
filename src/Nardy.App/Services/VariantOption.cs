namespace Nardy.App.Services;

/// <summary>Вариант нард для списка выбора: сам вариант и название на русском.</summary>
/// <param name="Variant">Вариант нард.</param>
/// <param name="Title">Название для интерфейса.</param>
public sealed record VariantOption(NardyVariant Variant, string Title);
