namespace Nardy.App.Services;

/// <summary>Сигнал отклика: звук и (или) вибрация.</summary>
public enum FeedbackCue
{
    /// <summary>Бросок кубиков.</summary>
    Dice,

    /// <summary>Шаг шашки.</summary>
    Move,

    /// <summary>Шашка соперника сбита.</summary>
    Hit,

    /// <summary>Победа человека.</summary>
    Victory,

    /// <summary>Поражение человека.</summary>
    Defeat,
}
