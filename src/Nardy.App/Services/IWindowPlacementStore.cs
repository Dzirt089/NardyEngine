namespace Nardy.App.Services;

/// <summary>Хранилище положения окна Desktop (спека 21, §4).</summary>
public interface IWindowPlacementStore
{
    /// <summary>Загружает сохранённое положение окна.</summary>
    /// <returns>Положение или отказ с причиной.</returns>
    Result<WindowPlacement> Load();

    /// <summary>Сохраняет положение окна.</summary>
    /// <param name="placement">Положение.</param>
    /// <returns>Итог записи.</returns>
    Result Save(WindowPlacement placement);
}
