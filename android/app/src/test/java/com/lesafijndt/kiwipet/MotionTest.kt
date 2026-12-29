package com.lesafijndt.kiwipet

import com.lesafijndt.kiwipet.core.Activity
import com.lesafijndt.kiwipet.core.FocusState
import com.lesafijndt.kiwipet.core.Motion
import com.lesafijndt.kiwipet.core.Pose
import org.junit.Assert.assertEquals
import org.junit.Assert.assertTrue
import org.junit.Test
import kotlin.math.abs

class MotionTest {
    @Test
    fun gaitEyesFoodAndHeldMatchCodexRig() {
        val first = Motion.sample(Activity.WALKING, 0.15, 11.0, 0.0)
        val second = Motion.sample(Activity.WALKING, 0.46, 11.0, 0.0)
        assertTrue(first.footAY + first.footBY < -1.0)
        assertTrue(second.footAY + second.footBY < -1.0)
        assertTrue((first.footAY - first.footBY) * (second.footAY - second.footBY) < 0.0)

        assertTrue(Motion.sample(Activity.SLEEPING, 3.0, 11.0, 0.0).eyes > 0.95)
        assertTrue(Motion.sample(Activity.WAKING, 1.3, 11.0, 0.0).eyes < 0.1)
        assertTrue(Motion.sample(Activity.WORM, 1.15, 11.0, 0.0).headAngle > 0.4)
        assertTrue(Motion.sample(Activity.HELD, 0.4, 11.0, 0.0).footAY > 1.0)
    }

    @Test
    fun jumpWaveThrownGazeAndFocusOverlaysWork() {
        val jump = Motion.sample(Activity.JUMPING, 0.48, 2.0, 0.0)
        assertTrue(jump.lift > 20.0 && jump.footAY < -4.0 && jump.headAngle < -0.1)

        val wave = Motion.sample(Activity.WAVING, 0.72, 2.0, 0.0)
        assertTrue(wave.heart > 0.5 && wave.eyes > 0.5 && wave.headY < -2.0)

        val thrown = Motion.sampleThrown(0.3, 600.0)
        val clamped = Motion.sampleThrown(0.3, 5000.0)
        assertTrue(thrown.pitch > 10.0)
        assertEquals(24.0, clamped.pitch, 0.01)
        assertEquals(0.0, thrown.eyes, 0.01)

        val base = Motion.sample(Activity.IDLE, 0.0, 1.0, 0.0)
        val gazed = base.copy()
        Motion.applyGaze(gazed, -1.0, 0.5)
        assertTrue(gazed.headAngle < base.headAngle && gazed.headY < base.headY && gazed.headX > base.headX)

        val focusing = base.copy()
        Motion.applyCompanionOverlay(focusing, FocusState.FOCUSING, 1.0)
        assertTrue(focusing.pitch > base.pitch && focusing.headX > base.headX)

        val completed = base.copy()
        Motion.applyCompanionOverlay(completed, FocusState.COMPLETED, 0.3)
        assertTrue(completed.lift > base.lift && completed.eyes > 0.8)

        val a = Pose(headAngle = 0.0, lift = 0.0)
        val b = Pose(headAngle = 1.0, lift = 10.0)
        b.easeFrom(a, 0.5)
        assertTrue(abs(b.headAngle - 0.5) < 0.01 && abs(b.lift - 5.0) < 0.01)
    }
}
