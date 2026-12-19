using System;
using System.IO;
using System.Linq;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using EmojiFolderIcon.Core;
using EmojiFolderIcon.UI;

class Program
{
    [STAThread]
    static void Main()
    {
        foreach (var emoji in new[] { "😀", "👀", "👁️", "🐻‍❄️", "❤️‍🔥", "1️⃣" })
        {
            var pixels = RenderPixels(emoji);
            bool colorful = false;
            for (int y = 0; y < 90; y++)
            for (int x = 0; x < 90; x++)
            {
                int i = (y * 90 + x) * 4;
                if ((x == 0 || y == 0 || x == 89 || y == 89) && pixels[i + 3] != 0)
                    throw new Exception($"{emoji} touches the edge of its preview");
                if (pixels[i + 3] > 0 && (pixels[i] != pixels[i + 1] || pixels[i + 1] != pixels[i + 2]))
                    colorful = true;
            }
            if (!colorful)
                throw new Exception($"{emoji} is blank or monochrome");
        }

        if (RenderPixels("🐻").SequenceEqual(RenderPixels("🐻‍❄️")) ||
            RenderPixels("❤️").SequenceEqual(RenderPixels("❤️‍🔥")))
            throw new Exception("A combined emoji rendered identically to its base emoji");

        var converter = new EmojiConverter();
        foreach (var emoji in new[] { "🚀", "🐻‍❄️", "❤️‍🔥" })
        {
            string path = Path.Combine(Path.GetTempPath(), $"EmojiFolderIcon-preview-{Guid.NewGuid():N}.png");
            try
            {
                var preview = converter.RenderBitmapSource(emoji, 128);
                converter.RenderPng(emoji, path, 128);
                var png = new BitmapImage();
                png.BeginInit();
                png.CacheOption = BitmapCacheOption.OnLoad;
                png.UriSource = new Uri(path);
                png.EndInit();
                var decoded = new FormatConvertedBitmap(png, PixelFormats.Pbgra32, null, 0);
                byte[] previewPixels = new byte[128 * 128 * 4];
                byte[] pngPixels = new byte[previewPixels.Length];
                preview.CopyPixels(previewPixels, 128 * 4, 0);
                decoded.CopyPixels(pngPixels, 128 * 4, 0);
                if (!previewPixels.Where((value, i) => Math.Abs(value - pngPixels[i]) > 2).Any())
                    continue;
                throw new Exception($"{emoji} preview does not match the generated image");
            }
            finally
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
        }

        Console.WriteLine("Emoji rendering checks passed.");
    }

    static byte[] RenderPixels(string emoji)
    {
        var bitmap = new FormatConvertedBitmap(
            EmojiRenderer.RenderEmojiToImage(emoji), PixelFormats.Bgra32, null, 0);
        var pixels = new byte[90 * 90 * 4];
        bitmap.CopyPixels(pixels, 90 * 4, 0);
        return pixels;
    }
}
