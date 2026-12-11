using System;

internal static class RoutineVerification
{
    private static void Check(bool state, string message)
    {
        if (!state) throw new Exception(message);
    }

    private static DateTime At(int hour) { return new DateTime(2026, 12, 11, hour, 0, 0); }

    private static PetBrain Make(int hour, double hunger = 20, double trust = 35)
    {
        return new PetBrain(new Random(3), new Profile { Hunger = hunger, Trust = trust }, At(hour));
    }

    public static void Main()
    {
        Check(Routine.At(At(6)) == RoutinePhase.Dawn && Routine.At(At(8)) == RoutinePhase.Day &&
            Routine.At(At(19)) == RoutinePhase.Dusk && Routine.At(At(21)) == RoutinePhase.Night &&
            Routine.At(At(0)) == RoutinePhase.Night, "Transitions at all four boundaries");

        var day = Make(13);
        var night = Make(23);
        int dayAsleep = 0, nightAsleep = 0, dayMoving = 0, nightMoving = 0;
        bool dayWoke = false;
        for (int i = 0; i < 18000; i++)
        {
            day.Step(.05);
            night.Step(.05);
            if (day.Activity == Activity.Sleeping) dayAsleep++;
            if (night.Activity == Activity.Sleeping) nightAsleep++;
            if (day.Activity == Activity.Waking) dayWoke = true;
            if (day.Activity == Activity.Walking || day.Activity == Activity.Running) dayMoving++;
            if (night.Activity == Activity.Walking || night.Activity == Activity.Running) nightMoving++;
        }
        Check(dayWoke && dayAsleep > 3 * nightAsleep && dayAsleep > 9000, "Daytime naps with wake intervals");
        Check(nightMoving > 3 * dayMoving, "More nighttime roaming");

        var hungry = Make(23, 74);
        for (int i = 0; i < 82; i++) hungry.Step(.05);
        Check(hungry.Activity == Activity.Foraging && hungry.ForageFood != ForageFood.None && hungry.Hunger >= 74,
            "Finds a meal but does not eat immediately");
        for (int i = 0; i < 110; i++) hungry.Step(.05);
        Check(hungry.Hunger < 59 && hungry.Activity == Activity.Foraging, "Autonomous meal reduces hunger after pickup");

        var shy = Make(23, 20, 30);
        var tame = Make(23, 20, 91);
        Check(tame.CompanyRadius > shy.CompanyRadius && tame.ComfortDistance < shy.ComfortDistance,
            "Trust changes approach radius and stopping distance");
        bool came = false;
        for (int i = 0; i < 70; i++)
        {
            Check(!shy.TryApproach(167, .05), "Low trust does not initiate company");
            if (tame.TryApproach(167, .05)) { came = true; break; }
        }
        Check(came && tame.Activity == Activity.Approaching, "Tame bird initiates company");
        tame.ReachCompany();
        Check(tame.Activity == Activity.Greeting, "Greeting on arrival");
        Check(!tame.TryApproach(167, 2), "Approach cooldown");

        var dawn = Make(13);
        for (int i = 0; i < 250 && dawn.Activity != Activity.Sleeping; i++) dawn.Step(.05);
        Check(dawn.Activity == Activity.Sleeping, "Daytime initial nap");
        dawn.UpdateClock(At(21));
        Check(dawn.Activity == Activity.Waking, "Dusk or night releases daytime rest");
        Console.WriteLine("PASS: day/night schedule, daytime wake intervals, autonomous forage and trust proximity");
    }
}
