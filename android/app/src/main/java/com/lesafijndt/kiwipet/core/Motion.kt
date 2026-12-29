package com.lesafijndt.kiwipet.core

import kotlin.math.PI
import kotlin.math.abs
import kotlin.math.cos
import kotlin.math.max
import kotlin.math.min
import kotlin.math.sin

data class Pose(
    var bodyX: Double = 1.0,
    var bodyY: Double = 1.0,
    var pitch: Double = 0.0,
    var lift: Double = 0.0,
    var shift: Double = 0.0,
    var headAngle: Double = 0.0,
    var headX: Double = 0.0,
    var headY: Double = 0.0,
    var eyes: Double = 0.0,
    var jaw: Double = 0.0,
    var plumage: Double = 0.0,
    var footAX: Double = 0.0,
    var footAY: Double = 0.0,
    var footBX: Double = 0.0,
    var footBY: Double = 0.0,
    var toeA: Double = 0.0,
    var toeB: Double = 0.0,
    var foodAlpha: Double = 0.0,
    var foodLift: Double = 0.0,
    var ballX: Double = 0.0,
    var ballLift: Double = 0.0,
    var nestAlpha: Double = 0.0,
    var nestSink: Double = 0.0,
    var heart: Double = 0.0,
    var litter: Double = 0.0,
    var litterShift: Double = 0.0
) {
    fun easeFrom(prior: Pose, blend: Double) {
        bodyX = mix(prior.bodyX, bodyX, blend)
        bodyY = mix(prior.bodyY, bodyY, blend)
        pitch = mix(prior.pitch, pitch, blend)
        lift = mix(prior.lift, lift, blend)
        shift = mix(prior.shift, shift, blend)
        headAngle = mix(prior.headAngle, headAngle, blend)
        headX = mix(prior.headX, headX, blend)
        headY = mix(prior.headY, headY, blend)
        eyes = mix(prior.eyes, eyes, blend)
        jaw = mix(prior.jaw, jaw, blend)
        plumage = mix(prior.plumage, plumage, blend)
        footAX = mix(prior.footAX, footAX, blend)
        footAY = mix(prior.footAY, footAY, blend)
        footBX = mix(prior.footBX, footBX, blend)
        footBY = mix(prior.footBY, footBY, blend)
        toeA = mix(prior.toeA, toeA, blend)
        toeB = mix(prior.toeB, toeB, blend)
    }

    private fun mix(before: Double, after: Double, blend: Double): Double =
        before + (after - before) * blend
}

object Motion {
    const val WALK_CYCLE = 0.62
    private const val TAU = PI * 2.0

    fun sample(activity: Activity, t: Double, time: Double, stride: Double): Pose {
        val blink = max(pulse(time % 5.73, 2.38, 0.091), 0.9 * pulse(time % 11.41, 8.28, 0.084))
        val p = Pose(bodyX = 1.0, bodyY = 1.0 + 0.012 * sin(time * 2.25), eyes = blink)
        when (activity) {
            Activity.WALKING -> gait(p, t / WALK_CYCLE, max(0.55, stride), false)
            Activity.RUNNING -> gait(p, t / 0.39, max(0.75, stride), true)
            Activity.FOLLOWING, Activity.APPROACHING -> {
                gait(p, t / WALK_CYCLE, stride, false)
                p.headAngle -= (1.0 - stride) * 0.11 + if (activity == Activity.APPROACHING) 0.065 else 0.0
            }
            Activity.GREETING -> {
                p.headX = 7.0 * pulse(t, 1.04, 0.98)
                p.headAngle = -0.24 * pulse(t, 0.79, 0.77) + 0.13 * pulse(t, 1.62, 0.52)
                p.headY = -5.0 * pulse(t, 0.76, 0.71)
                p.eyes = max(p.eyes, 0.88 * pulse(t, 1.52, 0.13))
            }
            Activity.LISTENING -> {
                p.headX = 5.0 * pulse(t, 0.69, 0.69)
                p.headAngle = -0.20 * pulse(t, 0.76, 0.75) + 0.13 * pulse(t, 1.55, 0.49)
                p.headY = -4.0 * pulse(t, 0.55, 0.55)
            }
            Activity.EXPLORING -> {
                p.headAngle = 0.28 * pulse(t, 1.1, 1.1) + 0.06 * sin(t * 22.0) * pulse(t, 1.1, 0.75)
                p.headX = 7.0 * pulse(t, 1.0, 1.0)
                p.headY = 6.0 * pulse(t, 1.13, 1.01)
            }
            Activity.PROBING -> {
                peck(p, pulse(t, 0.69, 0.39) + 0.88 * pulse(t, 1.38, 0.27) + pulse(t, 2.31, 0.47))
            }
            Activity.PREENING -> {
                val groom = pulse(t, 1.65, 1.63)
                p.headAngle = 0.48 * groom + 0.16 * sin(t * 18.0) * groom
                p.headX = -25.0 * groom
                p.headY = -4.0 * groom
                p.pitch = -7.0 * groom
                p.eyes = max(blink, 0.72 * groom)
            }
            Activity.SCRATCHING -> {
                val scratch = pulse(t, 0.84, 0.83)
                p.footBX = -8.0 * scratch
                p.footBY = (-17.0 - 4.0 * sin(t * 38.0)) * scratch
                p.pitch = -9.0 * scratch
                p.headAngle = -0.18 * scratch
                p.bodyX += 0.022 * sin(t * 28.0) * scratch
            }
            Activity.RUFFLING -> {
                val shake = pulse(t, 0.68, 0.67)
                p.bodyX += (0.10 + 0.025 * sin(t * 44.0)) * shake
                p.bodyY += (0.065 + 0.017 * cos(t * 44.0)) * shake
                p.pitch = 4.5 * sin(t * 37.0) * shake
                p.eyes = max(blink, shake)
                p.plumage = sin(t * 31.0) * shake
            }
            Activity.STRETCHING -> {
                val stretch = pulse(t, 1.17, 1.16)
                p.bodyY += 0.10 * stretch
                p.bodyX -= 0.04 * stretch
                p.headAngle = -0.34 * stretch
                p.headX = 10.0 * stretch
                p.headY = -9.0 * stretch
                p.footAX = -8.0 * pulse(t, 1.05, 0.92)
                p.footAY = -4.0 * pulse(t, 1.05, 0.92)
            }
            Activity.SETTLING -> crouch(p, smooth(t / 1.35), time)
            Activity.NESTING -> {
                p.nestAlpha = smooth(t / 0.38)
                gait(p, t / WALK_CYCLE, (1.0 - smooth((t - 1.08) / 0.55)) * 0.68, false)
                p.shift = 18.0 * smooth((t - 0.28) / 1.03)
                p.nestSink = smooth((t - 1.42) / 1.16)
                crouch(p, p.nestSink, time)
            }
            Activity.SLEEPING -> {
                crouch(p, 1.0, time)
                p.nestAlpha = 1.0
                p.nestSink = 1.0
                p.shift = 18.0
            }
            Activity.WAKING -> {
                val quiet = 1.0 - smooth(t / 1.38)
                crouch(p, quiet, time)
                p.nestAlpha = 1.0 - smooth((t - 0.8) / 0.78)
                p.nestSink = quiet
                p.shift = 18.0 * quiet
                p.eyes = max(blink, 1.0 - smooth((t - 0.14) / 0.59))
                p.headAngle -= 0.28 * pulse(t, 1.02, 0.53)
            }
            Activity.BERRY -> {
                p.foodAlpha = smooth(t / 0.25) * (1.0 - smooth((t - 1.54) / 0.17))
                p.foodLift = 20.0 * smooth((t - 1.39) / 0.26)
                peck(p, pulse(t, 1.45, 0.63) + 0.23 * pulse(t, 0.55, 0.38))
                p.headAngle -= 0.23 * pulse(t, 2.05, 0.44) + 0.10 * pulse(t, 2.62, 0.29)
                p.jaw = pulse(t, 1.64, 0.27) + 0.36 * pulse(t, 2.16, 0.18)
            }
            Activity.WORM -> {
                p.foodAlpha = smooth(t / 0.36) * (1.0 - smooth((t - 1.89) / 0.21))
                p.foodLift = 31.0 * smooth((t - 1.56) / 0.51)
                peck(p, 0.8 * pulse(t, 1.03, 0.49) + pulse(t, 1.64, 0.39))
                p.headAngle -= 0.32 * pulse(t, 2.19, 0.58) + 0.14 * pulse(t, 2.92, 0.41)
                p.headX += 3.5 * sin((t - 1.65) * 33.0) * pulse(t, 1.92, 0.34)
                p.jaw = pulse(t, 1.99, 0.36) + 0.34 * pulse(t, 2.89, 0.17)
            }
            Activity.FORAGING -> {
                gait(p, t / WALK_CYCLE, stride, false)
                p.litter = smooth((t - 0.63) / 0.45) * (1.0 - smooth((t - 3.75) / 0.78))
                p.litterShift = 10.0 * smooth((t - 2.67) / 1.08)
                peck(p, 0.75 * pulse(t, 1.81, 0.38) + 0.91 * pulse(t, 2.61, 0.28) +
                    0.94 * pulse(t, 3.40, 0.42) + pulse(t, 4.75, 0.63))
                p.headX += 5.0 * pulse(t, 2.23, 0.48) + 4.0 * pulse(t, 4.1, 0.41)
                p.foodAlpha = smooth((t - 3.48) / 0.33) * (1.0 - smooth((t - 5.02) / 0.22))
                p.foodLift = 28.0 * smooth((t - 4.72) / 0.46)
                p.headAngle -= 0.30 * pulse(t, 5.38, 0.48) + 0.1 * pulse(t, 6.09, 0.35)
                p.jaw = pulse(t, 5.03, 0.32) + 0.50 * pulse(t, 5.86, 0.18)
            }
            Activity.BALL -> {
                val firstPush = pulse(t, 1.17, 0.48)
                val secondPush = pulse(t, 3.47, 0.49)
                val thirdPush = pulse(t, 5.06, 0.44)
                peck(p, 0.86 * (firstPush + secondPush + thirdPush))
                p.ballX = 6.0 + roll(t, 1.2) + 0.88 * roll(t, 3.5) + 0.60 * roll(t, 5.1)
                p.ballLift = 4.0 * (pulse(t, 1.36, 0.16) + pulse(t, 3.65, 0.15) + pulse(t, 5.22, 0.13))
                p.foodAlpha = smooth(t / 0.37) * (1.0 - smooth((t - 5.73) / 0.46))
                val chase = pulse(t, 2.39, 0.8) + pulse(t, 4.36, 0.49)
                gait(p, t / 0.44, chase, false)
            }
            Activity.PETTED -> {
                val relax = pulse(t, 0.84, 0.8)
                p.bodyY -= 0.085 * relax
                p.headAngle = -0.23 * relax + 0.045 * sin(t * 11.0) * relax
                p.headX = -4.0 * relax
                p.eyes = max(blink, 0.96 * relax)
                p.heart = smooth(t / 0.33) * (1.0 - smooth((t - 1.13) / 0.78))
            }
            Activity.HELD -> {
                p.bodyY += 0.048
                p.pitch = 5.0 * sin(t * 9.0)
                p.footAX = 7.0 * cos(t * 12.0)
                p.footBX = -6.0 * cos(t * 12.0)
                p.footAY = 6.0 + 3.0 * sin(t * 12.0)
                p.footBY = 6.0 - 3.0 * sin(t * 12.0)
                p.headAngle = -0.15 + 0.08 * sin(t * 10.0)
            }
            Activity.LANDING -> {
                val land = pulse(t, 0.14, 0.15)
                p.bodyY -= 0.19 * land
                p.bodyX += 0.065 * land
                p.headAngle = 0.16 * land
                p.lift = 7.0 * pulse(t, 0.33, 0.12)
            }
            Activity.STARTLED -> {
                val recoil = pulse(t, 0.22, 0.22)
                p.headX = -11.0 * recoil
                p.headAngle = -0.23 * recoil
                p.shift = -12.0 * pulse(t, 0.38, 0.35)
                p.lift = 4.0 * pulse(t, 0.32, 0.27)
                p.bodyY += 0.10 * recoil
            }
            Activity.CALLING -> {
                val call = pulse(t, 0.71, 0.55) + 0.87 * pulse(t, 1.65, 0.49)
                p.headAngle = -0.36 * call
                p.bodyY += 0.08 * call
                p.headX = 6.0 * call
                p.headY = -8.0 * call
                p.jaw = 0.92 * call
            }
            Activity.JUMPING -> {
                val crouch = pulse(t, 0.10, 0.12) + 0.85 * pulse(t, 0.92, 0.12)
                val air = if (t < 0.14 || t > 0.82) 0.0 else sin(((t - 0.14) / 0.68).coerceIn(0.0, 1.0) * PI)
                p.bodyY -= 0.11 * crouch - 0.055 * air
                p.bodyX += 0.06 * crouch - 0.03 * air
                p.lift = 28.0 * air
                p.footAY = -8.0 * air
                p.footBY = -9.0 * air
                p.toeA = 4.0 * air
                p.toeB = 4.0 * air
                p.headAngle = -0.24 * air + 0.10 * crouch
                p.headY = -4.0 * air
                p.jaw = 0.45 * pulse(t, 0.44, 0.22)
            }
            Activity.WAVING -> {
                val greet = pulse(t, 0.72, 0.68)
                val bob = sin(t * 14.0) * greet
                p.lift = 5.0 * abs(sin(t * 9.5)) * greet
                p.footAY = -5.0 * max(0.0, sin(t * 12.0)) * greet
                p.footBY = -5.0 * max(0.0, -sin(t * 12.0)) * greet
                p.headAngle = -0.22 * greet + 0.11 * bob
                p.headX = 6.0 * greet
                p.headY = -6.0 * greet + 2.5 * bob
                p.bodyY += 0.03 * greet
                p.eyes = max(blink, 0.78 * pulse(t, 0.76, 0.28))
                p.jaw = 0.55 * pulse(t, 0.55, 0.24) + 0.40 * pulse(t, 1.05, 0.20)
                p.heart = smooth(t / 0.28) * (1.0 - smooth((t - 0.98) / 0.48))
            }
            Activity.IDLE -> Unit
        }
        return p
    }

    fun sampleThrown(time: Double, vx: Double): Pose = Pose(
        bodyX = 0.96,
        bodyY = 1.05,
        pitch = (vx * 0.025).coerceIn(-24.0, 24.0),
        headAngle = -0.18 + 0.08 * sin(time * 12.0),
        headX = 3.0 * sin(time * 10.0),
        headY = -3.0,
        eyes = 0.0,
        jaw = 0.25,
        footAX = 8.0 * cos(time * 16.0),
        footBX = -7.0 * cos(time * 16.0),
        footAY = 7.0 + 3.0 * sin(time * 16.0),
        footBY = 7.0 - 3.0 * sin(time * 16.0)
    )

    fun applyGaze(p: Pose, gazePitch: Double, gazeLean: Double) {
        val gp = gazePitch.coerceIn(-1.0, 1.0)
        val gl = gazeLean.coerceIn(-1.0, 1.0)
        p.headAngle += gp * 0.24
        p.headY += gp * 4.5
        p.headX += gl * 3.5
    }

    fun applyCompanionOverlay(p: Pose, focus: FocusState, time: Double) {
        when (focus) {
            FocusState.FOCUSING -> {
                p.pitch += 2.2
                p.headAngle += 0.08 + 0.05 * sin(time * 2.6)
                p.headX += 3.0
            }
            FocusState.PAUSED -> {
                p.headAngle -= 0.16
                p.headY -= 3.0
            }
            FocusState.COMPLETED -> {
                val hop = abs(sin(time * 5.0))
                p.lift += 7.0 * hop
                p.headAngle -= 0.20
                p.eyes = max(p.eyes, 0.88)
                p.bodyY += 0.035 * hop
            }
            FocusState.ABORTED -> {
                p.bodyY -= 0.08
                p.bodyX += 0.04
                p.headAngle += 0.22
                p.headY += 4.0
                p.eyes = max(p.eyes, 0.52)
            }
            FocusState.NONE -> Unit
        }
    }

    private fun gait(p: Pose, cycles: Double, strength: Double, running: Boolean) {
        val phase = cycles % 1.0
        val amp = (if (running) 13.0 else 10.0) * strength
        val liftAmp = (if (running) 15.0 else 9.0) * strength
        val stepA = step(phase, amp, liftAmp)
        val stepB = step((phase + 0.5) % 1.0, amp, liftAmp)
        p.footAX = stepA.x; p.footAY = stepA.y; p.toeA = stepA.toe
        p.footBX = stepB.x; p.footBY = stepB.y; p.toeB = stepB.toe
        p.lift += abs(sin(phase * TAU)) * (if (running) 7.0 else 2.9) * strength
        p.pitch += sin(phase * TAU) * (if (running) 4.0 else 2.6) * strength + if (running) 4.0 else 0.0
        p.headAngle += 0.048 * sin(phase * TAU * 2.0 - 0.75) * strength
        p.headX += (if (running) 4.4 else 2.8) * strength * sin(phase * TAU)
        p.headY += 0.46 * p.lift
    }

    private data class StepOut(val x: Double, val y: Double, val toe: Double)

    private fun step(t: Double, width: Double, lift: Double): StepOut {
        val plant = 0.53
        if (t < plant) {
            return StepOut(
                x = width * (1.0 - 2.0 * t / plant),
                y = 0.0,
                toe = -lift * 0.19 * pulse(t, 0.057, 0.075)
            )
        }
        val swing = (t - plant) / (1.0 - plant)
        return StepOut(
            x = width * (2.0 * smooth(swing) - 1.0),
            y = -lift * sin(swing * PI),
            toe = lift * 0.31 * pulse(swing, 0.32, 0.33) - lift * 0.22 * pulse(swing, 0.82, 0.2)
        )
    }

    private fun peck(p: Pose, amount: Double) {
        p.headAngle += 0.78 * amount
        p.headY += 13.0 * amount
        p.pitch += 5.0 * amount
        p.bodyY -= 0.04 * amount
    }

    private fun crouch(p: Pose, depth: Double, time: Double) {
        p.bodyX += 0.115 * depth
        p.bodyY -= (0.27 - 0.006 * sin(time * 2.1)) * depth
        p.headX -= 13.0 * depth
        p.headAngle += 0.34 * depth
        p.headY += 7.0 * depth
        p.eyes = max(p.eyes, depth)
    }

    private fun roll(t: Double, start: Double): Double =
        14.0 * smooth((t - start) / 0.52) * (1.0 - smooth((t - start - 0.53) / 0.96))

    private fun pulse(time: Double, center: Double, radius: Double): Double =
        smooth(1.0 - abs(time - center) / radius)

    fun smooth(value: Double): Double {
        val v = min(1.0, max(0.0, value))
        return v * v * (3.0 - 2.0 * v)
    }
}
