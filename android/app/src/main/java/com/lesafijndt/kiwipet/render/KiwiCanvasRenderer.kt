package com.lesafijndt.kiwipet.render

import android.graphics.Canvas
import android.graphics.Color
import android.graphics.LinearGradient
import android.graphics.Paint
import android.graphics.Path
import android.graphics.RadialGradient
import android.graphics.RectF
import android.graphics.Shader
import android.graphics.Typeface
import com.lesafijndt.kiwipet.core.Activity
import com.lesafijndt.kiwipet.core.AppLanguage
import com.lesafijndt.kiwipet.core.FocusState
import com.lesafijndt.kiwipet.core.ForageFood
import com.lesafijndt.kiwipet.core.KiwiStrings
import com.lesafijndt.kiwipet.core.RoutinePhase
import com.lesafijndt.kiwipet.core.SpriteAtlas
import com.lesafijndt.kiwipet.core.SpriteFrame
import com.lesafijndt.kiwipet.core.WallpaperStyle
import kotlin.math.PI
import kotlin.math.abs
import kotlin.math.cos
import kotlin.math.min
import kotlin.math.sin

class KiwiCanvasRenderer(private val sprites: SpriteSheetLoader) {
    private val bitmapPaint = Paint(Paint.ANTI_ALIAS_FLAG or Paint.FILTER_BITMAP_FLAG)
    private val fillPaint = Paint(Paint.ANTI_ALIAS_FLAG).apply { style = Paint.Style.FILL }
    private val strokePaint = Paint(Paint.ANTI_ALIAS_FLAG).apply {
        style = Paint.Style.STROKE
        strokeCap = Paint.Cap.ROUND
        strokeJoin = Paint.Join.ROUND
    }
    private val textPaint = Paint(Paint.ANTI_ALIAS_FLAG).apply {
        textAlign = Paint.Align.CENTER
        typeface = Typeface.create(Typeface.DEFAULT, Typeface.BOLD)
    }

    private val dstRect = RectF()
    private val ovalRect = RectF()
    private val path = Path()

    private val starX = FloatArray(42) { i -> ((i * 73 % 997) / 997f) }
    private val starY = FloatArray(42) { i -> ((i * 41 % 547) / 1000f) + 0.04f }
    private val starSize = FloatArray(42) { i -> 1.1f + (i % 3) * 0.75f }

    fun drawSceneBackdrop(
        canvas: Canvas,
        width: Float,
        height: Float,
        phase: RoutinePhase,
        style: WallpaperStyle,
        time: Double,
        tiltX: Float = 0f
    ) {
        if (style == WallpaperStyle.MINIMAL_AMOLED) {
            fillPaint.shader = null
            fillPaint.color = Color.rgb(6, 9, 13)
            canvas.drawRect(0f, 0f, width, height, fillPaint)
            // Soft subtle ambient glow behind Kiwi
            val glowColor = when (phase) {
                RoutinePhase.DAWN -> Color.argb(40, 240, 178, 118)
                RoutinePhase.DAY -> Color.argb(36, 152, 206, 162)
                RoutinePhase.DUSK -> Color.argb(42, 206, 128, 146)
                RoutinePhase.NIGHT -> Color.argb(36, 96, 158, 142)
            }
            fillPaint.shader = RadialGradient(
                width * 0.5f + tiltX * 18f, height * 0.56f, min(width, height) * 0.48f,
                glowColor, Color.TRANSPARENT, Shader.TileMode.CLAMP
            )
            canvas.drawRect(0f, 0f, width, height, fillPaint)
            fillPaint.shader = null
            return
        }

        // Dynamic cozy circadian scene
        val (topColor, midColor, floorColor) = when (phase) {
            RoutinePhase.DAWN -> Triple(Color.rgb(98, 76, 110), Color.rgb(228, 162, 120), Color.rgb(74, 58, 44))
            RoutinePhase.DAY -> Triple(Color.rgb(166, 214, 184), Color.rgb(232, 224, 188), Color.rgb(108, 122, 74))
            RoutinePhase.DUSK -> Triple(Color.rgb(54, 48, 92), Color.rgb(196, 114, 92), Color.rgb(58, 44, 38))
            RoutinePhase.NIGHT -> Triple(Color.rgb(7, 11, 17), Color.rgb(16, 30, 38), Color.rgb(18, 28, 24))
        }

        val horizonY = height * 0.68f
        fillPaint.shader = LinearGradient(
            0f, 0f, 0f, horizonY,
            intArrayOf(topColor, midColor),
            floatArrayOf(0f, 1f),
            Shader.TileMode.CLAMP
        )
        canvas.drawRect(0f, 0f, width, horizonY, fillPaint)
        fillPaint.shader = null

        // Stars for night / dusk
        if (phase == RoutinePhase.NIGHT || phase == RoutinePhase.DUSK) {
            val baseAlpha = if (phase == RoutinePhase.NIGHT) 210 else 115
            for (i in starX.indices) {
                val twinkle = (0.45 + 0.55 * sin(time * (1.4 + (i % 5) * 0.35) + i * 2.1)).toFloat()
                fillPaint.color = Color.argb((baseAlpha * twinkle).toInt(), 255, 248, 224)
                val sx = (starX[i] * width + tiltX * 6f).coerceIn(0f, width)
                val sy = starY[i] * horizonY
                canvas.drawCircle(sx, sy, starSize[i], fillPaint)
            }
            // Crescent moon
            val mx = width * 0.78f + tiltX * 12f
            val my = height * 0.16f
            val mr = min(width, height) * 0.055f
            fillPaint.color = if (phase == RoutinePhase.NIGHT) Color.rgb(225, 246, 222) else Color.rgb(255, 224, 178)
            canvas.drawCircle(mx, my, mr, fillPaint)
            fillPaint.color = topColor
            canvas.drawCircle(mx + mr * 0.38f, my - mr * 0.22f, mr * 0.88f, fillPaint)
        } else {
            // Warm sun disc
            val sunX = width * (if (phase == RoutinePhase.DAWN) 0.26f else 0.74f) + tiltX * 12f
            val sunY = height * (if (phase == RoutinePhase.DAWN) 0.36f else 0.18f)
            val sunR = min(width, height) * 0.085f
            fillPaint.shader = RadialGradient(
                sunX, sunY, sunR * 2.2f,
                Color.argb(110, 255, 232, 166), Color.TRANSPARENT, Shader.TileMode.CLAMP
            )
            canvas.drawCircle(sunX, sunY, sunR * 2.2f, fillPaint)
            fillPaint.shader = null
            fillPaint.color = Color.rgb(255, 238, 186)
            canvas.drawCircle(sunX, sunY, sunR * 0.72f, fillPaint)
        }

        // Rolling hills silhouette
        val hillColor = when (phase) {
            RoutinePhase.DAWN -> Color.rgb(112, 86, 66)
            RoutinePhase.DAY -> Color.rgb(122, 152, 92)
            RoutinePhase.DUSK -> Color.rgb(74, 54, 56)
            RoutinePhase.NIGHT -> Color.rgb(15, 26, 26)
        }
        fillPaint.color = hillColor
        path.reset()
        path.moveTo(0f, horizonY)
        path.quadTo(width * 0.28f + tiltX * 16f, horizonY - height * 0.08f, width * 0.56f, horizonY - height * 0.02f)
        path.quadTo(width * 0.82f + tiltX * 12f, horizonY - height * 0.10f, width, horizonY - height * 0.03f)
        path.lineTo(width, height)
        path.lineTo(0f, height)
        path.close()
        canvas.drawPath(path, fillPaint)

        // Ground lawn
        fillPaint.shader = LinearGradient(
            0f, horizonY - 12f, 0f, height,
            intArrayOf(floorColor, darken(floorColor, 0.55f)),
            floatArrayOf(0f, 1f),
            Shader.TileMode.CLAMP
        )
        canvas.drawRect(0f, horizonY, width, height, fillPaint)
        fillPaint.shader = null

        // Fireflies at night
        if (phase == RoutinePhase.NIGHT) {
            for (i in 0 until 7) {
                val fx = (width * (0.12f + i * 0.13f) + sin(time * 0.7 + i * 1.9).toFloat() * 26f + tiltX * 14f)
                val fy = (horizonY + height * 0.03f + cos(time * 0.55 + i * 2.5).toFloat() * 48f)
                val glow = (0.35 + 0.65 * abs(sin(time * 1.2 + i * 1.3))).toFloat()
                fillPaint.color = Color.argb((120 * glow).toInt(), 184, 248, 178)
                canvas.drawCircle(fx, fy, 7.5f, fillPaint)
                fillPaint.color = Color.argb((230 * glow).toInt(), 240, 255, 210)
                canvas.drawCircle(fx, fy, 2.3f, fillPaint)
            }
        }
    }

    fun drawPet(
        canvas: Canvas,
        centerX: Float,
        floorY: Float,
        spriteHeight: Float,
        frame: SpriteFrame,
        activity: Activity,
        age: Double,
        time: Double,
        inNest: Boolean,
        forageFood: ForageFood,
        focusState: FocusState,
        focusText: String?,
        lang: AppLanguage,
        hunger: Double,
        drawShadow: Boolean = true,
        drawBubbles: Boolean = true,
        ballRollOffset: Float = 0f
    ) {
        val scale = spriteHeight / SpriteAtlas.CELL_HEIGHT.toFloat()
        val spriteWidth = SpriteAtlas.CELL_WIDTH * scale
        val baselineOffset = SpriteAtlas.BASELINE_Y * scale

        // Ground shadow
        if (drawShadow && activity != Activity.HELD && !inNest) {
            val liftFactor = (-frame.offsetY).coerceAtLeast(0.0).toFloat() * 0.02f
            fillPaint.shader = null
            fillPaint.color = Color.argb((88 * (1f - liftFactor.coerceAtMost(0.45f))).toInt(), 36, 24, 16)
            val rx = spriteWidth * (0.34f + liftFactor * 0.2f)
            val ry = spriteWidth * 0.055f
            ovalRect.set(centerX - rx, floorY - ry * 0.45f, centerX + rx, floorY + ry * 0.9f)
            canvas.drawOval(ovalRect, fillPaint)
        }

        // Nest background
        if (inNest) {
            drawNestBack(canvas, centerX, floorY, spriteWidth)
        }

        // Kiwi sprite with procedural squash/stretch/tilt/offset (never mirrored!)
        val bmp = sprites.getFrame(frame.row, frame.col)
        val topY = floorY - baselineOffset + (frame.offsetY * scale).toFloat()
        val drawX = centerX + (frame.offsetX * scale).toFloat()
        val pivotY = topY + baselineOffset
        canvas.save()
        canvas.translate(drawX, pivotY)
        canvas.rotate(frame.tiltDeg.toFloat())
        canvas.scale(frame.scaleX.toFloat(), frame.scaleY.toFloat())
        dstRect.set(-spriteWidth * 0.5f, -baselineOffset, spriteWidth * 0.5f, spriteHeight - baselineOffset)
        canvas.drawBitmap(bmp, null, dstRect, bitmapPaint)
        canvas.restore()

        // Nest front rim
        if (inNest) {
            drawNestFront(canvas, centerX, floorY, spriteWidth)
        }

        // Foreground props: berries, worm, ball
        val propX = centerX + spriteWidth * 0.42f + ballRollOffset
        if (activity == Activity.BERRY || (activity == Activity.FORAGING && forageFood == ForageFood.BERRY && age > 3.2 && age < 5.3)) {
            val lift = if (activity == Activity.BERRY && age > 1.35) ((age - 1.35) * 60.0).toFloat().coerceAtMost(spriteHeight * 0.22f) else 0f
            drawBerries(canvas, propX, floorY - lift, scale * 1.15f)
        } else if (activity == Activity.WORM || (activity == Activity.FORAGING && forageFood == ForageFood.WORM && age > 3.2 && age < 5.3)) {
            val lift = if (activity == Activity.WORM && age > 1.65) ((age - 1.65) * 70.0).toFloat().coerceAtMost(spriteHeight * 0.25f) else 0f
            drawWorm(canvas, propX, floorY - lift, scale * 1.15f, age)
        } else if (activity == Activity.BALL) {
            val bounce = abs(sin(age * 4.5)).toFloat() * 14f * scale
            val roll = (sin(age * 2.2) * 18.0 * scale).toFloat()
            drawBall(canvas, propX + roll, floorY - bounce, scale * 1.15f, (roll * 4f))
        }

        // Floating hearts when petted
        if (activity == Activity.PETTED && age < 2.0) {
            val alpha = (230 * (1.0 - (age / 2.0)).coerceIn(0.0, 1.0)).toInt()
            val hy = floorY - spriteHeight * (0.82f + (age * 0.16f).toFloat())
            drawHeart(canvas, centerX + spriteWidth * 0.24f, hy, 12f * scale, alpha)
        }

        // Sparkles on focus completion
        if (focusState == FocusState.COMPLETED) {
            val s1 = (0.75 + 0.25 * sin(time * 5.0)).toFloat()
            val s2 = (0.75 + 0.25 * cos(time * 4.2)).toFloat()
            drawSparkle(canvas, centerX - spriteWidth * 0.38f, floorY - spriteHeight * 0.72f, 10f * scale * s1, Color.rgb(255, 224, 130))
            drawSparkle(canvas, centerX + spriteWidth * 0.40f, floorY - spriteHeight * 0.78f, 9f * scale * s2, Color.rgb(255, 246, 214))
        }

        if (!drawBubbles) return

        // Focus countdown pill + speech bubble stacked cleanly above Kiwi
        var bubbleAnchorY = floorY - spriteHeight * 0.96f
        if (!focusText.isNullOrEmpty() && focusState != FocusState.NONE) {
            drawPill(canvas, centerX, bubbleAnchorY - 10f * scale, focusText, 12f * scale.coerceAtLeast(0.85f),
                Color.rgb(53, 41, 32), Color.rgb(255, 246, 224), Color.rgb(166, 128, 86))
            bubbleAnchorY -= 30f * scale.coerceAtLeast(0.85f)
        }

        val speech = when {
            focusState == FocusState.COMPLETED -> KiwiStrings.speechFocusDone(lang)
            activity == Activity.SLEEPING && (age % 6.5) < 2.4 -> "z z z"
            activity == Activity.CALLING && age in 0.25..2.0 -> KiwiStrings.speechCall(lang)
            activity == Activity.WAVING && age < 1.25 -> KiwiStrings.speechWave(lang)
            activity == Activity.IDLE && hunger > 86.0 && age < 1.9 -> KiwiStrings.speechHungry(lang)
            else -> null
        }
        if (speech != null) {
            drawPill(canvas, centerX, bubbleAnchorY - 8f * scale, speech, 12.5f * scale.coerceAtLeast(0.85f),
                Color.rgb(255, 247, 225), Color.rgb(78, 49, 34), Color.rgb(214, 184, 142))
        }
    }

    private fun drawNestBack(canvas: Canvas, cx: Float, floorY: Float, w: Float) {
        fillPaint.shader = null
        fillPaint.color = Color.rgb(106, 67, 41)
        ovalRect.set(cx - w * 0.56f, floorY - w * 0.22f, cx + w * 0.56f, floorY + w * 0.12f)
        canvas.drawOval(ovalRect, fillPaint)
        fillPaint.color = Color.rgb(211, 162, 92)
        ovalRect.set(cx - w * 0.52f, floorY - w * 0.21f, cx + w * 0.52f, floorY + w * 0.05f)
        canvas.drawOval(ovalRect, fillPaint)
        fillPaint.color = Color.rgb(92, 62, 38)
        ovalRect.set(cx - w * 0.44f, floorY - w * 0.18f, cx + w * 0.44f, floorY + w * 0.02f)
        canvas.drawOval(ovalRect, fillPaint)
    }

    private fun drawNestFront(canvas: Canvas, cx: Float, floorY: Float, w: Float) {
        fillPaint.color = Color.rgb(168, 120, 68)
        path.reset()
        path.moveTo(cx - w * 0.54f, floorY - w * 0.03f)
        path.quadTo(cx, floorY + w * 0.08f, cx + w * 0.54f, floorY - w * 0.03f)
        path.quadTo(cx + w * 0.45f, floorY + w * 0.16f, cx, floorY + w * 0.16f)
        path.quadTo(cx - w * 0.45f, floorY + w * 0.16f, cx - w * 0.54f, floorY - w * 0.03f)
        path.close()
        canvas.drawPath(path, fillPaint)
        strokePaint.color = Color.rgb(234, 192, 118)
        strokePaint.strokeWidth = 2f
        canvas.drawLine(cx - w * 0.30f, floorY + w * 0.06f, cx - w * 0.16f, floorY + w * 0.05f, strokePaint)
        canvas.drawLine(cx + w * 0.10f, floorY + w * 0.07f, cx + w * 0.28f, floorY + w * 0.04f, strokePaint)
    }

    private fun drawBerries(canvas: Canvas, x: Float, y: Float, scale: Float) {
        fillPaint.color = Color.rgb(111, 134, 67)
        ovalRect.set(x - 16f * scale, y - 10f * scale, x - 2f * scale, y)
        canvas.drawOval(ovalRect, fillPaint)
        fillPaint.color = Color.rgb(220, 74, 88)
        canvas.drawCircle(x - 4f * scale, y - 6f * scale, 6.5f * scale, fillPaint)
        canvas.drawCircle(x + 6f * scale, y - 5.5f * scale, 7.2f * scale, fillPaint)
        fillPaint.color = Color.rgb(255, 224, 218)
        canvas.drawCircle(x + 4f * scale, y - 8.2f * scale, 1.8f * scale, fillPaint)
    }

    private fun drawWorm(canvas: Canvas, x: Float, y: Float, scale: Float, age: Double) {
        val wave = sin(age * 10.0).toFloat() * 4f * scale
        path.reset()
        path.moveTo(x - 14f * scale, y - 3f * scale)
        path.cubicTo(x - 6f * scale, y - 14f * scale + wave, x + 2f * scale, y + 2f * scale - wave, x + 7f * scale, y - 6f * scale)
        path.cubicTo(x + 11f * scale, y - 13f * scale - wave, x + 15f * scale, y - 10f * scale + wave, x + 16f * scale, y - 4f * scale)
        strokePaint.color = Color.rgb(128, 58, 49)
        strokePaint.strokeWidth = 7f * scale
        canvas.drawPath(path, strokePaint)
        strokePaint.color = Color.rgb(233, 136, 121)
        strokePaint.strokeWidth = 4.6f * scale
        canvas.drawPath(path, strokePaint)
    }

    private fun drawBall(canvas: Canvas, x: Float, y: Float, scale: Float, spinDeg: Float) {
        val r = 11f * scale
        fillPaint.color = Color.rgb(104, 198, 152)
        canvas.drawCircle(x, y - r, r, fillPaint)
        canvas.save()
        canvas.translate(x, y - r)
        canvas.rotate(spinDeg)
        strokePaint.color = Color.rgb(235, 249, 208)
        strokePaint.strokeWidth = 2f * scale
        canvas.drawLine(-r * 0.72f, -r * 0.25f, r * 0.72f, r * 0.25f, strokePaint)
        fillPaint.color = Color.rgb(245, 255, 232)
        canvas.drawCircle(-r * 0.30f, -r * 0.35f, r * 0.20f, fillPaint)
        canvas.restore()
    }

    private fun drawHeart(canvas: Canvas, x: Float, y: Float, size: Float, alpha: Int) {
        fillPaint.color = Color.argb(alpha, 234, 96, 102)
        path.reset()
        path.moveTo(x, y + size * 0.6f)
        path.cubicTo(x - size * 1.1f, y - size * 0.2f, x - size * 0.6f, y - size * 1.1f, x, y - size * 0.35f)
        path.cubicTo(x + size * 0.6f, y - size * 1.1f, x + size * 1.1f, y - size * 0.2f, x, y + size * 0.6f)
        path.close()
        canvas.drawPath(path, fillPaint)
    }

    private fun drawSparkle(canvas: Canvas, x: Float, y: Float, size: Float, color: Int) {
        fillPaint.color = color
        path.reset()
        path.moveTo(x, y - size)
        path.lineTo(x + size * 0.28f, y - size * 0.28f)
        path.lineTo(x + size, y)
        path.lineTo(x + size * 0.28f, y + size * 0.28f)
        path.lineTo(x, y + size)
        path.lineTo(x - size * 0.28f, y + size * 0.28f)
        path.lineTo(x - size, y)
        path.lineTo(x - size * 0.28f, y - size * 0.28f)
        path.close()
        canvas.drawPath(path, fillPaint)
    }

    private fun drawPill(
        canvas: Canvas,
        cx: Float,
        bottomY: Float,
        text: String,
        textSizePx: Float,
        bgColor: Int,
        fgColor: Int,
        borderColor: Int
    ) {
        textPaint.textSize = textSizePx
        val padH = textSizePx * 0.85f
        val padV = textSizePx * 0.42f
        val tw = textPaint.measureText(text)
        val halfW = tw * 0.5f + padH
        val h = textSizePx + padV * 2f
        val clampedCx = cx.coerceIn(halfW + 6f, (canvas.width - halfW - 6f).coerceAtLeast(halfW + 6f))
        ovalRect.set(clampedCx - halfW, bottomY - h, clampedCx + halfW, bottomY)
        fillPaint.color = bgColor
        canvas.drawRoundRect(ovalRect, h * 0.5f, h * 0.5f, fillPaint)
        strokePaint.color = borderColor
        strokePaint.strokeWidth = 2f
        canvas.drawRoundRect(ovalRect, h * 0.5f, h * 0.5f, strokePaint)
        textPaint.color = fgColor
        val metrics = textPaint.fontMetrics
        val baseline = ovalRect.centerY() - (metrics.ascent + metrics.descent) * 0.5f
        canvas.drawText(text, clampedCx, baseline, textPaint)
    }

    private fun darken(color: Int, factor: Float): Int = Color.rgb(
        (Color.red(color) * factor).toInt().coerceIn(0, 255),
        (Color.green(color) * factor).toInt().coerceIn(0, 255),
        (Color.blue(color) * factor).toInt().coerceIn(0, 255)
    )
}
