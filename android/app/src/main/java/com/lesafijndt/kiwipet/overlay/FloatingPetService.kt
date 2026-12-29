package com.lesafijndt.kiwipet.overlay

import android.app.Notification
import android.app.NotificationChannel
import android.app.NotificationManager
import android.app.PendingIntent
import android.app.Service
import android.content.Context
import android.content.Intent
import android.content.pm.ServiceInfo
import android.graphics.Canvas
import android.graphics.PixelFormat
import android.graphics.Rect
import android.os.Build
import android.os.Handler
import android.os.IBinder
import android.os.Looper
import android.view.Gravity
import android.view.MotionEvent
import android.view.VelocityTracker
import android.view.View
import android.view.ViewConfiguration
import android.view.WindowManager
import android.widget.PopupMenu
import com.lesafijndt.kiwipet.R
import com.lesafijndt.kiwipet.audio.ChirpKind
import com.lesafijndt.kiwipet.audio.HapticCue
import com.lesafijndt.kiwipet.audio.KiwiHaptics
import com.lesafijndt.kiwipet.audio.KiwiSynthesizer
import com.lesafijndt.kiwipet.core.Activity
import com.lesafijndt.kiwipet.core.FocusEvent
import com.lesafijndt.kiwipet.core.FocusState
import com.lesafijndt.kiwipet.core.KiwiPhysics
import com.lesafijndt.kiwipet.core.KiwiStrings
import com.lesafijndt.kiwipet.core.Motion
import com.lesafijndt.kiwipet.core.Pose
import com.lesafijndt.kiwipet.core.ThrowState
import com.lesafijndt.kiwipet.data.PetRepository
import com.lesafijndt.kiwipet.render.KiwiCanvasRenderer
import com.lesafijndt.kiwipet.render.RealisticBirdRenderer
import com.lesafijndt.kiwipet.ui.MainActivity
import kotlin.math.abs
import kotlin.math.hypot
import kotlin.math.min
import kotlin.math.roundToInt
import kotlin.math.sqrt

class FloatingPetService : Service() {
    private lateinit var windowManager: WindowManager
    private lateinit var repository: PetRepository
    private lateinit var renderer: KiwiCanvasRenderer
    private lateinit var petView: OverlayPetView
    private lateinit var params: WindowManager.LayoutParams

    private val handler = Handler(Looper.getMainLooper())
    private var throwState = ThrowState()
    private var overlayWidthPx = 0
    private var overlayHeightPx = 0
    private var lastFrameNanos = 0L
    private var visualDirection = 1
    private var turnTime = 1.0
    private var lastDrawActivity = Activity.IDLE
    private var previousPose = Pose()
    private var displayedPose = Pose()
    private var motionChange = -1.0
    private var hasDrawn = false
    private var running = false

    private val frameLoop = object : Runnable {
        override fun run() {
            if (!running) return
            val now = System.nanoTime()
            val dt = ((now - lastFrameNanos) / 1_000_000_000.0).coerceIn(0.0, 0.06)
            lastFrameNanos = now

            val focusEvent = repository.stepSimulation(now)
            if (focusEvent == FocusEvent.COMPLETED) {
                KiwiSynthesizer.play(ChirpKind.FOCUS_DONE, repository.profile.muted)
                KiwiHaptics.perform(this@FloatingPetService, HapticCue.COMPLETE, repository.profile.hapticsEnabled)
            } else if (focusEvent == FocusEvent.ABORTED) {
                KiwiSynthesizer.play(ChirpKind.SAD, repository.profile.muted)
            }

            val bounds = workBounds()
            val maxX = (bounds.right - overlayWidthPx).coerceAtLeast(bounds.left).toDouble()
            val maxY = (bounds.bottom - overlayHeightPx).coerceAtLeast(bounds.top).toDouble()

            val brain = repository.brain
            if (throwState.active) {
                val res = KiwiPhysics.step(
                    throwState, dt,
                    bounds.left.toDouble(), maxX,
                    bounds.top.toDouble(), maxY,
                    repository.profile.snapToBottom
                )
                params.x = throwState.x.roundToInt()
                params.y = throwState.y.roundToInt()
                safeUpdateLayout()
                val speed = sqrt(throwState.vx * throwState.vx + throwState.vy * throwState.vy)
                if (res.bounced && speed > 180.0) {
                    KiwiSynthesizer.play(ChirpKind.HOP, repository.profile.muted)
                    KiwiHaptics.perform(this@FloatingPetService, HapticCue.BOUNCE, repository.profile.hapticsEnabled)
                }
                if (res.landed) {
                    repository.mutate { b, _ -> b.land() }
                }
            } else if (brain.activity == Activity.WALKING || brain.activity == Activity.RUNNING) {
                val speedPx = (if (brain.activity == Activity.RUNNING) 115.0 else 58.0) * resources.displayMetrics.density * 0.55
                var nextX = params.x + brain.direction * speedPx * dt
                if (nextX <= bounds.left.toDouble()) {
                    nextX = bounds.left.toDouble()
                    brain.turn()
                } else if (nextX >= maxX) {
                    nextX = maxX
                    brain.turn()
                }
                params.x = nextX.roundToInt()
                safeUpdateLayout()
            }

            if (brain.direction != visualDirection) {
                turnTime += dt
                if (turnTime >= 0.10) {
                    visualDirection = brain.direction
                    turnTime = -0.10
                }
            } else {
                turnTime = min(0.10, turnTime + dt)
            }

            petView.invalidate()
            handler.postDelayed(this, 33L)
        }
    }

    override fun onBind(intent: Intent?): IBinder? = null

    override fun onCreate() {
        super.onCreate()
        windowManager = getSystemService(WINDOW_SERVICE) as WindowManager
        repository = PetRepository.get(this)
        renderer = KiwiCanvasRenderer(RealisticBirdRenderer(this))

        val density = resources.displayMetrics.density
        overlayWidthPx = (208 * density).roundToInt()
        overlayHeightPx = (164 * density).roundToInt()

        val bounds = workBounds()
        params = WindowManager.LayoutParams(
            overlayWidthPx,
            overlayHeightPx,
            WindowManager.LayoutParams.TYPE_APPLICATION_OVERLAY,
            WindowManager.LayoutParams.FLAG_NOT_FOCUSABLE or WindowManager.LayoutParams.FLAG_LAYOUT_IN_SCREEN,
            PixelFormat.TRANSLUCENT
        ).apply {
            gravity = Gravity.TOP or Gravity.START
            x = (bounds.right - overlayWidthPx - (16 * density).roundToInt()).coerceAtLeast(bounds.left)
            y = (bounds.bottom - overlayHeightPx - (24 * density).roundToInt()).coerceAtLeast(bounds.top)
        }

        petView = OverlayPetView(this)
        startOverlayForeground()
        try {
            windowManager.addView(petView, params)
            running = true
            repository.setOverlayRunning(true)
            lastFrameNanos = System.nanoTime()
            handler.post(frameLoop)
        } catch (_: Throwable) {
            stopSelf()
        }
    }

    override fun onStartCommand(intent: Intent?, flags: Int, startId: Int): Int {
        if (intent?.action == ACTION_STOP) {
            stopSelf()
            return START_NOT_STICKY
        }
        return START_STICKY
    }

    override fun onDestroy() {
        running = false
        handler.removeCallbacks(frameLoop)
        if (::petView.isInitialized && petView.isAttachedToWindow) {
            try { windowManager.removeView(petView) } catch (_: Throwable) { }
        }
        repository.setOverlayRunning(false)
        repository.persistNow()
        super.onDestroy()
    }

    private fun startOverlayForeground() {
        val manager = getSystemService(NotificationManager::class.java)
        val channel = NotificationChannel(
            CHANNEL_ID,
            getString(R.string.overlay_channel_name),
            NotificationManager.IMPORTANCE_LOW
        )
        manager.createNotificationChannel(channel)

        val openIntent = PendingIntent.getActivity(
            this, 0,
            Intent(this, MainActivity::class.java).addFlags(Intent.FLAG_ACTIVITY_NEW_TASK or Intent.FLAG_ACTIVITY_SINGLE_TOP),
            PendingIntent.FLAG_IMMUTABLE or PendingIntent.FLAG_UPDATE_CURRENT
        )
        val stopIntent = PendingIntent.getService(
            this, 1,
            Intent(this, FloatingPetService::class.java).setAction(ACTION_STOP),
            PendingIntent.FLAG_IMMUTABLE or PendingIntent.FLAG_UPDATE_CURRENT
        )

        val notification = Notification.Builder(this, CHANNEL_ID)
            .setSmallIcon(R.mipmap.ic_launcher)
            .setContentTitle(getString(R.string.overlay_notification_title))
            .setContentText(getString(R.string.overlay_notification_text))
            .setContentIntent(openIntent)
            .setOngoing(true)
            .addAction(Notification.Action.Builder(null, getString(R.string.overlay_stop_action), stopIntent).build())
            .build()

        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.UPSIDE_DOWN_CAKE) {
            startForeground(NOTIFICATION_ID, notification, ServiceInfo.FOREGROUND_SERVICE_TYPE_SPECIAL_USE)
        } else {
            startForeground(NOTIFICATION_ID, notification)
        }
    }

    private fun workBounds(): Rect {
        return if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.R) {
            val metrics = windowManager.currentWindowMetrics
            val insets = metrics.windowInsets.getInsetsIgnoringVisibility(
                android.view.WindowInsets.Type.systemBars() or android.view.WindowInsets.Type.displayCutout()
            )
            val b = metrics.bounds
            Rect(b.left + insets.left, b.top + insets.top, b.right - insets.right, b.bottom - insets.bottom)
        } else {
            val dm = resources.displayMetrics
            Rect(0, (28 * dm.density).roundToInt(), dm.widthPixels, dm.heightPixels - (48 * dm.density).roundToInt())
        }
    }

    private fun safeUpdateLayout() {
        if (petView.isAttachedToWindow) {
            try { windowManager.updateViewLayout(petView, params) } catch (_: Throwable) { }
        }
    }

    private fun showQuickMenu(anchor: View) {
        val lang = repository.uiState.value.resolvedLanguage
        val popup = PopupMenu(this, anchor)
        val menu = popup.menu
        menu.add(0, 1, 0, KiwiStrings.berries(lang))
        menu.add(0, 2, 1, KiwiStrings.worm(lang))
        menu.add(0, 3, 2, KiwiStrings.ball(lang))
        menu.add(0, 4, 3, "${KiwiStrings.focusTitle(lang)} · 25m")
        menu.add(0, 5, 4, KiwiStrings.studioLabel(lang))
        menu.add(0, 6, 5, KiwiStrings.hideOverlay(lang))
        popup.setOnMenuItemClickListener { item ->
            when (item.itemId) {
                1 -> {
                    repository.mutate { b, _ -> b.feed() }
                    KiwiSynthesizer.play(ChirpKind.HAPPY, repository.profile.muted)
                    KiwiHaptics.perform(this, HapticCue.TAP, repository.profile.hapticsEnabled)
                }
                2 -> {
                    repository.mutate { b, _ -> b.offer(Activity.WORM) }
                    KiwiSynthesizer.play(ChirpKind.HAPPY, repository.profile.muted)
                    KiwiHaptics.perform(this, HapticCue.TAP, repository.profile.hapticsEnabled)
                }
                3 -> {
                    repository.mutate { b, _ -> b.play() }
                    KiwiSynthesizer.play(ChirpKind.HOP, repository.profile.muted)
                    KiwiHaptics.perform(this, HapticCue.JUMP, repository.profile.hapticsEnabled)
                }
                4 -> {
                    repository.mutate { _, f -> f.start(25) }
                    KiwiSynthesizer.play(ChirpKind.HOP, repository.profile.muted)
                    KiwiHaptics.perform(this, HapticCue.TAP, repository.profile.hapticsEnabled)
                }
                5 -> startActivity(
                    Intent(this, MainActivity::class.java).addFlags(Intent.FLAG_ACTIVITY_NEW_TASK or Intent.FLAG_ACTIVITY_SINGLE_TOP)
                )
                6 -> stopSelf()
            }
            true
        }
        popup.show()
    }

    private inner class OverlayPetView(context: Context) : View(context) {
        private val touchSlop = ViewConfiguration.get(context).scaledTouchSlop
        private var startX = 0f
        private var startY = 0f
        private var winStartX = 0
        private var winStartY = 0
        private var dragging = false
        private var longPressed = false
        private var lastTapMs = 0L
        private var tracker: VelocityTracker? = null

        private val longPressTask = Runnable {
            if (!dragging) {
                longPressed = true
                KiwiHaptics.perform(context, HapticCue.TAP, repository.profile.hapticsEnabled)
                showQuickMenu(this)
            }
        }

        override fun onDraw(canvas: Canvas) {
            super.onDraw(canvas)
            val snap = repository.uiState.value
            val visualAge = repository.visualAge()
            val brain = repository.brain

            val pose = if (throwState.active) {
                Motion.sampleThrown(visualAge, throwState.vx)
            } else {
                Motion.sample(brain.activity, brain.age, visualAge, if (brain.activity == Activity.WALKING || brain.activity == Activity.RUNNING) 0.9 else 0.0)
            }
            if (!throwState.active && (brain.activity == Activity.IDLE || brain.activity == Activity.LISTENING || brain.activity == Activity.EXPLORING)) {
                Motion.applyCompanionOverlay(pose, snap.focusState, visualAge)
            }
            if (hasDrawn) {
                if (lastDrawActivity != brain.activity) {
                    previousPose = displayedPose.copy()
                    motionChange = visualAge
                }
                val duration = if (brain.activity == Activity.LANDING) 0.068 else 0.17
                if (motionChange >= 0.0 && visualAge - motionChange < duration) {
                    pose.easeFrom(previousPose, Motion.smooth((visualAge - motionChange) / duration))
                }
            }
            hasDrawn = true
            lastDrawActivity = brain.activity
            displayedPose = pose.copy()

            val squash = 0.66 + 0.34 * Motion.smooth(abs(turnTime) / 0.10)
            val logicalScale = width / 260f
            val focusText = when (snap.focusState) {
                FocusState.FOCUSING, FocusState.PAUSED -> "${KiwiStrings.focusLabel(snap.focusState, snap.resolvedLanguage)} ${snap.focusRemainingText}"
                FocusState.COMPLETED, FocusState.ABORTED -> KiwiStrings.focusLabel(snap.focusState, snap.resolvedLanguage)
                FocusState.NONE -> null
            }

            renderer.drawPet(
                canvas = canvas,
                centerX = width * 0.5f,
                floorY = height * 0.91f,
                logicalScale = logicalScale,
                pose = pose,
                activity = brain.activity,
                facing = visualDirection,
                turnSquash = squash,
                age = brain.age,
                time = visualAge,
                inNest = brain.inNest,
                forageFood = brain.forageFood,
                focusState = snap.focusState,
                focusText = focusText,
                lang = snap.resolvedLanguage,
                hunger = brain.hunger
            )
        }

        override fun onTouchEvent(event: MotionEvent): Boolean {
            when (event.actionMasked) {
                MotionEvent.ACTION_DOWN -> {
                    throwState.active = false
                    startX = event.rawX
                    startY = event.rawY
                    winStartX = params.x
                    winStartY = params.y
                    dragging = false
                    longPressed = false
                    tracker?.recycle()
                    tracker = VelocityTracker.obtain().also { it.addMovement(event) }
                    handler.postDelayed(longPressTask, ViewConfiguration.getLongPressTimeout().toLong())
                    return true
                }
                MotionEvent.ACTION_MOVE -> {
                    tracker?.addMovement(event)
                    val dx = event.rawX - startX
                    val dy = event.rawY - startY
                    if (!dragging && !longPressed && hypot(dx, dy) > touchSlop) {
                        dragging = true
                        handler.removeCallbacks(longPressTask)
                        repository.mutate { b, _ -> b.pickUp() }
                    }
                    if (dragging) {
                        val b = workBounds()
                        val maxX = (b.right - overlayWidthPx).coerceAtLeast(b.left)
                        val maxY = (b.bottom - overlayHeightPx).coerceAtLeast(b.top)
                        params.x = (winStartX + dx.roundToInt()).coerceIn(b.left, maxX)
                        params.y = (winStartY + dy.roundToInt()).coerceIn(b.top, maxY)
                        safeUpdateLayout()
                    }
                    return true
                }
                MotionEvent.ACTION_UP, MotionEvent.ACTION_CANCEL -> {
                    handler.removeCallbacks(longPressTask)
                    tracker?.addMovement(event)
                    tracker?.computeCurrentVelocity(1000)
                    val vx = tracker?.xVelocity?.toDouble() ?: 0.0
                    val vy = tracker?.yVelocity?.toDouble() ?: 0.0
                    tracker?.recycle()
                    tracker = null

                    if (longPressed) return true
                    if (dragging) {
                        val b = workBounds()
                        val maxY = (b.bottom - overlayHeightPx).coerceAtLeast(b.top).toDouble()
                        throwState = KiwiPhysics.launch(
                            params.x.toDouble(), params.y.toDouble(),
                            vx, vy, maxY, repository.profile.snapToBottom
                        )
                        if (!throwState.active) {
                            repository.mutate { brain, _ -> brain.land() }
                        }
                    } else if (event.actionMasked == MotionEvent.ACTION_UP) {
                        val nowMs = System.currentTimeMillis()
                        if (nowMs - lastTapMs <= 340L) {
                            repository.mutate { b, _ -> b.jumpAndWave() }
                            KiwiSynthesizer.play(ChirpKind.HOP, repository.profile.muted)
                            KiwiHaptics.perform(context, HapticCue.JUMP, repository.profile.hapticsEnabled)
                            lastTapMs = 0L
                        } else {
                            repository.mutate { b, _ -> b.pet() }
                            KiwiSynthesizer.play(ChirpKind.HAPPY, repository.profile.muted)
                            KiwiHaptics.perform(context, HapticCue.TAP, repository.profile.hapticsEnabled)
                            lastTapMs = nowMs
                        }
                    }
                    return true
                }
            }
            return super.onTouchEvent(event)
        }
    }

    companion object {
        const val CHANNEL_ID = "kiwi_overlay_channel"
        const val NOTIFICATION_ID = 1001
        const val ACTION_STOP = "com.lesafijndt.kiwipet.STOP_OVERLAY"

        fun start(context: Context) {
            val intent = Intent(context, FloatingPetService::class.java)
            context.startForegroundService(intent)
        }

        fun stop(context: Context) {
            context.stopService(Intent(context, FloatingPetService::class.java))
        }
    }
}
