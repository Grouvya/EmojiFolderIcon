using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using EmojiFolderIcon.Core;
using EmojiFolderIcon.UI;
using SkiaSharp;

class Program
{
    [STAThread]
    static void Main()
    {
        foreach (var emoji in EmojiLibrary.All)
        {
            if (EmojiSearch.GetName(emoji) == emoji)
                throw new Exception($"Missing search name for {emoji}");
        }
        CheckSearch("🐰", "Animals & Nature", "flower", false);
        CheckSearch("🌷", "Animals & Nature", "flower", true);
        CheckSearch("🍕", "Food & Drink", "PIZZA", true);
        CheckSearch("🍋", "Food & Drink", "pizza", false);
        CheckSearch("☕", "Food & Drink", "coffee", true);
        CheckSearch("🚀", "Travel & Places", "rocket", true);
        CheckSearch("❤️", "Symbols", "red heart", true);
        CheckSearch("♈", "Symbols", "heart", false);
        CheckSearch("🐻‍❄️", "Animals & Nature", "polar bear", true);
        CheckSearch("🐱", "Animals & Nature", "animals cat", true);
        CheckSearch("🐰", "Animals & Nature", "animals cat", false);
        CheckSearch("🐻‍❄️", "Animals & Nature", "🐻‍❄", true);
        CheckSearch("1️⃣", "Symbols", "1⃣", true);
        CheckSearch("🐰", "Animals & Nature", "\uFE0F", false);
        CheckSearch("🐰", "Animals & Nature", "animals", true);
        CheckSearch("🐰", "Animals & Nature", "no-such-emoji-zzz", false);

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

        static void CheckSearch(string emoji, string category, string query, bool expected)
        {
            if (EmojiSearch.Matches(emoji, category, query) != expected)
                throw new Exception($"Search mismatch for {emoji} and '{query}'");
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

        CheckCustomImage(converter, CustomImageBackground.White);
        CheckCustomImage(converter, CustomImageBackground.Black);
        Console.WriteLine("Emoji and custom-image rendering checks passed.");
    }

    static byte[] RenderPixels(string emoji)
    {
        var bitmap = new FormatConvertedBitmap(
            EmojiRenderer.RenderEmojiToImage(emoji), PixelFormats.Bgra32, null, 0);
        var pixels = new byte[90 * 90 * 4];
        bitmap.CopyPixels(pixels, 90 * 4, 0);
        return pixels;
    }

    static void CheckCustomImage(EmojiConverter converter, CustomImageBackground mode)
    {
        string image = Path.Combine(Path.GetTempPath(), $"EmojiFolderIcon-image-{Guid.NewGuid():N}.png");
        string icon = Path.Combine(Path.GetTempPath(), $"EmojiFolderIcon-image-{Guid.NewGuid():N}.ico");
        try
        {
            SKColor background = mode == CustomImageBackground.White ? SKColors.White : SKColors.Black;
            using (var bitmap = new SKBitmap(16, 16))
            {
                bitmap.Erase(background);
                for (int y = 4; y < 12; y++)
                for (int x = 4; x < 12; x++)
                    bitmap.SetPixel(x, y, SKColors.Red);
                for (int y = 6; y < 10; y++)
                for (int x = 6; x < 10; x++)
                    bitmap.SetPixel(x, y, background);
                bitmap.SetPixel(0, 0, SKColors.Transparent);
                bitmap.SetPixel(2, 2, mode == CustomImageBackground.White
                    ? new SKColor(248, 248, 248) : new SKColor(8, 8, 8));
                for (int y = 4; y <= 6; y++)
                for (int x = 4; x <= 6; x++)
                    bitmap.SetPixel(x, y, new SKColor(0, 200, 0, 128));
                using var data = bitmap.Encode(SKEncodedImageFormat.Png, 100);
                using var output = File.Create(image);
                data.SaveTo(output);
            }

            var keep = converter.RenderCustomImagePreview(image);
            byte[] keepPixels = Pixels(keep);
            if (AlphaAt(keepPixels, 0, 0) != 255 || AlphaAt(keepPixels, 2, 2) != 255)
                throw new Exception($"{mode}: keeping the background must preserve the existing opaque canvas.");
            converter.ConvertImageToIcon(image, icon);
            CheckIconMatches(keepPixels, icon, $"{mode}: keeping the background");

            var opposite = mode == CustomImageBackground.White ? CustomImageBackground.Black : CustomImageBackground.White;
            if (AlphaAt(Pixels(converter.RenderCustomImagePreview(image, opposite)), 2, 2) != 255)
                throw new Exception($"{mode}: the opposite background color must not be removed.");

            var preview = converter.RenderCustomImagePreview(image, mode);
            byte[] previewPixels = Pixels(preview);
            if (AlphaAt(previewPixels, 0, 0) != 0 || AlphaAt(previewPixels, 2, 2) != 0)
                throw new Exception($"{mode}: transparent and near-background edge pixels must be transparent.");
            if (AlphaAt(previewPixels, 8, 8) != 255)
                throw new Exception($"{mode}: enclosed matching details must be retained.");
            if (Math.Abs(AlphaAt(previewPixels, 5, 5) - 128) > 4)
                throw new Exception($"{mode}: pre-existing partial transparency must be retained.");

            converter.ConvertImageToIcon(image, icon, mode);
            CheckIconMatches(previewPixels, icon, mode.ToString());
            if (mode == CustomImageBackground.White)
                CheckWindowSelection(image);
        }
        finally
        {
            if (File.Exists(image)) File.Delete(image);
            if (File.Exists(icon))
            {
                File.SetAttributes(icon, FileAttributes.Normal);
                File.Delete(icon);
            }
        }

        static void CheckWindowSelection(string image)
        {
            var window = new MainWindow();
            try
            {
                var selector = (ComboBox)window.FindName("BackgroundSelector");
                var grid = (ListBox)window.FindName("EmojiGrid");
                var preview = (Image)window.FindName("IconPreview");
                var headerIcon = (Image)window.FindName("HeaderAppIcon");
                if (headerIcon.Width < 64 || headerIcon.Height < 64 ||
                    headerIcon.Source is not BitmapSource headerBitmap ||
                    headerBitmap.PixelWidth < 256 || headerBitmap.PixelHeight < 256)
                    throw new Exception("The header icon must use the larger, high-resolution image.");
                if (selector.IsEnabled || selector.SelectedIndex != 0)
                    throw new Exception("Background controls must initially be disabled with the original background selected.");
                typeof(MainWindow).GetField("_selectedImage", BindingFlags.Instance | BindingFlags.NonPublic)!
                    .SetValue(window, image);
                selector.IsEnabled = true;
                selector.SelectedIndex = 1;
                var pixels = new byte[128 * 128 * 4];
                ((BitmapSource)preview.Source).CopyPixels(pixels, 128 * 4, 0);
                if (pixels[((2 * 8 + 4) * 128 + 2 * 8 + 4) * 4 + 3] != 0)
                    throw new Exception("Changing the background selection must update the preview.");
                grid.SelectedIndex = 0;
                if (selector.IsEnabled || ((TextBlock)window.FindName("TxtPreview")).Text != "Selected emoji")
                    throw new Exception("Selecting an emoji must disable custom-image background controls.");
            }
            finally
            {
                window.Close();
            }
        }

        static byte[] Pixels(BitmapSource source)
        {
            var converted = new FormatConvertedBitmap(source, PixelFormats.Pbgra32, null, 0);
            var pixels = new byte[128 * 128 * 4];
            converted.CopyPixels(pixels, 128 * 4, 0);
            return pixels;
        }

        static void CheckIconMatches(byte[] expected, string path, string label)
        {
            using var stream = File.OpenRead(path);
            var decoder = new IconBitmapDecoder(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
            byte[] actual = Pixels(decoder.Frames.First(frame => frame.PixelWidth == 128));
            if (expected.Where((value, i) => Math.Abs(value - actual[i]) > 2).Any())
                throw new Exception($"{label}: preview does not match the generated icon.");
        }

        static byte AlphaAt(byte[] pixels, int x, int y) => pixels[((y * 8 + 4) * 128 + x * 8 + 4) * 4 + 3];
    }
}
