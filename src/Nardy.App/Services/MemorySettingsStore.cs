namespace Nardy.App.Services;

/// <summary>Хранилище в памяти: значение по умолчанию в App, для тестов и режимов --smoke/--render (файловую систему пользователя не трогает).</summary>
public sealed class MemorySettingsStore : ISettingsStore
{
    private AppSettings? _current;

    /// <inheritdoc />
    public Result<AppSettings> Load() =>
        _current is null ? Result<AppSettings>.Fail("Настройки ещё не сохранялись.") : Result<AppSettings>.Ok(_current);

    /// <inheritdoc />
    public Result Save(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        _current = settings;
        return Result.Ok();
    }
}
