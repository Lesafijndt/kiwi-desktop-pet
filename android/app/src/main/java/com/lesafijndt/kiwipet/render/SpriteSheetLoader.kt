package com.lesafijndt.kiwipet.render

import android.content.Context
import android.graphics.Bitmap
import android.graphics.BitmapFactory
import com.lesafijndt.kiwipet.core.SpriteAtlas

class SpriteSheetLoader private constructor(context: Context) {
    private val cells: Array<Array<Bitmap?>> = Array(SpriteAtlas.ROWS) { arrayOfNulls(SpriteAtlas.COLUMNS) }

    init {
        val options = BitmapFactory.Options().apply {
            inScaled = false
            inPreferredConfig = Bitmap.Config.ARGB_8888
        }
        val atlas = context.assets.open("spritesheet.png").use { stream ->
            BitmapFactory.decodeStream(stream, null, options)
        } ?: error("Failed to decode assets/spritesheet.png")

        for (row in 0 until SpriteAtlas.ROWS) {
            val count = SpriteAtlas.ROW_FRAME_COUNTS[row]
            for (col in 0 until count) {
                cells[row][col] = Bitmap.createBitmap(
                    atlas,
                    col * SpriteAtlas.CELL_WIDTH,
                    row * SpriteAtlas.CELL_HEIGHT,
                    SpriteAtlas.CELL_WIDTH,
                    SpriteAtlas.CELL_HEIGHT
                )
            }
        }
        atlas.recycle()
    }

    fun getFrame(row: Int, col: Int): Bitmap {
        val r = row.coerceIn(0, SpriteAtlas.ROWS - 1)
        val c = col.coerceIn(0, SpriteAtlas.ROW_FRAME_COUNTS[r] - 1)
        return cells[r][c] ?: cells[0][0]!!
    }

    companion object {
        @Volatile private var instance: SpriteSheetLoader? = null

        fun get(context: Context): SpriteSheetLoader =
            instance ?: synchronized(this) {
                instance ?: SpriteSheetLoader(context.applicationContext).also { instance = it }
            }
    }
}
