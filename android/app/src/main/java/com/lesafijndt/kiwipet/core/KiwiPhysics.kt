package com.lesafijndt.kiwipet.core

import kotlin.math.abs
import kotlin.math.exp
import kotlin.math.sqrt

data class ThrowState(
    var active: Boolean = false,
    var x: Double = 0.0,
    var y: Double = 0.0,
    var vx: Double = 0.0,
    var vy: Double = 0.0
)

data class PhysicsStepResult(
    val bounced: Boolean = false,
    val landed: Boolean = false
)

object KiwiPhysics {
    const val MAX_THROW_SPEED = 1400.0
    const val MIN_LAUNCH_SPEED = 45.0
    const val SETTLE_SPEED = 28.0
    const val FREE_ROAM_DRAG = 3.2
    const val WALL_RESTITUTION = 0.58
    const val GRAVITY = 1650.0
    const val FLOOR_RESTITUTION = 0.42
    const val AIR_DRAG = 0.35

    fun launch(x: Double, y: Double, vx: Double, vy: Double, maxY: Double, snapToBottom: Boolean): ThrowState {
        var lvx = vx
        var lvy = vy
        var speed = sqrt(lvx * lvx + lvy * lvy)
        if (speed > MAX_THROW_SPEED) {
            val scale = MAX_THROW_SPEED / speed
            lvx *= scale
            lvy *= scale
            speed = MAX_THROW_SPEED
        }
        val shouldFall = snapToBottom && y < maxY - 1.0
        val active = speed >= MIN_LAUNCH_SPEED || shouldFall
        return ThrowState(active, x, y, if (active) lvx else 0.0, if (active) lvy else 0.0)
    }

    fun step(
        state: ThrowState,
        dtRaw: Double,
        minX: Double,
        maxXRaw: Double,
        minY: Double,
        maxYRaw: Double,
        snapToBottom: Boolean
    ): PhysicsStepResult {
        if (!state.active || dtRaw <= 0.0) return PhysicsStepResult()
        val dt = dtRaw.coerceAtMost(0.05)
        val maxX = if (maxXRaw < minX) minX else maxXRaw
        val maxY = if (maxYRaw < minY) minY else maxYRaw
        var bounced = false
        var landed = false

        if (snapToBottom) {
            state.vy += GRAVITY * dt
            val air = exp(-AIR_DRAG * dt)
            state.vx *= air
            state.x += state.vx * dt
            state.y += state.vy * dt

            if (state.x < minX) {
                state.x = minX
                if (state.vx < 0.0) { state.vx = -state.vx * WALL_RESTITUTION; bounced = true }
            } else if (state.x > maxX) {
                state.x = maxX
                if (state.vx > 0.0) { state.vx = -state.vx * WALL_RESTITUTION; bounced = true }
            }
            if (state.y < minY) {
                state.y = minY
                if (state.vy < 0.0) { state.vy = -state.vy * WALL_RESTITUTION; bounced = true }
            }
            if (state.y >= maxY) {
                state.y = maxY
                if (abs(state.vy) > 130.0) {
                    state.vy = -state.vy * FLOOR_RESTITUTION
                    state.vx *= 0.72
                    bounced = true
                } else {
                    state.vy = 0.0
                    state.vx *= 0.65
                    if (abs(state.vx) < SETTLE_SPEED) {
                        state.vx = 0.0
                        state.active = false
                        landed = true
                    }
                }
            }
            return PhysicsStepResult(bounced, landed)
        }

        val drag = exp(-FREE_ROAM_DRAG * dt)
        state.vx *= drag
        state.vy *= drag
        state.x += state.vx * dt
        state.y += state.vy * dt

        if (state.x < minX) {
            state.x = minX
            if (state.vx < 0.0) { state.vx = -state.vx * WALL_RESTITUTION; bounced = true }
        } else if (state.x > maxX) {
            state.x = maxX
            if (state.vx > 0.0) { state.vx = -state.vx * WALL_RESTITUTION; bounced = true }
        }
        if (state.y < minY) {
            state.y = minY
            if (state.vy < 0.0) { state.vy = -state.vy * WALL_RESTITUTION; bounced = true }
        } else if (state.y > maxY) {
            state.y = maxY
            if (state.vy > 0.0) { state.vy = -state.vy * WALL_RESTITUTION; bounced = true }
        }

        val speed = sqrt(state.vx * state.vx + state.vy * state.vy)
        if (speed < SETTLE_SPEED) {
            state.vx = 0.0
            state.vy = 0.0
            state.active = false
            landed = true
        }
        return PhysicsStepResult(bounced, landed)
    }
}
