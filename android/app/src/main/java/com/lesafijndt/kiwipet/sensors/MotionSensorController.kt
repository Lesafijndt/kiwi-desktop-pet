package com.lesafijndt.kiwipet.sensors

import android.content.Context
import android.hardware.Sensor
import android.hardware.SensorEvent
import android.hardware.SensorEventListener
import android.hardware.SensorManager
import kotlin.math.sqrt

class MotionSensorController(
    context: Context,
    private val onShake: () -> Unit
) : SensorEventListener {
    private val manager = context.getSystemService(Context.SENSOR_SERVICE) as? SensorManager
    private val accelerometer = manager?.getDefaultSensor(Sensor.TYPE_ACCELEROMETER)
    private var registered = false
    private var lastShakeMs = 0L

    @Volatile var tiltX: Float = 0f
        private set
    @Volatile var tiltY: Float = 0f
        private set

    fun start() {
        if (registered || manager == null || accelerometer == null) return
        manager.registerListener(this, accelerometer, SensorManager.SENSOR_DELAY_UI)
        registered = true
    }

    fun stop() {
        if (!registered || manager == null) return
        manager.unregisterListener(this)
        registered = false
        tiltX = 0f
        tiltY = 0f
    }

    override fun onSensorChanged(event: SensorEvent) {
        val ax = event.values[0]
        val ay = event.values[1]
        val az = event.values[2]
        val normX = (-ax / SensorManager.GRAVITY_EARTH).coerceIn(-1f, 1f)
        val normY = (ay / SensorManager.GRAVITY_EARTH).coerceIn(-1f, 1f)
        tiltX = tiltX * 0.85f + normX * 0.15f
        tiltY = tiltY * 0.85f + normY * 0.15f

        val mag = sqrt(ax * ax + ay * ay + az * az)
        val now = System.currentTimeMillis()
        if (mag > 14.5f && now - lastShakeMs > 1400L) {
            lastShakeMs = now
            onShake()
        }
    }

    override fun onAccuracyChanged(sensor: Sensor?, accuracy: Int) = Unit
}
