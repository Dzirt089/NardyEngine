namespace Nardy.App.Services;

/// <summary>История в памяти: значение по умолчанию в App, для тестов и режимов --smoke/--render.</summary>
public sealed class MemoryGameHistoryStore : IGameHistoryStore
{
    private IReadOnlyList<GameRecord> _records = Array.Empty<GameRecord>();

    /// <inheritdoc />
    public IReadOnlyList<GameRecord> Load() => _records;

    /// <inheritdoc />
    public Result Append(GameRecord record)
    {
        _records = GameHistory.Append(_records, record);
        return Result.Ok();
    }
}
