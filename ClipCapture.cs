using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

internal sealed partial class KiwiWindow
{
    internal static int Record(string ffmpeg, string audio, string output)
    {
        var petWindow = new KiwiWindow(null, false);
        petWindow.scene.Measure(new Size(PetWidth, PetHeight));
        petWindow.scene.Arrange(new Rect(0, 0, PetWidth, PetHeight));
        petWindow.scene.UpdateLayout();
        new PortraitClip(petWindow).Export(ffmpeg, audio, output);
        return 0;
    }

    private sealed class PortraitClip
    {
        private const int Fps = 30, Frames = 648, PixelWidth = 720, PixelHeight = 1280;
        private const int W = 720, H = 1280;
        private readonly KiwiWindow window;
        private readonly DrawingVisual visual = new DrawingVisual();
        private readonly RenderTargetBitmap birdView = new RenderTargetBitmap(
            (int)PetWidth * 3 / 2, (int)PetHeight * 3 / 2, 144, 144, PixelFormats.Pbgra32);
        private readonly Typeface heavy = new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal,
            FontWeights.Black, FontStretches.Normal);
        private readonly Typeface medium = new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal,
            FontWeights.SemiBold, FontStretches.Normal);

        private static readonly Brush Cream = Solid(255, 241, 214);
        private static readonly Brush Gold = Solid(255, 192, 115);
        private static readonly Brush Mint = Solid(197, 249, 209);
        private static readonly Brush Moss = Solid(155, 202, 170);
        private static readonly Brush NightStatus = Solid(20, 44, 36);
        private static readonly Brush DayStatus = Solid(65, 41, 29);
        private static readonly Brush DayWall = Wallpaper(Color.FromRgb(155, 106, 59), Color.FromRgb(38, 26, 21), .38);
        private static readonly Brush NightWall = Wallpaper(Color.FromRgb(48, 95, 70), Color.FromRgb(10, 24, 25), .44);
        private static readonly Brush Horizon = new LinearGradientBrush(Color.FromArgb(42, 11, 14, 15),
            Color.FromArgb(130, 10, 18, 15), 90);
        private static readonly Brush Faint = new SolidColorBrush(Color.FromArgb(98, 220, 239, 211));
        private static readonly Pen Fine = new Pen(new SolidColorBrush(Color.FromArgb(32, 247, 253, 227)), 1);
        private static readonly Pen CursorEdge = new Pen(Solid(26, 31, 25), 2.6);
        private static readonly Geometry CursorShape = Geometry.Parse("M 0,0 L 2,25 8,19 14,30 18,28 12,17 21,16 Z");
        private static readonly Brush CornerBlack = new SolidColorBrush(Color.FromArgb(93, 10, 18, 17));
        private static readonly Point[] Dust = MakeDust();
        private static readonly Brush[] NightDust = DustColors(155, 202, 170);
        private static readonly Brush[] DayDust = DustColors(255, 192, 115);

        internal PortraitClip(KiwiWindow window)
        {
            this.window = window;
            RenderOptions.SetBitmapScalingMode(visual, BitmapScalingMode.HighQuality);
        }

        internal void Export(string ffmpeg, string audio, string output)
        {
            var target = new RenderTargetBitmap(PixelWidth, PixelHeight, 96, 96, PixelFormats.Pbgra32);
            var pixels = new byte[PixelWidth * PixelHeight * 4];
            string flags = "-hide_banner -loglevel error -y -f rawvideo -pixel_format bgra -video_size " +
                PixelWidth + "x" + PixelHeight + " -framerate " + Fps + " -i pipe:0 -i " + Quote(audio) +
                " -map 0:v:0 -map 1:a:0 -vf scale=1080:1920:flags=lanczos -c:v libx264 -preset fast" +
                " -crf 17 -pix_fmt yuv420p -c:a aac -b:a 192k -ar 48000 -movflags +faststart -shortest " + Quote(output);
            var start = new ProcessStartInfo(ffmpeg, flags)
            {
                UseShellExecute = false, RedirectStandardInput = true, CreateNoWindow = true
            };
            using (var encode = Process.Start(start))
            {
                Stream pipe = encode.StandardInput.BaseStream;
                for (int i = 0; i < Frames; i++)
                {
                    Draw(i / (double)Fps);
                    target.Clear();
                    target.Render(visual);
                    if (i == 12) SavePreview(target, Path.Combine(Path.GetDirectoryName(output), "clip-first.png"));
                    target.CopyPixels(pixels, PixelWidth * 4, 0);
                    pipe.Write(pixels, 0, pixels.Length);
                    if (i % 90 == 89) Console.WriteLine("Rendered " + (i + 1) + " / " + Frames + " frames");
                }
                pipe.Flush();
                encode.StandardInput.Close();
                encode.WaitForExit();
                if (encode.ExitCode != 0) throw new Exception("FFmpeg exit " + encode.ExitCode);
            }
        }

        private void Draw(double t)
        {
            bool day = t < 3.4;
            Brush accent = day ? Gold : Mint;
            Activity activity;
            double phase, scale, x, floor, edit, cursorX = 0, cursorY = 0, pulse = 0;
            string kicker, first, second, time, task;
            bool nest = false;
            double v = 0;
            int direction = 1;
            if (day)
            {
                phase = .4 + t;
                edit = t;
                activity = Activity.Sleeping;
                nest = true;
                scale = 2.35 + .09 * t / 3.4;
                x = -33; floor = 899;
                time = "14:03"; task = "ДНЕВНОЙ СОН"; kicker = "МОЙ НОВЫЙ КОЛЛЕГА";
                first = "Я завёл киви,"; second = "чтобы меньше отвлекаться.";
            }
            else if (t < 7.05)
            {
                edit = t - 3.4;
                bool wake = edit < 1.35;
                activity = wake ? Activity.Waking : Activity.Running;
                nest = wake;
                phase = wake ? edit * 1.2 : edit - 1.35;
                v = wake ? 0 : 80;
                scale = 2.24; floor = 896;
                x = wake ? -139 : -139 + 229 * Ease((edit - 1.35) / 2.25);
                time = "23:47"; task = "НОЧНОЙ ОБХОД"; kicker = "ТЕМ ВРЕМЕНЕМ";
                first = "В 23:47 он"; second = "выходит на смену.";
            }
            else if (t < 13.55)
            {
                edit = t - 7.05;
                activity = Activity.Foraging;
                phase = .30 + edit * 1.04;
                v = Math.Max(0, (1.14 - phase) * 32);
                scale = 2.48 + .11 * Ease(edit / 4.8);
                x = -37 + 20 * Ease(edit / .9); floor = 908;
                time = "23:48"; task = "ПОИСК КОРМА"; kicker = "ОСМОТР МЕСТА СОБЫТИЯ";
                first = phase < 5.16 ? "Улика найдена." : "Улика съедена.";
                second = phase < 5.16 ? "" : "Дело закрыто.";
                if (phase >= 5.16) edit = (phase - 5.16) / 1.04;
            }
            else if (t < 17.73)
            {
                edit = t - 13.55;
                activity = Activity.Ball;
                phase = .31 + edit;
                v = 24;
                scale = 2.47;
                x = -84 + 35 * Ease((edit - .7) / 2.6); floor = 905;
                time = "23:49"; task = "ИГРА"; kicker = "ПЕРЕРЫВ";
                first = "Теперь футбол."; second = "";
            }
            else
            {
                edit = t - 17.73;
                bool approach = edit < 1.14;
                bool greeted = edit < 1.66;
                activity = approach ? Activity.Approaching : greeted ? Activity.Greeting : Activity.Petted;
                phase = approach ? edit : greeted ? edit - 1.14 : edit - 1.66;
                scale = 2.29 + .18 * Ease(edit / 3.7);
                x = -130 + 155 * Ease(edit / 1.3); floor = 901;
                v = approach ? 43 : 0;
                cursorX = 591 - 175 * Ease((edit - .3) / 1.36);
                cursorY = 751 - 36 * Ease((edit - .3) / 1.36);
                pulse = Math.Max(0, 1 - Math.Abs(edit - 1.69) / .27);
                time = "23:50"; task = "ДОВЕРИЕ"; kicker = "КОНЕЦ СМЕНЫ";
                first = edit < 2.45 ? "Подошёл за лаской." : "Кажется, это его";
                second = edit < 2.45 ? "" : "рабочий стол.";
                if (edit >= 2.45) edit -= 2.45;
            }

            window.visualDirection = direction;
            window.velocity = v;
            window.DrawPose(activity, phase, t, nest, false, ForageFood.Worm);
            window.scene.UpdateLayout();
            birdView.Clear();
            birdView.Render(window.scene);
            using (DrawingContext dc = visual.RenderOpen())
            {
                DrawBackdrop(dc, day, t);
                DrawHeader(dc, day, time, accent);
                DrawTitle(dc, first, second, kicker, day, accent, edit);
                dc.DrawImage(birdView, new Rect(W / 2.0 - PetWidth * scale / 2 + x,
                    floor - Props.Floor * scale, PetWidth * scale, PetHeight * scale));
                if (cursorX > 0) DrawPointer(dc, cursorX, cursorY, pulse);
                DrawTask(dc, task, day, accent);
                if (t >= 3.4 && t < 3.58)
                {
                    dc.PushOpacity(.67 * Math.Pow(1 - (t - 3.4) / .18, 2));
                    dc.DrawRectangle(Mint, null, new Rect(0, 0, W, H));
                    dc.Pop();
                }
            }
        }

        private void DrawBackdrop(DrawingContext dc, bool day, double t)
        {
            dc.DrawRectangle(day ? DayWall : NightWall, null, new Rect(0, 0, W, H));
            for (int i = 0; i < Dust.Length; i++)
            {
                Point point = Dust[i];
                int strength = (int)(7.5 + 7.4 * Math.Sin(i * 3.2 + t * .75));
                dc.DrawEllipse(day ? DayDust[strength] : NightDust[strength], null,
                    new Point(point.X + 4 * Math.Sin(t * .41 + i), point.Y - .57 * t), (i % 3) * .48 + .7,
                    (i % 3) * .48 + .7);
            }
            dc.DrawRectangle(Horizon, null, new Rect(0, 914, W, H - 914));
            dc.DrawLine(Fine, new Point(32, 914), new Point(688, 914));
            dc.DrawRoundedRectangle(null, Fine, new Rect(31, 79, 658, 1063), 31, 31);
        }

        private void DrawHeader(DrawingContext dc, bool day, string time, Brush accent)
        {
            dc.DrawRoundedRectangle(day ? DayStatus : NightStatus, Fine, new Rect(63, 106, 243, 40), 20, 20);
            dc.DrawEllipse(accent, null, new Point(85, 126), 4, 4);
            Caption(dc, "КИВИ НА РАБОЧЕМ СТОЛЕ", 100, 115, 14, accent, medium);
            dc.DrawRoundedRectangle(CornerBlack, Fine, new Rect(529, 106, 127, 40), 20, 20);
            Caption(dc, time, 546, 111.5, 22, Cream, heavy);
            if (day)
            {
                dc.DrawEllipse(Gold, null, new Point(630, 126), 5.1, 5.1);
                var sunRay = new Pen(Gold, 1.2);
                for (int i = 0; i < 8; i++)
                {
                    double a = Math.PI * i / 4;
                    dc.DrawLine(sunRay, new Point(630 + 7 * Math.Cos(a), 126 + 7 * Math.Sin(a)),
                        new Point(630 + 9.2 * Math.Cos(a), 126 + 9.2 * Math.Sin(a)));
                }
            }
            else
            {
                dc.DrawEllipse(Mint, null, new Point(628, 126), 8, 8);
                dc.DrawEllipse(NightStatus, null, new Point(632, 122), 7.5, 7.5);
            }
        }

        private void DrawTitle(DrawingContext dc, string first, string second, string kicker, bool day, Brush accent, double edit)
        {
            Caption(dc, kicker, 64, 203, 20, accent, medium);
            double enter = Ease(edit * 6.4 + .15);
            dc.PushOpacity(.56 + .44 * enter);
            double drop = 12 * (1 - enter);
            Caption(dc, first, 62, 236 + drop, 68, Cream, heavy);
            if (second.Length != 0)
                Caption(dc, second, 63, 317 + drop, second.Length > 24 ? 48 : 58, day ? Gold : Mint, heavy);
            dc.Pop();
        }

        private void DrawTask(DrawingContext dc, string task, bool day, Brush accent)
        {
            FormattedText text = Text(task, 17, accent, medium);
            double width = text.Width + 57;
            double x = (W - width) / 2;
            dc.DrawRoundedRectangle(day ? DayStatus : NightStatus, Fine, new Rect(x, 985, width, 43), 22, 22);
            dc.DrawEllipse(accent, null, new Point(x + 21, 1007), 3.5, 3.5);
            dc.DrawText(text, new Point(x + 34, 995));
            Caption(dc, "ДЕСКТОПНЫЙ ПИТОМЕЦ", 267, 1097, 14, Faint, medium);
        }

        private void DrawPointer(DrawingContext dc, double x, double y, double flash)
        {
            if (flash > 0)
            {
                dc.PushOpacity(flash);
                double radius = 11 + (1 - flash) * 19;
                dc.DrawEllipse(null, new Pen(Mint, 2), new Point(x, y), radius, radius);
                dc.Pop();
            }
            dc.PushTransform(new TranslateTransform(x, y));
            dc.PushTransform(new ScaleTransform(1.35, 1.35));
            dc.DrawGeometry(Cream, CursorEdge, CursorShape);
            dc.Pop();
            dc.Pop();
        }

        private void Caption(DrawingContext dc, string s, double x, double y, double size, Brush fg, Typeface font)
        {
            FormattedText value = Text(s, size, fg, font);
            if (value.Width > W - x - 62) value.SetFontSize(size * (W - x - 62) / value.Width);
            dc.DrawText(value, new Point(x, y));
        }

        private static FormattedText Text(string text, double size, Brush fg, Typeface font)
        {
            return new FormattedText(text, CultureInfo.GetCultureInfo("ru-RU"), FlowDirection.LeftToRight,
                font, size, fg, 1.25);
        }

        private static Brush Solid(byte r, byte g, byte b)
        {
            var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
            brush.Freeze();
            return brush;
        }

        private static Brush Wallpaper(Color center, Color other, double x)
        {
            var brush = new RadialGradientBrush(center, other) { GradientOrigin = new Point(x, .46), RadiusX = .75, RadiusY = .59 };
            brush.Freeze();
            return brush;
        }

        private static Point[] MakeDust()
        {
            var rng = new Random(470);
            var values = new Point[105];
            for (int i = 0; i < values.Length; i++) values[i] = new Point(34 + rng.NextDouble() * 652, 158 + rng.NextDouble() * 766);
            return values;
        }

        private static Brush[] DustColors(byte r, byte g, byte b)
        {
            var colors = new Brush[16];
            for (int i = 0; i < colors.Length; i++)
            {
                var brush = new SolidColorBrush(Color.FromArgb((byte)(5 + i * 3), r, g, b));
                brush.Freeze();
                colors[i] = brush;
            }
            return colors;
        }

        private static void SavePreview(BitmapSource target, string path)
        {
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(target));
            using (var file = File.Create(path)) encoder.Save(file);
        }

        private static double Ease(double value)
        {
            value = Math.Max(0, Math.Min(1, value));
            return value * value * (3 - 2 * value);
        }

        private static string Quote(string value) { return "\"" + value.Replace("\"", "\\\"") + "\""; }
    }
}
