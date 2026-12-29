package com.lesafijndt.kiwipet.core

import kotlin.math.ceil
import kotlin.math.max
import kotlin.math.min

enum class FocusState {
    NONE, FOCUSING, PAUSED, COMPLETED, ABORTED
}

enum class FocusEvent {
    NONE, COMPLETED, ABORTED
}

class FocusSession(initialMinutes: Int = 25) {
    private var bannerRemaining: Double = 0.0

    var state: FocusState = FocusState.NONE
        private set
    var totalSeconds: Double = 0.0
        private set
    var remainingSeconds: Double = 0.0
        private set
    var defaultMinutes: Int = clampMinutes(initialMinutes)
        set(value) { field = clampMinutes(value) }

    val progress: Double
        get() {
            if (totalSeconds <= 0.0) return 0.0
            return min(1.0, max(0.0, 1.0 - remainingSeconds / totalSeconds))
        }

    fun start(minutes: Int) {
        val clamped = clampMinutes(minutes)
        defaultMinutes = clamped
        totalSeconds = clamped * 60.0
        remainingSeconds = totalSeconds
        bannerRemaining = 0.0
        state = FocusState.FOCUSING
    }

    fun pause() {
        if (state == FocusState.FOCUSING) state = FocusState.PAUSED
    }

    fun resume() {
        if (state == FocusState.PAUSED) state = FocusState.FOCUSING
    }

    fun cancel() {
        if (state == FocusState.FOCUSING || state == FocusState.PAUSED) {
            remainingSeconds = 0.0
            bannerRemaining = ABORTED_HOLD_SECONDS
            state = FocusState.ABORTED
        } else if (state != FocusState.NONE) {
            clear()
        }
    }

    fun clear() {
        state = FocusState.NONE
        totalSeconds = 0.0
        remainingSeconds = 0.0
        bannerRemaining = 0.0
    }

    fun step(seconds: Double): FocusEvent {
        if (seconds <= 0.0) return FocusEvent.NONE
        if (state == FocusState.FOCUSING) {
            remainingSeconds -= seconds
            if (remainingSeconds <= 0.0) {
                remainingSeconds = 0.0
                bannerRemaining = COMPLETED_HOLD_SECONDS
                state = FocusState.COMPLETED
                return FocusEvent.COMPLETED
            }
        } else if (state == FocusState.COMPLETED || state == FocusState.ABORTED) {
            bannerRemaining -= seconds
            if (bannerRemaining <= 0.0) clear()
        }
        return FocusEvent.NONE
    }

    fun formatRemaining(): String {
        val total = ceil(max(0.0, remainingSeconds)).toInt()
        val mins = total / 60
        val secs = total % 60
        return "%02d:%02d".format(mins, secs)
    }

    companion object {
        const val COMPLETED_HOLD_SECONDS = 8.0
        const val ABORTED_HOLD_SECONDS = 5.0
        private fun clampMinutes(minutes: Int): Int = minutes.coerceIn(1, 180)
    }
}
