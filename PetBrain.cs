using System;
using System.Globalization;
using System.IO;

internal enum Activity
{
    Idle, Walking, Running, Listening, Exploring, Probing, Preening, Scratching, Ruffling, Stretching,
    Settling, Sleeping, Waking, Nesting, Berry, Worm, Ball, Following, Petted, Held, Landing, Startled, Calling,
    Foraging, Approaching, Greeting, Jumping, Waving
}

internal sealed class PetBrain
{
    private readonly Random random;
    private double untilNext;
    private bool consumed, waveAfterJump;
    private double awakeTime, dayWakeWindow, companyDwell, companyCooldown;
    public Activity Activity { get; private set; }
    public double Age { get; private set; }
    public double Hunger { get; private set; }
    public double Energy { get; private set; }
    public double Mood { get; private set; }
    public double Trust { get; private set; }
    public int Direction { get; private set; }
    public bool InNest { get; private set; }
    public bool IsAutomatic { get; private set; }
    public RoutinePhase Phase { get; private set; }
    public ForageFood ForageFood { get; private set; }
    public double CompanyRadius { get { return 95 + Trust * 2.1; } }
    public double ComfortDistance { get { return 119 - Trust * .65; } }

    public PetBrain(Random random, Profile profile = null, DateTime? local = null)
    {
        this.random = random;
        profile = profile ?? new Profile();
        Hunger = profile.Hunger;
        Energy = profile.Energy;
        Mood = profile.Mood;
        Trust = profile.Trust;
        Direction = -1;
        Phase = Routine.At(local ?? DateTime.Now);
        dayWakeWindow = 12 + random.NextDouble() * 9;
        if (Routine.IsQuiet(Phase)) awakeTime = dayWakeWindow - 2.75;
        Start(Activity.Idle, 3, true);
    }

    public void ApplyImportedNeeds(double hunger, double energy, double mood, double trust)
    {
        Hunger = Bound(hunger);
        Energy = Bound(energy);
        Mood = Bound(mood);
        Trust = Bound(trust);
    }

    public void UpdateClock(DateTime local)
    {
        RoutinePhase next = Routine.At(local);
        if (next == Phase) return;
        bool wasQuiet = Routine.IsQuiet(Phase);
        Phase = next;
        if (wasQuiet && !Routine.IsQuiet(next) && IsAutomatic &&
            (Activity == Activity.Sleeping || Activity == Activity.Nesting) && Energy >= 30)
            Start(Activity.Waking, 1.65, true);
        if (!wasQuiet && Routine.IsQuiet(next)) awakeTime = dayWakeWindow - 9;
    }

    public void Step(double seconds, bool autonomous = true)
    {
        if (!autonomous && IsAutomatic) return;
        Age += seconds;
        bool sleeping = Activity == Activity.Sleeping;
        bool active = Activity == Activity.Walking || Activity == Activity.Running || Activity == Activity.Ball ||
            Activity == Activity.Following || Activity == Activity.Approaching || Activity == Activity.Foraging;
        bool quiet = Routine.IsQuiet(Phase);
        if (autonomous) companyCooldown = Math.Max(0, companyCooldown - seconds);
        if (!sleeping) awakeTime += seconds;
        Hunger = Bound(Hunger + seconds * (sleeping ? .047 : active ? .165 : .085));
        Energy = Bound(Energy + seconds * (sleeping ? (quiet ? 1.0 : 1.65) : active ? -.28 : -.065));
        Mood = Bound(Mood + seconds * (Hunger > 72 ? -.13 : -.035));

        if (!consumed && ((Activity == Activity.Berry && Age >= 1.65) ||
            (Activity == Activity.Worm && Age >= 2.04)))
        {
            Hunger = Bound(Hunger - (Activity == Activity.Worm ? 39 : 27));
            Mood = Bound(Mood + 6);
            Trust = Bound(Trust + 2);
            consumed = true;
        }
        if (!consumed && Activity == Activity.Foraging && ForageFood != ForageFood.None && Age >= 5.19)
        {
            Hunger = Bound(Hunger - (ForageFood == ForageFood.Worm ? 39 : 28));
            Mood = Bound(Mood + 3);
            consumed = true;
        }
        if (sleeping)
        {
            bool hungryWake = IsAutomatic && quiet && Hunger >= 71 && Age > 10;
            if (Age < untilNext && !hungryWake) return;
            bool wake = IsAutomatic ? quiet || Energy >= 67 : Energy >= 87;
            if (wake)
            {
                awakeTime = 0;
                dayWakeWindow = 12 + random.NextDouble() * 11;
                Start(Activity.Waking, 1.65, IsAutomatic);
            }
            return;
        }

        if (Age < untilNext) return;

        if (Activity == Activity.Nesting || Activity == Activity.Settling)
        {
            double duration = IsAutomatic && quiet ? 52 + random.NextDouble() * 40 : 12;
            Start(Activity.Sleeping, duration, IsAutomatic);
            return;
        }

        if (Activity == Activity.Jumping && waveAfterJump)
        {
            waveAfterJump = false;
            Start(Activity.Waving, 1.5);
            return;
        }

        if (Activity != Activity.Idle)
        {
            InNest = false;
            Start(Activity.Idle, quiet ? 2 + random.NextDouble() * 3 : .5 + random.NextDouble() * 2.3, true);
            return;
        }

        double hungryAt = quiet ? 55 : 39;
        if (Hunger >= hungryAt && Energy >= 15)
        {
            BeginForage(true, true);
            return;
        }
        if (Energy < (quiet ? 43 : 27) || (quiet && awakeTime >= dayWakeWindow))
        {
            InNest = true;
            Start(Activity.Nesting, 2.7, true);
            return;
        }

        int choice = random.Next(100);
        if (quiet)
        {
            if (choice < 15) Start(Activity.Walking, 2.3 + random.NextDouble() * 2.1, true);
            else if (choice < 36) Start(Activity.Stretching, 2.6, true);
            else if (choice < 56) Start(Activity.Preening, 3.5, true);
            else if (choice < 76) Start(Activity.Listening, 2.4, true);
            else Start(Activity.Idle, 3.2 + random.NextDouble() * 3, true);
            return;
        }
        if (choice < 35)
        {
            Face(random.Next(2) == 0 ? -1 : 1);
            Start(Activity.Walking, 3.7 + random.NextDouble() * 5, true);
        }
        else if (choice < 44 && Energy > 48) Start(Activity.Running, 1.6 + random.NextDouble(), true);
        else if (choice < 56) Start(Activity.Exploring, 2.5, true);
        else if (choice < 68) BeginForage(Hunger >= 14 && random.Next(5) != 0, true);
        else if (choice < 76) Start(Activity.Preening, 3.5, true);
        else if (choice < 82) Start(Activity.Scratching, 1.75, true);
        else if (choice < 88) Start(Activity.Ruffling, 1.4, true);
        else if (choice < 94) Start(Activity.Stretching, 2.6, true);
        else Start(Activity.Listening, 2.2, true);
    }

    private void BeginForage(bool success, bool automatic)
    {
        InNest = false;
        consumed = false;
        ForageFood = !success ? ForageFood.None : random.Next(4) == 0 ? ForageFood.Berry : ForageFood.Worm;
        Start(Activity.Foraging, success ? 7.05 : 4.55, automatic);
    }

    public bool TryApproach(double distance, double dwellSeconds)
    {
        double minimumTrust = Routine.IsQuiet(Phase) ? 64 : 42;
        bool available = IsAutomatic && (Activity == Activity.Idle || Activity == Activity.Walking ||
            Activity == Activity.Exploring || Activity == Activity.Listening);
        if (!available || Trust < minimumTrust || Energy < 34 || Hunger > 60 || companyCooldown > 0 ||
            distance > CompanyRadius || distance <= ComfortDistance)
        {
            companyDwell = 0;
            return false;
        }
        companyDwell += dwellSeconds;
        if (companyDwell < .65 + (100 - Trust) * .044) return false;
        companyDwell = 0;
        companyCooldown = 17 + (100 - Trust) * .75 + (Routine.IsQuiet(Phase) ? 20 : 0);
        Start(Activity.Approaching, 8.5, true);
        return true;
    }

    public void ReachCompany()
    {
        if (Activity != Activity.Approaching) return;
        Start(Activity.Greeting, 2.3, true);
        Mood = Bound(Mood + 2);
    }

    public void LoseCompany()
    {
        if (Activity == Activity.Approaching) Start(Activity.Listening, 1.2, true);
    }

    public void Turn() { Direction = -Direction; }
    public void Face(int direction) { Direction = direction < 0 ? -1 : 1; }
    public void Wake()
    {
        awakeTime = 0;
        Start(Activity.Waking, 1.65);
    }
    public void Sleep() { InNest = false; Start(Activity.Settling, 1.35); }
    public void Nest() { InNest = true; Start(Activity.Nesting, 2.7); }
    public void Feed() { Offer(Activity.Berry); }
    public void Offer(Activity food)
    {
        InNest = false;
        consumed = false;
        Start(food, food == Activity.Worm ? 3.95 : 3.2);
    }
    public void Play()
    {
        InNest = false;
        Mood = Bound(Mood + 12);
        Energy = Bound(Energy - 4);
        Start(Activity.Ball, 6.2);
    }
    public void Follow() { InNest = false; Start(Activity.Following, 15); }
    public void Listen(int direction, bool sudden)
    {
        if (Activity != Activity.Idle && Activity != Activity.Walking && Activity != Activity.Exploring) return;
        Face(direction);
        Start(sudden && Trust < 42 ? Activity.Startled : Activity.Listening, sudden ? 1.25 : 2, true);
    }
    public void Call() { InNest = false; Start(Activity.Calling, 2.45); }
    public void Search() { BeginForage(random.Next(5) != 0 || Hunger >= 35, false); }
    public void Pet()
    {
        if (Activity == Activity.Sleeping && InNest) { Wake(); return; }
        Mood = Bound(Mood + 8);
        Trust = Bound(Trust + 1.7);
        Start(Activity.Petted, 2.15);
    }
    public void Jump()
    {
        InNest = false;
        Mood = Bound(Mood + 6);
        Energy = Bound(Energy - 1);
        Start(Activity.Jumping, 1.1);
    }
    public void Wave()
    {
        InNest = false;
        Mood = Bound(Mood + 4);
        Trust = Bound(Trust + 0.8);
        Start(Activity.Waving, 1.5);
    }
    public void JumpAndWave()
    {
        InNest = false;
        Mood = Bound(Mood + 8);
        Energy = Bound(Energy - 1);
        Trust = Bound(Trust + 0.8);
        Start(Activity.Jumping, 1.0);
        waveAfterJump = true;
    }
    public void PickUp() { InNest = false; Start(Activity.Held, double.PositiveInfinity); }
    public void Land() { Start(Activity.Landing, .48); }

    private void Start(Activity activity, double duration, bool automatic = false)
    {
        Activity = activity;
        Age = 0;
        untilNext = duration;
        IsAutomatic = automatic;
        waveAfterJump = false;
    }

    private static double Bound(double value) { return Math.Max(0, Math.Min(100, value)); }
}

internal sealed class Profile
{
    public double Hunger = 20, Energy = 75, Mood = 62, Trust = 35;
    public double X = double.NaN, Y = double.NaN;
    public bool Topmost = true, Paused;
    public string Language = "auto";
    public bool Muted;
    public bool SnapToBottom;
    public int FocusMinutes = 25;

    public static Profile Load(string file)
    {
        var profile = new Profile();
        try
        {
            if (string.IsNullOrEmpty(file) || !File.Exists(file)) return profile;
            string[] lines = File.ReadAllLines(file);
            if (lines.Length < 8 || (lines[0] != "1" && lines[0] != "2" && lines[0] != "3")) return profile;
            profile.Hunger = ReadNumber(lines[1], profile.Hunger, 0, 100);
            profile.Energy = ReadNumber(lines[2], profile.Energy, 0, 100);
            profile.Mood = ReadNumber(lines[3], profile.Mood, 0, 100);
            profile.X = ReadNumber(lines[4], profile.X, -50000, 50000);
            profile.Y = ReadNumber(lines[5], profile.Y, -50000, 50000);
            profile.Topmost = lines[6] != "0";
            profile.Paused = lines[7] == "1";
            if ((lines[0] == "2" || lines[0] == "3") && lines.Length >= 9)
                profile.Trust = ReadNumber(lines[8], profile.Trust, 0, 100);
            if (lines[0] == "3" && lines.Length >= 13)
            {
                profile.Language = Localization.ToPreferenceCode(Localization.ParsePreference(lines[9]));
                profile.Muted = lines[10] == "1";
                profile.SnapToBottom = lines[11] == "1";
                profile.FocusMinutes = (int)Math.Round(ReadNumber(lines[12], 25, 1, 180));
            }
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        return profile;
    }

    public void Save(string file)
    {
        string dir = Path.GetDirectoryName(file);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        var format = CultureInfo.InvariantCulture;
        string temp = file + ".tmp";
        string lang = Localization.ToPreferenceCode(Localization.ParsePreference(Language));
        int focus = FocusMinutes < 1 ? 1 : FocusMinutes > 180 ? 180 : FocusMinutes;
        File.WriteAllLines(temp, new[] {
            "3",
            Hunger.ToString("R", format),
            Energy.ToString("R", format),
            Mood.ToString("R", format),
            X.ToString("R", format),
            Y.ToString("R", format),
            Topmost ? "1" : "0",
            Paused ? "1" : "0",
            Trust.ToString("R", format),
            lang,
            Muted ? "1" : "0",
            SnapToBottom ? "1" : "0",
            focus.ToString(format)
        });
        if (File.Exists(file)) File.Replace(temp, file, null);
        else File.Move(temp, file);
    }

    private static double ReadNumber(string text, double fallback, double minimum, double maximum)
    {
        double value;
        return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
            && value >= minimum && value <= maximum ? value : fallback;
    }
}

internal static class ProfileJson
{
    public static string ToJson(Profile profile)
    {
        if (profile == null) profile = new Profile();
        var fmt = CultureInfo.InvariantCulture;
        string lang = Localization.ToPreferenceCode(Localization.ParsePreference(profile.Language));
        int focus = profile.FocusMinutes < 1 ? 1 : profile.FocusMinutes > 180 ? 180 : profile.FocusMinutes;
        return string.Format(fmt,
            "{{\n  \"version\": 3,\n  \"hunger\": {0:0.##},\n  \"energy\": {1:0.##},\n  \"mood\": {2:0.##},\n  \"trust\": {3:0.##},\n  \"language\": \"{4}\",\n  \"muted\": {5},\n  \"snapToBottom\": {6},\n  \"focusMinutes\": {7}\n}}",
            Clamp(profile.Hunger, 0, 100),
            Clamp(profile.Energy, 0, 100),
            Clamp(profile.Mood, 0, 100),
            Clamp(profile.Trust, 0, 100),
            SimpleJson.Escape(lang),
            profile.Muted ? "true" : "false",
            profile.SnapToBottom ? "true" : "false",
            focus);
    }

    public static bool TryFromJson(string json, out Profile profile)
    {
        profile = null;
        var map = SimpleJson.ParseFlatObject(json);
        if (map == null || map.Count == 0) return false;
        var next = new Profile();
        string raw;
        double num;
        if (!map.TryGetValue("hunger", out raw) || !TryDouble(raw, 0, 100, out num)) return false;
        next.Hunger = num;
        if (!map.TryGetValue("energy", out raw) || !TryDouble(raw, 0, 100, out num)) return false;
        next.Energy = num;
        if (!map.TryGetValue("mood", out raw) || !TryDouble(raw, 0, 100, out num)) return false;
        next.Mood = num;
        if (map.TryGetValue("trust", out raw) && TryDouble(raw, 0, 100, out num)) next.Trust = num;
        if (map.TryGetValue("language", out raw))
            next.Language = Localization.ToPreferenceCode(Localization.ParsePreference(raw));
        if (map.TryGetValue("muted", out raw)) next.Muted = string.Equals(raw, "true", StringComparison.OrdinalIgnoreCase);
        if (map.TryGetValue("snapToBottom", out raw)) next.SnapToBottom = string.Equals(raw, "true", StringComparison.OrdinalIgnoreCase);
        if (map.TryGetValue("focusMinutes", out raw) && TryDouble(raw, 1, 180, out num))
            next.FocusMinutes = (int)Math.Round(num);
        profile = next;
        return true;
    }

    private static bool TryDouble(string text, double min, double max, out double value)
    {
        return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
            && !double.IsNaN(value) && !double.IsInfinity(value) && value >= min && value <= max;
    }

    private static double Clamp(double value, double min, double max)
    {
        if (value < min) return min;
        if (value > max) return max;
        return value;
    }
}
