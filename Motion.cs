using System;

internal struct Pose
{
    public double BodyX, BodyY, Pitch, Lift, Shift;
    public double HeadAngle, HeadX, HeadY, Eyes, Jaw, Plumage;
    public double FootAX, FootAY, FootBX, FootBY, ToeA, ToeB;
    public double FoodAlpha, FoodLift, BallX, BallLift, NestAlpha, NestSink, Heart;
    public double Litter, LitterShift;

    internal void EaseFrom(Pose prior, double blend)
    {
        BodyX = Mix(prior.BodyX, BodyX, blend);
        BodyY = Mix(prior.BodyY, BodyY, blend);
        Pitch = Mix(prior.Pitch, Pitch, blend);
        Lift = Mix(prior.Lift, Lift, blend);
        Shift = Mix(prior.Shift, Shift, blend);
        HeadAngle = Mix(prior.HeadAngle, HeadAngle, blend);
        HeadX = Mix(prior.HeadX, HeadX, blend);
        HeadY = Mix(prior.HeadY, HeadY, blend);
        Eyes = Mix(prior.Eyes, Eyes, blend);
        Jaw = Mix(prior.Jaw, Jaw, blend);
        Plumage = Mix(prior.Plumage, Plumage, blend);
        FootAX = Mix(prior.FootAX, FootAX, blend);
        FootAY = Mix(prior.FootAY, FootAY, blend);
        FootBX = Mix(prior.FootBX, FootBX, blend);
        FootBY = Mix(prior.FootBY, FootBY, blend);
        ToeA = Mix(prior.ToeA, ToeA, blend);
        ToeB = Mix(prior.ToeB, ToeB, blend);
    }

    private static double Mix(double before, double after, double blend) { return before + (after - before) * blend; }
}

internal static class Motion
{
    public const double WalkCycle = .62;
    private const double Tau = Math.PI * 2;

    public static Pose Sample(Activity activity, double t, double time, double stride)
    {
        double blink = Math.Max(Pulse(time % 5.73, 2.38, .091), .9 * Pulse(time % 11.41, 8.28, .084));
        var p = new Pose { BodyX = 1, BodyY = 1 + .012 * Math.Sin(time * 2.25), Eyes = blink };
        switch (activity)
        {
            case Activity.Walking:
                Gait(ref p, t / WalkCycle, Math.Max(.55, stride), false);
                break;
            case Activity.Running:
                Gait(ref p, t / .39, Math.Max(.75, stride), true);
                break;
            case Activity.Following:
            case Activity.Approaching:
                Gait(ref p, t / WalkCycle, stride, false);
                p.HeadAngle -= (1 - stride) * .11 + (activity == Activity.Approaching ? .065 : 0);
                break;
            case Activity.Greeting:
                p.HeadX = 7 * Pulse(t, 1.04, .98);
                p.HeadAngle = -.24 * Pulse(t, .79, .77) + .13 * Pulse(t, 1.62, .52);
                p.HeadY = -5 * Pulse(t, .76, .71);
                p.Eyes = Math.Max(p.Eyes, .88 * Pulse(t, 1.52, .13));
                break;
            case Activity.Listening:
                p.HeadX = 5 * Pulse(t, .69, .69);
                p.HeadAngle = -.20 * Pulse(t, .76, .75) + .13 * Pulse(t, 1.55, .49);
                p.HeadY = -4 * Pulse(t, .55, .55);
                break;
            case Activity.Exploring:
                p.HeadAngle = .28 * Pulse(t, 1.1, 1.1) + .06 * Math.Sin(t * 22) * Pulse(t, 1.1, .75);
                p.HeadX = 7 * Pulse(t, 1, 1);
                p.HeadY = 6 * Pulse(t, 1.13, 1.01);
                break;
            case Activity.Probing:
                Peck(ref p, Pulse(t, .69, .39) + .88 * Pulse(t, 1.38, .27) + Pulse(t, 2.31, .47));
                break;
            case Activity.Preening:
                double groom = Pulse(t, 1.65, 1.63);
                p.HeadAngle = .48 * groom + .16 * Math.Sin(t * 18) * groom;
                p.HeadX = -25 * groom;
                p.HeadY = -4 * groom;
                p.Pitch = -7 * groom;
                p.Eyes = Math.Max(blink, .72 * groom);
                break;
            case Activity.Scratching:
                double scratch = Pulse(t, .84, .83);
                p.FootBX = -8 * scratch;
                p.FootBY = (-17 - 4 * Math.Sin(t * 38)) * scratch;
                p.Pitch = -9 * scratch;
                p.HeadAngle = -.18 * scratch;
                p.BodyX += .022 * Math.Sin(t * 28) * scratch;
                break;
            case Activity.Ruffling:
                double shake = Pulse(t, .68, .67);
                p.BodyX += (.10 + .025 * Math.Sin(t * 44)) * shake;
                p.BodyY += (.065 + .017 * Math.Cos(t * 44)) * shake;
                p.Pitch = 4.5 * Math.Sin(t * 37) * shake;
                p.Eyes = Math.Max(blink, shake);
                p.Plumage = Math.Sin(t * 31) * shake;
                break;
            case Activity.Stretching:
                double stretch = Pulse(t, 1.17, 1.16);
                p.BodyY += .10 * stretch;
                p.BodyX -= .04 * stretch;
                p.HeadAngle = -.34 * stretch;
                p.HeadX = 10 * stretch;
                p.HeadY = -9 * stretch;
                p.FootAX = -8 * Pulse(t, 1.05, .92);
                p.FootAY = -4 * Pulse(t, 1.05, .92);
                break;
            case Activity.Settling:
                Crouch(ref p, Smooth(t / 1.35), time);
                break;
            case Activity.Nesting:
                p.NestAlpha = Smooth(t / .38);
                Gait(ref p, t / WalkCycle, (1 - Smooth((t - 1.08) / .55)) * .68, false);
                p.Shift = 18 * Smooth((t - .28) / 1.03);
                p.NestSink = Smooth((t - 1.42) / 1.16);
                Crouch(ref p, p.NestSink, time);
                break;
            case Activity.Sleeping:
                Crouch(ref p, 1, time);
                p.NestAlpha = p.NestSink = 1;
                p.Shift = 18;
                break;
            case Activity.Waking:
                double quiet = 1 - Smooth(t / 1.38);
                Crouch(ref p, quiet, time);
                p.NestAlpha = 1 - Smooth((t - .8) / .78);
                p.NestSink = quiet;
                p.Shift = 18 * quiet;
                p.Eyes = Math.Max(blink, 1 - Smooth((t - .14) / .59));
                p.HeadAngle -= .28 * Pulse(t, 1.02, .53);
                break;
            case Activity.Berry:
                p.FoodAlpha = Smooth(t / .25) * (1 - Smooth((t - 1.54) / .17));
                p.FoodLift = 20 * Smooth((t - 1.39) / .26);
                Peck(ref p, Pulse(t, 1.45, .63) + .23 * Pulse(t, .55, .38));
                p.HeadAngle -= .23 * Pulse(t, 2.05, .44) + .10 * Pulse(t, 2.62, .29);
                p.Jaw = Pulse(t, 1.64, .27) + .36 * Pulse(t, 2.16, .18);
                break;
            case Activity.Worm:
                p.FoodAlpha = Smooth(t / .36) * (1 - Smooth((t - 1.89) / .21));
                p.FoodLift = 31 * Smooth((t - 1.56) / .51);
                Peck(ref p, .8 * Pulse(t, 1.03, .49) + Pulse(t, 1.64, .39));
                p.HeadAngle -= .32 * Pulse(t, 2.19, .58) + .14 * Pulse(t, 2.92, .41);
                p.HeadX += 3.5 * Math.Sin((t - 1.65) * 33) * Pulse(t, 1.92, .34);
                p.Jaw = Pulse(t, 1.99, .36) + .34 * Pulse(t, 2.89, .17);
                break;
            case Activity.Foraging:
                Gait(ref p, t / WalkCycle, stride, false);
                p.Litter = Smooth((t - .63) / .45) * (1 - Smooth((t - 3.75) / .78));
                p.LitterShift = 10 * Smooth((t - 2.67) / 1.08);
                Peck(ref p, .75 * Pulse(t, 1.81, .38) + .91 * Pulse(t, 2.61, .28) +
                    .94 * Pulse(t, 3.40, .42) + Pulse(t, 4.75, .63));
                p.HeadX += 5 * Pulse(t, 2.23, .48) + 4 * Pulse(t, 4.1, .41);
                p.FoodAlpha = Smooth((t - 3.48) / .33) * (1 - Smooth((t - 5.02) / .22));
                p.FoodLift = 28 * Smooth((t - 4.72) / .46);
                p.HeadAngle -= .30 * Pulse(t, 5.38, .48) + .1 * Pulse(t, 6.09, .35);
                p.Jaw = Pulse(t, 5.03, .32) + .50 * Pulse(t, 5.86, .18);
                break;
            case Activity.Ball:
                double firstPush = Pulse(t, 1.17, .48);
                double secondPush = Pulse(t, 3.47, .49);
                double thirdPush = Pulse(t, 5.06, .44);
                Peck(ref p, .86 * (firstPush + secondPush + thirdPush));
                p.BallX = 6 + Roll(t, 1.2) + .88 * Roll(t, 3.5) + .60 * Roll(t, 5.1);
                p.BallLift = 4 * (Pulse(t, 1.36, .16) + Pulse(t, 3.65, .15) + Pulse(t, 5.22, .13));
                p.FoodAlpha = Smooth(t / .37) * (1 - Smooth((t - 5.73) / .46));
                double chase = Pulse(t, 2.39, .8) + Pulse(t, 4.36, .49);
                Gait(ref p, t / .44, chase, false);
                break;
            case Activity.Petted:
                double relax = Pulse(t, .84, .8);
                p.BodyY -= .085 * relax;
                p.HeadAngle = -.23 * relax + .045 * Math.Sin(t * 11) * relax;
                p.HeadX = -4 * relax;
                p.Eyes = Math.Max(blink, .96 * relax);
                p.Heart = Smooth(t / .33) * (1 - Smooth((t - 1.13) / .78));
                break;
            case Activity.Held:
                p.BodyY += .048;
                p.Pitch = 5 * Math.Sin(t * 9);
                p.FootAX = 7 * Math.Cos(t * 12);
                p.FootBX = -6 * Math.Cos(t * 12);
                p.FootAY = 6 + 3 * Math.Sin(t * 12);
                p.FootBY = 6 - 3 * Math.Sin(t * 12);
                p.HeadAngle = -.15 + .08 * Math.Sin(t * 10);
                break;
            case Activity.Landing:
                double land = Pulse(t, .14, .15);
                p.BodyY -= .19 * land;
                p.BodyX += .065 * land;
                p.HeadAngle = .16 * land;
                p.Lift = 7 * Pulse(t, .33, .12);
                break;
            case Activity.Startled:
                double recoil = Pulse(t, .22, .22);
                p.HeadX = -11 * recoil;
                p.HeadAngle = -.23 * recoil;
                p.Shift = -12 * Pulse(t, .38, .35);
                p.Lift = 4 * Pulse(t, .32, .27);
                p.BodyY += .10 * recoil;
                break;
            case Activity.Calling:
                double call = Pulse(t, .71, .55) + .87 * Pulse(t, 1.65, .49);
                p.HeadAngle = -.36 * call;
                p.BodyY += .08 * call;
                p.HeadX = 6 * call;
                p.HeadY = -8 * call;
                p.Jaw = .92 * call;
                break;
            case Activity.Jumping:
                double crouch = Pulse(t, .10, .12) + .85 * Pulse(t, .92, .12);
                double air = Math.Sin(Math.Max(0, Math.Min(1, (t - .14) / .68)) * Math.PI);
                if (t < .14 || t > .82) air = 0;
                p.BodyY -= .11 * crouch - .055 * air;
                p.BodyX += .06 * crouch - .03 * air;
                p.Lift = 28 * air;
                p.FootAY = -8 * air;
                p.FootBY = -9 * air;
                p.ToeA = 4 * air;
                p.ToeB = 4 * air;
                p.HeadAngle = -.24 * air + .10 * crouch;
                p.HeadY = -4 * air;
                p.Jaw = .45 * Pulse(t, .44, .22);
                break;
            case Activity.Waving:
                double greet = Pulse(t, .72, .68);
                double bob = Math.Sin(t * 14) * greet;
                p.Lift = 5 * Math.Abs(Math.Sin(t * 9.5)) * greet;
                p.FootAY = -5 * Math.Max(0, Math.Sin(t * 12)) * greet;
                p.FootBY = -5 * Math.Max(0, -Math.Sin(t * 12)) * greet;
                p.HeadAngle = -.22 * greet + .11 * bob;
                p.HeadX = 6 * greet;
                p.HeadY = -6 * greet + 2.5 * bob;
                p.BodyY += .03 * greet;
                p.Eyes = Math.Max(blink, .78 * Pulse(t, .76, .28));
                p.Jaw = .55 * Pulse(t, .55, .24) + .40 * Pulse(t, 1.05, .20);
                p.Heart = Smooth(t / .28) * (1 - Smooth((t - .98) / .48));
                break;
        }
        return p;
    }

    public static Pose SampleThrown(double time, double vx, double vy)
    {
        double pitch = vx * 0.025;
        if (pitch < -24) pitch = -24;
        if (pitch > 24) pitch = 24;
        return new Pose
        {
            BodyX = 0.96,
            BodyY = 1.05,
            Pitch = pitch,
            HeadAngle = -0.18 + 0.08 * Math.Sin(time * 12),
            HeadX = 3 * Math.Sin(time * 10),
            HeadY = -3,
            Eyes = 0,
            Jaw = 0.25,
            FootAX = 8 * Math.Cos(time * 16),
            FootBX = -7 * Math.Cos(time * 16),
            FootAY = 7 + 3 * Math.Sin(time * 16),
            FootBY = 7 - 3 * Math.Sin(time * 16)
        };
    }

    public static void ApplyGaze(ref Pose p, double gazePitch, double gazeLean)
    {
        double gp = Math.Max(-1, Math.Min(1, gazePitch));
        double gl = Math.Max(-1, Math.Min(1, gazeLean));
        p.HeadAngle += gp * 0.24;
        p.HeadY += gp * 4.5;
        p.HeadX += gl * 3.5;
    }

    public static void ApplyCompanionOverlay(ref Pose p, FocusState focus, AgentStatusKind agent, double time)
    {
        if (agent != AgentStatusKind.None)
        {
            switch (agent)
            {
                case AgentStatusKind.Running:
                    p.Pitch += 2.6;
                    p.HeadAngle += 0.10 + 0.06 * Math.Sin(time * 3.4);
                    p.HeadX += 3.5;
                    p.HeadY += 2.0 * Math.Sin(time * 3.4);
                    return;
                case AgentStatusKind.Waiting:
                    p.HeadAngle -= 0.19 + 0.04 * Math.Sin(time * 2.2);
                    p.HeadX += 4.5;
                    p.HeadY -= 3.5;
                    return;
                case AgentStatusKind.Review:
                    double bounce = Math.Abs(Math.Sin(time * 5.2));
                    p.Lift += 6.5 * bounce;
                    p.HeadAngle -= 0.18;
                    p.Eyes = Math.Max(p.Eyes, 0.85 * (0.65 + 0.35 * Math.Sin(time * 3.0)));
                    p.BodyY += 0.03 * bounce;
                    return;
                case AgentStatusKind.Failed:
                    p.BodyY -= 0.09;
                    p.BodyX += 0.04;
                    p.HeadAngle += 0.24;
                    p.HeadY += 4.5;
                    p.Eyes = Math.Max(p.Eyes, 0.58);
                    return;
            }
        }

        switch (focus)
        {
            case FocusState.Focusing:
                p.Pitch += 2.2;
                p.HeadAngle += 0.08 + 0.05 * Math.Sin(time * 2.6);
                p.HeadX += 3.0;
                break;
            case FocusState.Paused:
                p.HeadAngle -= 0.16;
                p.HeadY -= 3.0;
                break;
            case FocusState.Completed:
                double hop = Math.Abs(Math.Sin(time * 5.0));
                p.Lift += 7.0 * hop;
                p.HeadAngle -= 0.20;
                p.Eyes = Math.Max(p.Eyes, 0.88);
                p.BodyY += 0.035 * hop;
                break;
            case FocusState.Aborted:
                p.BodyY -= 0.08;
                p.BodyX += 0.04;
                p.HeadAngle += 0.22;
                p.HeadY += 4.0;
                p.Eyes = Math.Max(p.Eyes, 0.52);
                break;
        }
    }

    private static void Gait(ref Pose p, double cycles, double strength, bool running)
    {
        double phase = cycles % 1;
        double amplitude = (running ? 13 : 10) * strength;
        Step(phase, amplitude, running ? 15 * strength : 9 * strength, out p.FootAX, out p.FootAY, out p.ToeA);
        Step((phase + .5) % 1, amplitude, running ? 15 * strength : 9 * strength, out p.FootBX, out p.FootBY, out p.ToeB);
        p.Lift += Math.Abs(Math.Sin(phase * Tau)) * (running ? 7 : 2.9) * strength;
        p.Pitch += Math.Sin(phase * Tau) * (running ? 4 : 2.6) * strength + (running ? 4 : 0);
        p.HeadAngle += .048 * Math.Sin(phase * Tau * 2 - .75) * strength;
        p.HeadX += (running ? 4.4 : 2.8) * strength * Math.Sin(phase * Tau);
        p.HeadY += .46 * p.Lift;
    }

    private static void Step(double t, double width, double lift, out double x, out double y, out double toe)
    {
        const double plant = .53;
        if (t < plant)
        {
            x = width * (1 - 2 * t / plant);
            y = 0;
            toe = -lift * .19 * Pulse(t, .057, .075);
            return;
        }
        double swing = (t - plant) / (1 - plant);
        x = width * (2 * Smooth(swing) - 1);
        y = -lift * Math.Sin(swing * Math.PI);
        toe = lift * .31 * Pulse(swing, .32, .33) - lift * .22 * Pulse(swing, .82, .2);
    }

    private static void Peck(ref Pose p, double amount)
    {
        p.HeadAngle += .78 * amount;
        p.HeadY += 13 * amount;
        p.Pitch += 5 * amount;
        p.BodyY -= .04 * amount;
    }

    private static void Crouch(ref Pose p, double depth, double time)
    {
        p.BodyX += .115 * depth;
        p.BodyY -= (.27 - .006 * Math.Sin(time * 2.1)) * depth;
        p.HeadX -= 13 * depth;
        p.HeadAngle += .34 * depth;
        p.HeadY += 7 * depth;
        p.Eyes = Math.Max(p.Eyes, depth);
    }

    private static double Roll(double t, double start)
    {
        return 14 * Smooth((t - start) / .52) * (1 - Smooth((t - start - .53) / .96));
    }

    private static double Pulse(double time, double center, double radius)
    {
        return Smooth(1 - Math.Abs(time - center) / radius);
    }

    internal static double Smooth(double value)
    {
        value = Math.Max(0, Math.Min(1, value));
        return value * value * (3 - 2 * value);
    }
}
