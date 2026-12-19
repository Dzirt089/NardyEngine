using System.Buffers.Binary;

namespace Nardy.App.Services;

/// <summary>
/// Звуки сигналов, синтезированные в коде (D-027): без файлов и пакетов. PCM 16 бит, моно, <see cref="SampleRate"/> Гц.
/// Кубики — три коротких щелчка-шума, ход — деревянный щелчок, сбитие — двойной глухой удар, победа и поражение — арпеджио.
/// </summary>
public static class FeedbackSounds
{
    /// <summary>Частота дискретизации.</summary>
    public const int SampleRate = 22050;

    /// <summary>Размер заголовка WAV.</summary>
    public const int WavHeaderBytes = 44;

    private const double Volume = 0.35;
    private const double MaxSample = short.MaxValue;
    private const int NoiseSeed = 20261219;
    private const double ClickMs = 28;
    private const double DiceGapMs = 70;
    private const int DiceClicks = 3;
    private const double MoveToneHz = 880;
    private const double HitToneHz = 330;
    private const double HitGapMs = 90;
    private const double NoteMs = 110;
    private const double NoiseShare = 0.6;
    private const double ToneShare = 0.7;
    private const double DecayRate = 9;
    private const double NoteDecayRate = 4;
    private static readonly double[] VictoryNotes = { 523.25, 659.25, 783.99, 1046.5 };
    private static readonly double[] DefeatNotes = { 392.0, 329.63, 261.63 };

    /// <summary>Отсчёты сигнала.</summary>
    /// <param name="cue">Сигнал.</param>
    /// <returns>PCM 16 бит.</returns>
    public static short[] Pcm(FeedbackCue cue) => cue switch
    {
        FeedbackCue.Dice => Dice(),
        FeedbackCue.Move => Click(MoveToneHz, NoiseShare / 2),
        FeedbackCue.Hit => Concat(Click(HitToneHz, NoiseShare), Silence(HitGapMs), Click(HitToneHz, NoiseShare)),
        FeedbackCue.Victory => Notes(VictoryNotes),
        FeedbackCue.Defeat => Notes(DefeatNotes),
        _ => Array.Empty<short>(),
    };

    /// <summary>Сигнал в формате WAV (для PlaySound на Windows).</summary>
    /// <param name="cue">Сигнал.</param>
    /// <returns>Байты WAV.</returns>
    public static byte[] Wav(FeedbackCue cue)
    {
        var pcm = Pcm(cue);
        var dataBytes = pcm.Length * sizeof(short);
        var wav = new byte[WavHeaderBytes + dataBytes];
        var span = wav.AsSpan();
        "RIFF"u8.CopyTo(span);
        BinaryPrimitives.WriteInt32LittleEndian(span[4..], WavHeaderBytes - 8 + dataBytes);
        "WAVEfmt "u8.CopyTo(span[8..]);
        BinaryPrimitives.WriteInt32LittleEndian(span[16..], 16);
        BinaryPrimitives.WriteInt16LittleEndian(span[20..], 1);
        BinaryPrimitives.WriteInt16LittleEndian(span[22..], 1);
        BinaryPrimitives.WriteInt32LittleEndian(span[24..], SampleRate);
        BinaryPrimitives.WriteInt32LittleEndian(span[28..], SampleRate * sizeof(short));
        BinaryPrimitives.WriteInt16LittleEndian(span[32..], sizeof(short));
        BinaryPrimitives.WriteInt16LittleEndian(span[34..], 16);
        "data"u8.CopyTo(span[36..]);
        BinaryPrimitives.WriteInt32LittleEndian(span[40..], dataBytes);
        for (var index = 0; index < pcm.Length; index++)
        {
            BinaryPrimitives.WriteInt16LittleEndian(span[(WavHeaderBytes + (index * sizeof(short)))..], pcm[index]);
        }

        return wav;
    }

    private static int Samples(double milliseconds) => (int)(SampleRate * milliseconds / 1000);

    private static short[] Silence(double milliseconds) => new short[Samples(milliseconds)];

    private static short[] Dice()
    {
        var parts = new List<short[]>();
        for (var index = 0; index < DiceClicks; index++)
        {
            parts.Add(Click(MoveToneHz * (1 + (index * 0.25)), NoiseShare));
            parts.Add(Silence(DiceGapMs * (1 - (index * 0.2))));
        }

        return Concat(parts.ToArray());
    }

    private static short[] Click(double toneHz, double noiseShare)
    {
        var noise = new Random(NoiseSeed);
        var samples = new short[Samples(ClickMs)];
        for (var index = 0; index < samples.Length; index++)
        {
            var time = (double)index / SampleRate;
            var envelope = Math.Exp(-DecayRate * index / samples.Length);
            var tone = Math.Sin(2 * Math.PI * toneHz * time) * (1 - noiseShare);
            var hiss = ((noise.NextDouble() * 2) - 1) * noiseShare;
            samples[index] = ToSample((tone + hiss) * envelope);
        }

        return samples;
    }

    private static short[] Notes(IReadOnlyList<double> notes)
    {
        var parts = new List<short[]>();
        foreach (var hz in notes)
        {
            var samples = new short[Samples(NoteMs)];
            for (var index = 0; index < samples.Length; index++)
            {
                var time = (double)index / SampleRate;
                var envelope = Math.Exp(-NoteDecayRate * index / samples.Length);
                samples[index] = ToSample(Math.Sin(2 * Math.PI * hz * time) * envelope * ToneShare);
            }

            parts.Add(samples);
        }

        return Concat(parts.ToArray());
    }

    private static short ToSample(double value) => (short)Math.Clamp(value * Volume * MaxSample, short.MinValue, short.MaxValue);

    private static short[] Concat(params short[][] parts)
    {
        var result = new short[parts.Sum(part => part.Length)];
        var offset = 0;
        foreach (var part in parts)
        {
            part.CopyTo(result, offset);
            offset += part.Length;
        }

        return result;
    }
}
