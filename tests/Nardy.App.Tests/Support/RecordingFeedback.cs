using Nardy.App.Services;

namespace Nardy.App.Tests.Support;

/// <summary>Отклик, который запоминает сигналы вместо звука и вибрации.</summary>
internal sealed class RecordingFeedback : IGameFeedback
{
    private readonly List<(FeedbackCue Cue, bool Sound, bool Vibrate)> _played = new();

    public bool SupportsSound => true;

    public bool SupportsVibration => true;

    public IReadOnlyList<(FeedbackCue Cue, bool Sound, bool Vibrate)> Played => _played;

    public IReadOnlyList<FeedbackCue> Cues => _played.Select(item => item.Cue).ToList();

    public void Play(FeedbackCue cue, bool sound, bool vibrate) => _played.Add((cue, sound, vibrate));

    public void Clear() => _played.Clear();
}
