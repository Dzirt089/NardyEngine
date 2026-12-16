using Nardy.App.Services;

namespace Nardy.App.Tests.Support;

/// <summary>Хранилище, которое всегда отказывает: так проверяется, что отказ настроек не ломает модель.</summary>
internal sealed class FailingSettingsStore : ISettingsStore
{
    public int SaveAttempts { get; private set; }

    public Result<AppSettings> Load() => Result<AppSettings>.Fail("Нет доступа к настройкам.");

    public Result Save(AppSettings settings)
    {
        SaveAttempts++;
        return Result.Fail("Нет доступа к настройкам.");
    }
}
