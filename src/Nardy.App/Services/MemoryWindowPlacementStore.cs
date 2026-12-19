namespace Nardy.App.Services;

/// <summary>Хранилище положения окна в памяти (тесты, `--smoke`, `--render`; спека 21, §4).</summary>
public sealed class MemoryWindowPlacementStore : IWindowPlacementStore
{
    private WindowPlacement? _placement;

    /// <inheritdoc />
    public Result<WindowPlacement> Load() =>
        _placement is { } value
            ? Result<WindowPlacement>.Ok(value)
            : Result<WindowPlacement>.Fail("Положение окна ещё не сохранено.");

    /// <inheritdoc />
    public Result Save(WindowPlacement placement)
    {
        ArgumentNullException.ThrowIfNull(placement);
        _placement = placement;
        return Result.Ok();
    }
}
