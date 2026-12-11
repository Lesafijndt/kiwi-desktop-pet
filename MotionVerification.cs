using System;

internal static class MotionVerification
{
    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }

    public static void Main()
    {
        var first = Motion.Sample(Activity.Walking, .15, 11, 0);
        var second = Motion.Sample(Activity.Walking, .46, 11, 0);
        Check(first.FootAY + first.FootBY < -1 && second.FootAY + second.FootBY < -1 &&
            (first.FootAY - first.FootBY) * (second.FootAY - second.FootBY) < 0, "Alternating swing legs");
        Check(Motion.Sample(Activity.Sleeping, 3, 11, 0).Eyes > .95, "Closed eyes during sleep");
        Check(Motion.Sample(Activity.Waking, 1.3, 11, 0).Eyes < .1, "Opening eyes when waking");
        Check(Motion.Sample(Activity.Worm, 1.15, 11, 0).HeadAngle > .4, "Head bends toward worm");
        Check(Motion.Sample(Activity.Held, .4, 11, 0).FootAY > 1, "Held feet hang down");
        var pet = new PetBrain(new Random(42), new Profile { Hunger = 65 }, new DateTime(2026, 12, 11, 23, 0, 0));
        pet.Offer(Activity.Worm);
        for (int i = 0; i < 10; i++) pet.Step(.05);
        Check(pet.Hunger >= 65, "Inspecting does not consume the worm");
        for (int i = 0; i < 47; i++) pet.Step(.05);
        Check(pet.Hunger < 40, "Worm is consumed after pickup");
        pet.Play();
        Check(pet.Activity == Activity.Ball, "Ball activity");
        pet.Follow();
        Check(pet.Activity == Activity.Following, "Follow mode");
        pet.Nest();
        Check(pet.Activity == Activity.Nesting, "Nest entry");
        for (int i = 0; i < 56; i++) pet.Step(.05);
        Check(pet.Activity == Activity.Sleeping && pet.InNest, "Settles and sleeps in nest");
        pet.Wake();
        Check(pet.Activity == Activity.Waking && pet.InNest, "Wakes from nest");
        for (int i = 0; i < 40; i++) pet.Step(.05);
        Check(pet.Activity == Activity.Idle && !pet.InNest, "Leaves nest after waking");
        Console.WriteLine("PASS: alternating gait, eye, held motion, food timing, follow, ball, and shelter phases");
    }
}
