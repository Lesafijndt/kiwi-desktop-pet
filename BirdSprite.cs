using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

internal sealed class BirdSprite
{
    public const int BodyWidth = 168, BodyHeight = 140, PadX = 23, PadY = 16;
    public const int Width = BodyWidth + 2 * PadX, Height = BodyHeight + 2 * PadY;
    private const double Density = 1.5;
    private const int PixelsWide = Width * 3 / 2, PixelsHigh = Height * 3 / 2;
    private const int PixelPadX = PadX * 3 / 2, PixelPadY = PadY * 3 / 2;
    private const int PivotX = 121, PivotY = 75;
    private const double EyeX = 131.2, EyeY = 51.8;
    private readonly int[] open = new int[PixelsWide * PixelsHigh];
    private readonly int[] closed = new int[PixelsWide * PixelsHigh];
    private readonly int[] frame = new int[PixelsWide * PixelsHigh];
    private readonly float[] head = new float[PixelsWide * PixelsHigh];
    private readonly float[] footA = new float[PixelsWide * PixelsHigh];
    private readonly float[] footB = new float[PixelsWide * PixelsHigh];
    private readonly float[] claws = new float[PixelsWide * PixelsHigh];
    private readonly float[] featherWave = new float[PixelsWide * PixelsHigh];
    private readonly WriteableBitmap bitmap = new WriteableBitmap(PixelsWide, PixelsHigh, 144, 144, PixelFormats.Pbgra32, null);
    private Pose lastPose;
    private bool hasRendered;
    public BitmapSource Image { get { return bitmap; } }

    public BirdSprite(BitmapSource source)
    {
        var scaled = new TransformedBitmap(source,
            new ScaleTransform(BodyWidth * Density / source.PixelWidth, BodyHeight * Density / source.PixelHeight));
        var converted = new FormatConvertedBitmap(scaled, PixelFormats.Pbgra32, null, 0);
        int w = Math.Min(converted.PixelWidth, BodyWidth * 3 / 2);
        int h = Math.Min(converted.PixelHeight, BodyHeight * 3 / 2);
        var pixels = new int[w * h];
        converted.CopyPixels(new Int32Rect(0, 0, w, h), pixels, w * 4, 0);
        for (int y = 0; y < h; y++)
            Array.Copy(pixels, y * w, open, (y + PixelPadY) * PixelsWide + PixelPadX, w);
        Array.Copy(open, closed, open.Length);

        for (int y = 0; y < PixelsHigh; y++)
        {
            for (int x = 0; x < PixelsWide; x++)
            {
                int i = y * PixelsWide + x;
                double lx = x / Density, ly = y / Density;
                double nx = (lx - PadX) / BodyWidth;
                double ny = (ly - PadY) / BodyHeight;
                double front = Motion.Smooth((nx - .36) / .40);
                double lower = 1 - Motion.Smooth((ny - (.53 + .40 * nx)) / .15);
                head[i] = (float)(front * lower);

                double legs = Motion.Smooth((ny - .74) / .17);
                double near = Motion.Smooth((nx - .295) / .085);
                footA[i] = (float)(legs * (1 - near));
                footB[i] = (float)(legs * near);
                claws[i] = (float)Motion.Smooth((ny - .88) / .105);
                featherWave[i] = (float)((1 - front) * (1 - legs) * Math.Sin((nx * 1.2 + ny) * 14));

                double ex = (lx - EyeX) / 5.5, ey = (ly - EyeY) / 5.25;
                double blend = 1 - Motion.Smooth((ex * ex + ey * ey - .54) / .69);
                if (blend <= 0 || y + 14 >= PixelsHigh) continue;
                int feather = open[(y + 14) * PixelsWide + x - 2];
                int shut = Mix(open[i], feather, (int)(blend * 256));
                double line = Math.Abs(ly - (EyeY + .5 - .92 * ex * ex));
                double ink = (1 - Motion.Smooth((line - .18) / 1.05)) * (1 - Motion.Smooth((Math.Abs(ex) - .60) / .32));
                closed[i] = Mix(shut, unchecked((int)0xff432512), (int)(ink * 220));
            }
        }
    }

    private static bool SameWarp(Pose a, Pose b)
    {
        return Math.Abs(a.HeadAngle - b.HeadAngle) < 1e-4 &&
            Math.Abs(a.HeadX - b.HeadX) < 1e-4 &&
            Math.Abs(a.HeadY - b.HeadY) < 1e-4 &&
            Math.Abs(a.Eyes - b.Eyes) < 1e-4 &&
            Math.Abs(a.Jaw - b.Jaw) < 1e-4 &&
            Math.Abs(a.Plumage - b.Plumage) < 1e-4 &&
            Math.Abs(a.FootAX - b.FootAX) < 1e-4 &&
            Math.Abs(a.FootAY - b.FootAY) < 1e-4 &&
            Math.Abs(a.FootBX - b.FootBX) < 1e-4 &&
            Math.Abs(a.FootBY - b.FootBY) < 1e-4 &&
            Math.Abs(a.ToeA - b.ToeA) < 1e-4 &&
            Math.Abs(a.ToeB - b.ToeB) < 1e-4;
    }

    public void Render(Pose p)
    {
        if (hasRendered && SameWarp(lastPose, p)) return;
        lastPose = p;
        hasRendered = true;
        double cos = Math.Cos(-p.HeadAngle) - 1, sin = Math.Sin(-p.HeadAngle);
        int eye = (int)(256 * p.Eyes);
        double hx = p.HeadX * Density, hy = p.HeadY * Density;
        double ax = p.FootAX * Density, bx = p.FootBX * Density;
        double ay = p.FootAY * Density, by = p.FootBY * Density;
        double ta = p.ToeA * Density, tb = p.ToeB * Density;
        double feather = p.Plumage * 1.9 * Density;
        int i = 0;
        for (int y = 0; y < PixelsHigh; y++)
        {
            for (int x = 0; x < PixelsWide; x++, i++)
            {
                double w = head[i];
                double dx = x - PivotX * Density - w * hx, dy = y - PivotY * Density - w * hy;
                double a = footA[i], b = footB[i], toe = claws[i];
                double feetX = a * ax + b * bx;
                double feetY = a * (ay + toe * ta) + b * (by + toe * tb);
                double fromX = x + w * (cos * dx - sin * dy - hx) - feetX;
                double fromY = y + w * (sin * dx + cos * dy - hy) - feetY + featherWave[i] * feather;
                // The bill can reach the floor, but its warp must never sample the source toes.
                if (w > .001 && fromY > (PadY + BodyHeight * .77) * Density &&
                    fromX < (PadX + BodyWidth * .66) * Density)
                {
                    fromX = x - feetX;
                    fromY = y - feetY;
                }
                if (p.Jaw > .01 && fromX > 152 * Density && fromY > 59 * Density)
                {
                    double bill = fromX / Density - 152;
                    double line = (62 + .47 * bill + .011 * bill * bill) * Density;
                    if (fromY >= line)
                    {
                        fromY -= p.Jaw * 3.3 * Motion.Smooth(bill / 30) * Density;
                        if (fromY < line) { frame[i] = 0; continue; }
                    }
                }
                if (fromX < 0 || fromX >= PixelsWide - 1 || fromY < 0 || fromY >= PixelsHigh - 1)
                { frame[i] = 0; continue; }
                int sx = (int)fromX, sy = (int)fromY;
                int fx = (int)((fromX - sx) * 256), fy = (int)((fromY - sy) * 256);
                int index = sy * PixelsWide + sx;
                int value = Sample(open, index, fx, fy);
                if (eye > 0 && Math.Abs(fromX - EyeX * Density) < 6.6 * Density &&
                    Math.Abs(fromY - EyeY * Density) < 6.5 * Density)
                    value = Mix(value, Sample(closed, index, fx, fy), eye);
                frame[i] = value;
            }
        }
        bitmap.WritePixels(new Int32Rect(0, 0, PixelsWide, PixelsHigh), frame, PixelsWide * 4, 0);
    }

    private static int Sample(int[] pixels, int i, int fx, int fy)
    {
        int a = pixels[i], b = pixels[i + 1], c = pixels[i + PixelsWide], d = pixels[i + PixelsWide + 1];
        if ((a | b | c | d) == 0) return 0;
        return Mix(Mix(a, b, fx), Mix(c, d, fx), fy);
    }

    private static int Mix(int a, int b, int weight)
    {
        if (a == b || weight == 0) return a;
        unchecked
        {
            uint ua = (uint)a, ub = (uint)b, w = (uint)weight, inv = 256u - w;
            const uint mask = 0x00ff00ffu;
            uint low = ((ua & mask) * inv + (ub & mask) * w) >> 8;
            uint high = (((ua >> 8) & mask) * inv + ((ub >> 8) & mask) * w) >> 8;
            return (int)((low & mask) | ((high & mask) << 8));
        }
    }
}
