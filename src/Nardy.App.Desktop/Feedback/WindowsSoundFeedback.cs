using System.Runtime.InteropServices;
using Nardy.App.Services;

namespace Nardy.App.Desktop.Feedback;

/// <summary>
/// Звук на Windows через winmm <c>PlaySound</c> из памяти (D-027): без пакетов NuGet. Буферы WAV закреплены в памяти
/// на всё время работы, потому что асинхронное проигрывание читает их после возврата из вызова. Вибрации на ПК нет.
/// </summary>
internal sealed class WindowsSoundFeedback : IGameFeedback, IDisposable
{
    private const uint SndAsync = 0x0001;
    private const uint SndNoDefault = 0x0002;
    private const uint SndMemory = 0x0004;

    private readonly Dictionary<FeedbackCue, GCHandle> _sounds = new();

    /// <inheritdoc />
    public bool SupportsSound => OperatingSystem.IsWindows();

    /// <inheritdoc />
    public bool SupportsVibration => false;

    /// <inheritdoc />
    public void Play(FeedbackCue cue, bool sound, bool vibrate)
    {
        if (!sound || !OperatingSystem.IsWindows())
        {
            return;
        }

        if (!_sounds.TryGetValue(cue, out var handle))
        {
            handle = GCHandle.Alloc(FeedbackSounds.Wav(cue), GCHandleType.Pinned);
            _sounds[cue] = handle;
        }

        // Возврат false — звук не сыгран (нет устройства вывода); партия от этого не зависит.
        _ = PlaySound(handle.AddrOfPinnedObject(), IntPtr.Zero, SndMemory | SndAsync | SndNoDefault);
    }

    /// <summary>Останавливает звук и освобождает закреплённые буферы.</summary>
    public void Dispose()
    {
        if (OperatingSystem.IsWindows())
        {
            _ = PlaySound(IntPtr.Zero, IntPtr.Zero, 0);
        }

        foreach (var handle in _sounds.Values)
        {
            handle.Free();
        }

        _sounds.Clear();
    }

    [DllImport("winmm.dll", EntryPoint = "PlaySoundW", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PlaySound(IntPtr sound, IntPtr module, uint flags);
}
