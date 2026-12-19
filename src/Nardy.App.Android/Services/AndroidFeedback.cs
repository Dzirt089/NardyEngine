using Android.Content;
using Android.Media;
using Android.OS;
using Microsoft.Extensions.Logging;
using Nardy.App.Android.Logging;
using Nardy.App.Services;

namespace Nardy.App.Android.Services;

/// <summary>
/// Звук и вибрация на Android (D-027): звук — <see cref="AudioTrack"/> в статическом режиме с синтезированным PCM
/// (<see cref="FeedbackSounds"/>), вибрация — короткий <see cref="VibrationEffect"/> (API 26+). Ошибки платформы
/// записываются в журнал и не прерывают партию.
/// </summary>
internal sealed class AndroidFeedback : IGameFeedback, IDisposable
{
    private const int VibrationApi = 26;
    private const long DiceVibrationMs = 25;
    private const long MoveVibrationMs = 12;
    private const long HitVibrationMs = 40;
    private const long VictoryVibrationMs = 120;
    private const long DefeatVibrationMs = 80;

    private readonly Dictionary<FeedbackCue, AudioTrack> _tracks = new();
    private readonly Vibrator? _vibrator;
    private readonly ILogger _logger;

    /// <summary>Создаёт отклик.</summary>
    /// <param name="context">Контекст приложения.</param>
    /// <param name="logger">Журнал.</param>
    public AndroidFeedback(Context context, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(logger);
        _logger = logger;
        var vibrator = context.GetSystemService(Java.Lang.Class.FromType(typeof(Vibrator))) as Vibrator;
        _vibrator = vibrator is { } found && found.HasVibrator ? found : null;
    }

    /// <inheritdoc />
    public bool SupportsSound => true;

    /// <inheritdoc />
    public bool SupportsVibration => _vibrator is not null && OperatingSystem.IsAndroidVersionAtLeast(VibrationApi);

    /// <inheritdoc />
    public void Play(FeedbackCue cue, bool sound, bool vibrate)
    {
        try
        {
            if (sound)
            {
                PlaySound(cue);
            }

            if (vibrate)
            {
                Vibrate(cue);
            }
        }
        catch (Java.Lang.Exception ex)
        {
            AndroidLog.FeedbackFailed(_logger, cue.ToString(), ex.Message ?? ex.GetType().Name);
        }
    }

    /// <summary>Освобождает звуковые дорожки.</summary>
    public void Dispose()
    {
        foreach (var track in _tracks.Values)
        {
            track.Release();
            track.Dispose();
        }

        _tracks.Clear();
    }

    private static long VibrationMs(FeedbackCue cue) => cue switch
    {
        FeedbackCue.Dice => DiceVibrationMs,
        FeedbackCue.Move => MoveVibrationMs,
        FeedbackCue.Hit => HitVibrationMs,
        FeedbackCue.Victory => VictoryVibrationMs,
        _ => DefeatVibrationMs,
    };

    private static AudioTrack CreateTrack(short[] pcm)
    {
        using var attributes = new AudioAttributes.Builder()
            .SetUsage(AudioUsageKind.Game)!
            .SetContentType(AudioContentType.Sonification)!
            .Build()!;
        using var format = new AudioFormat.Builder()
            .SetEncoding(Encoding.Pcm16bit)!
            .SetSampleRate(FeedbackSounds.SampleRate)!
            .SetChannelMask(ChannelOut.Mono)!
            .Build()!;
        var track = new AudioTrack.Builder()
            .SetAudioAttributes(attributes)!
            .SetAudioFormat(format)!
            .SetTransferMode(AudioTrackMode.Static)!
            .SetBufferSizeInBytes(pcm.Length * sizeof(short))!
            .Build()!;
        track.Write(pcm, 0, pcm.Length);
        return track;
    }

    private void PlaySound(FeedbackCue cue)
    {
        if (!_tracks.TryGetValue(cue, out var track))
        {
            track = CreateTrack(FeedbackSounds.Pcm(cue));
            _tracks[cue] = track;
        }
        else
        {
            track.Stop();
            track.ReloadStaticData();
        }

        track.Play();
    }

    private void Vibrate(FeedbackCue cue)
    {
        // Анализатор CA1416 распознаёт проверку версии только с литералом: 26 = VibrationApi.
        if (_vibrator is { } vibrator && OperatingSystem.IsAndroidVersionAtLeast(26))
        {
            VibrateOneShot(vibrator, VibrationMs(cue));
        }
    }

    [System.Runtime.Versioning.SupportedOSPlatform("android26.0")]
    private static void VibrateOneShot(Vibrator vibrator, long milliseconds)
    {
        using var effect = VibrationEffect.CreateOneShot(milliseconds, VibrationEffect.DefaultAmplitude);
        vibrator.Vibrate(effect);
    }
}
