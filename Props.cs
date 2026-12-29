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

    private static readonly Brush Twig = Brush(90, 55, 34);
    private static readonly Brush DryGrass = Brush(191, 139, 66);
    private static readonly Brush Pith = Brush(232, 182, 109);
    private static readonly Brush Leaf = Brush(98, 113, 54);
    private static readonly Brush LeafLight = Brush(152, 158, 67);
    private static readonly Brush Berry = Round(231, 94, 99, 106, 30, 57);
    private static readonly Brush Ball = Round(173, 223, 165, 47, 110, 89);
    private static readonly Brush Burrow = Round(128, 100, 63, 54, 36, 27);
    private static readonly Brush NestRim = Round(192, 148, 83, 92, 59, 36);
    private static readonly Brush Heart = Brush(195, 73, 75);
    private static readonly Brush SparkleGold = Brush(255, 224, 130);
    private static readonly Brush SparkleCream = Brush(255, 246, 214);
    private static readonly Brush Glint = Brush(251, 225, 185);
    private static readonly Brush OakLeaf = Brush(142, 92, 44);
    private static readonly Brush Shadow = GroundShadow();
    private static readonly Pen WormEdge = Stroke(104, 51, 42, 5);
    private static readonly Pen WormBody = Stroke(208, 116, 99, 3.55);
    private static readonly Pen Bark = Stroke(119, 77, 47, 1.2);
    private static readonly Pen Grain = Stroke(239, 187, 105, .75);
    private static readonly Pen BallSeam = Stroke(222, 239, 172, 1.15);
    private static readonly Geometry LeafShape = Shape("M 0,0 C 2,-7 11,-8 15,-3 C 10,3 5,4 0,0 Z");
    private static readonly Geometry HeartShape = Shape("M 0,3 C -7,-6 -13,5 0,13 C 13,5 7,-6 0,3 Z");
    private static readonly Geometry SparkleShape = Shape("M 0,-7 L 2,-2 L 7,0 L 2,2 L 0,7 L -2,2 L -7,0 L -2,-2 Z");
    private static readonly Geometry Rim = Shape("M -76,-6 C -45,1 -29,0 0,2 C 32,2 60,-2 76,-7 C 62,14 25,15 -1,14 C -32,15 -60,13 -76,-6 Z");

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
        facing = direction;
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
            dc.PushOpacity(1 - Math.Min(.48, pose.Lift * .045));
            dc.DrawEllipse(Shadow, null, new Point(Center - facing * 25 + pose.Shift * facing, Floor + 1),
                40 + pose.Lift, 4.1 + pose.Lift * .13);
            dc.Pop();
        }
        if (nest && pose.NestAlpha > .001) DrawNest(dc);
        if (!foreground) return;
        if (pose.Litter > .001)
        {
            dc.PushOpacity(pose.Litter);
            SetPosition(dc, Center + facing * 63, Floor - 1);
            DrawLeaf(dc, -8 - facing * pose.LitterShift, 0, 188 + pose.LitterShift * 2, OakLeaf);
            DrawLeaf(dc, -1 + facing * pose.LitterShift, -1, -13 - pose.LitterShift * 2, DryGrass);
            DrawLeaf(dc, 8 + facing * pose.LitterShift * 1.4, 1, 10 + pose.LitterShift * 4, Twig);
            dc.Pop();
            dc.Pop();
        }
        if (pose.FoodAlpha > .001 && (activity != Activity.Foraging || found != ForageFood.None))
        {
            dc.PushOpacity(pose.FoodAlpha);
            SetPosition(dc, Center + facing * (activity == Activity.Ball ? 65 + pose.BallX : 65),
                Floor - (activity == Activity.Ball ? pose.BallLift : pose.FoodLift));
            if (activity == Activity.Ball) DrawBall(dc);
            else if (activity == Activity.Berry || found == ForageFood.Berry && activity == Activity.Foraging) DrawBerries(dc);
            else if (activity == Activity.Worm || found == ForageFood.Worm && activity == Activity.Foraging) DrawWorm(dc);
            dc.Pop();
            dc.Pop();
        }
        if (effects && pose.Heart > .001)
        {
            dc.PushOpacity(pose.Heart * .82);
            SetPosition(dc, Center + 22 * facing, 35 - Math.Min(17, age * 12));
            dc.DrawGeometry(Heart, null, HeartShape);
            dc.Pop();
            dc.Pop();
        }
        if (effects && sparkle)
        {
            DrawSparkle(dc, Center - 48, 56 - 7 * Math.Abs(Math.Sin(age * 3.1)), 0.85 + 0.2 * Math.Sin(age * 5.0), SparkleGold);
            DrawSparkle(dc, Center + 50, 50 - 9 * Math.Abs(Math.Cos(age * 2.7)), 0.72 + 0.2 * Math.Cos(age * 4.5), SparkleCream);
        }
    }

    private void DrawSparkle(DrawingContext dc, double x, double y, double scale, Brush brush)
    {
        dc.PushOpacity(0.88);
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
        SetPosition(dc, Center + facing * 17, Floor - 3);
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
            dc.DrawEllipse(Twig, null, new Point(0, -9), 80, 23);
            dc.DrawEllipse(DryGrass, null, new Point(0, -13), 76, 18);
            dc.DrawEllipse(Burrow, null, new Point(2, -13), 66, 13);
            for (int i = 0; i < 17; i++)
            {
                double x = -72 + (i * 47 % 146);
                DrawLeaf(dc, x, -15 - i % 9, i * 61 % 360, i % 3 == 0 ? LeafLight : Leaf);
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
        var center = new Point(0, -8);
        dc.DrawEllipse(Ball, null, center, 8, 8);
        spin.Angle = pose.BallX * facing * 8;
        spin.CenterY = -8;
        dc.PushTransform(spin.CloneCurrentValue());
        dc.DrawLine(BallSeam, new Point(-6.2, -10.4), new Point(6.5, -6.1));
        dc.DrawEllipse(Glint, null, new Point(-2.6, -11.4), 1.5, 1.1);
        dc.Pop();
        spin.CenterY = 0;
    }

    private void DrawBerries(DrawingContext dc)
    {
        if (pose.FoodLift < 2)
        {
            DrawLeaf(dc, -3, -3, -26, Leaf);
            dc.DrawEllipse(Berry, null, new Point(-4, -3.7), 3.9, 3.6);
        }
        dc.DrawEllipse(Berry, null, new Point(2.2, -4.6), 4.6, 4.1);
        dc.DrawEllipse(Glint, null, new Point(.8, -6.1), .9, .66);
    }

    private void DrawWorm(DrawingContext dc)
    {
        var curve = new StreamGeometry();
        using (var writer = curve.Open())
        {
            writer.BeginFigure(new Point(-9, -2.4), false, false);
            double wave = 3 * Math.Sin(age * 10);
            writer.BezierTo(new Point(-4, -10 + wave), new Point(1, 2 - wave), new Point(4, -4), true, false);
            writer.BezierTo(new Point(7, -10 - wave), new Point(9, -9 + wave), new Point(10, -4 + wave), true, false);
        }
        dc.DrawGeometry(null, WormEdge, curve);
        dc.DrawGeometry(null, WormBody, curve);
        dc.DrawEllipse(Pith, null, new Point(-5, -5 + Math.Sin(age * 10)), .8, 1.3);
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
        var brush = new RadialGradientBrush(Color.FromArgb(86, 34, 27, 21), Color.FromArgb(0, 34, 27, 21));
        brush.GradientStops.Insert(1, new GradientStop(Color.FromArgb(34, 34, 27, 21), .58));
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
