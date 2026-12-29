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
import com.lesafijndt.kiwipet.core.Pose
import com.lesafijndt.kiwipet.core.RoutinePhase
import com.lesafijndt.kiwipet.core.WallpaperStyle
import kotlin.math.PI
import kotlin.math.abs
import kotlin.math.cos
import kotlin.math.min
import kotlin.math.sin

class KiwiCanvasRenderer(private val bird: RealisticBirdRenderer) {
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
            val glowColor = when (phase) {
                RoutinePhase.DAWN -> Color.argb(42, 240, 178, 118)
                RoutinePhase.DAY -> Color.argb(38, 152, 206, 162)
                RoutinePhase.DUSK -> Color.argb(42, 206, 128, 146)
                RoutinePhase.NIGHT -> Color.argb(38, 96, 158, 142)
            }
            fillPaint.shader = RadialGradient(
                width * 0.5f + tiltX * 18f, height * 0.56f, min(width, height) * 0.48f,
                glowColor, Color.TRANSPARENT, Shader.TileMode.CLAMP
            )
            canvas.drawRect(0f, 0f, width, height, fillPaint)
            fillPaint.shader = null
            return
        }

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

        if (phase == RoutinePhase.NIGHT || phase == RoutinePhase.DUSK) {
            val baseAlpha = if (phase == RoutinePhase.NIGHT) 210 else 115
            for (i in starX.indices) {
                val twinkle = (0.45 + 0.55 * sin(time * (1.4 + (i % 5) * 0.35) + i * 2.1)).toFloat()
                fillPaint.color = Color.argb((baseAlpha * twinkle).toInt(), 255, 248, 224)
                val sx = (starX[i] * width + tiltX * 6f).coerceIn(0f, width)
                val sy = starY[i] * horizonY
                canvas.drawCircle(sx, sy, starSize[i], fillPaint)
            }
            val mx = width * 0.78f + tiltX * 12f
            val my = height * 0.16f
            val mr = min(width, height) * 0.055f
            fillPaint.color = if (phase == RoutinePhase.NIGHT) Color.rgb(225, 246, 222) else Color.rgb(255, 224, 178)
            canvas.drawCircle(mx, my, mr, fillPaint)
            fillPaint.color = topColor
            canvas.drawCircle(mx + mr * 0.38f, my - mr * 0.22f, mr * 0.88f, fillPaint)
        } else {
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

        fillPaint.shader = LinearGradient(
            0f, horizonY - 12f, 0f, height,
            intArrayOf(floorColor, darken(floorColor, 0.55f)),
            floatArrayOf(0f, 1f),
            Shader.TileMode.CLAMP
        )
        canvas.drawRect(0f, horizonY, width, height, fillPaint)
        fillPaint.shader = null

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
        logicalScale: Float,
        pose: Pose,
        activity: Activity,
        facing: Int,
        turnSquash: Double,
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
        val dir = if (facing < 0) -1 else 1
        val s = logicalScale // logical units matching Codex's 260x194 scene (1 logical unit = s px)
        val spriteW = BirdRigData.WIDTH * s
        val spriteH = BirdRigData.HEIGHT * s
        val feetAnchorY = spriteH * 0.885f // matches WPF RenderTransformOrigin(.5, .885)

        // 1. Ground shadow (Codex Props.cs alignment: Center - facing * 25 + shift * facing)
        if (drawShadow && activity != Activity.HELD && !inNest) {
            val liftFade = 1.0 - min(0.48, pose.lift * 0.045)
            val sx = centerX + (-dir * 25.0 + pose.shift * dir).toFloat() * s
            val rx = (40.0 + pose.lift).toFloat() * s
            val ry = (4.1 + pose.lift * 0.13).toFloat() * s
            fillPaint.shader = null
            fillPaint.color = Color.argb((86 * liftFade).toInt(), 34, 27, 21)
            ovalRect.set(sx - rx, floorY + s - ry, sx + rx, floorY + s + ry)
            canvas.drawOval(ovalRect, fillPaint)
        }

        // 2. Nest back (Codex Props.cs alignment: Center + facing * 17, Floor - 3)
        if (inNest && pose.nestAlpha > 0.001) {
            drawNest(canvas, centerX + dir * 17f * s, floorY - 3f * s, s, pose.nestAlpha.toFloat(), foreground = false)
        }

        // 3. Realistic fluffy Kiwi rendered via per-pixel skeletal warp!
        val bmp = bird.render(pose)
        val shiftX = if (inNest || activity == Activity.STARTLED) (dir * pose.shift * s).toFloat() else 0f
        val shiftY = (-pose.lift + if (inNest) 5.0 * pose.nestSink else 0.0).toFloat() * s
        canvas.save()
        canvas.translate(centerX + shiftX, floorY + shiftY)
        canvas.rotate((dir * pose.pitch).toFloat())
        canvas.scale((dir * turnSquash * pose.bodyX).toFloat(), pose.bodyY.toFloat())
        dstRect.set(-spriteW * 0.5f, -feetAnchorY, spriteW * 0.5f, spriteH - feetAnchorY)
        canvas.drawBitmap(bmp, null, dstRect, bitmapPaint)
        canvas.restore()

        // 4. Nest front rim
        if (inNest && pose.nestAlpha > 0.001) {
            drawNest(canvas, centerX + dir * 17f * s, floorY - 3f * s, s, pose.nestAlpha.toFloat(), foreground = true)
        }

        // 5. Leaf litter (Foraging)
        if (pose.litter > 0.001) {
            val lx = centerX + dir * 63f * s
            val ly = floorY - 1f * s
            val alpha = (pose.litter * 255).toInt().coerceIn(0, 255)
            drawLeaf(canvas, lx + (-8 - dir * pose.litterShift).toFloat() * s, ly, (188 + pose.litterShift * 2).toFloat(), s, Color.argb(alpha, 142, 92, 44))
            drawLeaf(canvas, lx + (-1 + dir * pose.litterShift).toFloat() * s, ly - s, (-13 - pose.litterShift * 2).toFloat(), s, Color.argb(alpha, 191, 139, 66))
            drawLeaf(canvas, lx + (8 + dir * pose.litterShift * 1.4).toFloat() * s, ly + s, (10 + pose.litterShift * 4).toFloat(), s, Color.argb(alpha, 90, 55, 34))
        }

        // 6. Food & Ball props (Codex Props.cs alignment: Center + facing * 65)
        if (pose.foodAlpha > 0.001 && (activity != Activity.FORAGING || forageFood != ForageFood.NONE)) {
            val alpha = (pose.foodAlpha * 255).toInt().coerceIn(0, 255)
            val fx = centerX + dir * (if (activity == Activity.BALL) (65.0 + pose.ballX).toFloat() * s else 65f * s) +
                (if (activity == Activity.BALL) ballRollOffset else 0f)
            val fy = floorY - (if (activity == Activity.BALL) pose.ballLift else pose.foodLift).toFloat() * s
            when {
                activity == Activity.BALL -> drawBall(canvas, fx, fy, s, (pose.ballX * dir * 8.0).toFloat(), alpha)
                activity == Activity.BERRY || (forageFood == ForageFood.BERRY && activity == Activity.FORAGING) ->
                    drawBerries(canvas, fx, fy, s, pose.foodLift, alpha)
                activity == Activity.WORM || (forageFood == ForageFood.WORM && activity == Activity.FORAGING) ->
                    drawWorm(canvas, fx, fy, s, age, alpha)
            }
        }

        // 7. Floating Heart (Petted & Waving)
        if (pose.heart > 0.001) {
            val alpha = (pose.heart * 0.85 * 255).toInt().coerceIn(0, 255)
            val hx = centerX + 22f * dir * s
            val hy = floorY - (146f - min(17f, (age * 12.0).toFloat())) * s
            drawHeart(canvas, hx, hy, 10f * s, alpha)
        }

        // 8. Golden sparkles on Focus Complete
        if (focusState == FocusState.COMPLETED) {
            val s1 = (0.82 + 0.2 * sin(time * 5.0)).toFloat()
            val s2 = (0.72 + 0.2 * cos(time * 4.5)).toFloat()
            drawSparkle(canvas, centerX - 48f * s, floorY - (125f + 7f * abs(sin(time * 3.1)).toFloat()) * s, 7f * s * s1, Color.rgb(255, 224, 130))
            drawSparkle(canvas, centerX + 50f * s, floorY - (131f + 9f * abs(cos(time * 2.7)).toFloat()) * s, 7f * s * s2, Color.rgb(255, 246, 214))
        }

        if (!drawBubbles) return

        // 9. Focus countdown pill + speech bubble stacked cleanly above Kiwi
        var bubbleAnchorY = floorY - 148f * s
        if (!focusText.isNullOrEmpty() && focusState != FocusState.NONE) {
            drawPill(
                canvas, centerX, bubbleAnchorY - 4f * s, focusText, 11.5f * s.coerceAtLeast(10f),
                Color.rgb(53, 41, 32), Color.rgb(255, 246, 224), Color.rgb(166, 128, 86)
            )
            bubbleAnchorY -= 26f * s.coerceAtLeast(24f)
        }

        val speech = when {
            focusState == FocusState.COMPLETED -> KiwiStrings.speechFocusDone(lang)
            activity == Activity.SLEEPING && (age % 6.5) < 2.3 -> "z z z"
            activity == Activity.CALLING && age in 0.33..2.0 -> KiwiStrings.speechCall(lang)
            activity == Activity.WAVING && age < 1.2 -> KiwiStrings.speechWave(lang)
            activity == Activity.IDLE && hunger > 86.0 && age < 1.9 -> KiwiStrings.speechHungry(lang)
            else -> null
        }
        if (speech != null) {
            drawPill(
                canvas, centerX, bubbleAnchorY - 4f * s, speech, 12f * s.coerceAtLeast(10.5f),
                Color.rgb(255, 247, 225), Color.rgb(78, 49, 34), Color.rgb(214, 184, 142)
            )
        }
    }

    private fun drawNest(canvas: Canvas, cx: Float, fy: Float, s: Float, alphaFloat: Float, foreground: Boolean) {
        val alpha = (alphaFloat * 255).toInt().coerceIn(0, 255)
        fillPaint.shader = null
        if (foreground) {
            fillPaint.color = Color.argb(alpha, 166, 122, 68)
            path.reset()
            path.moveTo(cx - 76f * s, fy - 6f * s)
            path.cubicTo(cx - 45f * s, fy + 1f * s, cx - 29f * s, fy, cx, fy + 2f * s)
            path.cubicTo(cx + 32f * s, fy + 2f * s, cx + 60f * s, fy - 2f * s, cx + 76f * s, fy - 7f * s)
            path.cubicTo(cx + 62f * s, fy + 14f * s, cx + 25f * s, fy + 15f * s, cx - 1f * s, fy + 14f * s)
            path.cubicTo(cx - 32f * s, fy + 15f * s, cx - 60f * s, fy + 13f * s, cx - 76f * s, fy - 6f * s)
            path.close()
            canvas.drawPath(path, fillPaint)
            for (i in 0 until 28) {
                val x = cx + (-71 + (i * 47 % 141)) * s
                val y = fy + (2 + (i * 17 % 10)) * s
                strokePaint.color = if (i % 3 == 0) Color.argb(alpha, 239, 187, 105) else Color.argb(alpha, 119, 77, 47)
                strokePaint.strokeWidth = (if (i % 3 == 0) 0.9f else 1.3f) * s
                canvas.drawLine(x, y, x + (4 + i % 9) * s, y + (-2 + i % 4) * s, strokePaint)
            }
            drawLeaf(canvas, cx - 58f * s, fy + 1f * s, 168f, s, Color.argb(alpha, 98, 113, 54))
            drawLeaf(canvas, cx + 41f * s, fy + 7f * s, -15f, s, Color.argb(alpha, 152, 158, 67))
            drawLeaf(canvas, cx + 57f * s, fy + 3f * s, -40f, s, Color.argb(alpha, 98, 113, 54))
        } else {
            fillPaint.color = Color.argb(alpha, 90, 55, 34)
            ovalRect.set(cx - 80f * s, fy - 32f * s, cx + 80f * s, fy + 14f * s)
            canvas.drawOval(ovalRect, fillPaint)
            fillPaint.color = Color.argb(alpha, 191, 139, 66)
            ovalRect.set(cx - 76f * s, fy - 31f * s, cx + 76f * s, fy + 5f * s)
            canvas.drawOval(ovalRect, fillPaint)
            fillPaint.color = Color.argb(alpha, 92, 68, 44)
            ovalRect.set(cx - 64f * s, fy - 26f * s, cx + 68f * s, fy)
            canvas.drawOval(ovalRect, fillPaint)
            for (i in 0 until 15) {
                val x = cx + (-72 + (i * 47 % 146)) * s
                val col = if (i % 3 == 0) Color.argb(alpha, 152, 158, 67) else Color.argb(alpha, 98, 113, 54)
                drawLeaf(canvas, x, fy + (-15 - i % 9) * s, (i * 61 % 360).toFloat(), s, col)
            }
        }
    }

    private fun drawLeaf(canvas: Canvas, x: Float, y: Float, angle: Float, s: Float, color: Int) {
        fillPaint.color = color
        canvas.save()
        canvas.translate(x, y)
        canvas.rotate(angle)
        path.reset()
        path.moveTo(0f, 0f)
        path.cubicTo(2f * s, -7f * s, 11f * s, -8f * s, 15f * s, -3f * s)
        path.cubicTo(10f * s, 3f * s, 5f * s, 4f * s, 0f, 0f)
        path.close()
        canvas.drawPath(path, fillPaint)
        canvas.restore()
    }

    private fun drawBall(canvas: Canvas, x: Float, y: Float, s: Float, spinDeg: Float, alpha: Int) {
        val r = 8f * s
        fillPaint.shader = null
        fillPaint.color = Color.argb(alpha, 110, 178, 128)
        canvas.drawCircle(x, y - r, r, fillPaint)
        canvas.save()
        canvas.translate(x, y - r)
        canvas.rotate(spinDeg)
        strokePaint.color = Color.argb(alpha, 222, 239, 172)
        strokePaint.strokeWidth = 1.2f * s
        canvas.drawLine(-6.2f * s, -2.4f * s, 6.5f * s, 1.9f * s, strokePaint)
        fillPaint.color = Color.argb(alpha, 251, 225, 185)
        canvas.drawCircle(-2.6f * s, -3.4f * s, 1.5f * s, fillPaint)
        canvas.restore()
    }

    private fun drawBerries(canvas: Canvas, x: Float, y: Float, s: Float, foodLift: Double, alpha: Int) {
        if (foodLift < 2.0) {
            drawLeaf(canvas, x - 3f * s, y - 3f * s, -26f, s, Color.argb(alpha, 98, 113, 54))
            fillPaint.color = Color.argb(alpha, 198, 66, 80)
            canvas.drawCircle(x - 4f * s, y - 3.7f * s, 3.8f * s, fillPaint)
        }
        fillPaint.color = Color.argb(alpha, 218, 76, 88)
        canvas.drawCircle(x + 2.2f * s, y - 4.6f * s, 4.4f * s, fillPaint)
        fillPaint.color = Color.argb(alpha, 251, 225, 185)
        canvas.drawCircle(x + 0.8f * s, y - 6.1f * s, 1.0f * s, fillPaint)
    }

    private fun drawWorm(canvas: Canvas, x: Float, y: Float, s: Float, age: Double, alpha: Int) {
        val wave = (3.0 * sin(age * 10.0)).toFloat() * s
        path.reset()
        path.moveTo(x - 9f * s, y - 2.4f * s)
        path.cubicTo(x - 4f * s, y - 10f * s + wave, x + 1f * s, y + 2f * s - wave, x + 4f * s, y - 4f * s)
        path.cubicTo(x + 7f * s, y - 10f * s - wave, x + 9f * s, y - 9f * s + wave, x + 10f * s, y - 4f * s + wave)
        strokePaint.color = Color.argb(alpha, 104, 51, 42)
        strokePaint.strokeWidth = 5f * s
        canvas.drawPath(path, strokePaint)
        strokePaint.color = Color.argb(alpha, 208, 116, 99)
        strokePaint.strokeWidth = 3.55f * s
        canvas.drawPath(path, strokePaint)
        fillPaint.color = Color.argb(alpha, 232, 182, 109)
        canvas.drawCircle(x - 5f * s, y - 5f * s + sin(age * 10.0).toFloat() * s, 1.1f * s, fillPaint)
    }

    private fun drawHeart(canvas: Canvas, x: Float, y: Float, size: Float, alpha: Int) {
        fillPaint.color = Color.argb(alpha, 195, 73, 75)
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
