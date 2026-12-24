using System.Media;

namespace PixelToad;

/// <summary>
/// Generates tiny, soft 8-bit chiptune sound effects in memory (zero external files).
/// </summary>
internal sealed class RetroAudio : IDisposable
{
    private const int SampleRate = 22050;
    private readonly byte[] _hopWav;
    private readonly byte[] _croakWav;
    private readonly byte[] _tongueWav;
    private readonly byte[] _slapWav;
    private readonly byte[] _scratchWav;
    private readonly byte[] _yawnWav;

    public bool Enabled { get; set; } = true;

    public RetroAudio()
    {
        _hopWav = BuildSweep(220, 460, 0.085, 0.14, square: false);
        _croakWav = BuildCroak();
        _tongueWav = BuildSweep(320, 920, 0.09, 0.14, square: true);
        _slapWav = BuildPop();
        _scratchWav = BuildScratch();
        _yawnWav = BuildYawn();
    }

    public void PlayHop() => PlayBytes(_hopWav);
    public void PlayCroak() => PlayBytes(_croakWav);
    public void PlayTongue() => PlayBytes(_tongueWav);
    public void PlaySlap() => PlayBytes(_slapWav);
    public void PlayScratch() => PlayBytes(_scratchWav);
    public void PlayYawn() => PlayBytes(_yawnWav);

    private void PlayBytes(byte[] wav)
    {
        if (!Enabled) return;
        try
        {
            // Fire-and-forget on thread pool so UI loop never stalls
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    using var ms = new MemoryStream(wav, writable: false);
                    using var sp = new SoundPlayer(ms);
                    sp.PlaySync();
                }
                catch
                {
                    // Ignore audio device errors
                }
            });
        }
        catch
        {
            // Ignore
        }
    }

    private static byte[] BuildSweep(double f0, double f1, double durationSec, double volume, bool square)
    {
        int count = (int)(SampleRate * durationSec);
        short[] samples = new short[count];
        double phase = 0;
        for (int i = 0; i < count; i++)
        {
            double t = (double)i / count;
            double freq = f0 + (f1 - f0) * t * t;
            phase += 2 * Math.PI * freq / SampleRate;
            double env = Math.Sin(Math.PI * t);
            double wave = square ? Math.Sign(Math.Sin(phase)) * 0.65 : Math.Sin(phase);
            samples[i] = (short)(wave * env * volume * short.MaxValue);
        }
        return EncodeWav(samples);
    }

    private static byte[] BuildCroak()
    {
        // Cute low two-pulse ribbit
        double durationSec = 0.18;
        int count = (int)(SampleRate * durationSec);
        short[] samples = new short[count];
        double phase = 0;
        for (int i = 0; i < count; i++)
        {
            double t = (double)i / count;
            double pulse = (t < 0.42) ? Math.Sin(Math.PI * (t / 0.42)) : (t > 0.52 ? Math.Sin(Math.PI * ((t - 0.52) / 0.48)) : 0);
            double freq = 135 + 85 * t + 18 * Math.Sin(2 * Math.PI * 38 * t);
            phase += 2 * Math.PI * freq / SampleRate;
            double wave = (Math.Sin(phase) + 0.35 * Math.Sign(Math.Sin(phase))) * 0.7;
            samples[i] = (short)(wave * pulse * 0.16 * short.MaxValue);
        }
        return EncodeWav(samples);
    }

    private static byte[] BuildPop()
    {
        int count = (int)(SampleRate * 0.065);
        short[] samples = new short[count];
        double phase = 0;
        for (int i = 0; i < count; i++)
        {
            double t = (double)i / count;
            double freq = 700 * (1 - 0.65 * t);
            phase += 2 * Math.PI * freq / SampleRate;
            double env = Math.Pow(1 - t, 1.8);
            samples[i] = (short)(Math.Sin(phase) * env * 0.18 * short.MaxValue);
        }
        return EncodeWav(samples);
    }

    private static byte[] BuildScratch()
    {
        int count = (int)(SampleRate * 0.07);
        short[] samples = new short[count];
        var rng = new Random(42);
        for (int i = 0; i < count; i++)
        {
            double t = (double)i / count;
            double env = Math.Sin(Math.PI * t);
            double noise = (rng.NextDouble() * 2 - 1) * 0.5;
            double tone = Math.Sin(2 * Math.PI * (520 + 200 * t) * i / SampleRate) * 0.5;
            samples[i] = (short)((noise * 0.45 + tone * 0.55) * env * 0.07 * short.MaxValue);
        }
        return EncodeWav(samples);
    }

    private static byte[] BuildYawn()
    {
        // Cute soft sleepy frog squeak-yawn (gentle rise then slow cozy downward sigh)
        double durationSec = 0.42;
        int count = (int)(SampleRate * durationSec);
        short[] samples = new short[count];
        double phase = 0;
        for (int i = 0; i < count; i++)
        {
            double t = (double)i / count;
            double freq = t < 0.25
                ? 320 + 200 * (t / 0.25)
                : 520 - 280 * ((t - 0.25) / 0.75);
            phase += 2 * Math.PI * freq / SampleRate;
            double env = Math.Sin(Math.PI * t) * (1.0 - 0.25 * t);
            double wave = Math.Sin(phase) * 0.8 + Math.Sin(phase * 2) * 0.2;
            samples[i] = (short)(wave * env * 0.12 * short.MaxValue);
        }
        return EncodeWav(samples);
    }

    private static byte[] EncodeWav(short[] samples)
    {
        using var ms = new MemoryStream(44 + samples.Length * 2);
        using var bw = new BinaryWriter(ms);
        int dataSize = samples.Length * 2;
        bw.Write("RIFF"u8);
        bw.Write(36 + dataSize);
        bw.Write("WAVE"u8);
        bw.Write("fmt "u8);
        bw.Write(16);          // PCM chunk size
        bw.Write((short)1);    // PCM format
        bw.Write((short)1);    // Mono
        bw.Write(SampleRate);
        bw.Write(SampleRate * 2);
        bw.Write((short)2);    // Block align
        bw.Write((short)16);   // Bits per sample
        bw.Write("data"u8);
        bw.Write(dataSize);
        foreach (short s in samples)
            bw.Write(s);
        return ms.ToArray();
    }

    public void Dispose()
    {
    }
}
