package com.lesafijndt.kiwipet.ui

import android.content.Context
import android.graphics.Canvas
import android.view.MotionEvent
import android.view.VelocityTracker
import android.view.View
import android.view.ViewConfiguration
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.ExperimentalLayoutApi
import androidx.compose.foundation.layout.FlowRow
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.safeDrawingPadding
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.foundation.verticalScroll
import androidx.compose.material3.Button
import androidx.compose.material3.CardDefaults
import androidx.compose.material3.ElevatedCard
import androidx.compose.material3.FilledTonalButton
import androidx.compose.material3.FilterChip
import androidx.compose.material3.LinearProgressIndicator
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.OutlinedButton
import androidx.compose.material3.Scaffold
import androidx.compose.material3.Switch
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.DisposableEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.unit.dp
import androidx.compose.ui.viewinterop.AndroidView
import com.lesafijndt.kiwipet.audio.ChirpKind
import com.lesafijndt.kiwipet.audio.HapticCue
import com.lesafijndt.kiwipet.audio.KiwiHaptics
import com.lesafijndt.kiwipet.audio.KiwiSynthesizer
import com.lesafijndt.kiwipet.core.Activity
import com.lesafijndt.kiwipet.core.AppLanguage
import com.lesafijndt.kiwipet.core.FocusEvent
import com.lesafijndt.kiwipet.core.FocusState
import com.lesafijndt.kiwipet.core.KiwiPhysics
import com.lesafijndt.kiwipet.core.KiwiStrings
import com.lesafijndt.kiwipet.core.SpriteAtlas
import com.lesafijndt.kiwipet.core.ThrowState
import com.lesafijndt.kiwipet.core.WallpaperStyle
import com.lesafijndt.kiwipet.data.KiwiUiState
import com.lesafijndt.kiwipet.data.PetRepository
import com.lesafijndt.kiwipet.render.KiwiCanvasRenderer
import com.lesafijndt.kiwipet.render.SpriteSheetLoader
import com.lesafijndt.kiwipet.sensors.MotionSensorController
import java.text.SimpleDateFormat
import java.util.Date
import java.util.Locale
import kotlin.math.PI
import kotlin.math.atan2
import kotlin.math.hypot
import kotlin.math.sqrt

@OptIn(ExperimentalLayoutApi::class)
@Composable
fun KiwiStudioScreen(
    state: KiwiUiState,
    repository: PetRepository,
    onToggleOverlay: (Boolean) -> Unit,
    onOpenWallpaperPicker: () -> Unit,
    onExportJson: () -> Unit,
    onImportJson: () -> Unit
) {
    val context = LocalContext.current
    val lang = state.resolvedLanguage
    val scroll = rememberScrollState()
    var selectedFocusMinutes by remember(state.focusDefaultMinutes) { mutableStateOf(state.focusDefaultMinutes) }
    val clockText = remember(state.phase, state.activity) {
        SimpleDateFormat("HH:mm", Locale.getDefault()).format(Date())
    }

    val sensors = remember(context) {
        MotionSensorController(context) {
            if (repository.profile.sensorsEnabled) {
                repository.mutate { b, _ -> b.jumpAndWave() }
                KiwiSynthesizer.play(ChirpKind.HOP, repository.profile.muted)
                KiwiHaptics.perform(context, HapticCue.JUMP, repository.profile.hapticsEnabled)
            }
        }
    }

    DisposableEffect(state.sensorsEnabled) {
        if (state.sensorsEnabled) sensors.start() else sensors.stop()
        onDispose { sensors.stop() }
    }

    Scaffold(
        modifier = Modifier
            .fillMaxSize()
            .safeDrawingPadding()
    ) { innerPadding ->
        Column(
            modifier = Modifier
                .fillMaxSize()
                .padding(innerPadding)
                .verticalScroll(scroll)
                .padding(horizontal = 16.dp, vertical = 12.dp),
            verticalArrangement = Arrangement.spacedBy(14.dp)
        ) {
            // Header
            Row(
                modifier = Modifier.fillMaxWidth(),
                horizontalArrangement = Arrangement.SpaceBetween,
                verticalAlignment = Alignment.CenterVertically
            ) {
                Column {
                    Text(
                        text = KiwiStrings.petName(lang),
                        style = MaterialTheme.typography.headlineMedium,
                        fontWeight = FontWeight.Bold
                    )
                    Text(
                        text = "${KiwiStrings.phaseLabel(state.phase, lang)} · $clockText · ${KiwiStrings.activityLabel(state.activity, lang)}",
                        style = MaterialTheme.typography.bodyMedium,
                        color = MaterialTheme.colorScheme.onSurfaceVariant
                    )
                }
            }

            // Interactive Kiwi Stage
            ElevatedCard(
                shape = RoundedCornerShape(24.dp),
                elevation = CardDefaults.elevatedCardElevation(defaultElevation = 3.dp),
                modifier = Modifier.fillMaxWidth()
            ) {
                Column {
                    AndroidView(
                        modifier = Modifier
                            .fillMaxWidth()
                            .height(290.dp)
                            .clip(RoundedCornerShape(topStart = 24.dp, topEnd = 24.dp)),
                        factory = { ctx -> KiwiStageView(ctx, repository, sensors) }
                    )
                    Text(
                        text = KiwiStrings.stageHint(lang),
                        style = MaterialTheme.typography.labelMedium,
                        color = MaterialTheme.colorScheme.onSurfaceVariant,
                        modifier = Modifier.padding(horizontal = 16.dp, vertical = 10.dp)
                    )
                }
            }

            // Needs HUD
            ElevatedCard(shape = RoundedCornerShape(20.dp), modifier = Modifier.fillMaxWidth()) {
                Column(
                    modifier = Modifier.padding(16.dp),
                    verticalArrangement = Arrangement.spacedBy(10.dp)
                ) {
                    Row(horizontalArrangement = Arrangement.spacedBy(12.dp), modifier = Modifier.fillMaxWidth()) {
                        NeedBar(KiwiStrings.fullness(lang), (100.0 - state.hunger) / 100.0, Modifier.weight(1f))
                        NeedBar(KiwiStrings.energy(lang), state.energy / 100.0, Modifier.weight(1f))
                    }
                    Row(horizontalArrangement = Arrangement.spacedBy(12.dp), modifier = Modifier.fillMaxWidth()) {
                        NeedBar(KiwiStrings.mood(lang), state.mood / 100.0, Modifier.weight(1f))
                        NeedBar(KiwiStrings.trust(lang), state.trust / 100.0, Modifier.weight(1f))
                    }
                }
            }

            // Care & Play Actions
            ElevatedCard(shape = RoundedCornerShape(20.dp), modifier = Modifier.fillMaxWidth()) {
                Column(
                    modifier = Modifier.padding(16.dp),
                    verticalArrangement = Arrangement.spacedBy(10.dp)
                ) {
                    Text(
                        text = KiwiStrings.careTitle(lang),
                        style = MaterialTheme.typography.titleMedium,
                        fontWeight = FontWeight.SemiBold
                    )
                    FlowRow(
                        horizontalArrangement = Arrangement.spacedBy(8.dp),
                        verticalArrangement = Arrangement.spacedBy(8.dp)
                    ) {
                        val asleep = state.activity == Activity.SLEEPING || state.activity == Activity.SETTLING || state.activity == Activity.NESTING
                        FilledTonalButton(onClick = {
                            repository.mutate { b, _ -> b.feed() }
                            KiwiSynthesizer.play(ChirpKind.HAPPY, repository.profile.muted)
                            KiwiHaptics.perform(context, HapticCue.TAP, repository.profile.hapticsEnabled)
                        }) { Text(KiwiStrings.berries(lang)) }

                        FilledTonalButton(onClick = {
                            repository.mutate { b, _ -> b.offer(Activity.WORM) }
                            KiwiSynthesizer.play(ChirpKind.HAPPY, repository.profile.muted)
                            KiwiHaptics.perform(context, HapticCue.TAP, repository.profile.hapticsEnabled)
                        }) { Text(KiwiStrings.worm(lang)) }

                        FilledTonalButton(onClick = {
                            repository.mutate { b, _ -> b.play() }
                            KiwiSynthesizer.play(ChirpKind.HOP, repository.profile.muted)
                            KiwiHaptics.perform(context, HapticCue.JUMP, repository.profile.hapticsEnabled)
                        }) { Text(KiwiStrings.ball(lang)) }

                        FilledTonalButton(onClick = {
                            repository.mutate { b, _ -> b.jumpAndWave() }
                            KiwiSynthesizer.play(ChirpKind.HOP, repository.profile.muted)
                            KiwiHaptics.perform(context, HapticCue.JUMP, repository.profile.hapticsEnabled)
                        }) { Text(KiwiStrings.jumpWave(lang)) }

                        OutlinedButton(onClick = {
                            repository.mutate { b, _ -> b.search() }
                            KiwiHaptics.perform(context, HapticCue.TAP, repository.profile.hapticsEnabled)
                        }) { Text(KiwiStrings.forage(lang)) }

                        OutlinedButton(onClick = {
                            repository.mutate { b, _ -> b.call() }
                            KiwiSynthesizer.play(ChirpKind.CALL, repository.profile.muted)
                            KiwiHaptics.perform(context, HapticCue.TAP, repository.profile.hapticsEnabled)
                        }) { Text(KiwiStrings.call(lang)) }

                        if (asleep) {
                            OutlinedButton(onClick = {
                                repository.mutate { b, _ -> b.wake() }
                                KiwiSynthesizer.play(ChirpKind.HAPPY, repository.profile.muted)
                                KiwiHaptics.perform(context, HapticCue.TAP, repository.profile.hapticsEnabled)
                            }) { Text(KiwiStrings.wake(lang)) }
                        } else {
                            OutlinedButton(onClick = {
                                repository.mutate { b, _ -> b.nest() }
                                KiwiSynthesizer.play(ChirpKind.SLEEPY, repository.profile.muted)
                                KiwiHaptics.perform(context, HapticCue.TAP, repository.profile.hapticsEnabled)
                            }) { Text(KiwiStrings.nest(lang)) }
                        }
                    }
                }
            }

            // Focus Companion Card
            ElevatedCard(shape = RoundedCornerShape(20.dp), modifier = Modifier.fillMaxWidth()) {
                Column(
                    modifier = Modifier.padding(16.dp),
                    verticalArrangement = Arrangement.spacedBy(10.dp)
                ) {
                    Row(
                        modifier = Modifier.fillMaxWidth(),
                        horizontalArrangement = Arrangement.SpaceBetween,
                        verticalAlignment = Alignment.CenterVertically
                    ) {
                        Text(
                            text = KiwiStrings.focusTitle(lang),
                            style = MaterialTheme.typography.titleMedium,
                            fontWeight = FontWeight.SemiBold
                        )
                        Text(
                            text = state.focusRemainingText,
                            style = MaterialTheme.typography.titleLarge,
                            fontWeight = FontWeight.Bold,
                            color = MaterialTheme.colorScheme.primary
                        )
                    }
                    if (state.focusState == FocusState.FOCUSING || state.focusState == FocusState.PAUSED) {
                        LinearProgressIndicator(
                            progress = { state.focusProgress },
                            modifier = Modifier.fillMaxWidth().height(6.dp).clip(RoundedCornerShape(3.dp))
                        )
                    }
                    Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                        listOf(15, 25, 45).forEach { mins ->
                            FilterChip(
                                selected = selectedFocusMinutes == mins,
                                onClick = {
                                    selectedFocusMinutes = mins
                                    repository.updateSettings { it.copy(focusMinutes = mins) }
                                },
                                label = { Text("${mins}m") }
                            )
                        }
                    }
                    Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                        when (state.focusState) {
                            FocusState.NONE, FocusState.COMPLETED, FocusState.ABORTED -> {
                                Button(onClick = {
                                    repository.mutate { _, f -> f.start(selectedFocusMinutes) }
                                    KiwiSynthesizer.play(ChirpKind.HOP, repository.profile.muted)
                                    KiwiHaptics.perform(context, HapticCue.TAP, repository.profile.hapticsEnabled)
                                }) { Text(KiwiStrings.start(lang)) }
                            }
                            FocusState.FOCUSING -> {
                                FilledTonalButton(onClick = {
                                    repository.mutate { _, f -> f.pause() }
                                }) { Text(KiwiStrings.pause(lang)) }
                                OutlinedButton(onClick = {
                                    repository.mutate { _, f -> f.cancel() }
                                    KiwiSynthesizer.play(ChirpKind.SAD, repository.profile.muted)
                                }) { Text(KiwiStrings.cancel(lang)) }
                            }
                            FocusState.PAUSED -> {
                                Button(onClick = {
                                    repository.mutate { _, f -> f.resume() }
                                }) { Text(KiwiStrings.resume(lang)) }
                                OutlinedButton(onClick = {
                                    repository.mutate { _, f -> f.cancel() }
                                    KiwiSynthesizer.play(ChirpKind.SAD, repository.profile.muted)
                                }) { Text(KiwiStrings.cancel(lang)) }
                            }
                        }
                    }
                }
            }

            // Pixel Phone Modes Card
            ElevatedCard(shape = RoundedCornerShape(20.dp), modifier = Modifier.fillMaxWidth()) {
                Column(
                    modifier = Modifier.padding(16.dp),
                    verticalArrangement = Arrangement.spacedBy(12.dp)
                ) {
                    Text(
                        text = KiwiStrings.pixelModesTitle(lang),
                        style = MaterialTheme.typography.titleMedium,
                        fontWeight = FontWeight.SemiBold
                    )
                    Row(
                        modifier = Modifier.fillMaxWidth(),
                        horizontalArrangement = Arrangement.SpaceBetween,
                        verticalAlignment = Alignment.CenterVertically
                    ) {
                        Column(modifier = Modifier.weight(1f)) {
                            Text(KiwiStrings.overlayLabel(lang), style = MaterialTheme.typography.bodyLarge)
                            Text(
                                KiwiStrings.overlayDesc(lang),
                                style = MaterialTheme.typography.bodySmall,
                                color = MaterialTheme.colorScheme.onSurfaceVariant
                            )
                        }
                        Spacer(Modifier.width(12.dp))
                        Switch(
                            checked = state.overlayRunning,
                            onCheckedChange = onToggleOverlay
                        )
                    }
                    Button(
                        onClick = onOpenWallpaperPicker,
                        modifier = Modifier.fillMaxWidth()
                    ) {
                        Text(KiwiStrings.wallpaperLabel(lang))
                    }
                }
            }

            // Settings & Backup Card
            ElevatedCard(shape = RoundedCornerShape(20.dp), modifier = Modifier.fillMaxWidth()) {
                Column(
                    modifier = Modifier.padding(16.dp),
                    verticalArrangement = Arrangement.spacedBy(10.dp)
                ) {
                    Text(
                        text = KiwiStrings.settingsTitle(lang),
                        style = MaterialTheme.typography.titleMedium,
                        fontWeight = FontWeight.SemiBold
                    )
                    Text(KiwiStrings.languageLabel(lang), style = MaterialTheme.typography.labelLarge)
                    Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                        listOf(
                            AppLanguage.AUTO to KiwiStrings.langAuto(lang),
                            AppLanguage.EN to "English",
                            AppLanguage.RU to "Русский"
                        ).forEach { (pref, label) ->
                            FilterChip(
                                selected = state.languagePref == pref,
                                onClick = { repository.updateSettings { it.copy(language = pref.code) } },
                                label = { Text(label) }
                            )
                        }
                    }

                    Text(KiwiStrings.wallpaperStyleLabel(lang), style = MaterialTheme.typography.labelLarge)
                    Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) {
                        FilterChip(
                            selected = state.wallpaperStyle == WallpaperStyle.DYNAMIC_SCENE,
                            onClick = { repository.updateSettings { it.copy(wallpaperStyle = WallpaperStyle.DYNAMIC_SCENE.code) } },
                            label = { Text(KiwiStrings.styleDynamic(lang)) }
                        )
                        FilterChip(
                            selected = state.wallpaperStyle == WallpaperStyle.MINIMAL_AMOLED,
                            onClick = { repository.updateSettings { it.copy(wallpaperStyle = WallpaperStyle.MINIMAL_AMOLED.code) } },
                            label = { Text(KiwiStrings.styleAmoled(lang)) }
                        )
                    }

                    SettingToggle(KiwiStrings.muteLabel(lang), state.muted) { v ->
                        repository.updateSettings { it.copy(muted = v) }
                    }
                    SettingToggle(KiwiStrings.hapticsLabel(lang), state.hapticsEnabled) { v ->
                        repository.updateSettings { it.copy(hapticsEnabled = v) }
                    }
                    SettingToggle(KiwiStrings.snapBottomLabel(lang), state.snapToBottom) { v ->
                        repository.updateSettings { it.copy(snapToBottom = v) }
                    }
                    SettingToggle(KiwiStrings.sensorsLabel(lang), state.sensorsEnabled) { v ->
                        repository.updateSettings { it.copy(sensorsEnabled = v) }
                    }

                    Row(horizontalArrangement = Arrangement.spacedBy(8.dp), modifier = Modifier.fillMaxWidth()) {
                        OutlinedButton(onClick = onExportJson, modifier = Modifier.weight(1f)) {
                            Text(KiwiStrings.exportJson(lang))
                        }
                        OutlinedButton(onClick = onImportJson, modifier = Modifier.weight(1f)) {
                            Text(KiwiStrings.importJson(lang))
                        }
                    }
                }
            }
            Spacer(Modifier.height(12.dp))
        }
    }
}

@Composable
private fun NeedBar(label: String, fraction: Double, modifier: Modifier = Modifier) {
    val clamped = fraction.toFloat().coerceIn(0f, 1f)
    Column(modifier = modifier, verticalArrangement = Arrangement.spacedBy(4.dp)) {
        Row(modifier = Modifier.fillMaxWidth(), horizontalArrangement = Arrangement.SpaceBetween) {
            Text(label, style = MaterialTheme.typography.labelMedium)
            Text("${(clamped * 100).toInt()}%", style = MaterialTheme.typography.labelMedium, fontWeight = FontWeight.SemiBold)
        }
        LinearProgressIndicator(
            progress = { clamped },
            modifier = Modifier.fillMaxWidth().height(7.dp).clip(RoundedCornerShape(4.dp))
        )
    }
}

@Composable
private fun SettingToggle(label: String, checked: Boolean, onChange: (Boolean) -> Unit) {
    Row(
        modifier = Modifier.fillMaxWidth(),
        horizontalArrangement = Arrangement.SpaceBetween,
        verticalAlignment = Alignment.CenterVertically
    ) {
        Text(label, style = MaterialTheme.typography.bodyMedium, modifier = Modifier.weight(1f))
        Switch(checked = checked, onCheckedChange = onChange)
    }
}

private class KiwiStageView(
    context: Context,
    private val repository: PetRepository,
    private val sensors: MotionSensorController
) : View(context) {
    private val renderer = KiwiCanvasRenderer(SpriteSheetLoader.get(context))
    private val touchSlop = ViewConfiguration.get(context).scaledTouchSlop
    private var lastNanos = System.nanoTime()

    private var petX = Float.NaN
    private var petY = Float.NaN
    private var throwState = ThrowState()
    private var gazeDeg = 180.0
    private var gazeUntilMs = 0L
    private var dragging = false
    private var startX = 0f
    private var startY = 0f
    private var dragOriginX = 0f
    private var dragOriginY = 0f
    private var lastTapMs = 0L
    private var tracker: VelocityTracker? = null

    private val ticker = object : Runnable {
        override fun run() {
            if (!isAttachedToWindow) return
            val now = System.nanoTime()
            val dt = ((now - lastNanos) / 1_000_000_000.0).coerceIn(0.0, 0.06)
            lastNanos = now

            val focusEvent = repository.stepSimulation(now)
            if (focusEvent == FocusEvent.COMPLETED) {
                KiwiSynthesizer.play(ChirpKind.FOCUS_DONE, repository.profile.muted)
                KiwiHaptics.perform(context, HapticCue.COMPLETE, repository.profile.hapticsEnabled)
            } else if (focusEvent == FocusEvent.ABORTED) {
                KiwiSynthesizer.play(ChirpKind.SAD, repository.profile.muted)
            }

            if (width > 0 && height > 0) {
                val marginX = width * 0.14f
                val minY = height * 0.42f
                val maxY = height * 0.86f
                if (petX.isNaN()) {
                    petX = width * 0.5f
                    petY = maxY
                }
                if (throwState.active) {
                    val res = KiwiPhysics.step(
                        throwState, dt,
                        marginX.toDouble(), (width - marginX).toDouble(),
                        minY.toDouble(), maxY.toDouble(),
                        repository.profile.snapToBottom
                    )
                    petX = throwState.x.toFloat()
                    petY = throwState.y.toFloat()
                    val speed = sqrt(throwState.vx * throwState.vx + throwState.vy * throwState.vy)
                    if (res.bounced && speed > 180.0) {
                        KiwiSynthesizer.play(ChirpKind.HOP, repository.profile.muted)
                        KiwiHaptics.perform(context, HapticCue.BOUNCE, repository.profile.hapticsEnabled)
                    }
                    if (res.landed) {
                        repository.mutate { b, _ -> b.land() }
                    }
                } else {
                    val brain = repository.brain
                    if (brain.activity == Activity.WALKING || brain.activity == Activity.RUNNING) {
                        val step = (if (brain.activity == Activity.RUNNING) 95.0 else 44.0) * dt
                        petX += (brain.direction * step).toFloat()
                        if (petX < marginX) { petX = marginX; brain.turn() }
                        if (petX > width - marginX) { petX = width - marginX; brain.turn() }
                    }
                    if (repository.profile.snapToBottom && !dragging && petY < maxY - 1f) {
                        throwState = KiwiPhysics.launch(petX.toDouble(), petY.toDouble(), 0.0, 0.0, maxY.toDouble(), true)
                    }
                }
            }
            invalidate()
            postDelayed(this, 33L)
        }
    }

    override fun onAttachedToWindow() {
        super.onAttachedToWindow()
        lastNanos = System.nanoTime()
        post(ticker)
    }

    override fun onDetachedFromWindow() {
        removeCallbacks(ticker)
        super.onDetachedFromWindow()
    }

    override fun onDraw(canvas: Canvas) {
        super.onDraw(canvas)
        if (width <= 0 || height <= 0) return
        val w = width.toFloat()
        val h = height.toFloat()
        if (petX.isNaN()) {
            petX = w * 0.5f
            petY = h * 0.86f
        }
        val snap = repository.uiState.value
        val visualAge = repository.visualAge()
        val brain = repository.brain
        val tiltX = if (snap.sensorsEnabled) sensors.tiltX else 0f

        renderer.drawSceneBackdrop(canvas, w, h, snap.phase, snap.wallpaperStyle, visualAge, tiltX)

        val hasGaze = System.currentTimeMillis() < gazeUntilMs
        val frame = SpriteAtlas.selectFrame(
            activity = brain.activity,
            age = brain.age,
            time = visualAge,
            direction = brain.direction,
            speed = if (throwState.active) hypot(throwState.vx, throwState.vy) else if (brain.activity == Activity.WALKING || brain.activity == Activity.RUNNING) 45.0 else 0.0,
            inNest = brain.inNest,
            hasGaze = hasGaze,
            gazeDeg = gazeDeg,
            focusState = snap.focusState,
            isThrown = throwState.active,
            velocityX = if (throwState.active) throwState.vx else 0.0,
            tiltHintDeg = tiltX * 6.0
        )

        val focusText = when (snap.focusState) {
            FocusState.FOCUSING, FocusState.PAUSED -> "${KiwiStrings.focusLabel(snap.focusState, snap.resolvedLanguage)} ${snap.focusRemainingText}"
            FocusState.COMPLETED, FocusState.ABORTED -> KiwiStrings.focusLabel(snap.focusState, snap.resolvedLanguage)
            FocusState.NONE -> null
        }

        renderer.drawPet(
            canvas = canvas,
            centerX = petX,
            floorY = petY,
            spriteHeight = h * 0.56f,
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
            ballRollOffset = tiltX * 22f
        )
    }

    override fun onTouchEvent(event: MotionEvent): Boolean {
        val dxGaze = (event.x - petX).toDouble()
        val dyGaze = (event.y - (petY - height * 0.25f)).toDouble()
        if (hypot(dxGaze, dyGaze) > 8.0) {
            gazeDeg = (atan2(dxGaze, -dyGaze) * 180.0 / PI + 360.0) % 360.0
            gazeUntilMs = System.currentTimeMillis() + 2600L
        }

        when (event.actionMasked) {
            MotionEvent.ACTION_DOWN -> {
                parent?.requestDisallowInterceptTouchEvent(true)
                throwState.active = false
                startX = event.x
                startY = event.y
                dragOriginX = petX
                dragOriginY = petY
                dragging = false
                tracker?.recycle()
                tracker = VelocityTracker.obtain().also { it.addMovement(event) }
                return true
            }
            MotionEvent.ACTION_MOVE -> {
                tracker?.addMovement(event)
                val dx = event.x - startX
                val dy = event.y - startY
                if (!dragging && hypot(dx, dy) > touchSlop) {
                    dragging = true
                    repository.mutate { b, _ -> b.pickUp() }
                }
                if (dragging) {
                    val marginX = width * 0.14f
                    petX = (dragOriginX + dx).coerceIn(marginX, width - marginX)
                    petY = (dragOriginY + dy).coerceIn(height * 0.42f, height * 0.86f)
                }
                return true
            }
            MotionEvent.ACTION_UP, MotionEvent.ACTION_CANCEL -> {
                parent?.requestDisallowInterceptTouchEvent(false)
                tracker?.addMovement(event)
                tracker?.computeCurrentVelocity(1000)
                val vx = tracker?.xVelocity?.toDouble() ?: 0.0
                val vy = tracker?.yVelocity?.toDouble() ?: 0.0
                tracker?.recycle()
                tracker = null

                if (dragging) {
                    dragging = false
                    throwState = KiwiPhysics.launch(
                        petX.toDouble(), petY.toDouble(),
                        vx, vy, (height * 0.86f).toDouble(),
                        repository.profile.snapToBottom
                    )
                    if (!throwState.active) repository.mutate { b, _ -> b.land() }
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
