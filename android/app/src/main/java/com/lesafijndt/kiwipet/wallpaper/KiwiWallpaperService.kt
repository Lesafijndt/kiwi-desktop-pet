package com.lesafijndt.kiwipet.wallpaper

import android.os.Handler
import android.os.Looper
import android.service.wallpaper.WallpaperService
import android.view.MotionEvent
import android.view.SurfaceHolder
import com.lesafijndt.kiwipet.audio.ChirpKind
import com.lesafijndt.kiwipet.audio.HapticCue
import com.lesafijndt.kiwipet.audio.KiwiHaptics
import com.lesafijndt.kiwipet.audio.KiwiSynthesizer
import com.lesafijndt.kiwipet.core.Activity
import com.lesafijndt.kiwipet.core.FocusEvent
import com.lesafijndt.kiwipet.core.FocusState
import com.lesafijndt.kiwipet.core.KiwiStrings
import com.lesafijndt.kiwipet.core.SpriteAtlas
import com.lesafijndt.kiwipet.data.PetRepository
import com.lesafijndt.kiwipet.render.KiwiCanvasRenderer
import com.lesafijndt.kiwipet.render.SpriteSheetLoader
import com.lesafijndt.kiwipet.sensors.MotionSensorController
import kotlin.math.PI
import kotlin.math.atan2
import kotlin.math.hypot

class KiwiWallpaperService : WallpaperService() {
    override fun onCreateEngine(): Engine = KiwiEngine()

    private inner class KiwiEngine : Engine() {
        private val handler = Handler(Looper.getMainLooper())
        private val repository = PetRepository.get(this@KiwiWallpaperService)
        private val renderer = KiwiCanvasRenderer(SpriteSheetLoader.get(this@KiwiWallpaperService))
        private val sensors = MotionSensorController(this@KiwiWallpaperService) {
            if (visible && repository.profile.sensorsEnabled) {
                repository.mutate { b, _ -> b.jumpAndWave() }
                KiwiSynthesizer.play(ChirpKind.HOP, repository.profile.muted)
                KiwiHaptics.perform(this@KiwiWallpaperService, HapticCue.JUMP, repository.profile.hapticsEnabled)
            }
        }

        private var visible = false
        private var lastNanos = System.nanoTime()
        private var petXFraction = 0.5f
        private var gazeDeg = 180.0
        private var gazeUntilMs = 0L
        private var lastTapMs = 0L

        private val drawLoop = object : Runnable {
            override fun run() {
                if (!visible) return
                val now = System.nanoTime()
                val dt = ((now - lastNanos) / 1_000_000_000.0).coerceIn(0.0, 0.06)
                lastNanos = now

                val focusEv = repository.stepSimulation(now)
                if (focusEv == FocusEvent.COMPLETED) {
                    KiwiSynthesizer.play(ChirpKind.FOCUS_DONE, repository.profile.muted)
                }

                val brain = repository.brain
                if (brain.activity == Activity.WALKING || brain.activity == Activity.RUNNING) {
                    val step = (if (brain.activity == Activity.RUNNING) 0.14 else 0.07) * dt
                    petXFraction += (brain.direction * step).toFloat()
                    if (petXFraction < 0.18f) { petXFraction = 0.18f; brain.turn() }
                    if (petXFraction > 0.82f) { petXFraction = 0.82f; brain.turn() }
                }

                drawFrame()
                handler.postDelayed(this, 33L)
            }
        }

        override fun onVisibilityChanged(visible: Boolean) {
            this.visible = visible
            if (visible) {
                lastNanos = System.nanoTime()
                if (repository.profile.sensorsEnabled) sensors.start()
                handler.removeCallbacks(drawLoop)
                handler.post(drawLoop)
            } else {
                sensors.stop()
                handler.removeCallbacks(drawLoop)
            }
        }

        override fun onDestroy() {
            visible = false
            sensors.stop()
            handler.removeCallbacks(drawLoop)
            super.onDestroy()
        }

        override fun onTouchEvent(event: MotionEvent) {
            val holder = surfaceHolder
            val rect = holder.surfaceFrame
            if (rect.width() <= 0 || rect.height() <= 0) return

            val cx = rect.width() * petXFraction
            val cy = rect.height() * 0.68f
            val dx = (event.x - cx).toDouble()
            val dy = (event.y - cy).toDouble()
            if (hypot(dx, dy) > 10.0) {
                gazeDeg = (atan2(dx, -dy) * 180.0 / PI + 360.0) % 360.0
                gazeUntilMs = System.currentTimeMillis() + 2600L
            }

            if (event.actionMasked == MotionEvent.ACTION_UP) {
                if (hypot(dx, dy) < rect.width() * 0.25) {
                    val now = System.currentTimeMillis()
                    if (now - lastTapMs <= 340L) {
                        repository.mutate { b, _ -> b.jumpAndWave() }
                        KiwiSynthesizer.play(ChirpKind.HOP, repository.profile.muted)
                        KiwiHaptics.perform(this@KiwiWallpaperService, HapticCue.JUMP, repository.profile.hapticsEnabled)
                        lastTapMs = 0L
                    } else {
                        repository.mutate { b, _ -> b.pet() }
                        KiwiSynthesizer.play(ChirpKind.HAPPY, repository.profile.muted)
                        KiwiHaptics.perform(this@KiwiWallpaperService, HapticCue.TAP, repository.profile.hapticsEnabled)
                        lastTapMs = now
                    }
                }
            }
            super.onTouchEvent(event)
        }

        private fun drawFrame() {
            val holder: SurfaceHolder = surfaceHolder
            val canvas = try { holder.lockCanvas() } catch (_: Throwable) { null } ?: return
            try {
                val w = canvas.width.toFloat()
                val h = canvas.height.toFloat()
                val snap = repository.uiState.value
                val visualAge = repository.visualAge()
                val brain = repository.brain

                if (snap.sensorsEnabled) sensors.start() else sensors.stop()
                val tiltX = if (snap.sensorsEnabled) sensors.tiltX else 0f

                renderer.drawSceneBackdrop(canvas, w, h, snap.phase, snap.wallpaperStyle, visualAge, tiltX)

                val hasGaze = System.currentTimeMillis() < gazeUntilMs
                val frame = SpriteAtlas.selectFrame(
                    activity = brain.activity,
                    age = brain.age,
                    time = visualAge,
                    direction = brain.direction,
                    speed = if (brain.activity == Activity.WALKING || brain.activity == Activity.RUNNING) 45.0 else 0.0,
                    inNest = brain.inNest,
                    hasGaze = hasGaze,
                    gazeDeg = gazeDeg,
                    focusState = snap.focusState,
                    isThrown = false,
                    velocityX = 0.0,
                    tiltHintDeg = tiltX * 6.0
                )

                val focusText = when (snap.focusState) {
                    FocusState.FOCUSING, FocusState.PAUSED -> "${KiwiStrings.focusLabel(snap.focusState, snap.resolvedLanguage)} ${snap.focusRemainingText}"
                    FocusState.COMPLETED, FocusState.ABORTED -> KiwiStrings.focusLabel(snap.focusState, snap.resolvedLanguage)
                    FocusState.NONE -> null
                }

                renderer.drawPet(
                    canvas = canvas,
                    centerX = w * petXFraction,
                    floorY = h * 0.72f,
                    spriteHeight = (w * 0.36f).coerceIn(220f, 440f),
                    frame = frame,
                    activity = brain.activity,
                    age = brain.age,
                    time = visualAge,
                    inNest = brain.inNest,
                    forageFood = brain.forageFood,
                    focusState = snap.focusState,
                    focusText = focusText,
                    lang = snap.resolvedLanguage,
                    hunger = brain.hunger,
                    ballRollOffset = tiltX * 26f
                )
            } finally {
                try { holder.unlockCanvasAndPost(canvas) } catch (_: Throwable) { }
            }
        }
    }
}
