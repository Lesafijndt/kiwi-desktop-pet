using System;
using System.IO;

internal static class CoreVerification
{
    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }

    public static void Main()
    {
        RunAll();
    }

    public static void RunAll()
    {
        TestLookDirections();
        TestSpriteFrameSelection();
        TestFocusSession();
        TestStatusBridge();
        TestPhysics();
        TestLocalization();
        TestProfileV3AndJson();
        TestJumpAndWave();
        TestVoices();
        Console.WriteLine("PASS: sprite atlas, 16 look directions, focus timer, status bridge, physics, localization, v3/JSON profile, and chirps");
    }

    private static void TestLookDirections()
    {
        Check(SpriteAtlas.AngleToLookIndex(0, -100) == 0, "Up is 000");
        Check(SpriteAtlas.AngleToLookIndex(100, -100) == 2, "Up-right is 045");
        Check(SpriteAtlas.AngleToLookIndex(100, 0) == 4, "Right is 090");
        Check(SpriteAtlas.AngleToLookIndex(100, 100) == 6, "Down-right is 135");
        Check(SpriteAtlas.AngleToLookIndex(0, 100) == 8, "Down is 180");
        Check(SpriteAtlas.AngleToLookIndex(-100, 100) == 10, "Down-left is 225");
        Check(SpriteAtlas.AngleToLookIndex(-100, 0) == 12, "Left is 270");
        Check(SpriteAtlas.AngleToLookIndex(-100, -100) == 14, "Up-left is 315");
        Check(SpriteAtlas.AngleToLookIndex(0, 0) == 8, "Zero vector defaults cleanly");

        for (int i = 0; i < 16; i++)
        {
            int row, col;
            SpriteAtlas.LookIndexToCell(i, out row, out col);
            Check(row == (i < 8 ? 9 : 10), "Look row mapping");
            Check(col == i % 8, "Look col mapping");
        }
        double smoothed = SpriteAtlas.SmoothAngle(350, 10, 0.1, 360);
        Check(Math.Abs(smoothed - 10) < 0.01, "Shortest arc wraps across 360->0");
    }

    private static void TestSpriteFrameSelection()
    {
        var rightWalk = SpriteAtlas.SelectFrame(Activity.Walking, 0.5, 1.0, 1, 40, false, false, 0, FocusState.None, AgentStatusKind.None, false, 40, 0);
        var leftWalk = SpriteAtlas.SelectFrame(Activity.Walking, 0.5, 1.0, -1, 40, false, false, 0, FocusState.None, AgentStatusKind.None, false, -40, 0);
        Check(rightWalk.Row == (int)SpriteRow.RunningRight, "Right walk uses row 1");
        Check(leftWalk.Row == (int)SpriteRow.RunningLeft, "Left walk uses row 2");

        var thrown = SpriteAtlas.SelectFrame(Activity.Idle, 0, 1.0, 1, 0, false, false, 0, FocusState.Focusing, AgentStatusKind.Failed, true, 300, -200);
        Check(thrown.Row == (int)SpriteRow.Jumping && thrown.Col == 2, "Thrown overrides all states");

        var held = SpriteAtlas.SelectFrame(Activity.Held, 0, 1.0, 1, 0, false, false, 0, FocusState.Focusing, AgentStatusKind.Running, false, 0, 0);
        Check(held.Row == (int)SpriteRow.Waiting && held.Col >= 2 && held.Col <= 4, "Held uses waiting cols 2..4");

        var petted = SpriteAtlas.SelectFrame(Activity.Petted, 0.5, 1.0, 1, 0, false, false, 0, FocusState.Focusing, AgentStatusKind.Failed, false, 0, 0);
        Check(petted.Row == (int)SpriteRow.Review, "Direct Petted overrides focus/agent status");

        var sleeping = SpriteAtlas.SelectFrame(Activity.Sleeping, 1.0, 1.0, 1, 0, true, false, 0, FocusState.None, AgentStatusKind.None, false, 0, 0);
        Check(sleeping.Row == (int)SpriteRow.Failed && (sleeping.Col == 4 || sleeping.Col == 5), "Sleep uses failed cols 4..5");

        var agent = SpriteAtlas.SelectFrame(Activity.Idle, 0.5, 1.0, 1, 0, false, false, 0, FocusState.Focusing, AgentStatusKind.Waiting, false, 0, 0);
        Check(agent.Row == (int)SpriteRow.Waiting, "Agent status overrides focus timer");

        var focus = SpriteAtlas.SelectFrame(Activity.Idle, 0.5, 1.0, 1, 0, false, false, 0, FocusState.Focusing, AgentStatusKind.None, false, 0, 0);
        Check(focus.Row == (int)SpriteRow.Running, "Focus timer uses thinking row 7");

        var gaze = SpriteAtlas.SelectFrame(Activity.Idle, 0.5, 1.0, 1, 0, false, true, 90, FocusState.None, AgentStatusKind.None, false, 0, 0);
        Check(gaze.IsLook && gaze.Row == 9 && gaze.Col == 4, "Gaze 090 selects row 9 col 4");

        var allActivities = (Activity[])Enum.GetValues(typeof(Activity));
        for (int i = 0; i < allActivities.Length; i++)
        {
            for (double t = 0; t <= 6.5; t += 0.37)
            {
                var frame = SpriteAtlas.SelectFrame(allActivities[i], t, t, i % 2 == 0 ? 1 : -1, 35, i % 3 == 0, true, (t * 53) % 360, FocusState.None, AgentStatusKind.None, false, 0, 0);
                Check(frame.Row >= 0 && frame.Row < SpriteAtlas.Rows, "Frame row in bounds");
                Check(frame.Col >= 0 && frame.Col < SpriteAtlas.RowFrameCounts[frame.Row], "Frame col in bounds");
            }
        }
    }

    private static void TestFocusSession()
    {
        var session = new FocusSession(25);
        Check(session.State == FocusState.None, "Initial focus state None");
        session.Start(1);
        Check(session.State == FocusState.Focusing && session.FormatRemaining() == "01:00", "Start 1m");
        session.Pause();
        Check(session.Step(10) == FocusEvent.None && session.FormatRemaining() == "01:00", "Paused does not advance");
        session.Resume();
        Check(session.Step(59) == FocusEvent.None && session.FormatRemaining() == "00:01", "Countdown 00:01");
        Check(session.Step(1.5) == FocusEvent.Completed && session.State == FocusState.Completed, "Completion event");
        session.Step(FocusSession.CompletedHoldSeconds + 0.1);
        Check(session.State == FocusState.None, "Completion banner clears");

        session.Start(5);
        session.Cancel();
        Check(session.State == FocusState.Aborted, "Cancel transitions to Aborted");
        session.Step(FocusSession.AbortedHoldSeconds + 0.1);
        Check(session.State == FocusState.None, "Aborted banner clears");
    }

    private static void TestStatusBridge()
    {
        AgentStatusKind kind;
        string msg;
        int ttl;
        Check(StatusBridge.TryParseCliArgs(new[] { "--status", "running", "--message", "Building APK", "--ttl", "60" }, out kind, out msg, out ttl), "Parse CLI args");
        Check(kind == AgentStatusKind.Running && msg == "Building APK" && ttl == 60, "CLI values");
        Check(StatusBridge.TryParseCliArgs(new[] { "--status", "waiting", "--message=Need approval", "--ttl=30" }, out kind, out msg, out ttl), "Parse CLI = syntax");
        Check(kind == AgentStatusKind.Waiting && msg == "Need approval" && ttl == 30, "CLI = values");
        Check(!StatusBridge.TryParseCliArgs(new[] { "--status", "bogus" }, out kind, out msg, out ttl), "Reject unknown status");

        string dir = Path.Combine(Path.GetTempPath(), "kiwi-status-" + Guid.NewGuid());
        string file = Path.Combine(dir, "agent.status");
        DateTime now = new DateTime(2026, 12, 28, 12, 0, 0, DateTimeKind.Utc);
        try
        {
            StatusBridge.WriteStatus(file, AgentStatusKind.Review, "PR ready", 90, now);
            var active = StatusBridge.ReadStatus(file, now.AddSeconds(30));
            Check(active.IsActive && active.Kind == AgentStatusKind.Review && active.Message == "PR ready", "Read key=value status");
            var expired = StatusBridge.ReadStatus(file, now.AddSeconds(95));
            Check(!expired.IsActive && expired.Kind == AgentStatusKind.None, "Expired status ignored");

            File.WriteAllText(file, "{\"state\":\"failed\",\"message\":\"Test failed\",\"ttl\":45}");
            File.SetLastWriteTimeUtc(file, now);
            var jsonSnap = StatusBridge.ReadStatus(file, now.AddSeconds(10));
            Check(jsonSnap.IsActive && jsonSnap.Kind == AgentStatusKind.Failed && jsonSnap.Message == "Test failed", "Read flat JSON status");
            var jsonExpired = StatusBridge.ReadStatus(file, now.AddSeconds(60));
            Check(!jsonExpired.IsActive, "Expired JSON status ignored");

            File.WriteAllText(file, "{corrupt json");
            Check(!StatusBridge.ReadStatus(file, now).IsActive, "Corrupt status safe");

            StatusBridge.WriteStatus(file, AgentStatusKind.None, "", 0, now);
            Check(!File.Exists(file), "Clear deletes status file");
        }
        finally
        {
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }
    }

    private static void TestPhysics()
    {
        var free = KiwiPhysics.Launch(10, 50, -900, 0, 200, false);
        Check(free.Active, "Fast throw activates physics");
        bool bounced = false;
        bool landed = false;
        for (int i = 0; i < 200; i++)
        {
            var res = KiwiPhysics.Step(ref free, 0.016, 0, 300, 0, 200, false);
            if (res.Bounced) bounced = true;
            if (res.Landed) { landed = true; break; }
            Check(free.X >= 0 && free.X <= 300 && free.Y >= 0 && free.Y <= 200, "Physics stays inside bounds");
        }
        Check(bounced && landed && !free.Active, "Free roam bounces and settles");

        var fall = KiwiPhysics.Launch(100, 20, 120, 0, 200, true);
        Check(fall.Active, "Snap-to-bottom drops from air");
        for (int i = 0; i < 300 && fall.Active; i++)
            KiwiPhysics.Step(ref fall, 0.016, 0, 300, 0, 200, true);
        Check(!fall.Active && Math.Abs(fall.Y - 200) < 0.01, "Gravity settles on bottom edge");
    }

    private static void TestLocalization()
    {
        Check(Localization.Resolve(AppLanguage.Auto, "ru-RU") == AppLanguage.Ru, "Auto detects Russian");
        Check(Localization.Resolve(AppLanguage.Auto, "en-US") == AppLanguage.En, "Auto detects English");
        Check(Localization.Resolve(AppLanguage.En, "ru-RU") == AppLanguage.En, "Manual EN overrides OS");
        Check(Localization.Resolve(AppLanguage.Ru, "en-US") == AppLanguage.Ru, "Manual RU overrides OS");
        Check(Localization.ActivityLabel(Activity.Sleeping, AppLanguage.Ru) == "Спит", "RU sleep label");
        Check(Localization.ActivityLabel(Activity.Sleeping, AppLanguage.En) == "Sleeping", "EN sleep label");
    }

    private static void TestProfileV3AndJson()
    {
        string dir = Path.Combine(Path.GetTempPath(), "kiwi-v3-" + Guid.NewGuid());
        string file = Path.Combine(dir, "pet.state");
        try
        {
            var profile = new Profile
            {
                Hunger = 42.5, Energy = 66, Mood = 77.25, Trust = 81.5,
                X = 120, Y = 340, Topmost = false, Paused = true,
                Language = "ru", Muted = true, SnapToBottom = true, FocusMinutes = 45
            };
            profile.Save(file);
            var loaded = Profile.Load(file);
            Check(loaded.Language == "ru" && loaded.Muted && loaded.SnapToBottom && loaded.FocusMinutes == 45, "v3 fields roundtrip");

            string json = ProfileJson.ToJson(profile);
            Profile imported;
            Check(ProfileJson.TryFromJson(json, out imported), "JSON import succeeds");
            Check(Math.Abs(imported.Hunger - 42.5) < 0.01 && Math.Abs(imported.Trust - 81.5) < 0.01 &&
                imported.Language == "ru" && imported.Muted && imported.SnapToBottom && imported.FocusMinutes == 45,
                "JSON fields match");
            Profile bad;
            Check(!ProfileJson.TryFromJson("{\"hunger\": 999}", out bad), "Reject out-of-range JSON");
            Check(!ProfileJson.TryFromJson("not json", out bad), "Reject malformed JSON");

            var pet = new PetBrain(new Random(3), new Profile(), new DateTime(2026, 12, 28, 12, 0, 0));
            pet.ApplyImportedNeeds(42.5, 66, 77.25, 81.5);
            Check(Math.Abs(pet.Hunger - 42.5) < 0.01 && Math.Abs(pet.Energy - 66) < 0.01 &&
                Math.Abs(pet.Mood - 77.25) < 0.01 && Math.Abs(pet.Trust - 81.5) < 0.01,
                "ApplyImportedNeeds updates pet needs");
            pet.ApplyImportedNeeds(-10, 150, 200, -5);
            Check(pet.Hunger == 0 && pet.Energy == 100 && pet.Mood == 100 && pet.Trust == 0,
                "ApplyImportedNeeds clamps out-of-range values");
        }
        finally
        {
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }
    }

    private static void TestJumpAndWave()
    {
        var pet = new PetBrain(new Random(7), new Profile(), new DateTime(2026, 12, 28, 22, 0, 0));
        pet.JumpAndWave();
        Check(pet.Activity == Activity.Jumping, "Starts with Jumping");
        pet.Step(1.1);
        Check(pet.Activity == Activity.Waving, "Chains into Waving");
        pet.Step(1.6);
        Check(pet.Activity == Activity.Idle, "Returns to Idle after Waving");
    }

    private static void TestVoices()
    {
        ChirpKind[] kinds = (ChirpKind[])Enum.GetValues(typeof(ChirpKind));
        for (int i = 0; i < kinds.Length; i++)
        {
            using (var wav = KiwiVoice.Create(kinds[i]))
            {
                Check(wav.Length > 44, "WAV header + samples present");
                byte[] header = new byte[4];
                wav.Read(header, 0, 4);
                Check(header[0] == (byte)'R' && header[1] == (byte)'I' && header[2] == (byte)'F' && header[3] == (byte)'F', "RIFF header");
            }
        }
    }
}
