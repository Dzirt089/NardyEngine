namespace Nardy.App.Services;

/// <summary>Тема для списка выбора: сама тема и подпись.</summary>
/// <param name="Theme">Тема оформления.</param>
/// <param name="Title">Подпись для интерфейса.</param>
public sealed record ThemeOption(AppTheme Theme, string Title);
