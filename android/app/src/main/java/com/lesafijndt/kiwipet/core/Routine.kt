package com.lesafijndt.kiwipet.core

enum class RoutinePhase {
    DAWN, DAY, DUSK, NIGHT
}

enum class ForageFood {
    NONE, WORM, BERRY
}

object Routine {
    fun atHour(hour: Int): RoutinePhase {
        val h = ((hour % 24) + 24) % 24
        return when {
            h >= 21 || h < 6 -> RoutinePhase.NIGHT
            h < 8 -> RoutinePhase.DAWN
            h < 19 -> RoutinePhase.DAY
            else -> RoutinePhase.DUSK
        }
    }

    fun isQuiet(phase: RoutinePhase): Boolean =
        phase == RoutinePhase.DAY || phase == RoutinePhase.DAWN
}
