package com.lesafijndt.kiwipet.render

import android.content.Context
import android.graphics.Bitmap
import android.graphics.BitmapFactory
import com.lesafijndt.kiwipet.core.Motion
import com.lesafijndt.kiwipet.core.Pose
import kotlin.math.abs
import kotlin.math.cos
import kotlin.math.min
import kotlin.math.sin

class BirdRigData private constructor(context: Context) {
    val open = IntArray(PIXELS_WIDE * PIXELS_HIGH)
    val closed = IntArray(PIXELS_WIDE * PIXELS_HIGH)
    val head = FloatArray(PIXELS_WIDE * PIXELS_HIGH)
    val footA = FloatArray(PIXELS_WIDE * PIXELS_HIGH)
    val footB = FloatArray(PIXELS_WIDE * PIXELS_HIGH)
    val claws = FloatArray(PIXELS_WIDE * PIXELS_HIGH)
    val featherWave = FloatArray(PIXELS_WIDE * PIXELS_HIGH)

    init {
        val opts = BitmapFactory.Options().apply {
            inScaled = false
            inPremultiplied = false
            inPreferredConfig = Bitmap.Config.ARGB_8888
        }
        val raw = context.assets.open("Kiwi.png").use { stream ->
            BitmapFactory.decodeStream(stream, null, opts)
        } ?: error("Failed to decode assets/Kiwi.png")

        val bodyW = (BODY_WIDTH * DENSITY).toInt() // 252
        val bodyH = (BODY_HEIGHT * DENSITY).toInt() // 210
        val srcW = raw.width
        val srcH = raw.height
        val srcPx = IntArray(srcW * srcH)
        raw.getPixels(srcPx, 0, srcW, 0, 0, srcW, srcH)
        raw.recycle()

        // Premultiply source before bilinear scaling so fluffy edges never bleed dark/colored halos.
        for (i in srcPx.indices) {
            val c = srcPx[i]
            val a = (c ushr 24) and 0xFF
            if (a == 0) {
                srcPx[i] = 0
            } else if (a < 255) {
                val r = (((c ushr 16) and 0xFF) * a + 127) / 255
                val g = (((c ushr 8) and 0xFF) * a + 127) / 255
                val b = ((c and 0xFF) * a + 127) / 255
                srcPx[i] = (a shl 24) or (r shl 16) or (g shl 8) or b
            }
        }

        // Bilinear downsample to 252x210 into padded 321x258 premultiplied buffer
        val scaleX = srcW.toDouble() / bodyW
        val scaleY = srcH.toDouble() / bodyH
        for (y in 0 until bodyH) {
            val sy = ((y + 0.5) * scaleY - 0.5).coerceIn(0.0, (srcH - 1).toDouble())
            val y0 = sy.toInt().coerceAtMost(srcH - 2).coerceAtLeast(0)
            val fy = ((sy - y0) * 256.0).toInt().coerceIn(0, 256)
            for (x in 0 until bodyW) {
                val sx = ((x + 0.5) * scaleX - 0.5).coerceIn(0.0, (srcW - 1).toDouble())
                val x0 = sx.toInt().coerceAtMost(srcW - 2).coerceAtLeast(0)
                val fx = ((sx - x0) * 256.0).toInt().coerceIn(0, 256)
                val idx = y0 * srcW + x0
                val a = srcPx[idx]
                val b = srcPx[idx + 1]
                val c = srcPx[idx + srcW]
                val d = srcPx[idx + srcW + 1]
                val out = if ((a or b or c or d) == 0) 0 else mix(mix(a, b, fx), mix(c, d, fx), fy)
                open[(y + PIXEL_PAD_Y) * PIXELS_WIDE + (x + PIXEL_PAD_X)] = out
            }
        }

        open.copyInto(closed)

        for (y in 0 until PIXELS_HIGH) {
            for (x in 0 until PIXELS_WIDE) {
                val i = y * PIXELS_WIDE + x
                val lx = x / DENSITY
                val ly = y / DENSITY
                val nx = (lx - PAD_X) / BODY_WIDTH
                val ny = (ly - PAD_Y) / BODY_HEIGHT

                val front = Motion.smooth((nx - 0.36) / 0.40)
                val lower = 1.0 - Motion.smooth((ny - (0.53 + 0.40 * nx)) / 0.15)
                head[i] = (front * lower).toFloat()

                val legs = Motion.smooth((ny - 0.74) / 0.17)
                val near = Motion.smooth((nx - 0.295) / 0.085)
                footA[i] = (legs * (1.0 - near)).toFloat()
                footB[i] = (legs * near).toFloat()
                claws[i] = Motion.smooth((ny - 0.88) / 0.105).toFloat()
                featherWave[i] = ((1.0 - front) * (1.0 - legs) * sin((nx * 1.2 + ny) * 14.0)).toFloat()

                val ex = (lx - EYE_X) / 5.5
                val ey = (ly - EYE_Y) / 5.25
                val blend = 1.0 - Motion.smooth((ex * ex + ey * ey - 0.54) / 0.69)
                if (blend <= 0.0 || y + 14 >= PIXELS_HIGH || x - 2 < 0) continue
                val feather = open[(y + 14) * PIXELS_WIDE + x - 2]
                val shut = mix(open[i], feather, (blend * 256.0).toInt())
                val line = abs(ly - (EYE_Y + 0.5 - 0.92 * ex * ex))
                val ink = (1.0 - Motion.smooth((line - 0.18) / 1.05)) * (1.0 - Motion.smooth((abs(ex) - 0.60) / 0.32))
                closed[i] = mix(shut, 0xFF432512.toInt(), (ink * 220.0).toInt())
            }
        }
    }

    companion object {
        const val BODY_WIDTH = 168
        const val BODY_HEIGHT = 140
        const val PAD_X = 23
        const val PAD_Y = 16
        const val WIDTH = BODY_WIDTH + 2 * PAD_X // 214
        const val HEIGHT = BODY_HEIGHT + 2 * PAD_Y // 172
        const val DENSITY = 1.5
        const val PIXELS_WIDE = WIDTH * 3 / 2 // 321
        const val PIXELS_HIGH = HEIGHT * 3 / 2 // 258
        const val PIXEL_PAD_X = PAD_X * 3 / 2
        const val PIXEL_PAD_Y = PAD_Y * 3 / 2
        const val PIVOT_X = 121.0
        const val PIVOT_Y = 75.0
        const val EYE_X = 131.2
        const val EYE_Y = 51.8

        @Volatile private var instance: BirdRigData? = null

        fun get(context: Context): BirdRigData =
            instance ?: synchronized(this) {
                instance ?: BirdRigData(context.applicationContext).also { instance = it }
            }

        internal fun mix(a: Int, b: Int, weight: Int): Int {
            if (a == b || weight == 0) return a
            val w = weight.toLong() and 0x1FFL
            val inv = 256L - w
            val mask = 0x00FF00FFL
            val ua = a.toLong() and 0xFFFFFFFFL
            val ub = b.toLong() and 0xFFFFFFFFL
            val low = ((ua and mask) * inv + (ub and mask) * w) ushr 8
            val high = (((ua ushr 8) and mask) * inv + ((ub ushr 8) and mask) * w) ushr 8
            return ((low and mask) or ((high and mask) shl 8)).toInt()
        }
    }
}

class RealisticBirdRenderer(context: Context) {
    private val rig = BirdRigData.get(context)
    private val frame = IntArray(BirdRigData.PIXELS_WIDE * BirdRigData.PIXELS_HIGH)
    val bitmap: Bitmap = Bitmap.createBitmap(BirdRigData.PIXELS_WIDE, BirdRigData.PIXELS_HIGH, Bitmap.Config.ARGB_8888)

    private var hasRendered = false
    private var lastHeadAngle = 0.0
    private var lastHeadX = 0.0
    private var lastHeadY = 0.0
    private var lastEyes = 0.0
    private var lastJaw = 0.0
    private var lastPlumage = 0.0
    private var lastFootAX = 0.0
    private var lastFootAY = 0.0
    private var lastFootBX = 0.0
    private var lastFootBY = 0.0
    private var lastToeA = 0.0
    private var lastToeB = 0.0

    fun render(p: Pose): Bitmap {
        if (hasRendered && sameWarp(p)) return bitmap
        saveWarp(p)
        hasRendered = true

        val d = BirdRigData.DENSITY
        val wPx = BirdRigData.PIXELS_WIDE
        val hPx = BirdRigData.PIXELS_HIGH
        val cosA = cos(-p.headAngle) - 1.0
        val sinA = sin(-p.headAngle)
        val eye = (256.0 * p.eyes.coerceIn(0.0, 1.0)).toInt()
        val hx = p.headX * d
        val hy = p.headY * d
        val ax = p.footAX * d
        val bx = p.footBX * d
        val ay = p.footAY * d
        val by = p.footBY * d
        val ta = p.toeA * d
        val tb = p.toeB * d
        val feather = p.plumage * 1.9 * d
        val billGuardY = (BirdRigData.PAD_Y + BirdRigData.BODY_HEIGHT * 0.77) * d
        val billGuardX = (BirdRigData.PAD_X + BirdRigData.BODY_WIDTH * 0.66) * d
        val eyeX = BirdRigData.EYE_X * d
        val eyeY = BirdRigData.EYE_Y * d
        val jawOn = p.jaw > 0.01

        val open = rig.open
        val closed = rig.closed
        val head = rig.head
        val footA = rig.footA
        val footB = rig.footB
        val claws = rig.claws
        val fWave = rig.featherWave

        var i = 0
        for (y in 0 until hPx) {
            for (x in 0 until wPx) {
                val w = head[i].toDouble()
                val dx = x - BirdRigData.PIVOT_X * d - w * hx
                val dy = y - BirdRigData.PIVOT_Y * d - w * hy
                val a = footA[i].toDouble()
                val b = footB[i].toDouble()
                val toe = claws[i].toDouble()
                val feetX = a * ax + b * bx
                val feetY = a * (ay + toe * ta) + b * (by + toe * tb)
                var fromX = x + w * (cosA * dx - sinA * dy - hx) - feetX
                var fromY = y + w * (sinA * dx + cosA * dy - hy) - feetY + fWave[i] * feather

                if (w > 0.001 && fromY > billGuardY && fromX < billGuardX) {
                    fromX = x - feetX
                    fromY = y - feetY
                }
                if (jawOn && fromX > 152.0 * d && fromY > 59.0 * d) {
                    val bill = fromX / d - 152.0
                    val line = (62.0 + 0.47 * bill + 0.011 * bill * bill) * d
                    if (fromY >= line) {
                        fromY -= p.jaw * 3.3 * Motion.smooth(bill / 30.0) * d
                        if (fromY < line) {
                            frame[i++] = 0
                            continue
                        }
                    }
                }
                if (fromX < 0.0 || fromX >= wPx - 1 || fromY < 0.0 || fromY >= hPx - 1) {
                    frame[i++] = 0
                    continue
                }
                val sx = fromX.toInt()
                val sy = fromY.toInt()
                val fx = ((fromX - sx) * 256.0).toInt()
                val fy = ((fromY - sy) * 256.0).toInt()
                val index = sy * wPx + sx
                var value = sample(open, wPx, index, fx, fy)
                if (eye > 0 && abs(fromX - eyeX) < 6.6 * d && abs(fromY - eyeY) < 6.5 * d) {
                    value = BirdRigData.mix(value, sample(closed, wPx, index, fx, fy), eye)
                }

                // Un-premultiply before Bitmap.setPixels so Android premultiplies cleanly with zero edge halos.
                val alpha = (value ushr 24) and 0xFF
                frame[i++] = if (alpha == 0) {
                    0
                } else if (alpha == 255) {
                    value
                } else {
                    val half = alpha shr 1
                    val r = min(255, (((value ushr 16) and 0xFF) * 255 + half) / alpha)
                    val g = min(255, (((value ushr 8) and 0xFF) * 255 + half) / alpha)
                    val bl = min(255, ((value and 0xFF) * 255 + half) / alpha)
                    (alpha shl 24) or (r shl 16) or (g shl 8) or bl
                }
            }
        }
        bitmap.setPixels(frame, 0, wPx, 0, 0, wPx, hPx)
        return bitmap
    }

    private fun sample(pixels: IntArray, stride: Int, i: Int, fx: Int, fy: Int): Int {
        val a = pixels[i]
        val b = pixels[i + 1]
        val c = pixels[i + stride]
        val d = pixels[i + stride + 1]
        if ((a or b or c or d) == 0) return 0
        return BirdRigData.mix(BirdRigData.mix(a, b, fx), BirdRigData.mix(c, d, fx), fy)
    }

    private fun sameWarp(p: Pose): Boolean =
        abs(p.headAngle - lastHeadAngle) < 1e-4 &&
            abs(p.headX - lastHeadX) < 1e-4 &&
            abs(p.headY - lastHeadY) < 1e-4 &&
            abs(p.eyes - lastEyes) < 1e-4 &&
            abs(p.jaw - lastJaw) < 1e-4 &&
            abs(p.plumage - lastPlumage) < 1e-4 &&
            abs(p.footAX - lastFootAX) < 1e-4 &&
            abs(p.footAY - lastFootAY) < 1e-4 &&
            abs(p.footBX - lastFootBX) < 1e-4 &&
            abs(p.footBY - lastFootBY) < 1e-4 &&
            abs(p.toeA - lastToeA) < 1e-4 &&
            abs(p.toeB - lastToeB) < 1e-4

    private fun saveWarp(p: Pose) {
        lastHeadAngle = p.headAngle
        lastHeadX = p.headX
        lastHeadY = p.headY
        lastEyes = p.eyes
        lastJaw = p.jaw
        lastPlumage = p.plumage
        lastFootAX = p.footAX
        lastFootAY = p.footAY
        lastFootBX = p.footBX
        lastFootBY = p.footBY
        lastToeA = p.toeA
        lastToeB = p.toeB
    }
}
