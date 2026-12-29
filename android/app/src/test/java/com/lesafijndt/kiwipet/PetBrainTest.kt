package com.lesafijndt.kiwipet

import com.lesafijndt.kiwipet.core.Activity
import com.lesafijndt.kiwipet.core.AppLanguage
import com.lesafijndt.kiwipet.core.KiwiStrings
import com.lesafijndt.kiwipet.core.PetBrain
import com.lesafijndt.kiwipet.core.PetProfile
import com.lesafijndt.kiwipet.core.ProfileJson
import com.lesafijndt.kiwipet.core.Routine
import com.lesafijndt.kiwipet.core.RoutinePhase
import org.junit.Assert.assertEquals
import org.junit.Assert.assertFalse
import org.junit.Assert.assertNotNull
import org.junit.Assert.assertNull
import org.junit.Assert.assertTrue
import org.junit.Test
import kotlin.random.Random

class PetBrainTest {
    @Test
    fun routineBoundariesMatchWindows() {
        assertEquals(RoutinePhase.NIGHT, Routine.atHour(0))
        assertEquals(RoutinePhase.DAWN, Routine.atHour(6))
        assertEquals(RoutinePhase.DAY, Routine.atHour(8))
        assertEquals(RoutinePhase.DUSK, Routine.atHour(19))
        assertEquals(RoutinePhase.NIGHT, Routine.atHour(21))
    }

    @Test
    fun careAndJumpWaveComboWork() {
        val brain = PetBrain(Random(7), PetProfile(hunger = 60.0), initialHour = 22)
        brain.pet()
        assertEquals(Activity.PETTED, brain.activity)
        assertTrue(brain.trust > 35.0)

        brain.jumpAndWave()
        assertEquals(Activity.JUMPING, brain.activity)
        brain.step(1.1)
        assertEquals(Activity.WAVING, brain.activity)
        brain.step(1.6)
        assertEquals(Activity.IDLE, brain.activity)
    }

    @Test
    fun foodTimingAndSleepWakeWork() {
        val brain = PetBrain(Random(12), PetProfile(hunger = 65.0), initialHour = 23)
        brain.offer(Activity.WORM)
        repeat(10) { brain.step(0.05) }
        assertTrue(brain.hunger >= 65.0)
        repeat(47) { brain.step(0.05) }
        assertTrue(brain.hunger < 40.0)

        brain.nest()
        assertEquals(Activity.NESTING, brain.activity)
        repeat(56) { brain.step(0.05) }
        assertEquals(Activity.SLEEPING, brain.activity)
        assertTrue(brain.inNest)
        brain.wake()
        assertEquals(Activity.WAKING, brain.activity)
        repeat(40) { brain.step(0.05) }
        assertEquals(Activity.IDLE, brain.activity)
        assertFalse(brain.inNest)
    }

    @Test
    fun jsonBackupRoundtripAndValidation() {
        val original = PetProfile(
            hunger = 41.25,
            energy = 68.5,
            mood = 79.0,
            trust = 84.5,
            language = "ru",
            muted = true,
            snapToBottom = true,
            focusMinutes = 45
        )
        val json = ProfileJson.toJson(original)
        val parsed = ProfileJson.fromJson(json)
        assertNotNull(parsed)
        assertEquals(41.25, parsed!!.hunger, 0.01)
        assertEquals(84.5, parsed.trust, 0.01)
        assertEquals("ru", parsed.language)
        assertTrue(parsed.muted)
        assertTrue(parsed.snapToBottom)
        assertEquals(45, parsed.focusMinutes)

        assertNull(ProfileJson.fromJson("not json"))
        assertNull(ProfileJson.fromJson("{\"hunger\": 150, \"energy\": 50, \"mood\": 50}"))
    }

    @Test
    fun localizationMatchesEnAndRu() {
        assertEquals(AppLanguage.RU, KiwiStrings.resolve(AppLanguage.AUTO, "ru-RU"))
        assertEquals(AppLanguage.EN, KiwiStrings.resolve(AppLanguage.AUTO, "en-US"))
        assertEquals(AppLanguage.EN, KiwiStrings.resolve(AppLanguage.EN, "ru-RU"))
        assertEquals("Спит", KiwiStrings.activityLabel(Activity.SLEEPING, AppLanguage.RU))
        assertEquals("Sleeping", KiwiStrings.activityLabel(Activity.SLEEPING, AppLanguage.EN))
    }
}
