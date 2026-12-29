package com.lesafijndt.kiwipet.core

import java.util.Locale

enum class AppLanguage(val code: String) {
    AUTO("auto"), EN("en"), RU("ru");

    companion object {
        fun fromCode(code: String?): AppLanguage = when (code?.trim()?.lowercase(Locale.ROOT)) {
            "en", "english" -> EN
            "ru", "russian" -> RU
            else -> AUTO
        }
    }
}

enum class WallpaperStyle(val code: String) {
    DYNAMIC_SCENE("dynamic"), MINIMAL_AMOLED("amoled");

    companion object {
        fun fromCode(code: String?): WallpaperStyle =
            if (code == "amoled") MINIMAL_AMOLED else DYNAMIC_SCENE
    }
}

object KiwiStrings {
    fun resolve(pref: AppLanguage, localeTag: String = Locale.getDefault().toLanguageTag()): AppLanguage =
        when (pref) {
            AppLanguage.EN, AppLanguage.RU -> pref
            AppLanguage.AUTO -> if (localeTag.lowercase(Locale.ROOT).startsWith("ru")) AppLanguage.RU else AppLanguage.EN
        }

    fun petName(lang: AppLanguage): String = if (lang == AppLanguage.RU) "Киви" else "Kiwi"

    fun phaseLabel(phase: RoutinePhase, lang: AppLanguage): String = if (lang == AppLanguage.RU) {
        when (phase) {
            RoutinePhase.DAWN -> "Рассвет"
            RoutinePhase.DAY -> "День"
            RoutinePhase.DUSK -> "Сумерки"
            RoutinePhase.NIGHT -> "Ночь"
        }
    } else {
        when (phase) {
            RoutinePhase.DAWN -> "Dawn"
            RoutinePhase.DAY -> "Day"
            RoutinePhase.DUSK -> "Dusk"
            RoutinePhase.NIGHT -> "Night"
        }
    }

    fun activityLabel(activity: Activity, lang: AppLanguage): String {
        val ru = lang == AppLanguage.RU
        return when (activity) {
            Activity.NESTING, Activity.SETTLING -> if (ru) "Устраивается" else "Settling in"
            Activity.SLEEPING -> if (ru) "Спит" else "Sleeping"
            Activity.WAKING -> if (ru) "Просыпается" else "Waking up"
            Activity.FORAGING, Activity.PROBING -> if (ru) "Ищет корм" else "Foraging"
            Activity.BERRY, Activity.WORM -> if (ru) "Ест" else "Eating"
            Activity.WALKING, Activity.RUNNING -> if (ru) "Гуляет" else "Roaming"
            Activity.FOLLOWING, Activity.APPROACHING -> if (ru) "Подходит" else "Approaching"
            Activity.GREETING -> if (ru) "Здоровается" else "Greeting"
            Activity.PETTED -> if (ru) "Радуется" else "Happy"
            Activity.BALL -> if (ru) "Играет" else "Playing"
            Activity.PREENING -> if (ru) "Чистит перья" else "Preening"
            Activity.JUMPING -> if (ru) "Прыгает" else "Jumping"
            Activity.WAVING -> if (ru) "Машет" else "Waving"
            Activity.HELD -> if (ru) "На ручках" else "Held"
            Activity.CALLING -> if (ru) "Зовёт" else "Calling"
            Activity.STARTLED -> if (ru) "Удивлён" else "Startled"
            else -> if (ru) "Осматривается" else "Looking around"
        }
    }

    fun focusLabel(state: FocusState, lang: AppLanguage): String {
        val ru = lang == AppLanguage.RU
        return when (state) {
            FocusState.FOCUSING -> if (ru) "Фокус" else "Focus"
            FocusState.PAUSED -> if (ru) "Пауза" else "Paused"
            FocusState.COMPLETED -> if (ru) "Готово!" else "Done!"
            FocusState.ABORTED -> if (ru) "Отменено" else "Cancelled"
            FocusState.NONE -> ""
        }
    }

    fun speechCall(lang: AppLanguage) = if (lang == AppLanguage.RU) "Ки-и!" else "Kee-wi!"
    fun speechWave(lang: AppLanguage) = if (lang == AppLanguage.RU) "Привет!" else "Hi!"
    fun speechHungry(lang: AppLanguage) = if (lang == AppLanguage.RU) "Ищу корм" else "Hungry"
    fun speechFocusDone(lang: AppLanguage) = if (lang == AppLanguage.RU) "Отлично!" else "Focus done!"

    fun fullness(lang: AppLanguage) = if (lang == AppLanguage.RU) "Сытость" else "Fullness"
    fun energy(lang: AppLanguage) = if (lang == AppLanguage.RU) "Силы" else "Energy"
    fun mood(lang: AppLanguage) = if (lang == AppLanguage.RU) "Настроение" else "Mood"
    fun trust(lang: AppLanguage) = if (lang == AppLanguage.RU) "Доверие" else "Trust"

    fun careTitle(lang: AppLanguage) = if (lang == AppLanguage.RU) "Уход и игры" else "Care & Play"
    fun berries(lang: AppLanguage) = if (lang == AppLanguage.RU) "Ягоды" else "Berries"
    fun worm(lang: AppLanguage) = if (lang == AppLanguage.RU) "Червячок" else "Worm"
    fun ball(lang: AppLanguage) = if (lang == AppLanguage.RU) "Мячик" else "Ball"
    fun forage(lang: AppLanguage) = if (lang == AppLanguage.RU) "Поиск" else "Forage"
    fun call(lang: AppLanguage) = if (lang == AppLanguage.RU) "Позвать" else "Call"
    fun jumpWave(lang: AppLanguage) = if (lang == AppLanguage.RU) "Прыжок" else "Jump"
    fun nest(lang: AppLanguage) = if (lang == AppLanguage.RU) "Гнездо" else "Nest"
    fun sleep(lang: AppLanguage) = if (lang == AppLanguage.RU) "Сон" else "Sleep"
    fun wake(lang: AppLanguage) = if (lang == AppLanguage.RU) "Разбудить" else "Wake"

    fun focusTitle(lang: AppLanguage) = if (lang == AppLanguage.RU) "Фокус-таймер" else "Focus Companion"
    fun start(lang: AppLanguage) = if (lang == AppLanguage.RU) "Старт" else "Start"
    fun pause(lang: AppLanguage) = if (lang == AppLanguage.RU) "Пауза" else "Pause"
    fun resume(lang: AppLanguage) = if (lang == AppLanguage.RU) "Продолжить" else "Resume"
    fun cancel(lang: AppLanguage) = if (lang == AppLanguage.RU) "Отмена" else "Cancel"

    fun pixelModesTitle(lang: AppLanguage) = if (lang == AppLanguage.RU) "Режимы Pixel" else "Phone Modes"
    fun overlayLabel(lang: AppLanguage) = if (lang == AppLanguage.RU) "Киви поверх приложений" else "Floating Overlay Pet"
    fun overlayDesc(lang: AppLanguage) = if (lang == AppLanguage.RU) "Гуляет поверх экрана; долгое нажатие — меню" else "Roams over apps; long-press for quick menu"
    fun wallpaperLabel(lang: AppLanguage) = if (lang == AppLanguage.RU) "Установить живые обои" else "Set as Live Wallpaper"
    fun studioLabel(lang: AppLanguage) = if (lang == AppLanguage.RU) "Студия" else "Studio"
    fun hideOverlay(lang: AppLanguage) = if (lang == AppLanguage.RU) "Спрятать" else "Hide"

    fun settingsTitle(lang: AppLanguage) = if (lang == AppLanguage.RU) "Настройки и резервная копия" else "Settings & Backup"
    fun languageLabel(lang: AppLanguage) = if (lang == AppLanguage.RU) "Язык" else "Language"
    fun langAuto(lang: AppLanguage) = if (lang == AppLanguage.RU) "Авто" else "Auto"
    fun muteLabel(lang: AppLanguage) = if (lang == AppLanguage.RU) "Без звука" else "Mute chirps"
    fun hapticsLabel(lang: AppLanguage) = if (lang == AppLanguage.RU) "Тактильный отклик" else "Pixel haptics"
    fun snapBottomLabel(lang: AppLanguage) = if (lang == AppLanguage.RU) "Тяготение к нижнему краю" else "Snap to bottom edge"
    fun sensorsLabel(lang: AppLanguage) = if (lang == AppLanguage.RU) "Реакция на наклон и встряхивание" else "Tilt & shake reactions"
    fun wallpaperStyleLabel(lang: AppLanguage) = if (lang == AppLanguage.RU) "Фон обоев" else "Wallpaper backdrop"
    fun styleDynamic(lang: AppLanguage) = if (lang == AppLanguage.RU) "Уютный день/ночь" else "Dynamic scene"
    fun styleAmoled(lang: AppLanguage) = if (lang == AppLanguage.RU) "Минимал AMOLED" else "Minimal AMOLED"
    fun exportJson(lang: AppLanguage) = if (lang == AppLanguage.RU) "Экспорт JSON" else "Export JSON"
    fun importJson(lang: AppLanguage) = if (lang == AppLanguage.RU) "Импорт JSON" else "Import JSON"
    fun stageHint(lang: AppLanguage) = if (lang == AppLanguage.RU) "Нажми — погладить · Двойное — прыжок · Тяни и бросай" else "Tap to pet · Double-tap to jump · Drag & toss"
    fun backupSaved(lang: AppLanguage) = if (lang == AppLanguage.RU) "Резервная копия сохранена" else "Backup exported"
    fun backupLoaded(lang: AppLanguage) = if (lang == AppLanguage.RU) "Резервная копия загружена" else "Backup imported"
    fun backupInvalid(lang: AppLanguage) = if (lang == AppLanguage.RU) "Неверный файл JSON" else "Invalid backup JSON"
}
