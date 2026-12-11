using System;
using System.IO;

internal static class Verification
{
    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }

    public static void Main()
    {
        var pet = new PetBrain(new Random(12), null, new DateTime(2026, 12, 11, 23, 0, 0));
        pet.Play();
        Check(pet.Activity == Activity.Ball && pet.Mood > 65, "Play response");
        pet.Pet();
        Check(pet.Activity == Activity.Petted && pet.Mood > 75 && pet.Trust > 35, "Pet response");
        pet.Feed();
        pet.Step(1.8);
        Check(pet.Activity == Activity.Berry && pet.Hunger < 5, "Timed feed response");
        pet.Sleep();
        double energy = pet.Energy;
        for (int i = 0; i < 60; i++) pet.Step(.05);
        Check(pet.Activity == Activity.Sleeping && pet.Energy > energy, "Rest restores energy");
        pet.Wake();
        pet.Step(1.7);
        Check(pet.Activity == Activity.Idle, "Wake response");

        bool walked = false, explored = false, slept = false;
        for (int i = 0; i < 17000; i++)
        {
            pet.Step(.05);
            walked |= pet.Activity == Activity.Walking;
            explored |= pet.Activity == Activity.Exploring;
            slept |= pet.Activity == Activity.Sleeping;
            Check(pet.Energy >= 0 && pet.Energy <= 100 && pet.Hunger >= 0 && pet.Hunger <= 100 &&
                pet.Mood >= 0 && pet.Mood <= 100, "Needs stay within bounds");
        }
        Check(walked && explored && slept, "Autonomous routine");

        string directory = Path.Combine(Path.GetTempPath(), "kiwi-check-" + Guid.NewGuid());
        string file = Path.Combine(directory, "pet.state");
        var profile = new Profile { Hunger = 38.25, Mood = 71, Energy = 52, Trust = 58.25, X = -500, Y = 410,
            Topmost = false, Paused = true };
        try
        {
            profile.Save(file);
            profile.Save(file);
            var saved = Profile.Load(file);
            Check(saved.Hunger == 38.25 && saved.Mood == 71 && saved.Energy == 52 &&
                saved.X == -500 && saved.Y == 410 && !saved.Topmost && saved.Paused && saved.Trust == 58.25, "Profile roundtrip");
            File.WriteAllLines(file, new[] { "1", "21", "52", "80", "-300", "400", "1", "0" });
            var prior = Profile.Load(file);
            Check(prior.Hunger == 21 && prior.Mood == 80 && prior.Energy == 52 && prior.Trust == 35 && prior.X == -300,
                "Legacy profile migration");
            File.WriteAllText(file, "corrupt");
            Check(double.IsNaN(Profile.Load(file).X), "Invalid profile fallback");
        }
        finally { if (Directory.Exists(directory)) Directory.Delete(directory, true); }
        Console.WriteLine("PASS: care, autonomous activity, needs, and persistence");
    }
}
