using System;

internal enum RoutinePhase { Dawn, Day, Dusk, Night }
internal enum ForageFood { None, Worm, Berry }

internal static class Routine
{
    public static RoutinePhase At(DateTime local)
    {
        int hour = local.Hour;
        if (hour >= 21 || hour < 6) return RoutinePhase.Night;
        if (hour < 8) return RoutinePhase.Dawn;
        return hour < 19 ? RoutinePhase.Day : RoutinePhase.Dusk;
    }

    public static bool IsQuiet(RoutinePhase phase) { return phase == RoutinePhase.Day || phase == RoutinePhase.Dawn; }

    public static string Label(RoutinePhase phase)
    {
        switch (phase)
        {
            case RoutinePhase.Dawn: return "Рассвет";
            case RoutinePhase.Day: return "День";
            case RoutinePhase.Dusk: return "Сумерки";
            default: return "Ночь";
        }
    }
}
