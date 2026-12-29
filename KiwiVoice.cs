using System;
using System.IO;
using System.Text;

internal enum ChirpKind { Call, Happy, Hop, Sad, FocusDone, Sleepy }

internal static class KiwiVoice
{
    private const int Rate = 24000;

    public static MemoryStream Create()
    {
        return Create(ChirpKind.Call);
    }

    public static MemoryStream Create(ChirpKind kind)
    {
        switch (kind)
        {
            case ChirpKind.Happy: return RenderHappy();
            case ChirpKind.Hop: return RenderHop();
            case ChirpKind.Sad: return RenderSad();
            case ChirpKind.FocusDone: return RenderFocusDone();
            case ChirpKind.Sleepy: return RenderSleepy();
            default: return RenderCall();
        }
    }

    private static MemoryStream RenderCall()
    {
        int samples = 2 * Rate;
        return Synthesize(samples, delegate(double t, ref double phase)
        {
            double offset = t < 1.12 ? t - 0.26 : t - 1.12;
            double progress = offset / (t < 1.12 ? 0.67 : 0.53);
            if (progress <= 0 || progress >= 1) return 0;
            double f = 1380 + 810 * Math.Sin(progress * Math.PI * 0.93) + 95 * Math.Sin(offset * 32);
            phase += 2 * Math.PI * f / Rate;
            double swell = Motion.Smooth(progress / 0.22) * (1 - Motion.Smooth((progress - 0.78) / 0.22));
            return (Math.Sin(phase) + 0.24 * Math.Sin(2 * phase) + 0.055 * Math.Sin(3 * phase)) *
                swell * (0.9 + 0.1 * Math.Sin(offset * 73)) * 0.12;
        });
    }

    private static MemoryStream RenderHappy()
    {
        int samples = (int)(0.58 * Rate);
        return Synthesize(samples, delegate(double t, ref double phase)
        {
            double noteLen = 0.14;
            int idx = (int)(t / noteLen);
            if (idx > 2) return 0;
            double p = (t - idx * noteLen) / noteLen;
            double baseFreq = idx == 0 ? 1520 : idx == 1 ? 1860 : 2190;
            double f = baseFreq + 220 * Math.Sin(p * Math.PI) + 45 * Math.Sin(t * 95);
            phase += 2 * Math.PI * f / Rate;
            double env = Motion.Smooth(p / 0.18) * (1 - Motion.Smooth((p - 0.68) / 0.32));
            return (Math.Sin(phase) + 0.20 * Math.Sin(2 * phase)) * env * 0.11;
        });
    }

    private static MemoryStream RenderHop()
    {
        int samples = (int)(0.24 * Rate);
        return Synthesize(samples, delegate(double t, ref double phase)
        {
            double p = t / 0.22;
            if (p >= 1) return 0;
            double f = 980 + 780 * Motion.Smooth(p);
            phase += 2 * Math.PI * f / Rate;
            double env = Motion.Smooth(p / 0.15) * (1 - Motion.Smooth((p - 0.45) / 0.55));
            return (Math.Sin(phase) + 0.15 * Math.Sin(2 * phase)) * env * 0.11;
        });
    }

    private static MemoryStream RenderSad()
    {
        int samples = (int)(0.85 * Rate);
        return Synthesize(samples, delegate(double t, ref double phase)
        {
            double p = t / 0.80;
            if (p >= 1) return 0;
            double f = 1280 - 440 * Motion.Smooth(p) + 28 * Math.Sin(t * 36);
            phase += 2 * Math.PI * f / Rate;
            double env = Motion.Smooth(p / 0.14) * (1 - Motion.Smooth((p - 0.60) / 0.40));
            return (Math.Sin(phase) + 0.12 * Math.Sin(2 * phase)) * env * 0.10;
        });
    }

    private static MemoryStream RenderFocusDone()
    {
        int samples = (int)(1.15 * Rate);
        double[] notes = new[] { 523.25, 659.25, 783.99, 1046.5 };
        return Synthesize(samples, delegate(double t, ref double phase)
        {
            double total = 0;
            for (int i = 0; i < notes.Length; i++)
            {
                double start = i * 0.16;
                double local = t - start;
                if (local < 0 || local > 0.60) continue;
                double env = Motion.Smooth(local / 0.03) * Math.Exp(-local * 5.2);
                double ph = 2 * Math.PI * notes[i] * local;
                total += (Math.Sin(ph) + 0.25 * Math.Sin(2 * ph) + 0.08 * Math.Sin(3 * ph)) * env;
            }
            return total * 0.09;
        });
    }

    private static MemoryStream RenderSleepy()
    {
        int samples = (int)(0.68 * Rate);
        return Synthesize(samples, delegate(double t, ref double phase)
        {
            double p = t / 0.62;
            if (p >= 1) return 0;
            double f = 860 - 150 * Math.Sin(p * Math.PI * 0.85);
            phase += 2 * Math.PI * f / Rate;
            double env = Motion.Smooth(p / 0.28) * (1 - Motion.Smooth((p - 0.55) / 0.45));
            return Math.Sin(phase) * env * 0.075;
        });
    }

    private delegate double SampleFunc(double t, ref double phase);

    private static MemoryStream Synthesize(int samples, SampleFunc sampleAt)
    {
        var stream = new MemoryStream(44 + samples * 2);
        using (var writer = new BinaryWriter(stream, Encoding.ASCII, true))
        {
            writer.Write(Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(36 + samples * 2);
            writer.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
            writer.Write(16);
            writer.Write((short)1);
            writer.Write((short)1);
            writer.Write(Rate);
            writer.Write(Rate * 2);
            writer.Write((short)2);
            writer.Write((short)16);
            writer.Write(Encoding.ASCII.GetBytes("data"));
            writer.Write(samples * 2);
            double phase = 0;
            for (int i = 0; i < samples; i++)
            {
                double v = sampleAt(i / (double)Rate, ref phase);
                if (v > 1) v = 1;
                if (v < -1) v = -1;
                writer.Write((short)(v * 18000));
            }
        }
        stream.Position = 0;
        return stream;
    }
}
