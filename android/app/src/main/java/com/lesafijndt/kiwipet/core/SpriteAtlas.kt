package com.lesafijndt.kiwipet.core

import kotlin.math.PI
import kotlin.math.abs
import kotlin.math.atan2
import kotlin.math.floor
import kotlin.math.min
import kotlin.math.sign
import kotlin.math.sin

enum class SpriteRow(val row: Int, val frames: Int) {
    IDLE(0, 6),
    RUNNING_RIGHT(1, 8),
    RUNNING_LEFT(2, 8),
    WAVING(3, 4),
    JUMPING(4, 5),
    FAILED(5, 8),
    WAITING(6, 6),
    RUNNING(7, 6),
    REVIEW(8, 6),
    LOOK_ROW_9(9, 8),
    LOOK_ROW_10(10, 8)
}

data class SpriteFrame(
    val row: Int,
    val col: Int,
    val scaleX: Double = 1.0,
    val scaleY: Double = 1.0,
    val tiltDeg: Double = 0.0,
    val offsetX: Double = 0.0,
    val offsetY: Double = 0.0,
    val isLook: Boolean = false
)

object SpriteAtlas {
    const val COLUMNS = 8
    const val ROWS = 11
    const val CELL_WIDTH = 192
    const val CELL_HEIGHT = 208
    const val ATLAS_WIDTH = 1536
    const val ATLAS_HEIGHT = 2288
    const val BASELINE_Y = 202

    val ROW_FRAME_COUNTS = intArrayOf(6, 8, 8, 4, 5, 8, 6, 6, 6, 8, 8)
    private val IDLE_DURATIONS = doubleArrayOf(0.28, 0.11, 0.11, 0.14, 0.14, 0.32)
    private const val IDLE_CYCLE = 1.10

    fun angleToLookIndex(dx: Double, dy: Double): Int {
        if (dx * dx + dy * dy < 1e-6) return 8
        val deg = (atan2(dx, -dy) * 180.0 / PI + 360.0) % 360.0
        return (floor((deg + 11.25) / 22.5).toInt()) % 16
    }

    fun degreeToLookIndex(deg: Double): Int {
        val norm = ((deg % 360.0) + 360.0) % 360.0
        return (floor((norm + 11.25) / 22.5).toInt()) % 16
    }

    fun lookIndexToCell(index: Int): Pair<Int, Int> {
        val idx = ((index % 16) + 16) % 16
        return (if (idx < 8) 9 else 10) to (idx % 8)
    }

    fun smoothAngle(currentDeg: Double, targetDeg: Double, dt: Double, maxDegPerSec: Double): Double {
        val diff = ((targetDeg - currentDeg + 540.0) % 360.0) - 180.0
        val maxStep = (maxDegPerSec * dt).coerceAtLeast(0.0)
        return if (abs(diff) <= maxStep) {
            ((targetDeg % 360.0) + 360.0) % 360.0
        } else {
            (((currentDeg + sign(diff) * maxStep) % 360.0) + 360.0) % 360.0
        }
    }

    fun selectFrame(
        activity: Activity,
        age: Double,
        time: Double,
        direction: Int,
        speed: Double,
        inNest: Boolean,
        hasGaze: Boolean,
        gazeDeg: Double,
        focusState: FocusState,
        isThrown: Boolean,
        velocityX: Double,
        tiltHintDeg: Double = 0.0
    ): SpriteFrame {
        val dir = if (direction < 0) -1.0 else 1.0

        if (isThrown) {
            return clamp(
                SpriteFrame(
                    row = SpriteRow.JUMPING.row,
                    col = 2,
                    scaleX = 0.96,
                    scaleY = 1.04,
                    tiltDeg = (velocityX * 0.045).coerceIn(-22.0, 22.0)
                )
            )
        }

        if (activity == Activity.HELD) {
            val col = 2 + (floor(time * 4.5).toInt() % 3)
            return clamp(
                SpriteFrame(
                    row = SpriteRow.WAITING.row,
                    col = col,
                    scaleX = 0.96,
                    scaleY = 1.04,
                    tiltDeg = (velocityX * 0.03).coerceIn(-18.0, 18.0) + 4.0 * sin(time * 8.0)
                )
            )
        }

        if (activity == Activity.LANDING) {
            val p = pulse(age, 0.14, 0.16)
            return clamp(
                SpriteFrame(
                    row = SpriteRow.JUMPING.row,
                    col = 4,
                    scaleX = 1.0 + 0.13 * p,
                    scaleY = 1.0 - 0.13 * p
                )
            )
        }

        when (activity) {
            Activity.PETTED -> {
                val cozy = pulse(age, 0.85, 0.78)
                return clamp(
                    SpriteFrame(
                        row = SpriteRow.REVIEW.row,
                        col = loopFrame(age, 6.0, 6),
                        scaleX = 1.04 + 0.03 * cozy,
                        scaleY = 0.96 - 0.03 * cozy,
                        tiltDeg = tiltHintDeg * 0.4
                    )
                )
            }
            Activity.JUMPING -> {
                val stretch = sin(age.coerceIn(0.0, 1.0) * PI)
                return clamp(
                    SpriteFrame(
                        row = SpriteRow.JUMPING.row,
                        col = min(4, floor(age.coerceAtLeast(0.0) / 0.20).toInt()),
                        scaleX = 1.0 - 0.03 * stretch,
                        scaleY = 1.0 + 0.04 * stretch,
                        tiltDeg = tiltHintDeg * 0.5
                    )
                )
            }
            Activity.WAVING, Activity.GREETING -> return clamp(
                SpriteFrame(
                    row = SpriteRow.WAVING.row,
                    col = loopFrame(age, 5.5, 4),
                    scaleY = 1.0 + 0.025 * sin(age * 6.0),
                    tiltDeg = tiltHintDeg * 0.5
                )
            )
            Activity.CALLING -> {
                val chirp = pulse(age, 0.71, 0.45) + 0.85 * pulse(age, 1.65, 0.42)
                return clamp(
                    SpriteFrame(
                        row = SpriteRow.WAVING.row,
                        col = loopFrame(age, 6.0, 4),
                        scaleX = 1.0 - 0.03 * chirp,
                        scaleY = 1.0 + 0.06 * chirp,
                        offsetY = -4.0 * chirp
                    )
                )
            }
            Activity.STARTLED -> return if (age < 0.45) {
                clamp(
                    SpriteFrame(
                        row = SpriteRow.JUMPING.row,
                        col = if (age < 0.20) 1 else 2,
                        scaleX = 0.95,
                        scaleY = 1.06,
                        offsetX = -8.0 * dir * pulse(age, 0.22, 0.22)
                    )
                )
            } else {
                clamp(
                    SpriteFrame(
                        row = SpriteRow.WAITING.row,
                        col = 2,
                        offsetX = -4.0 * dir * (1.0 - ((age - 0.45) / 0.8).coerceIn(0.0, 1.0))
                    )
                )
            }
            Activity.BERRY, Activity.WORM -> {
                val eatAt = if (activity == Activity.WORM) 2.04 else 1.65
                return if (age < eatAt) {
                    val (r, c) = lookIndexToCell(if (dir > 0) 6 else 10)
                    val peck = pulse(age, eatAt - 0.30, 0.35)
                    clamp(SpriteFrame(r, c, 1.0, 1.0 - 0.04 * peck, dir * 6.0 * peck, 0.0, 3.0 * peck, true))
                } else {
                    clamp(
                        SpriteFrame(
                            row = SpriteRow.REVIEW.row,
                            col = loopFrame(age - eatAt, 5.5, 6),
                            scaleX = 1.03,
                            scaleY = 0.97 + 0.025 * sin((age - eatAt) * 8.0)
                        )
                    )
                }
            }
            Activity.BALL -> {
                val chase = (age > 1.60 && age < 2.95) || (age > 3.85 && age < 4.65)
                val push = (age in 1.05..1.60) || (age in 3.30..3.85) || (age in 4.95..5.45)
                return when {
                    push -> clamp(SpriteFrame(SpriteRow.JUMPING.row, min(4, floor(((age % 0.65) / 0.65) * 5).toInt())))
                    chase -> clamp(SpriteFrame(if (dir > 0) SpriteRow.RUNNING_RIGHT.row else SpriteRow.RUNNING_LEFT.row, loopFrame(age, 10.5, 8)))
                    else -> {
                        val (r, c) = lookIndexToCell(if (dir > 0) 6 else 10)
                        clamp(SpriteFrame(r, c, isLook = true))
                    }
                }
            }
            else -> Unit
        }

        when (focusState) {
            FocusState.FOCUSING -> return clamp(
                SpriteFrame(SpriteRow.RUNNING.row, loopFrame(time, 4.8, 6), scaleY = 1.0 + 0.012 * sin(time * 2.2), tiltDeg = tiltHintDeg * 0.4)
            )
            FocusState.PAUSED -> return clamp(SpriteFrame(SpriteRow.WAITING.row, loopFrame(time, 4.0, 6)))
            FocusState.COMPLETED -> {
                val hop = abs(sin(time * 5.0))
                return clamp(SpriteFrame(SpriteRow.REVIEW.row, loopFrame(time, 6.0, 6), scaleY = 1.0 + 0.03 * hop, offsetY = -hop * 6.0))
            }
            FocusState.ABORTED -> return clamp(SpriteFrame(SpriteRow.FAILED.row, loopFrame(time, 4.8, 8)))
            FocusState.NONE -> Unit
        }

        return when (activity) {
            Activity.WALKING, Activity.RUNNING, Activity.APPROACHING, Activity.FOLLOWING -> {
                val fps = if (activity == Activity.RUNNING) (10.0 + speed * 0.06).coerceIn(10.0, 15.0)
                else (6.0 + speed * 0.08).coerceIn(6.0, 12.5)
                clamp(
                    SpriteFrame(
                        row = if (dir > 0) SpriteRow.RUNNING_RIGHT.row else SpriteRow.RUNNING_LEFT.row,
                        col = loopFrame(time, fps, 8),
                        offsetY = -abs(sin(time * fps * 0.7)) * 1.5,
                        tiltDeg = tiltHintDeg * 0.3
                    )
                )
            }
            Activity.SLEEPING, Activity.SETTLING, Activity.NESTING -> {
                val breath = sin(time * 2.0)
                clamp(
                    SpriteFrame(
                        row = SpriteRow.FAILED.row,
                        col = if ((floor(time / 1.6).toInt() % 2) == 0) 4 else 5,
                        scaleX = 1.05 - 0.015 * breath,
                        scaleY = 0.93 + 0.025 * breath,
                        offsetY = if (inNest) 8.0 else 4.0
                    )
                )
            }
            Activity.WAKING -> if (age < 0.6) {
                clamp(SpriteFrame(SpriteRow.FAILED.row, 4, scaleY = 0.95, offsetY = if (inNest) 6.0 else 3.0))
            } else {
                val stretch = pulse(age, 1.10, 0.45)
                clamp(
                    SpriteFrame(
                        row = SpriteRow.IDLE.row,
                        col = when { age < 1.05 -> 2; age < 1.35 -> 1; else -> 0 },
                        scaleX = 1.0 - 0.03 * stretch,
                        scaleY = 1.0 + 0.06 * stretch,
                        offsetY = if (inNest) (6.0 * (1.0 - ((age - 0.6) / 0.8).coerceIn(0.0, 1.0))).coerceAtLeast(0.0) else 0.0
                    )
                )
            }
            Activity.FORAGING -> when {
                age < 1.35 -> clamp(SpriteFrame(if (dir > 0) SpriteRow.RUNNING_RIGHT.row else SpriteRow.RUNNING_LEFT.row, loopFrame(age, 8.0, 8)))
                age < 5.19 -> if ((floor(age * 1.1).toInt() % 2) == 0) {
                    clamp(SpriteFrame(SpriteRow.RUNNING.row, loopFrame(age, 5.5, 6)))
                } else {
                    val (r, c) = lookIndexToCell(if (dir > 0) 6 else 10)
                    clamp(SpriteFrame(r, c, tiltDeg = dir * 5.0, isLook = true))
                }
                else -> clamp(SpriteFrame(SpriteRow.REVIEW.row, loopFrame(age - 5.19, 5.5, 6)))
            }
            Activity.EXPLORING, Activity.PROBING -> clamp(
                SpriteFrame(SpriteRow.RUNNING.row, loopFrame(age, 5.0, 6), tiltDeg = if (activity == Activity.PROBING) dir * 4.5 * sin(age * 5.0) else 0.0)
            )
            Activity.PREENING -> clamp(SpriteFrame(SpriteRow.REVIEW.row, loopFrame(age, 4.5, 6), tiltDeg = dir * 5.0 * sin(age * 4.0)))
            Activity.SCRATCHING -> clamp(SpriteFrame(SpriteRow.JUMPING.row, if (age % 0.6 < 0.3) 1 else 3, tiltDeg = dir * 3.5 * sin(age * 18.0)))
            Activity.RUFFLING -> {
                val puff = pulse(age, 0.7, 0.65)
                clamp(SpriteFrame(SpriteRow.IDLE.row, 2, 1.0 + 0.08 * puff, 1.0 + 0.04 * puff, 4.0 * sin(age * 36.0) * puff))
            }
            Activity.STRETCHING -> {
                val ext = pulse(age, 1.2, 1.1)
                clamp(SpriteFrame(SpriteRow.IDLE.row, 0, 1.0 - 0.04 * ext, 1.0 + 0.09 * ext))
            }
            Activity.LISTENING -> if (hasGaze) {
                val (r, c) = lookIndexToCell(degreeToLookIndex(gazeDeg))
                clamp(SpriteFrame(r, c, scaleY = 1.0 + 0.015 * sin(time * 2.4), tiltDeg = tiltHintDeg, isLook = true))
            } else {
                clamp(SpriteFrame(SpriteRow.WAITING.row, loopFrame(age, 4.5, 6), tiltDeg = tiltHintDeg * 0.6))
            }
            else -> if (hasGaze) {
                val (r, c) = lookIndexToCell(degreeToLookIndex(gazeDeg))
                clamp(SpriteFrame(r, c, scaleY = 1.0 + 0.012 * sin(time * 2.2), tiltDeg = tiltHintDeg, isLook = true))
            } else {
                clamp(SpriteFrame(SpriteRow.IDLE.row, idleFrameIndex(time), scaleY = 1.0 + 0.012 * sin(time * 2.2), tiltDeg = tiltHintDeg))
            }
        }
    }

    private fun idleFrameIndex(time: Double): Int {
        var t = time % IDLE_CYCLE
        if (t < 0.0) t += IDLE_CYCLE
        var acc = 0.0
        for (i in IDLE_DURATIONS.indices) {
            acc += IDLE_DURATIONS[i]
            if (t < acc) return i
        }
        return IDLE_DURATIONS.lastIndex
    }

    private fun loopFrame(t: Double, fps: Double, count: Int): Int {
        if (count <= 1) return 0
        return floor(t.coerceAtLeast(0.0) * fps).toInt() % count
    }

    private fun pulse(time: Double, center: Double, radius: Double): Double {
        if (radius <= 0.0) return 0.0
        val v = (1.0 - abs(time - center) / radius).coerceIn(0.0, 1.0)
        return v * v * (3.0 - 2.0 * v)
    }

    private fun clamp(frame: SpriteFrame): SpriteFrame {
        val r = frame.row.coerceIn(0, ROWS - 1)
        val c = frame.col.coerceIn(0, ROW_FRAME_COUNTS[r] - 1)
        return if (r == frame.row && c == frame.col) frame else frame.copy(row = r, col = c)
    }
}
