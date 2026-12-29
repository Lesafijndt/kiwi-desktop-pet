package com.lesafijndt.kiwipet.core

import kotlin.math.max
import kotlin.math.min
import kotlin.random.Random

enum class Activity {
    IDLE, WALKING, RUNNING, LISTENING, EXPLORING, PROBING, PREENING, SCRATCHING, RUFFLING, STRETCHING,
    SETTLING, SLEEPING, WAKING, NESTING, BERRY, WORM, BALL, FOLLOWING, PETTED, HELD, LANDING, STARTLED, CALLING,
    FORAGING, APPROACHING, GREETING, JUMPING, WAVING
}

class PetBrain(
    private val random: Random = Random.Default,
    profile: PetProfile = PetProfile(),
    initialHour: Int = 12
) {
    private var untilNext: Double = 3.0
    private var consumed: Boolean = false
    private var waveAfterJump: Boolean = false
    private var awakeTime: Double = 0.0
    private var dayWakeWindow: Double = 12.0 + random.nextDouble() * 9.0
    private var companyDwell: Double = 0.0
    private var companyCooldown: Double = 0.0

    var activity: Activity = Activity.IDLE
        private set
    var age: Double = 0.0
        private set
    var hunger: Double = bound(profile.hunger)
        private set
    var energy: Double = bound(profile.energy)
        private set
    var mood: Double = bound(profile.mood)
        private set
    var trust: Double = bound(profile.trust)
        private set
    var direction: Int = 1
        private set
    var inNest: Boolean = false
        private set
    var isAutomatic: Boolean = true
        private set
    var phase: RoutinePhase = Routine.atHour(initialHour)
        private set
    var forageFood: ForageFood = ForageFood.NONE
        private set

    val companyRadius: Double get() = 95.0 + trust * 2.1
    val comfortDistance: Double get() = 119.0 - trust * 0.65

    init {
        if (Routine.isQuiet(phase)) awakeTime = dayWakeWindow - 2.75
        start(Activity.IDLE, 3.0, true)
    }

    fun applyImportedNeeds(newHunger: Double, newEnergy: Double, newMood: Double, newTrust: Double) {
        hunger = bound(newHunger)
        energy = bound(newEnergy)
        mood = bound(newMood)
        trust = bound(newTrust)
    }

    fun updateHour(hour: Int) {
        val next = Routine.atHour(hour)
        if (next == phase) return
        val wasQuiet = Routine.isQuiet(phase)
        phase = next
        if (wasQuiet && !Routine.isQuiet(next) && isAutomatic &&
            (activity == Activity.SLEEPING || activity == Activity.NESTING) && energy >= 30.0
        ) {
            start(Activity.WAKING, 1.65, true)
        }
        if (!wasQuiet && Routine.isQuiet(next)) awakeTime = dayWakeWindow - 9.0
    }

    fun step(seconds: Double, autonomous: Boolean = true) {
        if (seconds <= 0.0) return
        if (!autonomous && isAutomatic) return
        age += seconds
        val sleeping = activity == Activity.SLEEPING
        val active = activity == Activity.WALKING || activity == Activity.RUNNING ||
            activity == Activity.BALL || activity == Activity.FOLLOWING ||
            activity == Activity.APPROACHING || activity == Activity.FORAGING
        val quiet = Routine.isQuiet(phase)

        if (autonomous) companyCooldown = max(0.0, companyCooldown - seconds)
        if (!sleeping) awakeTime += seconds
        hunger = bound(hunger + seconds * if (sleeping) 0.047 else if (active) 0.165 else 0.085)
        energy = bound(energy + seconds * if (sleeping) { if (quiet) 1.0 else 1.65 } else if (active) -0.28 else -0.065)
        mood = bound(mood + seconds * if (hunger > 72.0) -0.13 else -0.035)

        if (!consumed && ((activity == Activity.BERRY && age >= 1.65) || (activity == Activity.WORM && age >= 2.04))) {
            hunger = bound(hunger - if (activity == Activity.WORM) 39.0 else 27.0)
            mood = bound(mood + 6.0)
            trust = bound(trust + 2.0)
            consumed = true
        }
        if (!consumed && activity == Activity.FORAGING && forageFood != ForageFood.NONE && age >= 5.19) {
            hunger = bound(hunger - if (forageFood == ForageFood.WORM) 39.0 else 28.0)
            mood = bound(mood + 3.0)
            consumed = true
        }

        if (sleeping) {
            val hungryWake = isAutomatic && quiet && hunger >= 71.0 && age > 10.0
            if (age < untilNext && !hungryWake) return
            val wake = if (isAutomatic) quiet || energy >= 67.0 else energy >= 87.0
            if (wake) {
                awakeTime = 0.0
                dayWakeWindow = 12.0 + random.nextDouble() * 11.0
                start(Activity.WAKING, 1.65, isAutomatic)
            }
            return
        }

        if (age < untilNext) return

        if (activity == Activity.NESTING || activity == Activity.SETTLING) {
            val duration = if (isAutomatic && quiet) 52.0 + random.nextDouble() * 40.0 else 12.0
            start(Activity.SLEEPING, duration, isAutomatic)
            return
        }

        if (activity == Activity.JUMPING && waveAfterJump) {
            waveAfterJump = false
            start(Activity.WAVING, 1.5, false)
            return
        }

        if (activity != Activity.IDLE) {
            inNest = false
            val idleDur = if (quiet) 2.0 + random.nextDouble() * 3.0 else 0.5 + random.nextDouble() * 2.3
            start(Activity.IDLE, idleDur, true)
            return
        }

        val hungryAt = if (quiet) 55.0 else 39.0
        if (hunger >= hungryAt && energy >= 15.0) {
            beginForage(true, true)
            return
        }
        if (energy < (if (quiet) 43.0 else 27.0) || (quiet && awakeTime >= dayWakeWindow)) {
            inNest = true
            start(Activity.NESTING, 2.7, true)
            return
        }

        val choice = random.nextInt(100)
        if (quiet) {
            when {
                choice < 15 -> start(Activity.WALKING, 2.3 + random.nextDouble() * 2.1, true)
                choice < 36 -> start(Activity.STRETCHING, 2.6, true)
                choice < 56 -> start(Activity.PREENING, 3.5, true)
                choice < 76 -> start(Activity.LISTENING, 2.4, true)
                else -> start(Activity.IDLE, 3.2 + random.nextDouble() * 3.0, true)
            }
            return
        }

        when {
            choice < 35 -> {
                face(if (random.nextBoolean()) 1 else -1)
                start(Activity.WALKING, 3.7 + random.nextDouble() * 5.0, true)
            }
            choice < 44 && energy > 48.0 -> start(Activity.RUNNING, 1.6 + random.nextDouble(), true)
            choice < 56 -> start(Activity.EXPLORING, 2.5, true)
            choice < 68 -> beginForage(hunger >= 14.0 && random.nextInt(5) != 0, true)
            choice < 76 -> start(Activity.PREENING, 3.5, true)
            choice < 82 -> start(Activity.SCRATCHING, 1.75, true)
            choice < 88 -> start(Activity.RUFFLING, 1.4, true)
            choice < 94 -> start(Activity.STRETCHING, 2.6, true)
            else -> start(Activity.LISTENING, 2.2, true)
        }
    }

    private fun beginForage(success: Boolean, automatic: Boolean) {
        inNest = false
        consumed = false
        forageFood = when {
            !success -> ForageFood.NONE
            random.nextInt(4) == 0 -> ForageFood.BERRY
            else -> ForageFood.WORM
        }
        start(Activity.FORAGING, if (success) 7.05 else 4.55, automatic)
    }

    fun tryApproach(distance: Double, dwellSeconds: Double): Boolean {
        val minimumTrust = if (Routine.isQuiet(phase)) 64.0 else 42.0
        val available = isAutomatic && (activity == Activity.IDLE || activity == Activity.WALKING ||
            activity == Activity.EXPLORING || activity == Activity.LISTENING)
        if (!available || trust < minimumTrust || energy < 34.0 || hunger > 60.0 ||
            companyCooldown > 0.0 || distance > companyRadius || distance <= comfortDistance
        ) {
            companyDwell = 0.0
            return false
        }
        companyDwell += dwellSeconds
        if (companyDwell < 0.65 + (100.0 - trust) * 0.044) return false
        companyDwell = 0.0
        companyCooldown = 17.0 + (100.0 - trust) * 0.75 + if (Routine.isQuiet(phase)) 20.0 else 0.0
        start(Activity.APPROACHING, 8.5, true)
        return true
    }

    fun turn() { direction = -direction }
    fun face(dir: Int) { direction = if (dir < 0) -1 else 1 }
    fun wake() { awakeTime = 0.0; start(Activity.WAKING, 1.65, false) }
    fun sleep() { inNest = false; start(Activity.SETTLING, 1.35, false) }
    fun nest() { inNest = true; start(Activity.NESTING, 2.7, false) }
    fun feed() = offer(Activity.BERRY)
    fun offer(food: Activity) {
        inNest = false
        consumed = false
        start(food, if (food == Activity.WORM) 3.95 else 3.2, false)
    }
    fun play() {
        inNest = false
        mood = bound(mood + 12.0)
        energy = bound(energy - 4.0)
        start(Activity.BALL, 6.2, false)
    }
    fun call() { inNest = false; start(Activity.CALLING, 2.45, false) }
    fun search() = beginForage(random.nextInt(5) != 0 || hunger >= 35.0, false)
    fun pet() {
        if (activity == Activity.SLEEPING && inNest) { wake(); return }
        mood = bound(mood + 8.0)
        trust = bound(trust + 1.7)
        start(Activity.PETTED, 2.15, false)
    }
    fun jump() {
        inNest = false
        mood = bound(mood + 6.0)
        energy = bound(energy - 1.0)
        start(Activity.JUMPING, 1.1, false)
    }
    fun wave() {
        inNest = false
        mood = bound(mood + 4.0)
        trust = bound(trust + 0.8)
        start(Activity.WAVING, 1.5, false)
    }
    fun jumpAndWave() {
        inNest = false
        mood = bound(mood + 8.0)
        energy = bound(energy - 1.0)
        trust = bound(trust + 0.8)
        start(Activity.JUMPING, 1.0, false)
        waveAfterJump = true
    }
    fun pickUp() { inNest = false; start(Activity.HELD, Double.POSITIVE_INFINITY, false) }
    fun land() { start(Activity.LANDING, 0.48, false) }

    private fun start(next: Activity, duration: Double, automatic: Boolean) {
        activity = next
        age = 0.0
        untilNext = duration
        isAutomatic = automatic
        waveAfterJump = false
    }

    private fun bound(value: Double): Double = min(100.0, max(0.0, value))
}
