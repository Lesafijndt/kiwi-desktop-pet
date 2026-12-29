package com.lesafijndt.kiwipet

import com.lesafijndt.kiwipet.core.FocusEvent
import com.lesafijndt.kiwipet.core.FocusSession
import com.lesafijndt.kiwipet.core.FocusState
import com.lesafijndt.kiwipet.core.KiwiPhysics
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertTrue
import org.junit.Test
import kotlin.math.abs

class FocusAndPhysicsTest {
    @Test
    fun focusSessionLifecycle() {
        val session = FocusSession(25)
        assertEquals(FocusState.NONE, session.state)
        session.start(1)
        assertEquals("01:00", session.formatRemaining())
        session.pause()
        assertEquals(FocusEvent.NONE, session.step(10.0))
        assertEquals("01:00", session.formatRemaining())
        session.resume()
        assertEquals(FocusEvent.NONE, session.step(59.0))
        assertEquals("00:01", session.formatRemaining())
        assertEquals(FocusEvent.COMPLETED, session.step(1.5))
        assertEquals(FocusState.COMPLETED, session.state)
        session.step(FocusSession.COMPLETED_HOLD_SECONDS + 0.1)
        assertEquals(FocusState.NONE, session.state)

        session.start(5)
        session.cancel()
        assertEquals(FocusState.ABORTED, session.state)
        session.step(FocusSession.ABORTED_HOLD_SECONDS + 0.1)
        assertEquals(FocusState.NONE, session.state)
    }

    @Test
    fun freeRoamBouncesAndSnapToBottomSettles() {
        val free = KiwiPhysics.launch(10.0, 50.0, -900.0, 0.0, 200.0, false)
        assertTrue(free.active)
        var bounced = false
        var landed = false
        repeat(200) {
            val res = KiwiPhysics.step(free, 0.016, 0.0, 300.0, 0.0, 200.0, false)
            if (res.bounced) bounced = true
            if (res.landed) { landed = true; return@repeat }
            assertTrue(free.x in 0.0..300.0)
            assertTrue(free.y in 0.0..200.0)
        }
        assertTrue(bounced)
        assertTrue(landed)
        assertFalse(free.active)

        val fall = KiwiPhysics.launch(100.0, 20.0, 120.0, 0.0, 200.0, true)
        assertTrue(fall.active)
        var steps = 0
        while (fall.active && steps < 300) {
            KiwiPhysics.step(fall, 0.016, 0.0, 300.0, 0.0, 200.0, true)
            steps++
        }
        assertFalse(fall.active)
        assertTrue(abs(fall.y - 200.0) < 0.01)
    }
}
