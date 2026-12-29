package com.lesafijndt.kiwipet.audio

import android.media.AudioAttributes
import android.media.AudioFormat
import android.media.AudioTrack
import java.util.concurrent.Executors
import kotlin.math.PI
import kotlin.math.exp
import kotlin.math.sin

enum class ChirpKind {
    CALL, HAPPY, HOP, SAD, FOCUS_DONE, SLEEPY
}

object KiwiSynthesizer {
    private const val RATE = 24000
    private val executor = Executors.newSingleThreadExecutor()

    fun play(kind: ChirpKind, muted: Boolean) {
        if (muted) return
        executor.execute {
            val pcm = synthesize(kind)
            try {
                val track = AudioTrack.Builder()
                    .setAudioAttributes(
                        AudioAttributes.Builder()
                            .setUsage(AudioAttributes.USAGE_GAME)
                            .setContentType(AudioAttributes.CONTENT_TYPE_SONIFICATION)
                            .build()
                    )
                    .setAudioFormat(
                        AudioFormat.Builder()
                            .setEncoding(AudioFormat.ENCODING_PCM_16BIT)
                            .setSampleRate(RATE)
                            .setChannelMask(AudioFormat.CHANNEL_OUT_MONO)
                            .build()
                    )
                    .setTransferMode(AudioTrack.MODE_STATIC)
                    .setBufferSizeInBytes(pcm.size * 2)
                    .build()
                track.write(pcm, 0, pcm.size)
                track.play()
                val durationMs = (pcm.size * 1000L) / RATE + 80L
                Thread.sleep(durationMs)
                track.stop()
                track.release()
            } catch (_: Throwable) {
            }
        }
    }

    private fun synthesize(kind: ChirpKind): ShortArray = when (kind) {
        ChirpKind.CALL -> makeSamples(2.0) { t, phase ->
            val offset = if (t < 1.12) t - 0.26 else t - 1.12
            val p = offset / if (t < 1.12) 0.67 else 0.53
            if (p <= 0.0 || p >= 1.0) return@makeSamples 0.0 to phase
            val f = 1380.0 + 810.0 * sin(p * PI * 0.93) + 95.0 * sin(offset * 32.0)
            val ph = phase + 2.0 * PI * f / RATE
            val env = smooth(p / 0.22) * (1.0 - smooth((p - 0.78) / 0.22))
            val sample = (sin(ph) + 0.24 * sin(2 * ph) + 0.055 * sin(3 * ph)) * env * 0.12
            sample to ph
        }
        ChirpKind.HAPPY -> makeSamples(0.58) { t, phase ->
            val noteLen = 0.14
            val idx = (t / noteLen).toInt()
            if (idx > 2) return@makeSamples 0.0 to phase
            val p = (t - idx * noteLen) / noteLen
            val baseFreq = when (idx) { 0 -> 1520.0; 1 -> 1860.0; else -> 2190.0 }
            val f = baseFreq + 220.0 * sin(p * PI) + 45.0 * sin(t * 95.0)
            val ph = phase + 2.0 * PI * f / RATE
            val env = smooth(p / 0.18) * (1.0 - smooth((p - 0.68) / 0.32))
            (sin(ph) + 0.20 * sin(2 * ph)) * env * 0.11 to ph
        }
        ChirpKind.HOP -> makeSamples(0.24) { t, phase ->
            val p = t / 0.22
            if (p >= 1.0) return@makeSamples 0.0 to phase
            val f = 980.0 + 780.0 * smooth(p)
            val ph = phase + 2.0 * PI * f / RATE
            val env = smooth(p / 0.15) * (1.0 - smooth((p - 0.45) / 0.55))
            (sin(ph) + 0.15 * sin(2 * ph)) * env * 0.11 to ph
        }
        ChirpKind.SAD -> makeSamples(0.85) { t, phase ->
            val p = t / 0.80
            if (p >= 1.0) return@makeSamples 0.0 to phase
            val f = 1280.0 - 440.0 * smooth(p) + 28.0 * sin(t * 36.0)
            val ph = phase + 2.0 * PI * f / RATE
            val env = smooth(p / 0.14) * (1.0 - smooth((p - 0.60) / 0.40))
            (sin(ph) + 0.12 * sin(2 * ph)) * env * 0.10 to ph
        }
        ChirpKind.FOCUS_DONE -> {
            val notes = doubleArrayOf(523.25, 659.25, 783.99, 1046.5)
            makeSamples(1.15) { t, phase ->
                var total = 0.0
                for (i in notes.indices) {
                    val local = t - i * 0.16
                    if (local < 0.0 || local > 0.60) continue
                    val env = smooth(local / 0.03) * exp(-local * 5.2)
                    val ph = 2.0 * PI * notes[i] * local
                    total += (sin(ph) + 0.25 * sin(2 * ph) + 0.08 * sin(3 * ph)) * env
                }
                total * 0.09 to phase
            }
        }
        ChirpKind.SLEEPY -> makeSamples(0.68) { t, phase ->
            val p = t / 0.62
            if (p >= 1.0) return@makeSamples 0.0 to phase
            val f = 860.0 - 150.0 * sin(p * PI * 0.85)
            val ph = phase + 2.0 * PI * f / RATE
            val env = smooth(p / 0.28) * (1.0 - smooth((p - 0.55) / 0.45))
            sin(ph) * env * 0.075 to ph
        }
    }

    private fun makeSamples(seconds: Double, block: (Double, Double) -> Pair<Double, Double>): ShortArray {
        val count = (seconds * RATE).toInt()
        val out = ShortArray(count)
        var phase = 0.0
        for (i in 0 until count) {
            val (v, nextPhase) = block(i.toDouble() / RATE, phase)
            phase = nextPhase
            out[i] = (v.coerceIn(-1.0, 1.0) * 18000.0).toInt().toShort()
        }
        return out
    }

    private fun smooth(value: Double): Double {
        val c = value.coerceIn(0.0, 1.0)
        return c * c * (3.0 - 2.0 * c)
    }
}
