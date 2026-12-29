using System;

internal enum FocusState { None, Focusing, Paused, Completed, Aborted }
internal enum FocusEvent { None, Completed, Aborted }

internal sealed class FocusSession
{
    public const double CompletedHoldSeconds = 8.0;
    public const double AbortedHoldSeconds = 5.0;

    private double bannerRemaining;

    public FocusState State { get; private set; }
    public double TotalSeconds { get; private set; }
    public double RemainingSeconds { get; private set; }
    public int DefaultMinutes { get; set; }

    public FocusSession(int defaultMinutes = 25)
    {
        DefaultMinutes = ClampMinutes(defaultMinutes);
        State = FocusState.None;
    }

    public void Start(int minutes)
    {
        int clamped = ClampMinutes(minutes);
        DefaultMinutes = clamped;
        TotalSeconds = clamped * 60.0;
        RemainingSeconds = TotalSeconds;
        bannerRemaining = 0;
        State = FocusState.Focusing;
    }

    public void Pause()
    {
        if (State == FocusState.Focusing) State = FocusState.Paused;
    }

    public void Resume()
    {
        if (State == FocusState.Paused) State = FocusState.Focusing;
    }

    public void Cancel()
    {
        if (State == FocusState.Focusing || State == FocusState.Paused)
        {
            RemainingSeconds = 0;
            bannerRemaining = AbortedHoldSeconds;
            State = FocusState.Aborted;
        }
        else if (State != FocusState.None)
        {
            Clear();
        }
    }

    public void Clear()
    {
        State = FocusState.None;
        TotalSeconds = 0;
        RemainingSeconds = 0;
        bannerRemaining = 0;
    }

    public FocusEvent Step(double seconds)
    {
        if (seconds <= 0) return FocusEvent.None;
        if (State == FocusState.Focusing)
        {
            RemainingSeconds -= seconds;
            if (RemainingSeconds <= 0)
            {
                RemainingSeconds = 0;
                bannerRemaining = CompletedHoldSeconds;
                State = FocusState.Completed;
                return FocusEvent.Completed;
            }
        }
        else if (State == FocusState.Completed || State == FocusState.Aborted)
        {
            bannerRemaining -= seconds;
            if (bannerRemaining <= 0) Clear();
        }
        return FocusEvent.None;
    }

    public string FormatRemaining()
    {
        int total = (int)Math.Ceiling(Math.Max(0, RemainingSeconds));
        int minutes = total / 60;
        int secs = total % 60;
        return string.Format("{0:00}:{1:00}", minutes, secs);
    }

    public double Progress
    {
        get
        {
            if (TotalSeconds <= 0) return 0;
            double ratio = 1.0 - RemainingSeconds / TotalSeconds;
            if (ratio < 0) return 0;
            if (ratio > 1) return 1;
            return ratio;
        }
    }

    private static int ClampMinutes(int minutes)
    {
        if (minutes < 1) return 1;
        if (minutes > 180) return 180;
        return minutes;
    }
}
