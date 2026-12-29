package com.lesafijndt.kiwipet

import com.lesafijndt.kiwipet.core.Activity
import com.lesafijndt.kiwipet.core.FocusState
import com.lesafijndt.kiwipet.core.SpriteAtlas
import com.lesafijndt.kiwipet.core.SpriteRow
import org.junit.Assert.assertEquals
import org.junit.Assert.assertTrue
import org.junit.Test

class SpriteAtlasTest {
    @Test
    fun lookDirectionsMapClockwiseAcrossTwoRows() {
        assertEquals(0, SpriteAtlas.angleToLookIndex(0.0, -100.0))
        assertEquals(2, SpriteAtlas.angleToLookIndex(100.0, -100.0))
        assertEquals(4, SpriteAtlas.angleToLookIndex(100.0, 0.0))
        assertEquals(6, SpriteAtlas.angleToLookIndex(100.0, 100.0))
        assertEquals(8, SpriteAtlas.angleToLookIndex(0.0, 100.0))
        assertEquals(10, SpriteAtlas.angleToLookIndex(-100.0, 100.0))
        assertEquals(12, SpriteAtlas.angleToLookIndex(-100.0, 0.0))
        assertEquals(14, SpriteAtlas.angleToLookIndex(-100.0, -100.0))
        assertEquals(8, SpriteAtlas.angleToLookIndex(0.0, 0.0))

        for (i in 0 until 16) {
            val (row, col) = SpriteAtlas.lookIndexToCell(i)
            assertEquals(if (i < 8) 9 else 10, row)
            assertEquals(i % 8, col)
        }
    }

    @Test
    fun priorityAndBoundsHoldForEveryActivity() {
        val rightWalk = SpriteAtlas.selectFrame(Activity.WALKING, 0.5, 1.0, 1, 40.0, false, false, 0.0, FocusState.NONE, false, 40.0)
        val leftWalk = SpriteAtlas.selectFrame(Activity.WALKING, 0.5, 1.0, -1, 40.0, false, false, 0.0, FocusState.NONE, false, -40.0)
        assertEquals(SpriteRow.RUNNING_RIGHT.row, rightWalk.row)
        assertEquals(SpriteRow.RUNNING_LEFT.row, leftWalk.row)

        val thrown = SpriteAtlas.selectFrame(Activity.IDLE, 0.0, 1.0, 1, 0.0, false, false, 0.0, FocusState.FOCUSING, true, 300.0)
        assertEquals(SpriteRow.JUMPING.row, thrown.row)
        assertEquals(2, thrown.col)

        val sleep = SpriteAtlas.selectFrame(Activity.SLEEPING, 1.0, 1.0, 1, 0.0, true, false, 0.0, FocusState.NONE, false, 0.0)
        assertEquals(SpriteRow.FAILED.row, sleep.row)
        assertTrue(sleep.col == 4 || sleep.col == 5)

        val focus = SpriteAtlas.selectFrame(Activity.IDLE, 0.5, 1.0, 1, 0.0, false, false, 0.0, FocusState.FOCUSING, false, 0.0)
        assertEquals(SpriteRow.RUNNING.row, focus.row)

        for (act in Activity.entries) {
            for (step in 0..12) {
                val t = step * 0.51
                val frame = SpriteAtlas.selectFrame(act, t, t, if (step % 2 == 0) 1 else -1, 35.0, step % 3 == 0, true, (t * 47.0) % 360.0, FocusState.NONE, false, 0.0)
                assertTrue(frame.row in 0 until SpriteAtlas.ROWS)
                assertTrue(frame.col in 0 until SpriteAtlas.ROW_FRAME_COUNTS[frame.row])
            }
        }
    }
}
