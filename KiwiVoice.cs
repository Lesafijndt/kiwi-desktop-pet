using System;
using System.IO;
using System.Text;

internal static class KiwiVoice
{
    public static MemoryStream Create()
    {
        const int rate = 24000;
        const int samples = 2 * rate;
        var stream = new MemoryStream(44 + samples * 2);
        using (var writer = new BinaryWriter(stream, Encoding.ASCII, true))
        {
            writer.Write(Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(36 + samples * 2);
            writer.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
            writer.Write(16);
            writer.Write((short)1);
            writer.Write((short)1);
            writer.Write(rate);
            writer.Write(rate * 2);
            writer.Write((short)2);
            writer.Write((short)16);
            writer.Write(Encoding.ASCII.GetBytes("data"));
            writer.Write(samples * 2);
            double phase = 0;
            for (int i = 0; i < samples; i++)
            {
                double t = i / (double)rate;
                double offset = t < 1.12 ? t - .26 : t - 1.12;
                double progress = offset / (t < 1.12 ? .67 : .53);
                if (progress <= 0 || progress >= 1) { writer.Write((short)0); continue; }
                double f = 1380 + 810 * Math.Sin(progress * Math.PI * .93) + 95 * Math.Sin(offset * 32);
                phase += 2 * Math.PI * f / rate;
                double swell = Motion.Smooth(progress / .22) * (1 - Motion.Smooth((progress - .78) / .22));
                double sample = (Math.Sin(phase) + .24 * Math.Sin(2 * phase) + .055 * Math.Sin(3 * phase)) *
                    swell * (.9 + .1 * Math.Sin(offset * 73));
                writer.Write((short)(sample * 1500));
            }
        }
        stream.Position = 0;
        return stream;
    }
}
