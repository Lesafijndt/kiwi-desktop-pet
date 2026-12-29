using System;
using System.Globalization;

internal enum AppLanguage { Auto, En, Ru }

internal static class Localization
{
    public static AppLanguage ParsePreference(string text)
    {
        if (string.IsNullOrEmpty(text)) return AppLanguage.Auto;
        string lower = text.Trim().ToLowerInvariant();
        if (lower == "en" || lower == "english") return AppLanguage.En;
        if (lower == "ru" || lower == "russian") return AppLanguage.Ru;
        return AppLanguage.Auto;
    }

    public static string ToPreferenceCode(AppLanguage pref)
    {
        switch (pref)
        {
            case AppLanguage.En: return "en";
            case AppLanguage.Ru: return "ru";
            default: return "auto";
        }
    }

    public static AppLanguage Resolve(AppLanguage pref, string cultureName)
    {
        if (pref == AppLanguage.En || pref == AppLanguage.Ru) return pref;
        if (string.IsNullOrEmpty(cultureName))
            cultureName = CultureInfo.CurrentUICulture.Name;
        if (!string.IsNullOrEmpty(cultureName) &&
            cultureName.StartsWith("ru", StringComparison.OrdinalIgnoreCase))
            return AppLanguage.Ru;
        return AppLanguage.En;
    }

    public static string PetName(AppLanguage lang)
    {
        return lang == AppLanguage.Ru ? "Киви" : "Kiwi";
    }

    public static string TrayTooltip(AppLanguage lang)
    {
        return lang == AppLanguage.Ru ? "Киви — питомец" : "Kiwi — desktop pet";
    }

    public static string PhaseLabel(RoutinePhase phase, AppLanguage lang)
    {
        if (lang == AppLanguage.Ru) return Routine.Label(phase);
        switch (phase)
        {
            case RoutinePhase.Dawn: return "Dawn";
            case RoutinePhase.Day: return "Day";
            case RoutinePhase.Dusk: return "Dusk";
            default: return "Night";
        }
    }

    public static string ActivityLabel(Activity activity, AppLanguage lang)
    {
        bool ru = lang == AppLanguage.Ru;
        switch (activity)
        {
            case Activity.Nesting:
            case Activity.Settling: return ru ? "Устраивается" : "Settling in";
            case Activity.Sleeping: return ru ? "Спит" : "Sleeping";
            case Activity.Waking: return ru ? "Просыпается" : "Waking up";
            case Activity.Foraging:
            case Activity.Probing: return ru ? "Ищет корм" : "Foraging";
            case Activity.Berry:
            case Activity.Worm: return ru ? "Ест" : "Eating";
            case Activity.Walking:
            case Activity.Running: return ru ? "Гуляет" : "Roaming";
            case Activity.Following:
            case Activity.Approaching: return ru ? "Подходит" : "Approaching";
            case Activity.Greeting: return ru ? "Здоровается" : "Greeting";
            case Activity.Petted: return ru ? "Радуется" : "Happy";
            case Activity.Ball: return ru ? "Играет" : "Playing";
            case Activity.Preening: return ru ? "Чистит перья" : "Preening";
            case Activity.Jumping: return ru ? "Прыгает" : "Jumping";
            case Activity.Waving: return ru ? "Машет" : "Waving";
            case Activity.Held: return ru ? "На ручках" : "Held";
            case Activity.Calling: return ru ? "Зовёт" : "Calling";
            case Activity.Startled: return ru ? "Удивлён" : "Startled";
            default: return ru ? "Осматривается" : "Looking around";
        }
    }

    public static string AgentStatusLabel(AgentStatusKind kind, AppLanguage lang)
    {
        bool ru = lang == AppLanguage.Ru;
        switch (kind)
        {
            case AgentStatusKind.Running: return ru ? "Работает" : "Thinking";
            case AgentStatusKind.Waiting: return ru ? "Ждёт" : "Waiting";
            case AgentStatusKind.Review: return ru ? "Готово" : "Ready";
            case AgentStatusKind.Failed: return ru ? "Ошибка" : "Failed";
            default: return "";
        }
    }

    public static string FocusLabel(FocusState state, AppLanguage lang)
    {
        bool ru = lang == AppLanguage.Ru;
        switch (state)
        {
            case FocusState.Focusing: return ru ? "Фокус" : "Focus";
            case FocusState.Paused: return ru ? "Пауза" : "Paused";
            case FocusState.Completed: return ru ? "Готово!" : "Done!";
            case FocusState.Aborted: return ru ? "Отменено" : "Cancelled";
            default: return "";
        }
    }

    public static string WindowTitle(Activity activity, FocusState focus, AgentStatusKind agent, AppLanguage lang)
    {
        string name = PetName(lang);
        if (agent != AgentStatusKind.None) return name + " · " + AgentStatusLabel(agent, lang);
        if (focus == FocusState.Focusing || focus == FocusState.Paused) return name + " · " + FocusLabel(focus, lang);
        return name + " · " + ActivityLabel(activity, lang);
    }

    public static string StatusSummary(RoutinePhase phase, DateTime local, Activity activity, double hunger,
        double energy, double mood, double trust, AppLanguage lang)
    {
        if (lang == AppLanguage.Ru)
        {
            return string.Format(
                "Киви · {0} {1:HH:mm} · {2}\nСытость {3:0}%  ·  Силы {4:0}%\nНастроение {5:0}%  ·  Доверие {6:0}%",
                PhaseLabel(phase, lang), local, ActivityLabel(activity, lang),
                100 - hunger, energy, mood, trust);
        }
        return string.Format(
            "Kiwi · {0} {1:HH:mm} · {2}\nFullness {3:0}%  ·  Energy {4:0}%\nMood {5:0}%  ·  Trust {6:0}%",
            PhaseLabel(phase, lang), local, ActivityLabel(activity, lang),
            100 - hunger, energy, mood, trust);
    }

    public static string SpeechFollow(AppLanguage lang) { return lang == AppLanguage.Ru ? "Иду" : "Coming"; }
    public static string SpeechCall(AppLanguage lang) { return lang == AppLanguage.Ru ? "Ки-и!" : "Kee-wi!"; }
    public static string SpeechHungry(AppLanguage lang) { return lang == AppLanguage.Ru ? "Ищу корм" : "Hungry"; }
    public static string SpeechPaused(AppLanguage lang) { return lang == AppLanguage.Ru ? "Пауза" : "Paused"; }
    public static string SpeechWave(AppLanguage lang) { return lang == AppLanguage.Ru ? "Привет!" : "Hi!"; }
    public static string SpeechFocusDone(AppLanguage lang) { return lang == AppLanguage.Ru ? "Отлично!" : "Focus done!"; }

    public static string MenuSnacks(AppLanguage lang) { return lang == AppLanguage.Ru ? "Угостить" : "Treats"; }
    public static string MenuBerries(AppLanguage lang) { return lang == AppLanguage.Ru ? "Ягоды" : "Berries"; }
    public static string MenuWorm(AppLanguage lang) { return lang == AppLanguage.Ru ? "Червячок" : "Worm"; }
    public static string MenuPlayBall(AppLanguage lang) { return lang == AppLanguage.Ru ? "Покатить мячик" : "Roll ball"; }
    public static string MenuJumpWave(AppLanguage lang) { return lang == AppLanguage.Ru ? "Прыгнуть и помахать" : "Jump & wave"; }
    public static string MenuForage(AppLanguage lang) { return lang == AppLanguage.Ru ? "Поискать корм" : "Forage"; }
    public static string MenuFollow(AppLanguage lang) { return lang == AppLanguage.Ru ? "Позвать за курсором" : "Follow cursor"; }
    public static string MenuCall(AppLanguage lang) { return lang == AppLanguage.Ru ? "Окликнуть" : "Call"; }
    public static string MenuSleep(AppLanguage lang) { return lang == AppLanguage.Ru ? "Уложить спать" : "Sleep"; }
    public static string MenuNest(AppLanguage lang) { return lang == AppLanguage.Ru ? "Отдых в гнезде" : "Rest in nest"; }
    public static string MenuWake(AppLanguage lang) { return lang == AppLanguage.Ru ? "Разбудить" : "Wake up"; }

    public static string MenuFocus(AppLanguage lang) { return lang == AppLanguage.Ru ? "Фокус-таймер" : "Focus timer"; }
    public static string MenuFocusMinutes(int minutes, AppLanguage lang)
    {
        return lang == AppLanguage.Ru ? string.Format("Старт · {0} мин", minutes) : string.Format("Start · {0} min", minutes);
    }
    public static string MenuFocusPause(AppLanguage lang) { return lang == AppLanguage.Ru ? "Пауза таймера" : "Pause timer"; }
    public static string MenuFocusResume(AppLanguage lang) { return lang == AppLanguage.Ru ? "Продолжить таймер" : "Resume timer"; }
    public static string MenuFocusCancel(AppLanguage lang) { return lang == AppLanguage.Ru ? "Отменить таймер" : "Cancel timer"; }
    public static string MenuClearAgent(AppLanguage lang) { return lang == AppLanguage.Ru ? "Сбросить статус" : "Clear agent status"; }

    public static string MenuOptions(AppLanguage lang) { return lang == AppLanguage.Ru ? "Настройки" : "Settings"; }
    public static string MenuLanguage(AppLanguage lang) { return lang == AppLanguage.Ru ? "Язык" : "Language"; }
    public static string MenuLangAuto(AppLanguage lang) { return lang == AppLanguage.Ru ? "Авто (система)" : "Auto (system)"; }
    public static string MenuLangEn(AppLanguage lang) { return "English"; }
    public static string MenuLangRu(AppLanguage lang) { return "Русский"; }
    public static string MenuMute(AppLanguage lang) { return lang == AppLanguage.Ru ? "Без звука" : "Mute sound"; }
    public static string MenuSnapBottom(AppLanguage lang) { return lang == AppLanguage.Ru ? "Тяготение к краю" : "Snap to bottom edge"; }
    public static string MenuPause(AppLanguage lang) { return lang == AppLanguage.Ru ? "Пауза" : "Pause"; }
    public static string MenuResume(AppLanguage lang) { return lang == AppLanguage.Ru ? "Продолжить" : "Resume"; }
    public static string MenuTopmost(AppLanguage lang) { return lang == AppLanguage.Ru ? "Поверх окон" : "Always on top"; }
    public static string MenuExportJson(AppLanguage lang) { return lang == AppLanguage.Ru ? "Экспорт JSON…" : "Export backup JSON…"; }
    public static string MenuImportJson(AppLanguage lang) { return lang == AppLanguage.Ru ? "Импорт JSON…" : "Import backup JSON…"; }
    public static string MenuHome(AppLanguage lang) { return lang == AppLanguage.Ru ? "Вернуть к краю экрана" : "Return to corner"; }
    public static string MenuShowHide(AppLanguage lang) { return lang == AppLanguage.Ru ? "Показать / спрятать" : "Show / hide"; }
    public static string MenuHide(AppLanguage lang) { return lang == AppLanguage.Ru ? "Спрятать" : "Hide"; }
    public static string MenuExit(AppLanguage lang) { return lang == AppLanguage.Ru ? "Выход" : "Exit"; }

    public static string DialogExportTitle(AppLanguage lang) { return lang == AppLanguage.Ru ? "Экспорт состояния Киви" : "Export Kiwi backup"; }
    public static string DialogImportTitle(AppLanguage lang) { return lang == AppLanguage.Ru ? "Импорт состояния Киви" : "Import Kiwi backup"; }
    public static string DialogImportInvalid(AppLanguage lang) { return lang == AppLanguage.Ru ? "Неверный файл JSON." : "Invalid Kiwi backup JSON."; }
}
