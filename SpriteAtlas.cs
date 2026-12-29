using System;

internal enum SpriteRow
{
    Idle = 0,
    RunningRight = 1,
    RunningLeft = 2,
    Waving = 3,
    Jumping = 4,
    Failed = 5,
    Waiting = 6,
    Running = 7,
    Review = 8,
    LookRow9 = 9,
    LookRow10 = 10
}

internal struct SpriteFrame
{
    public int Row, Col;
    public double ScaleX, ScaleY, TiltDeg, OffsetX, OffsetY;
    public bool IsLook;
}

internal static class SpriteAtlas
{
    public const int Columns = 8;
    public const int Rows = 11;
    public const int CellWidth = 192;
    public const int CellHeight = 208;
    public const int AtlasWidth = 1536;
    public const int AtlasHeight = 2288;
    public const int BaselineY = 202;

    public static readonly int[] RowFrameCounts = new[] { 6, 8, 8, 4, 5, 8, 6, 6, 6, 8, 8 };
    private static readonly double[] IdleFrameDurations = new[] { 0.28, 0.11, 0.11, 0.14, 0.14, 0.32 };
    private const double IdleCycleDuration = 1.10;

    public static int FrameCount(int row)
    {
        if (row < 0 || row >= RowFrameCounts.Length) return 1;
        return RowFrameCounts[row];
    }

    public static int AngleToLookIndex(double dx, double dy)
    {
        if (dx * dx + dy * dy < 1e-6) return 8;
        double deg = (Math.Atan2(dx, -dy) * 180.0 / Math.PI + 360.0) % 360.0;
        return ((int)Math.Floor((deg + 11.25) / 22.5)) % 16;
    }

    public static int DegreeToLookIndex(double deg)
    {
        double normalized = ((deg % 360.0) + 360.0) % 360.0;
        return ((int)Math.Floor((normalized + 11.25) / 22.5)) % 16;
    }

    public static void LookIndexToCell(int index, out int row, out int col)
    {
        int idx = ((index % 16) + 16) % 16;
        row = idx < 8 ? (int)SpriteRow.LookRow9 : (int)SpriteRow.LookRow10;
        col = idx % 8;
    }

    public static double SmoothAngle(double currentDeg, double targetDeg, double dt, double maxDegPerSec)
    {
        double diff = ((targetDeg - currentDeg + 540.0) % 360.0) - 180.0;
        double maxStep = Math.Max(0, maxDegPerSec * dt);
        if (Math.Abs(diff) <= maxStep) return ((targetDeg % 360.0) + 360.0) % 360.0;
        double next = currentDeg + Math.Sign(diff) * maxStep;
        return ((next % 360.0) + 360.0) % 360.0;
    }

    public static SpriteFrame SelectFrame(
        Activity activity,
        double age,
        double time,
        int direction,
        double speed,
        bool inNest,
        bool hasGaze,
        double gazeDeg,
        FocusState focusState,
        AgentStatusKind agentStatus,
        bool isThrown,
        double velocityX,
        double velocityY)
    {
        var f = new SpriteFrame { Row = 0, Col = 0, ScaleX = 1, ScaleY = 1, TiltDeg = 0, OffsetX = 0, OffsetY = 0, IsLook = false };
        double dir = direction < 0 ? -1.0 : 1.0;

        // 1. Thrown airborne
        if (isThrown)
        {
            f.Row = (int)SpriteRow.Jumping;
            f.Col = 2;
            f.TiltDeg = Clamp(velocityX * 0.045, -22, 22);
            f.ScaleX = 0.96;
            f.ScaleY = 1.04;
            return ClampFrame(f);
        }

        // 2. Held / dragging
        if (activity == Activity.Held)
        {
            f.Row = (int)SpriteRow.Waiting;
            f.Col = 2 + (((int)Math.Floor(time * 4.5)) % 3);
            f.TiltDeg = Clamp(velocityX * 0.03, -18, 18) + 4.0 * Math.Sin(time * 8.0);
            f.ScaleX = 0.96;
            f.ScaleY = 1.04;
            return ClampFrame(f);
        }

        // 3. Landing squash
        if (activity == Activity.Landing)
        {
            double pulse = Pulse(age, 0.14, 0.16);
            f.Row = (int)SpriteRow.Jumping;
            f.Col = 4;
            f.ScaleX = 1.0 + 0.13 * pulse;
            f.ScaleY = 1.0 - 0.13 * pulse;
            return ClampFrame(f);
        }

        // 4. Direct interactive reactions (always override focus / agent status)
        switch (activity)
        {
            case Activity.Petted:
                f.Row = (int)SpriteRow.Review;
                f.Col = LoopFrame(age, 6.0, 6);
                double cozy = Pulse(age, 0.85, 0.78);
                f.ScaleX = 1.04 + 0.03 * cozy;
                f.ScaleY = 0.96 - 0.03 * cozy;
                return ClampFrame(f);

            case Activity.Jumping:
                f.Row = (int)SpriteRow.Jumping;
                f.Col = Math.Min(4, (int)Math.Floor(Math.Max(0, age) / 0.20));
                double hopStretch = Math.Sin(Clamp(age / 1.0, 0, 1) * Math.PI);
                f.ScaleX = 1.0 - 0.03 * hopStretch;
                f.ScaleY = 1.0 + 0.04 * hopStretch;
                return ClampFrame(f);

            case Activity.Waving:
            case Activity.Greeting:
                f.Row = (int)SpriteRow.Waving;
                f.Col = LoopFrame(age, 5.5, 4);
                f.ScaleY = 1.0 + 0.025 * Math.Sin(age * 6.0);
                return ClampFrame(f);

            case Activity.Calling:
                f.Row = (int)SpriteRow.Waving;
                f.Col = LoopFrame(age, 6.0, 4);
                double chirp = Pulse(age, 0.71, 0.45) + 0.85 * Pulse(age, 1.65, 0.42);
                f.ScaleX = 1.0 - 0.03 * chirp;
                f.ScaleY = 1.0 + 0.06 * chirp;
                f.OffsetY = -4.0 * chirp;
                return ClampFrame(f);

            case Activity.Startled:
                if (age < 0.45)
                {
                    f.Row = (int)SpriteRow.Jumping;
                    f.Col = age < 0.20 ? 1 : 2;
                    f.OffsetX = -8.0 * dir * Pulse(age, 0.22, 0.22);
                    f.ScaleY = 1.06;
                    f.ScaleX = 0.95;
                }
                else
                {
                    f.Row = (int)SpriteRow.Waiting;
                    f.Col = 2;
                    f.OffsetX = -4.0 * dir * (1.0 - Clamp((age - 0.45) / 0.8, 0, 1));
                }
                return ClampFrame(f);

            case Activity.Berry:
            case Activity.Worm:
                double eatAt = activity == Activity.Worm ? 2.04 : 1.65;
                if (age < eatAt)
                {
                    int lookIdx = dir > 0 ? 6 : 10; // 135 deg right-down / 225 deg left-down
                    LookIndexToCell(lookIdx, out f.Row, out f.Col);
                    f.IsLook = true;
                    double peck = Pulse(age, eatAt - 0.30, 0.35);
                    f.TiltDeg = dir * 6.0 * peck;
                    f.ScaleY = 1.0 - 0.04 * peck;
                    f.OffsetY = 3.0 * peck;
                }
                else
                {
                    f.Row = (int)SpriteRow.Review;
                    f.Col = LoopFrame(age - eatAt, 5.5, 6);
                    f.ScaleX = 1.03;
                    f.ScaleY = 0.97 + 0.025 * Math.Sin((age - eatAt) * 8.0);
                }
                return ClampFrame(f);

            case Activity.Ball:
                bool chase = (age > 1.60 && age < 2.95) || (age > 3.85 && age < 4.65);
                bool push = (age >= 1.05 && age <= 1.60) || (age >= 3.30 && age <= 3.85) || (age >= 4.95 && age <= 5.45);
                if (push)
                {
                    f.Row = (int)SpriteRow.Jumping;
                    f.Col = Math.Min(4, (int)Math.Floor(((age % 0.65) / 0.65) * 5));
                }
                else if (chase)
                {
                    f.Row = dir > 0 ? (int)SpriteRow.RunningRight : (int)SpriteRow.RunningLeft;
                    f.Col = LoopFrame(age, 10.5, 8);
                }
                else
                {
                    LookIndexToCell(dir > 0 ? 6 : 10, out f.Row, out f.Col);
                    f.IsLook = true;
                }
                return ClampFrame(f);
        }

        // 5. External agent status
        if (agentStatus != AgentStatusKind.None)
        {
            f.ScaleY = 1.0 + 0.015 * Math.Sin(time * 2.4);
            switch (agentStatus)
            {
                case AgentStatusKind.Running:
                    f.Row = (int)SpriteRow.Running;
                    f.Col = LoopFrame(time, 5.5, 6);
                    return ClampFrame(f);
                case AgentStatusKind.Waiting:
                    f.Row = (int)SpriteRow.Waiting;
                    f.Col = LoopFrame(time, 4.5, 6);
                    return ClampFrame(f);
                case AgentStatusKind.Review:
                    f.Row = (int)SpriteRow.Review;
                    f.Col = LoopFrame(time, 5.0, 6);
                    return ClampFrame(f);
                case AgentStatusKind.Failed:
                    f.Row = (int)SpriteRow.Failed;
                    f.Col = LoopFrame(time, 5.0, 8);
                    return ClampFrame(f);
            }
        }

        // 6. Active Focus / Pomodoro session
        if (focusState != FocusState.None)
        {
            switch (focusState)
            {
                case FocusState.Focusing:
                    f.Row = (int)SpriteRow.Running;
                    f.Col = LoopFrame(time, 4.8, 6);
                    f.ScaleY = 1.0 + 0.012 * Math.Sin(time * 2.2);
                    return ClampFrame(f);
                case FocusState.Paused:
                    f.Row = (int)SpriteRow.Waiting;
                    f.Col = LoopFrame(time, 4.0, 6);
                    return ClampFrame(f);
                case FocusState.Completed:
                    f.Row = (int)SpriteRow.Review;
                    f.Col = LoopFrame(time, 6.0, 6);
                    f.OffsetY = -Math.Abs(Math.Sin(time * 5.0)) * 6.0;
                    f.ScaleY = 1.0 + 0.03 * Math.Abs(Math.Sin(time * 5.0));
                    return ClampFrame(f);
                case FocusState.Aborted:
                    f.Row = (int)SpriteRow.Failed;
                    f.Col = LoopFrame(time, 4.8, 8);
                    return ClampFrame(f);
            }
        }

        // 7. Autonomous pet activities
        switch (activity)
        {
            case Activity.Walking:
            case Activity.Running:
            case Activity.Approaching:
            case Activity.Following:
                if (activity == Activity.Following && speed <= 4.0 && hasGaze)
                {
                    LookIndexToCell(DegreeToLookIndex(gazeDeg), out f.Row, out f.Col);
                    f.IsLook = true;
                    f.ScaleY = 1.0 + 0.012 * Math.Sin(time * 2.2);
                    return ClampFrame(f);
                }
                double moveFps = activity == Activity.Running
                    ? Clamp(10.0 + speed * 0.06, 10.0, 15.0)
                    : Clamp(6.0 + speed * 0.08, 6.0, 12.5);
                f.Row = dir > 0 ? (int)SpriteRow.RunningRight : (int)SpriteRow.RunningLeft;
                f.Col = LoopFrame(time, moveFps, 8);
                f.OffsetY = -Math.Abs(Math.Sin(time * moveFps * 0.7)) * 1.5;
                return ClampFrame(f);

            case Activity.Sleeping:
            case Activity.Settling:
            case Activity.Nesting:
                double breath = Math.Sin(time * 2.0);
                f.Row = (int)SpriteRow.Failed;
                f.Col = (((int)Math.Floor(time / 1.6)) % 2) == 0 ? 4 : 5;
                f.ScaleX = 1.05 - 0.015 * breath;
                f.ScaleY = 0.93 + 0.025 * breath;
                f.OffsetY = inNest ? 8.0 : 4.0;
                return ClampFrame(f);

            case Activity.Waking:
                if (age < 0.6)
                {
                    f.Row = (int)SpriteRow.Failed;
                    f.Col = 4;
                    f.ScaleY = 0.95;
                    f.OffsetY = inNest ? 6.0 : 3.0;
                }
                else
                {
                    f.Row = (int)SpriteRow.Idle;
                    int wakeCol = age < 1.05 ? 2 : age < 1.35 ? 1 : 0;
                    f.Col = wakeCol;
                    double stretch = Pulse(age, 1.10, 0.45);
                    f.ScaleY = 1.0 + 0.06 * stretch;
                    f.ScaleX = 1.0 - 0.03 * stretch;
                    f.OffsetY = inNest ? Math.Max(0, 6.0 * (1.0 - Clamp((age - 0.6) / 0.8, 0, 1))) : 0;
                }
                return ClampFrame(f);

            case Activity.Foraging:
                if (age < 1.35)
                {
                    f.Row = dir > 0 ? (int)SpriteRow.RunningRight : (int)SpriteRow.RunningLeft;
                    f.Col = LoopFrame(age, 8.0, 8);
                }
                else if (age < 5.19)
                {
                    if (((int)Math.Floor(age * 1.1)) % 2 == 0)
                    {
                        f.Row = (int)SpriteRow.Running;
                        f.Col = LoopFrame(age, 5.5, 6);
                    }
                    else
                    {
                        LookIndexToCell(dir > 0 ? 6 : 10, out f.Row, out f.Col);
                        f.IsLook = true;
                        f.TiltDeg = dir * 5.0;
                    }
                }
                else
                {
                    f.Row = (int)SpriteRow.Review;
                    f.Col = LoopFrame(age - 5.19, 5.5, 6);
                }
                return ClampFrame(f);

            case Activity.Exploring:
            case Activity.Probing:
                f.Row = (int)SpriteRow.Running;
                f.Col = LoopFrame(age, 5.0, 6);
                if (activity == Activity.Probing) f.TiltDeg = dir * 4.5 * Math.Sin(age * 5.0);
                return ClampFrame(f);

            case Activity.Preening:
                f.Row = (int)SpriteRow.Review;
                f.Col = LoopFrame(age, 4.5, 6);
                f.TiltDeg = dir * 5.0 * Math.Sin(age * 4.0);
                return ClampFrame(f);

            case Activity.Scratching:
                f.Row = (int)SpriteRow.Jumping;
                f.Col = age % 0.6 < 0.3 ? 1 : 3;
                f.TiltDeg = dir * 3.5 * Math.Sin(age * 18.0);
                return ClampFrame(f);

            case Activity.Ruffling:
                f.Row = (int)SpriteRow.Idle;
                f.Col = 2;
                double puff = Pulse(age, 0.7, 0.65);
                f.ScaleX = 1.0 + 0.08 * puff;
                f.ScaleY = 1.0 + 0.04 * puff;
                f.TiltDeg = 4.0 * Math.Sin(age * 36.0) * puff;
                return ClampFrame(f);

            case Activity.Stretching:
                f.Row = (int)SpriteRow.Idle;
                f.Col = 0;
                double ext = Pulse(age, 1.2, 1.1);
                f.ScaleY = 1.0 + 0.09 * ext;
                f.ScaleX = 1.0 - 0.04 * ext;
                return ClampFrame(f);

            case Activity.Listening:
                if (hasGaze)
                {
                    LookIndexToCell(DegreeToLookIndex(gazeDeg), out f.Row, out f.Col);
                    f.IsLook = true;
                }
                else
                {
                    f.Row = (int)SpriteRow.Waiting;
                    f.Col = LoopFrame(age, 4.5, 6);
                }
                f.ScaleY = 1.0 + 0.015 * Math.Sin(time * 2.4);
                return ClampFrame(f);

            default:
                if (hasGaze)
                {
                    LookIndexToCell(DegreeToLookIndex(gazeDeg), out f.Row, out f.Col);
                    f.IsLook = true;
                }
                else
                {
                    f.Row = (int)SpriteRow.Idle;
                    f.Col = IdleFrameIndex(time);
                }
                f.ScaleY = 1.0 + 0.012 * Math.Sin(time * 2.2);
                return ClampFrame(f);
        }
    }

    private static int IdleFrameIndex(double time)
    {
        double t = time % IdleCycleDuration;
        if (t < 0) t += IdleCycleDuration;
        double acc = 0;
        for (int i = 0; i < IdleFrameDurations.Length; i++)
        {
            acc += IdleFrameDurations[i];
            if (t < acc) return i;
        }
        return IdleFrameDurations.Length - 1;
    }

    private static int LoopFrame(double t, double fps, int count)
    {
        if (count <= 1) return 0;
        int idx = (int)Math.Floor(Math.Max(0, t) * fps);
        return idx % count;
    }

    private static SpriteFrame ClampFrame(SpriteFrame f)
    {
        if (f.Row < 0) f.Row = 0;
        if (f.Row >= Rows) f.Row = Rows - 1;
        int max = RowFrameCounts[f.Row];
        if (f.Col < 0) f.Col = 0;
        if (f.Col >= max) f.Col = max - 1;
        return f;
    }

    private static double Pulse(double time, double center, double radius)
    {
        if (radius <= 0) return 0;
        double v = Clamp(1.0 - Math.Abs(time - center) / radius, 0, 1);
        return v * v * (3.0 - 2.0 * v);
    }

    private static double Clamp(double value, double lo, double hi)
    {
        if (value < lo) return lo;
        if (value > hi) return hi;
        return value;
    }
}
