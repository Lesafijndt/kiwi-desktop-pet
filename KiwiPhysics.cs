using System;

internal struct ThrowState
{
    public bool Active;
    public double X, Y, Vx, Vy;
}

internal struct PhysicsStepResult
{
    public bool Bounced, Landed;
}

internal static class KiwiPhysics
{
    public const double MaxThrowSpeed = 1400.0;
    public const double MinLaunchSpeed = 45.0;
    public const double SettleSpeed = 28.0;
    public const double FreeRoamDrag = 3.2;
    public const double WallRestitution = 0.58;
    public const double Gravity = 1650.0;
    public const double FloorRestitution = 0.42;
    public const double AirDrag = 0.35;

    public static ThrowState Launch(double x, double y, double vx, double vy, double maxY, bool snapToBottom)
    {
        double speed = Math.Sqrt(vx * vx + vy * vy);
        if (speed > MaxThrowSpeed)
        {
            double factor = MaxThrowSpeed / speed;
            vx *= factor;
            vy *= factor;
            speed = MaxThrowSpeed;
        }
        bool shouldFall = snapToBottom && y < maxY - 1.0;
        bool active = speed >= MinLaunchSpeed || shouldFall;
        return new ThrowState
        {
            Active = active,
            X = x,
            Y = y,
            Vx = active ? vx : 0,
            Vy = active ? vy : 0
        };
    }

    public static PhysicsStepResult Step(
        ref ThrowState state,
        double dt,
        double minX,
        double maxX,
        double minY,
        double maxY,
        bool snapToBottom)
    {
        var result = new PhysicsStepResult();
        if (!state.Active || dt <= 0) return result;
        if (dt > 0.05) dt = 0.05;

        if (maxX < minX) maxX = minX;
        if (maxY < minY) maxY = minY;

        if (snapToBottom)
        {
            state.Vy += Gravity * dt;
            double air = Math.Exp(-AirDrag * dt);
            state.Vx *= air;
            state.X += state.Vx * dt;
            state.Y += state.Vy * dt;

            if (state.X < minX)
            {
                state.X = minX;
                if (state.Vx < 0) { state.Vx = -state.Vx * WallRestitution; result.Bounced = true; }
            }
            else if (state.X > maxX)
            {
                state.X = maxX;
                if (state.Vx > 0) { state.Vx = -state.Vx * WallRestitution; result.Bounced = true; }
            }
            if (state.Y < minY)
            {
                state.Y = minY;
                if (state.Vy < 0) { state.Vy = -state.Vy * WallRestitution; result.Bounced = true; }
            }
            if (state.Y >= maxY)
            {
                state.Y = maxY;
                if (Math.Abs(state.Vy) > 130.0)
                {
                    state.Vy = -state.Vy * FloorRestitution;
                    state.Vx *= 0.72;
                    result.Bounced = true;
                }
                else
                {
                    state.Vy = 0;
                    state.Vx *= 0.65;
                    if (Math.Abs(state.Vx) < SettleSpeed)
                    {
                        state.Vx = 0;
                        state.Active = false;
                        result.Landed = true;
                    }
                }
            }
            return result;
        }

        double drag = Math.Exp(-FreeRoamDrag * dt);
        state.Vx *= drag;
        state.Vy *= drag;
        state.X += state.Vx * dt;
        state.Y += state.Vy * dt;

        if (state.X < minX)
        {
            state.X = minX;
            if (state.Vx < 0) { state.Vx = -state.Vx * WallRestitution; result.Bounced = true; }
        }
        else if (state.X > maxX)
        {
            state.X = maxX;
            if (state.Vx > 0) { state.Vx = -state.Vx * WallRestitution; result.Bounced = true; }
        }
        if (state.Y < minY)
        {
            state.Y = minY;
            if (state.Vy < 0) { state.Vy = -state.Vy * WallRestitution; result.Bounced = true; }
        }
        else if (state.Y > maxY)
        {
            state.Y = maxY;
            if (state.Vy > 0) { state.Vy = -state.Vy * WallRestitution; result.Bounced = true; }
        }

        double speed = Math.Sqrt(state.Vx * state.Vx + state.Vy * state.Vy);
        if (speed < SettleSpeed)
        {
            state.Vx = 0;
            state.Vy = 0;
            state.Active = false;
            result.Landed = true;
        }
        return result;
    }
}
