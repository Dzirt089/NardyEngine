namespace Nardy.App.Tests.Support;

/// <summary>Часы с заданным моментом и поясом: время в тестах не зависит от машины.</summary>
internal sealed class FixedTimeProvider : TimeProvider
{
    private readonly DateTimeOffset _now;
    private readonly TimeZoneInfo _zone;

    /// <param name="now">Текущий момент.</param>
    /// <param name="zone">Местный пояс; по умолчанию UTC.</param>
    public FixedTimeProvider(DateTimeOffset now, TimeZoneInfo? zone = null)
    {
        _now = now;
        _zone = zone ?? TimeZoneInfo.Utc;
    }

    public override TimeZoneInfo LocalTimeZone => _zone;

    public override DateTimeOffset GetUtcNow() => _now;
}
