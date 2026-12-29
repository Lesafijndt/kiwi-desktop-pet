using System;
using System.Windows;
using System.Windows.Media;

internal sealed class Props : FrameworkElement
{
    public const double Center = 130;
    public const double Floor = 181;
    private readonly bool foreground;
    private readonly TranslateTransform position = new TranslateTransform();
    private readonly RotateTransform spin = new RotateTransform();
    private ForageFood found;
    private Pose pose;
    private Activity activity;
    private int facing;
    private bool nest, effects, sparkle;
    private double age;

    // Restyled warm plush-matched palette cohesive with v2 Kiwi
    private static readonly Brush Twig = Brush(106, 67, 41);
    private static readonly Brush DryGrass = Brush(211, 162, 92);
    private static readonly Brush Pith = Brush(244, 206, 146);
    private static readonly Brush Leaf = Brush(111, 134, 67);
    private static readonly Brush LeafLight = Brush(164, 178, 86);
    private static readonly Brush Berry = Round(242, 108, 114, 132, 34, 62);
    private static readonly Brush Ball = Round(167, 232, 189, 54, 126, 98);
    private static readonly Brush Burrow = Round(134, 92, 58, 56, 36, 25);
    private static readonly Brush NestRim = Round(206, 158, 94, 106, 66, 39);
    private static readonly Brush Heart = Brush(234, 96, 102);
    private static readonly Brush SparkleGold = Brush(255, 224, 130);
    private static readonly Brush SparkleCream = Brush(255, 246, 214);
    private static readonly Brush Glint = Brush(255, 242, 216);
    private static readonly Brush OakLeaf = Brush(166, 104, 48);
    private static readonly Brush Shadow = GroundShadow();
    private static readonly Pen WormEdge = Stroke(128, 58, 49, 5.2);
    private static readonly Pen WormBody = Stroke(233, 136, 121, 3.6);
    private static readonly Pen Bark = Stroke(134, 86, 48, 1.3);
    private static readonly Pen Grain = Stroke(244, 200, 124, .85);
    private static readonly Pen BallSeam = Stroke(235, 249, 208, 1.3);
    private static readonly Geometry LeafShape = Shape("M 0,0 C 2,-7 12,-8 16,-3 C 11,4 5,5 0,0 Z");
    private static readonly Geometry HeartShape = Shape("M 0,3 C -7,-6 -13,5 0,13 C 13,5 7,-6 0,3 Z");
    private static readonly Geometry SparkleShape = Shape("M 0,-7 L 2,-2 L 7,0 L 2,2 L 0,7 L -2,2 L -7,0 L -2,-2 Z");
    private static readonly Geometry Rim = Shape("M -76,-5 C -45,2 -29,1 0,3 C 32,3 60,-1 76,-6 C 62,15 25,16 -1,15 C -32,16 -60,14 -76,-5 Z");

    public Props(bool foreground)
    {
        this.foreground = foreground;
        Width = 260;
        Height = 194;
        IsHitTestVisible = false;
    }

    public void Update(Pose next, Activity action, int direction, bool inNest, bool particles, double time,
        ForageFood forageFood, bool showSparkle = false)
    {
        pose = next;
        activity = action;
        facing = direction < 0 ? -1 : 1;
        nest = inNest;
        effects = particles;
        age = time;
        found = forageFood;
        sparkle = showSparkle;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext dc)
    {
        if (!foreground && activity != Activity.Held && !nest)
        {
            double shadowAlpha = 1 - Math.Min(.48, pose.Lift * .045);
            dc.PushOpacity(shadowAlpha);
            dc.DrawEllipse(Shadow, null, new Point(Center + pose.Shift * facing * 0.4, Floor + 1),
                42 + pose.Lift * 0.6, 5.2 + pose.Lift * .10);
            dc.Pop();
        }
        if (nest && pose.NestAlpha > .001) DrawNest(dc);
        if (!foreground) return;
        if (pose.Litter > .001)
        {
            dc.PushOpacity(pose.Litter);
            SetPosition(dc, Center + facing * 56, Floor - 1);
            DrawLeaf(dc, -9 - facing * pose.LitterShift, 0, 188 + pose.LitterShift * 2, OakLeaf);
            DrawLeaf(dc, -1 + facing * pose.LitterShift, -1, -13 - pose.LitterShift * 2, DryGrass);
            DrawLeaf(dc, 8 + facing * pose.LitterShift * 1.4, 1, 10 + pose.LitterShift * 4, Twig);
            dc.Pop();
            dc.Pop();
        }
        if (pose.FoodAlpha > .001 && (activity != Activity.Foraging || found != ForageFood.None))
        {
            dc.PushOpacity(pose.FoodAlpha);
            SetPosition(dc, Center + facing * (activity == Activity.Ball ? 56 + pose.BallX * 0.75 : 54),
                Floor - (activity == Activity.Ball ? pose.BallLift : pose.FoodLift * 0.85));
            if (activity == Activity.Ball) DrawBall(dc);
            else if (activity == Activity.Berry || (found == ForageFood.Berry && activity == Activity.Foraging)) DrawBerries(dc);
            else if (activity == Activity.Worm || (found == ForageFood.Worm && activity == Activity.Foraging)) DrawWorm(dc);
            dc.Pop();
            dc.Pop();
        }
        if (effects && pose.Heart > .001)
        {
            dc.PushOpacity(pose.Heart * .90);
            SetPosition(dc, Center + 28 * facing, 56 - Math.Min(22, age * 14));
            dc.DrawGeometry(Heart, null, HeartShape);
            dc.Pop();
            dc.Pop();
        }
        if (effects && sparkle)
        {
            DrawSparkle(dc, Center - 44, 68 - 8 * Math.Abs(Math.Sin(age * 3.1)), 0.85 + 0.2 * Math.Sin(age * 5.0), SparkleGold);
            DrawSparkle(dc, Center + 46, 62 - 10 * Math.Abs(Math.Cos(age * 2.7)), 0.70 + 0.2 * Math.Cos(age * 4.5), SparkleCream);
        }
    }

    private void DrawSparkle(DrawingContext dc, double x, double y, double scale, Brush brush)
    {
        dc.PushOpacity(0.85);
        SetPosition(dc, x, y);
        dc.PushTransform(new ScaleTransform(scale, scale));
        dc.DrawGeometry(brush, null, SparkleShape);
        dc.Pop();
        dc.Pop();
        dc.Pop();
    }

    private void SetPosition(DrawingContext dc, double x, double y)
    {
        position.X = x;
        position.Y = y;
        dc.PushTransform(position.CloneCurrentValue());
    }

    private void DrawNest(DrawingContext dc)
    {
        dc.PushOpacity(pose.NestAlpha);
        SetPosition(dc, Center, Floor - 2);
        if (foreground)
        {
            dc.DrawGeometry(NestRim, null, Rim);
            for (int i = 0; i < 37; i++)
            {
                double x = -71 + (i * 47 % 141);
                double y = 2 + (i * 17 % 10);
                dc.DrawLine(i % 3 == 0 ? Grain : Bark, new Point(x, y), new Point(x + 4 + i % 9, y - 2 + i % 4));
            }
            DrawLeaf(dc, -58, 1, 168, Leaf);
            DrawLeaf(dc, 41, 7, -15, LeafLight);
            DrawLeaf(dc, 57, 3, -40, Leaf);
        }
        else
        {
            dc.DrawEllipse(Twig, null, new Point(0, -10), 80, 24);
            dc.DrawEllipse(DryGrass, null, new Point(0, -14), 76, 18);
            dc.DrawEllipse(Burrow, null, new Point(0, -14), 66, 13);
            for (int i = 0; i < 17; i++)
            {
                double x = -72 + (i * 47 % 146);
                DrawLeaf(dc, x, -16 - i % 9, i * 61 % 360, i % 3 == 0 ? LeafLight : Leaf);
            }
        }
        dc.Pop();
        dc.Pop();
    }

    private void DrawLeaf(DrawingContext dc, double x, double y, double angle, Brush fill)
    {
        SetPosition(dc, x, y);
        spin.Angle = angle;
        dc.PushTransform(spin.CloneCurrentValue());
        dc.DrawGeometry(fill, null, LeafShape);
        dc.Pop();
        dc.Pop();
    }

    private void DrawBall(DrawingContext dc)
    {
        var center = new Point(0, -9);
        dc.DrawEllipse(Ball, null, center, 9.2, 9.2);
        spin.Angle = pose.BallX * facing * 8;
        spin.CenterY = -9;
        dc.PushTransform(spin.CloneCurrentValue());
        dc.DrawLine(BallSeam, new Point(-7.0, -11.4), new Point(7.2, -6.4));
        dc.DrawEllipse(Glint, null, new Point(-3.0, -12.6), 1.8, 1.3);
        dc.Pop();
        spin.CenterY = 0;
    }

    private void DrawBerries(DrawingContext dc)
    {
        if (pose.FoodLift < 2)
        {
            DrawLeaf(dc, -4, -3.5, -26, Leaf);
            dc.DrawEllipse(Berry, null, new Point(-5, -4.6), 4.6, 4.3);
            dc.DrawEllipse(Glint, null, new Point(-6.4, -6.1), 1.0, 0.75);
        }
        dc.DrawEllipse(Berry, null, new Point(2.8, -5.2), 5.4, 4.9);
        dc.DrawEllipse(Glint, null, new Point(1.1, -7.0), 1.1, 0.8);
    }

    private void DrawWorm(DrawingContext dc)
    {
        var curve = new StreamGeometry();
        using (var writer = curve.Open())
        {
            writer.BeginFigure(new Point(-10, -2.5), false, false);
            double wave = 3.2 * Math.Sin(age * 10);
            writer.BezierTo(new Point(-4.5, -11 + wave), new Point(1, 2 - wave), new Point(4.5, -4.5), true, false);
            writer.BezierTo(new Point(7.5, -11 - wave), new Point(10, -9.5 + wave), new Point(11, -4 + wave), true, false);
        }
        dc.DrawGeometry(null, WormEdge, curve);
        dc.DrawGeometry(null, WormBody, curve);
        dc.DrawEllipse(Pith, null, new Point(-5.5, -5.5 + Math.Sin(age * 10)), 1.0, 1.5);
    }

    private static Brush Brush(byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
        brush.Freeze();
        return brush;
    }

    private static Brush Round(byte lr, byte lg, byte lb, byte dr, byte dg, byte db)
    {
        var brush = new RadialGradientBrush(Color.FromRgb(lr, lg, lb), Color.FromRgb(dr, dg, db))
        {
            GradientOrigin = new Point(.32, .22), RadiusX = .73, RadiusY = .8
        };
        brush.Freeze();
        return brush;
    }

    private static Brush GroundShadow()
    {
        var brush = new RadialGradientBrush(Color.FromArgb(92, 42, 28, 18), Color.FromArgb(0, 42, 28, 18));
        brush.GradientStops.Insert(1, new GradientStop(Color.FromArgb(38, 42, 28, 18), .58));
        brush.Freeze();
        return brush;
    }

    private static Pen Stroke(byte r, byte g, byte b, double width)
    {
        var pen = new Pen(Brush(r, g, b), width) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        pen.Freeze();
        return pen;
    }

    private static Geometry Shape(string svgPath)
    {
        var geometry = Geometry.Parse(svgPath);
        geometry.Freeze();
        return geometry;
    }
}
