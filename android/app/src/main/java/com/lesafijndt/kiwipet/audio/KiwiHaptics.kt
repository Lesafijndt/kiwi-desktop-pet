package com.lesafijndt.kiwipet.audio

import android.content.Context
import android.os.Build
import android.os.VibrationEffect
import android.os.Vibrator
import android.os.VibratorManager

enum class HapticCue {
    TAP, JUMP, BOUNCE, COMPLETE
}

object KiwiHaptics {
    fun perform(context: Context, cue: HapticCue, enabled: Boolean) {
        if (!enabled) return
        try {
            val vibrator: Vibrator? = if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.S) {
                (context.getSystemService(Context.VIBRATOR_MANAGER_SERVICE) as? VibratorManager)?.defaultVibrator
            } else {
                @Suppress("DEPRECATION")
                context.getSystemService(Context.VIBRATOR_SERVICE) as? Vibrator
            }
            if (vibrator == null || !vibrator.hasVibrator()) return
            val effect = when (cue) {
                HapticCue.TAP -> VibrationEffect.createPredefined(VibrationEffect.EFFECT_CLICK)
                HapticCue.JUMP -> VibrationEffect.createPredefined(VibrationEffect.EFFECT_TICK)
                HapticCue.BOUNCE -> VibrationEffect.createPredefined(VibrationEffect.EFFECT_HEAVY_CLICK)
                HapticCue.COMPLETE -> VibrationEffect.createWaveform(longArrayOf(0, 35, 70, 55), -1)
            }
            vibrator.vibrate(effect)
        } catch (_: Throwable) {
        }
    }
}
