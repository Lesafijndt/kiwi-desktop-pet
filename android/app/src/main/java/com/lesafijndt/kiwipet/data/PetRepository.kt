package com.lesafijndt.kiwipet.data

import android.content.Context
import androidx.datastore.preferences.core.booleanPreferencesKey
import androidx.datastore.preferences.core.doublePreferencesKey
import androidx.datastore.preferences.core.edit
import androidx.datastore.preferences.core.intPreferencesKey
import androidx.datastore.preferences.core.stringPreferencesKey
import androidx.datastore.preferences.preferencesDataStore
import com.lesafijndt.kiwipet.core.Activity
import com.lesafijndt.kiwipet.core.AppLanguage
import com.lesafijndt.kiwipet.core.FocusEvent
import com.lesafijndt.kiwipet.core.FocusSession
import com.lesafijndt.kiwipet.core.FocusState
import com.lesafijndt.kiwipet.core.KiwiStrings
import com.lesafijndt.kiwipet.core.PetBrain
import com.lesafijndt.kiwipet.core.PetProfile
import com.lesafijndt.kiwipet.core.ProfileJson
import com.lesafijndt.kiwipet.core.RoutinePhase
import com.lesafijndt.kiwipet.core.WallpaperStyle
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.SupervisorJob
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.flow.first
import kotlinx.coroutines.launch
import java.util.Calendar

private val Context.kiwiDataStore by preferencesDataStore(name = "kiwi_pet_prefs")

data class KiwiUiState(
    val activity: Activity = Activity.IDLE,
    val phase: RoutinePhase = RoutinePhase.DAY,
    val hunger: Double = 20.0,
    val energy: Double = 75.0,
    val mood: Double = 62.0,
    val trust: Double = 35.0,
    val inNest: Boolean = false,
    val focusState: FocusState = FocusState.NONE,
    val focusRemainingText: String = "25:00",
    val focusProgress: Float = 0f,
    val focusDefaultMinutes: Int = 25,
    val languagePref: AppLanguage = AppLanguage.AUTO,
    val resolvedLanguage: AppLanguage = AppLanguage.EN,
    val muted: Boolean = false,
    val hapticsEnabled: Boolean = true,
    val snapToBottom: Boolean = false,
    val sensorsEnabled: Boolean = true,
    val wallpaperStyle: WallpaperStyle = WallpaperStyle.DYNAMIC_SCENE,
    val overlayRunning: Boolean = false
)

class PetRepository private constructor(private val appContext: Context) {
    private val scope = CoroutineScope(SupervisorJob() + Dispatchers.IO)
    private val lock = Any()

    val brain = PetBrain(initialHour = currentHour())
    val focus = FocusSession(25)

    private var lastTickNanos: Long = System.nanoTime()
    private var lastPersistSeconds: Double = 0.0
    private var totalVisualAge: Double = 0.0

    @Volatile var profile: PetProfile = PetProfile()
        private set

    private val _uiState = MutableStateFlow(buildSnapshot())
    val uiState: StateFlow<KiwiUiState> = _uiState.asStateFlow()

    @Volatile var overlayRunning: Boolean = false
        private set

    private var loaded = false

    private object Keys {
        val HUNGER = doublePreferencesKey("hunger")
        val ENERGY = doublePreferencesKey("energy")
        val MOOD = doublePreferencesKey("mood")
        val TRUST = doublePreferencesKey("trust")
        val LANGUAGE = stringPreferencesKey("language")
        val MUTED = booleanPreferencesKey("muted")
        val SNAP_BOTTOM = booleanPreferencesKey("snap_to_bottom")
        val FOCUS_MIN = intPreferencesKey("focus_minutes")
        val HAPTICS = booleanPreferencesKey("haptics_enabled")
        val SENSORS = booleanPreferencesKey("sensors_enabled")
        val WALLPAPER_STYLE = stringPreferencesKey("wallpaper_style")
    }

    init {
        scope.launch { loadFromStore() }
    }

    private suspend fun loadFromStore() {
        val prefs = appContext.kiwiDataStore.data.first()
        val restored = PetProfile(
            hunger = prefs[Keys.HUNGER] ?: 20.0,
            energy = prefs[Keys.ENERGY] ?: 75.0,
            mood = prefs[Keys.MOOD] ?: 62.0,
            trust = prefs[Keys.TRUST] ?: 35.0,
            language = prefs[Keys.LANGUAGE] ?: "auto",
            muted = prefs[Keys.MUTED] ?: false,
            snapToBottom = prefs[Keys.SNAP_BOTTOM] ?: false,
            focusMinutes = prefs[Keys.FOCUS_MIN] ?: 25,
            hapticsEnabled = prefs[Keys.HAPTICS] ?: true,
            sensorsEnabled = prefs[Keys.SENSORS] ?: true,
            wallpaperStyle = prefs[Keys.WALLPAPER_STYLE] ?: "dynamic"
        )
        synchronized(lock) {
            profile = restored
            brain.applyImportedNeeds(restored.hunger, restored.energy, restored.mood, restored.trust)
            brain.updateHour(currentHour())
            focus.defaultMinutes = restored.focusMinutes
            loaded = true
            emitSnapshotLocked()
        }
    }

    fun visualAge(): Double = synchronized(lock) { totalVisualAge }

    fun stepSimulation(nowNanos: Long = System.nanoTime()): FocusEvent {
        val focusEvent: FocusEvent
        val shouldPersist: Boolean
        synchronized(lock) {
            val dt = ((nowNanos - lastTickNanos) / 1_000_000_000.0).coerceIn(0.0, 0.1)
            lastTickNanos = nowNanos
            totalVisualAge += dt
            brain.updateHour(currentHour())
            brain.step(dt, autonomous = true)
            focusEvent = focus.step(dt)
            shouldPersist = loaded && (totalVisualAge - lastPersistSeconds > 20.0)
            if (shouldPersist) lastPersistSeconds = totalVisualAge
            emitSnapshotLocked()
        }
        if (shouldPersist) persistAsync()
        return focusEvent
    }

    fun mutate(block: (PetBrain, FocusSession) -> Unit) {
        synchronized(lock) {
            block(brain, focus)
            emitSnapshotLocked()
        }
        persistAsync()
    }

    fun updateSettings(transform: (PetProfile) -> PetProfile) {
        synchronized(lock) {
            profile = transform(profile)
            focus.defaultMinutes = profile.focusMinutes
            emitSnapshotLocked()
        }
        persistAsync()
    }

    fun setOverlayRunning(running: Boolean) {
        synchronized(lock) {
            overlayRunning = running
            emitSnapshotLocked()
        }
    }

    fun exportJson(): String = synchronized(lock) {
        ProfileJson.toJson(currentProfileLocked())
    }

    fun importJson(json: String): Boolean {
        val parsed = ProfileJson.fromJson(json) ?: return false
        synchronized(lock) {
            brain.applyImportedNeeds(parsed.hunger, parsed.energy, parsed.mood, parsed.trust)
            profile = profile.copy(
                hunger = parsed.hunger,
                energy = parsed.energy,
                mood = parsed.mood,
                trust = parsed.trust,
                language = parsed.language,
                muted = parsed.muted,
                snapToBottom = parsed.snapToBottom,
                focusMinutes = parsed.focusMinutes
            )
            focus.defaultMinutes = parsed.focusMinutes
            brain.jumpAndWave()
            emitSnapshotLocked()
        }
        persistAsync()
        return true
    }

    fun persistNow() {
        persistAsync()
    }

    private fun currentProfileLocked(): PetProfile = profile.copy(
        hunger = brain.hunger,
        energy = brain.energy,
        mood = brain.mood,
        trust = brain.trust,
        focusMinutes = focus.defaultMinutes
    )

    private fun buildSnapshot(): KiwiUiState {
        val pref = AppLanguage.fromCode(profile.language)
        return KiwiUiState(
            activity = brain.activity,
            phase = brain.phase,
            hunger = brain.hunger,
            energy = brain.energy,
            mood = brain.mood,
            trust = brain.trust,
            inNest = brain.inNest,
            focusState = focus.state,
            focusRemainingText = if (focus.state == FocusState.NONE) "%02d:00".format(focus.defaultMinutes) else focus.formatRemaining(),
            focusProgress = focus.progress.toFloat(),
            focusDefaultMinutes = focus.defaultMinutes,
            languagePref = pref,
            resolvedLanguage = KiwiStrings.resolve(pref),
            muted = profile.muted,
            hapticsEnabled = profile.hapticsEnabled,
            snapToBottom = profile.snapToBottom,
            sensorsEnabled = profile.sensorsEnabled,
            wallpaperStyle = WallpaperStyle.fromCode(profile.wallpaperStyle),
            overlayRunning = overlayRunning
        )
    }

    private fun emitSnapshotLocked() {
        _uiState.value = buildSnapshot()
    }

    private fun persistAsync() {
        val snap = synchronized(lock) { currentProfileLocked() }
        scope.launch {
            appContext.kiwiDataStore.edit { prefs ->
                prefs[Keys.HUNGER] = snap.hunger
                prefs[Keys.ENERGY] = snap.energy
                prefs[Keys.MOOD] = snap.mood
                prefs[Keys.TRUST] = snap.trust
                prefs[Keys.LANGUAGE] = snap.language
                prefs[Keys.MUTED] = snap.muted
                prefs[Keys.SNAP_BOTTOM] = snap.snapToBottom
                prefs[Keys.FOCUS_MIN] = snap.focusMinutes
                prefs[Keys.HAPTICS] = snap.hapticsEnabled
                prefs[Keys.SENSORS] = snap.sensorsEnabled
                prefs[Keys.WALLPAPER_STYLE] = snap.wallpaperStyle
            }
        }
    }

    companion object {
        @Volatile private var instance: PetRepository? = null

        fun get(context: Context): PetRepository =
            instance ?: synchronized(this) {
                instance ?: PetRepository(context.applicationContext).also { instance = it }
            }

        private fun currentHour(): Int = Calendar.getInstance().get(Calendar.HOUR_OF_DAY)
    }
}
