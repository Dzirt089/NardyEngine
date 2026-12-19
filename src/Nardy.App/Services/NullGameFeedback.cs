namespace Nardy.App.Services;

/// <summary>Без отклика: по умолчанию в App, в тестах и режимах --smoke/--render.</summary>
public sealed class NullGameFeedback : IGameFeedback
{
    /// <inheritdoc />
    public bool SupportsSound => false;

    /// <inheritdoc />
    public bool SupportsVibration => false;

    /// <inheritdoc />
    public void Play(FeedbackCue cue, bool sound, bool vibrate)
    {
        // Платформа без отклика: сигнал намеренно не подаётся.
    }
}
