using System;
using System.IO;
using System.Windows.Media.Imaging;
using EmojiFolderIcon.Core;
using SkiaSharp;

internal static class Program
{
    private static readonly EmojiConverter Converter = new EmojiConverter();
    private static string imagePath = "";
    private static string iconPath = "";

    [STAThread]
    private static void Main()
    {
        string prefix = Path.Combine(Environment.CurrentDirectory, "image-editing-" + Guid.NewGuid().ToString("N"));
        imagePath = prefix + ".png";
        iconPath = prefix + ".ico";
        try
        {
            TestCropAndZoom();
            TestTolerance();
            TestAutomaticBackground();
            TestTransparencyAndCompatibility();
            TestValidation();
            Console.WriteLine("Image editing tests passed.");
        }
        finally
        {
            if (File.Exists(imagePath)) File.Delete(imagePath);
            if (File.Exists(iconPath))
            {
                File.SetAttributes(iconPath, FileAttributes.Normal);
                File.Delete(iconPath);
            }
        }
    }

    private static void TestAutomaticBackground()
    {
        var auto = new CustomImageEditOptions(CustomImageBackground.Auto, 16);
        var blue = new SKColor(30, 120, 200);
        Save(16, 16, (x, y) => x >= 4 && x < 12 && y >= 4 && y < 12 ? SKColors.Red : blue);
        CheckPixel(Preview(auto), 4, 4, 0, 0, 0, 0);
        CheckPixel(Preview(auto), 32, 32, 0, 0, 255, 255);
        CheckIconMatches(auto);

        Save(16, 16, (x, y) => x < 8 ? SKColors.Blue : SKColors.Lime);
        CheckPixel(Preview(auto), 4, 4, 255, 0, 0, 255);
        CheckPixel(Preview(auto), 60, 4, 0, 255, 0, 255);
        Save(16, 16, (x, y) => x < 4 ? SKColors.Transparent : SKColors.Red);
        CheckPixel(Preview(auto), 32, 32, 0, 0, 255, 255);
        Save(16, 16, (_, _) => blue);
        CheckPixel(Preview(auto), 32, 32, 200, 120, 30, 255);
    }

    private static void Save(int width, int height, Func<int, int, SKColor> color)
    {
        using var bitmap = new SKBitmap(width, height, SKColorType.Rgba8888, SKAlphaType.Unpremul);
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                bitmap.SetPixel(x, y, color(x, y));
        using var data = bitmap.Encode(SKEncodedImageFormat.Png, 100);
        File.WriteAllBytes(imagePath, data.ToArray());
    }

    private static byte[] Preview(CustomImageEditOptions options, int size = 64)
    {
        BitmapSource bitmap = Converter.RenderCustomImagePreview(imagePath, options, size);
        if (!bitmap.IsFrozen) throw new Exception("Preview must be frozen.");
        byte[] pixels = new byte[size * size * 4];
        bitmap.CopyPixels(pixels, size * 4, 0);
        return pixels;
    }

    private static void CheckPixel(byte[] pixels, int x, int y, byte b, byte g, byte r, byte a, int size = 64)
    {
        int i = (y * size + x) * 4;
        if (Math.Abs(pixels[i] - b) > 2 || Math.Abs(pixels[i + 1] - g) > 2 ||
            Math.Abs(pixels[i + 2] - r) > 2 || Math.Abs(pixels[i + 3] - a) > 2)
            throw new Exception($"Unexpected pixel at {x},{y}: {pixels[i]},{pixels[i + 1]},{pixels[i + 2]},{pixels[i + 3]}");
    }

    private static void CheckIconMatches(CustomImageEditOptions options)
    {
        Converter.ConvertImageToIcon(imagePath, iconPath, options);
        using var reader = new BinaryReader(File.OpenRead(iconPath));
        reader.BaseStream.Position = 4;
        int count = reader.ReadUInt16();
        if (count != 7) throw new Exception("Unexpected ICO entry count.");
        for (int i = 0; i < count; i++)
        {
            int size = reader.ReadByte();
            if (size == 0) size = 256;
            reader.BaseStream.Position += 7;
            reader.ReadUInt32();
            int offset = reader.ReadInt32();
            long nextEntry = reader.BaseStream.Position;
            reader.BaseStream.Position = offset + 40;
            byte[] straight = reader.ReadBytes(size * size * 4);
            byte[] preview = Preview(options, size);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    int p = (y * size + x) * 4;
                    int s = ((size - 1 - y) * size + x) * 4;
                    int a = straight[s + 3];
                    if (preview[p + 3] != a) throw new Exception("Preview and ICO alpha differ.");
                    for (int channel = 0; channel < 3; channel++)
                        if (Math.Abs(preview[p + channel] - straight[s + channel] * a / 255) > 1)
                            throw new Exception("Preview and ICO colors differ.");
                }
            reader.BaseStream.Position = nextEntry;
        }
    }

    private static void TestCropAndZoom()
    {
        Save(16, 16, (x, y) => x < 8
            ? (y < 8 ? SKColors.Red : SKColors.Blue)
            : (y < 8 ? SKColors.Lime : SKColors.Yellow));
        var topLeft = new CustomImageEditOptions(cropWidth: .5f, cropHeight: .5f);
        var bottomRight = new CustomImageEditOptions(cropLeft: .5f, cropTop: .5f, cropWidth: .5f, cropHeight: .5f);
        CheckPixel(Preview(topLeft), 32, 32, 0, 0, 255, 255);
        CheckPixel(Preview(bottomRight), 32, 32, 0, 255, 255, 255);
        var bottomLeft = new CustomImageEditOptions(cropTop: .5f, cropWidth: .5f, cropHeight: .5f);
        CheckPixel(Preview(bottomLeft), 32, 32, 255, 0, 0, 255);

        Save(16, 16, (x, y) => x >= 4 && x < 12 && y >= 4 && y < 12 ? SKColors.Red : SKColors.Blue);
        var centered = new CustomImageEditOptions(cropLeft: .25f, cropTop: .25f, cropWidth: .5f, cropHeight: .5f);
        CheckPixel(Preview(centered), 32, 32, 0, 0, 255, 255);
        CheckPixel(Preview(new CustomImageEditOptions()), 8, 8, 255, 0, 0, 255);
        var zoom = new CustomImageEditOptions(zoom: 2);
        CheckPixel(Preview(zoom), 8, 8, 0, 0, 255, 255);
        CheckIconMatches(new CustomImageEditOptions(cropLeft: .125f, cropTop: .125f, cropWidth: .75f, cropHeight: .75f, zoom: 1.5f));
    }

    private static void TestTolerance()
    {
        foreach (bool white in new[] { true, false })
        {
            byte shade = white ? (byte)245 : (byte)10;
            Save(16, 16, (x, y) => x < 2 || y < 2 || x >= 14 || y >= 14
                ? new SKColor(shade, shade, shade)
                : (x >= 6 && x < 10 && y >= 6 && y < 10 ? (white ? SKColors.White : SKColors.Black) : SKColors.Red));
            var mode = white ? CustomImageBackground.White : CustomImageBackground.Black;
            CheckPixel(Preview(new CustomImageEditOptions(mode, 9)), 4, 4, shade, shade, shade, 255);
            var remove = new CustomImageEditOptions(mode, 10);
            CheckPixel(Preview(remove), 4, 4, 0, 0, 0, 0);
            CheckPixel(Preview(remove), 32, 32, white ? (byte)255 : (byte)0, white ? (byte)255 : (byte)0, white ? (byte)255 : (byte)0, 255);
            CheckIconMatches(remove);
        }
    }

    private static void TestTransparencyAndCompatibility()
    {
        Save(8, 8, (x, y) => x < 2 ? SKColors.Transparent : new SKColor(200, 100, 50, 128));
        var keep = new CustomImageEditOptions();
        if (keep.CompositeKeepOnWhite) throw new Exception("White composition must default to false.");
        CheckPixel(Preview(keep), 4, 32, 0, 0, 0, 0);
        CheckPixel(Preview(keep), 48, 32, 25, 50, 100, 128);
        CheckIconMatches(keep);
        foreach (var background in new[] { CustomImageBackground.White, CustomImageBackground.Black })
        {
            var removal = new CustomImageEditOptions(background, compositeKeepOnWhite: true);
            CheckPixel(Preview(removal), 4, 32, 0, 0, 0, 0);
            CheckPixel(Preview(removal), 48, 32, 25, 50, 100, 128);
            CheckIconMatches(removal);
        }

        var legacy = Converter.RenderCustomImagePreview(imagePath);
        byte[] pixels = new byte[128 * 128 * 4];
        legacy.CopyPixels(pixels, 128 * 4, 0);
        CheckPixel(pixels, 4, 64, 255, 255, 255, 255, 128);
        var whiteKeep = new CustomImageEditOptions(compositeKeepOnWhite: true);
        if (!whiteKeep.CompositeKeepOnWhite) throw new Exception("White composition was not enabled.");
        if (!pixels.AsSpan().SequenceEqual(Preview(whiteKeep, 128)))
            throw new Exception("White composition differs from the legacy preview.");
        Converter.ConvertImageToIcon(imagePath, iconPath);
        byte[] legacyIcon = File.ReadAllBytes(iconPath);
        CheckIconMatches(whiteKeep);
        if (!legacyIcon.AsSpan().SequenceEqual(File.ReadAllBytes(iconPath)))
            throw new Exception("White composition differs from the legacy icon.");
    }

    private static void TestValidation()
    {
        ExpectInvalid(() => new CustomImageEditOptions(tolerance: 256));
        ExpectInvalid(() => new CustomImageEditOptions(cropLeft: .75f, cropWidth: .5f));
        ExpectInvalid(() => new CustomImageEditOptions(cropTop: float.NaN));
        ExpectInvalid(() => new CustomImageEditOptions(zoom: .9f));
        ExpectInvalid(() => new CustomImageEditOptions(zoom: float.PositiveInfinity));
    }

    private static void ExpectInvalid(Action action)
    {
        try { action(); }
        catch (ArgumentOutOfRangeException) { return; }
        throw new Exception("Invalid options were accepted.");
    }
}
