using System;
using System.IO;
using System.Windows.Media.Imaging;
using SkiaSharp;
using SkiaSharp.HarfBuzz;
using EmojiFolderIcon.Core;

namespace EmojiFolderIcon.UI
{
    public static class EmojiRenderer
    {
        private static readonly SKTypeface EmojiTypeface =
            SKTypeface.FromFamilyName("Segoe UI Emoji") ?? SKTypeface.Default;
        private static readonly SKShaper Shaper = new(EmojiTypeface);

        public static BitmapImage RenderEmojiToImage(string emoji, int size = 90)
        {
            ArgumentException.ThrowIfNullOrEmpty(emoji);
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(size);

            using var bitmap = new SKBitmap(size, size, SKColorType.Rgba8888, SKAlphaType.Premul);
            using var canvas = new SKCanvas(bitmap);
            using var paint = new SKPaint
            {
                Typeface = EmojiTypeface,
                TextSize = size * 0.75f,
                IsAntialias = true,
                Color = SKColors.Black,
                TextAlign = SKTextAlign.Center
            };

            canvas.Clear(SKColors.Transparent);
            canvas.DrawShapedText(Shaper, emoji, size / 2f, size / 2f + paint.TextSize / 3f, paint);
            canvas.Flush();
            using var pixmap = bitmap.PeekPixels();
            EmojiColorizer.ColorizeMonochrome(pixmap);

            using var image = SKImage.FromBitmap(bitmap);
            using var png = image.Encode(SKEncodedImageFormat.Png, 100);
            using var stream = new MemoryStream(png.ToArray());
            var result = new BitmapImage();
            result.BeginInit();
            result.StreamSource = stream;
            result.CacheOption = BitmapCacheOption.OnLoad;
            result.EndInit();
            result.Freeze();
            return result;
        }
    }

    public class EmojiItemWithImage
    {
        public string Emoji { get; set; } = "";
        public string Keyword { get; set; } = "";
        public string Category { get; set; } = "";
        public required BitmapImage ColorfulImage { get; set; }
    }
}
