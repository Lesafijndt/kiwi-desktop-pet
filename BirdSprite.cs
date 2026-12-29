using System;
using System.Windows;
using System.Windows.Media.Imaging;

internal sealed class BirdSprite
{
    public const int DisplayWidth = 144;
    public const int DisplayHeight = 156;
    public const double BaselineY = DisplayHeight * (double)SpriteAtlas.BaselineY / SpriteAtlas.CellHeight;

    private readonly BitmapSource[,] frames = new BitmapSource[SpriteAtlas.Rows, SpriteAtlas.Columns];

    public BitmapSource IconFrame { get { return frames[0, 0]; } }

    public BirdSprite(BitmapSource atlas)
    {
        if (atlas == null) throw new ArgumentNullException("atlas");
        if (atlas.PixelWidth != SpriteAtlas.AtlasWidth || atlas.PixelHeight != SpriteAtlas.AtlasHeight)
        {
            throw new InvalidOperationException(string.Format(
                "Expected spritesheet {0}x{1}, got {2}x{3}.",
                SpriteAtlas.AtlasWidth, SpriteAtlas.AtlasHeight, atlas.PixelWidth, atlas.PixelHeight));
        }
        for (int row = 0; row < SpriteAtlas.Rows; row++)
        {
            int count = SpriteAtlas.RowFrameCounts[row];
            for (int col = 0; col < count; col++)
            {
                var rect = new Int32Rect(
                    col * SpriteAtlas.CellWidth,
                    row * SpriteAtlas.CellHeight,
                    SpriteAtlas.CellWidth,
                    SpriteAtlas.CellHeight);
                var crop = new CroppedBitmap(atlas, rect);
                crop.Freeze();
                frames[row, col] = crop;
            }
        }
    }

    public BitmapSource GetFrame(int row, int col)
    {
        if (row < 0) row = 0;
        if (row >= SpriteAtlas.Rows) row = SpriteAtlas.Rows - 1;
        int max = SpriteAtlas.RowFrameCounts[row];
        if (col < 0) col = 0;
        if (col >= max) col = max - 1;
        return frames[row, col];
    }
}
