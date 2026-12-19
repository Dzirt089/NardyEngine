namespace Nardy.App.Services;

/// <summary>Звук и вибрация платформы (спека 20). Реализации — в головах Desktop и Android, по умолчанию — без отклика.</summary>
public interface IGameFeedback
{
    /// <summary>Умеет ли платформа звук.</summary>
    bool SupportsSound { get; }

    /// <summary>Умеет ли платформа вибрацию.</summary>
    bool SupportsVibration { get; }

    /// <summary>Подаёт сигнал.</summary>
    /// <param name="cue">Сигнал.</param>
    /// <param name="sound">Играть звук.</param>
    /// <param name="vibrate">Вибрировать.</param>
    void Play(FeedbackCue cue, bool sound, bool vibrate);
}
